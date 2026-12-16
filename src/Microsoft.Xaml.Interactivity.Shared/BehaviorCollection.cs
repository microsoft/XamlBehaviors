// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using Windows.ApplicationModel;
using Windows.Foundation.Collections;

#if WinUI
using Microsoft.UI.Xaml;
#else
using Windows.UI.Xaml;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// Represents a collection of IBehaviors with a shared <see cref="Microsoft.Xaml.Interactivity.BehaviorCollection.AssociatedObject"/>.
/// </summary>
public sealed partial class BehaviorCollection : DependencyObjectCollection
{
    // A reusable list for the snapshots used to iterate over the behaviors while their hooks
    // modify the collection, so that attaching and detaching doesn't allocate on every call.
    // It is thread static as the behaviors are on the UI thread (there is one per window).
    [ThreadStatic]
    private static List<DependencyObject?>? s_snapshotCache;

    // After a VectorChanged event we need to compare the current state of the collection
    // with the old collection so that we can call Detach on all removed items. This mirror is
    // always updated before any behavior hook runs, as a hook can modify the collection. An item
    // that was rejected (and so is never attached) is a null entry, to keep the indices aligned.
    private readonly List<DependencyObject?> _oldCollection = [];

    // Set while detaching, so that a behavior added by a hook isn't attached to an object the collection is leaving,
    // and so that a hook detaching the collection again is ignored
    private bool _isDetaching;

    /// <summary>
    /// Initializes a new instance of the <see cref="BehaviorCollection"/> class.
    /// </summary>
    public BehaviorCollection()
    {
        VectorChanged += BehaviorCollection_VectorChanged;
    }

    /// <summary>
    /// Gets the <see cref="DependencyObject"/> to which the <see cref="BehaviorCollection"/> is attached, or <see langword="null"/> while it is detached.
    /// </summary>
    public DependencyObject? AssociatedObject
    {
        get;
        private set;
    }

    /// <summary>
    /// Attaches the collection of behaviors to the specified <see cref="DependencyObject"/>.
    /// </summary>
    /// <param name="associatedObject">The <see cref="DependencyObject"/> to which to attach.</param>
    /// <remarks>
    /// If a behavior throws, the exception propagates and the remaining behaviors are not attached.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// The <see cref="BehaviorCollection"/> is already attached to a different <see cref="DependencyObject"/>.
    /// </exception>
    public void Attach(DependencyObject associatedObject)
    {
        // Already attached to this object
        if (associatedObject == AssociatedObject)
        {
            return;
        }

        // Behaviors are not attached in the designer
        if (DesignMode.DesignModeEnabled)
        {
            return;
        }

        // Attached to a different object
        if (AssociatedObject != null)
        {
            throw new InvalidOperationException(ResourceHelper.GetString("CannotAttachBehaviorMultipleTimesExceptionMessage"));
        }

        Debug.Assert(associatedObject != null, "The previous checks should keep us from ever setting null here.");
        AssociatedObject = associatedObject;

        // Nothing to attach in an empty collection
        if (_oldCollection.Count == 0)
        {
            return;
        }

        // A single behavior is the common case, and a hook can't invalidate any other item, so skip the snapshot
        if (_oldCollection.Count == 1)
        {
            if (_oldCollection[0] is { } singleItem)
            {
                AttachBehavior(singleItem);
            }

            return;
        }

        // The behaviors can modify the collection from their hooks, so iterate over a snapshot
        List<DependencyObject?> snapshot = RentSnapshot();

        try
        {
            for (int i = 0; i < snapshot.Count; i++)
            {
                DependencyObject? item = snapshot[i];

                // Skip the nulls of rejected items, and the behaviors a hook removed before they were attached
                if (item != null && _oldCollection.Contains(item))
                {
                    AttachBehavior(item);
                }
            }
        }
        finally
        {
            ReturnSnapshot(snapshot);
        }
    }

    /// <summary>
    /// Detaches the collection of behaviors from the <see cref="Microsoft.Xaml.Interactivity.BehaviorCollection.AssociatedObject"/>.
    /// </summary>
    /// <remarks>
    /// If a behavior throws, the exception propagates, the remaining behaviors are not detached and the collection stays attached.
    /// Calling this method from a behavior while the collection is already being detached has no effect.
    /// </remarks>
    public void Detach()
    {
        // A hook can end up detaching the collection again (for example by removing it from its element).
        // That has to be ignored, as the outer call is detaching the behaviors and then clears AssociatedObject.
        if (_isDetaching)
        {
            return;
        }

        // Keep AssociatedObject set for the hooks, but stop behaviors added by a hook from being attached
        _isDetaching = true;

        try
        {
            // Same shortcuts as in Attach
            if (_oldCollection.Count == 1)
            {
                if (_oldCollection[0] is { } singleItem)
                {
                    DetachBehavior((IBehavior)singleItem);
                }
            }
            else if (_oldCollection.Count > 1)
            {
                DetachSnapshot();
            }
        }
        finally
        {
            _isDetaching = false;
        }

        AssociatedObject = null;
    }

    /// <summary>
    /// Detaches all the behaviors in the collection, iterating over a snapshot as the hooks can modify the collection.
    /// </summary>
    private void DetachSnapshot()
    {
        List<DependencyObject?> snapshot = RentSnapshot();

        try
        {
            for (int i = 0; i < snapshot.Count; i++)
            {
                // Skip the nulls of rejected items, and the behaviors a hook removed (which detached them)
                if (snapshot[i] is { } item && _oldCollection.Contains(item))
                {
                    DetachBehavior((IBehavior)item);
                }
            }
        }
        finally
        {
            ReturnSnapshot(snapshot);
        }
    }

    /// <summary>
    /// Keeps the mirror of the collection in sync with the changes, and attaches or detaches the behaviors accordingly.
    /// </summary>
    /// <param name="sender">The collection that changed.</param>
    /// <param name="eventArgs">The description of the change.</param>
    private void BehaviorCollection_VectorChanged(IObservableVector<DependencyObject> sender, IVectorChangedEventArgs eventArgs)
    {
        // The mirror has to be updated before any behavior hook runs, as the nested events of a hook are mapped through it
        switch (eventArgs.CollectionChange)
        {
            // A reset (such as a Clear) rebuilds the whole mirror
            case CollectionChange.Reset:
                ResetItems();
                break;

            // A new item: validate it, add it to the mirror (or a null if rejected) and attach it
            case CollectionChange.ItemInserted:
                int insertedIndex = (int)eventArgs.Index;
                DependencyObject insertedItem = this[insertedIndex];
                InvalidOperationException? insertError = GetValidationException(insertedItem, _oldCollection);

                // A null placeholder for a rejected item keeps the mirror indices aligned with the collection
                _oldCollection.Insert(insertedIndex, insertError == null ? insertedItem : null);

                if (insertError != null)
                {
                    throw insertError;
                }

                AttachBehavior(insertedItem);
                break;

            // A replaced item: validate the new one, swap it in the mirror, then detach the old one and attach the new one
            case CollectionChange.ItemChanged:
                int changeIndex = (int)eventArgs.Index;
                DependencyObject newItem = this[changeIndex];
                DependencyObject? oldItem = _oldCollection[changeIndex];
                InvalidOperationException? changeError = GetValidationException(newItem, _oldCollection);

                _oldCollection[changeIndex] = changeError == null ? newItem : null;

                // The old item is gone from the collection either way, so it is always detached
                if (oldItem != null)
                {
                    DetachBehavior((IBehavior)oldItem);
                }

                if (changeError != null)
                {
                    throw changeError;
                }

                // The hook of the old behavior might have removed the new one
                if (_oldCollection.Contains(newItem))
                {
                    AttachBehavior(newItem);
                }

                break;

            // A removed item: look it up in the mirror (the collection no longer has it), drop it and detach it
            case CollectionChange.ItemRemoved:
                int removedIndex = (int)eventArgs.Index;
                DependencyObject? removedItem = _oldCollection[removedIndex];
                _oldCollection.RemoveAt(removedIndex);

                if (removedItem != null)
                {
                    DetachBehavior((IBehavior)removedItem);
                }

                break;

            default:
                Debug.Assert(false, "Unsupported collection operation attempted.");
                break;
        }
    }

    /// <summary>
    /// Handles a reset of the collection (such as <c>Clear</c>): detaches the old behaviors and attaches the new ones.
    /// </summary>
    private void ResetItems()
    {
        // Read through the interface: in the legacy uap10.0 project Count can't be accessed on this class without the `this.` qualifier
        // (CS0120, and CS0205 through base), which the code style analyzers flag as unnecessary for the SDK-style projects
        IList<DependencyObject> items = this;

        // Nothing to do when clearing an empty collection, as the mirror already matches it
        if (_oldCollection.Count == 0 && items.Count == 0)
        {
            return;
        }

        // The old behaviors, to detach after the mirror has been rebuilt
        List<DependencyObject?> oldItems = RentSnapshot();
        InvalidOperationException? error = null;

        try
        {
            // Rebuild the mirror from the collection first, validating each item and without running any hook
            _oldCollection.Clear();

            for (int i = 0; i < items.Count; i++)
            {
                DependencyObject item = items[i];
                InvalidOperationException? itemError = GetValidationException(item, _oldCollection);

                // Rejected items get a null placeholder, and the first error is thrown at the end
                _oldCollection.Add(itemError == null ? item : null);
                error ??= itemError;
            }

            // Taken before the hooks run, so that the behaviors they add are not attached twice. A Clear has
            // nothing to attach, unless a hook adds items, which are attached by the insert itself. This is a plain
            // allocation, as a reset that keeps items is rare (only IVector.ReplaceAll can do it) and not worth a second cache.
            List<DependencyObject?>? newItems = _oldCollection.Count > 0 ? [.. _oldCollection] : null;

            // Detach the old behaviors, skipping the nulls of rejected items and the ones that are still in the
            // collection (kept by the reset, or added again by a hook, so they are still attached)
            for (int i = 0; i < oldItems.Count; i++)
            {
                if (oldItems[i] is { } oldItem && !_oldCollection.Contains(oldItem))
                {
                    DetachBehavior((IBehavior)oldItem);
                }
            }

            if (newItems != null)
            {
                // Attach the new behaviors, unless a detach hook removed them
                for (int i = 0; i < newItems.Count; i++)
                {
                    if (newItems[i] is { } newItem && _oldCollection.Contains(newItem))
                    {
                        AttachBehavior(newItem);
                    }
                }
            }
        }
        finally
        {
            ReturnSnapshot(oldItems);
        }

        if (error != null)
        {
            throw error;
        }
    }

    /// <summary>
    /// Gets a list with a copy of the mirror, to iterate over while the hooks of the behaviors modify the collection.
    /// </summary>
    /// <returns>The snapshot, which has to be given back with <see cref="ReturnSnapshot"/> when done.</returns>
    /// <remarks>
    /// The snapshots are reused to not allocate on every attach and detach. A thread static list is enough as
    /// the behaviors are on the UI thread, and a nested call allocates its own list.
    /// </remarks>
    private List<DependencyObject?> RentSnapshot()
    {
        List<DependencyObject?> snapshot = s_snapshotCache ?? [];

        s_snapshotCache = null;
        snapshot.AddRange(_oldCollection);

        return snapshot;
    }

    /// <summary>
    /// Clears a snapshot and makes it available for reuse.
    /// </summary>
    /// <param name="snapshot">The snapshot to give back.</param>
    private static void ReturnSnapshot(List<DependencyObject?> snapshot)
    {
        snapshot.Clear();
        s_snapshotCache = snapshot;
    }

    /// <summary>
    /// Attaches a behavior to the <see cref="AssociatedObject"/>, if the collection is attached and not detaching.
    /// </summary>
    /// <param name="item">The behavior to attach.</param>
    private void AttachBehavior(DependencyObject item)
    {
        IBehavior behavior = (IBehavior)item;

        // Nothing to attach to when the collection isn't attached, a hook detached it, or it is being detached.
        // A behavior a hook already attached to this object (for example by adding it again) is skipped too.
        if (AssociatedObject != null && !_isDetaching && behavior.AssociatedObject != AssociatedObject)
        {
            behavior.Attach(AssociatedObject);
        }
    }

    /// <summary>
    /// Detaches a behavior, if it is attached.
    /// </summary>
    /// <param name="behavior">The behavior to detach.</param>
    private static void DetachBehavior(IBehavior behavior)
    {
        // A behavior can already be detached, for example if a hook of another behavior removed it
        if (behavior.AssociatedObject != null)
        {
            behavior.Detach();
        }
    }

    /// <summary>
    /// Checks whether an item can be added to the collection.
    /// </summary>
    /// <param name="item">The item to validate.</param>
    /// <param name="existingItems">The items already in the collection, to detect duplicates.</param>
    /// <returns>The exception to throw if the item is not valid, or <see langword="null"/> otherwise.</returns>
    private static InvalidOperationException? GetValidationException(DependencyObject item, List<DependencyObject?> existingItems)
    {
        if (item is not IBehavior)
        {
            return new InvalidOperationException(ResourceHelper.GetString("NonBehaviorAddedToBehaviorCollectionExceptionMessage"));
        }

        if (existingItems.Contains(item))
        {
            return new InvalidOperationException(ResourceHelper.GetString("DuplicateBehaviorInCollectionExceptionMessage"));
        }

        return null;
    }
}