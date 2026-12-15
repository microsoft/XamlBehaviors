// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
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
    private static List<DependencyObject> s_snapshotCache;

    // After a VectorChanged event we need to compare the current state of the collection
    // with the old collection so that we can call Detach on all removed items. This mirror is
    // always updated before any behavior hook runs, as a hook can modify the collection. An item
    // that was rejected (and so is never attached) is a null entry, to keep the indices aligned.
    private readonly List<DependencyObject> _oldCollection = new List<DependencyObject>();

    // Set while detaching, so that a behavior added by a hook isn't attached to an object the collection is leaving,
    // and so that a hook detaching the collection again is ignored
    private bool _isDetaching;

    /// <summary>
    /// Initializes a new instance of the <see cref="BehaviorCollection"/> class.
    /// </summary>
    public BehaviorCollection()
    {
        this.VectorChanged += this.BehaviorCollection_VectorChanged;
    }

    /// <summary>
    /// Gets the <see cref="DependencyObject"/> to which the <see cref="BehaviorCollection"/> is attached.
    /// </summary>
    public DependencyObject AssociatedObject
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
        if (associatedObject == this.AssociatedObject)
        {
            return;
        }

        // Behaviors are not attached in the designer
        if (global::Windows.ApplicationModel.DesignMode.DesignModeEnabled)
        {
            return;
        }

        // Attached to a different object
        if (this.AssociatedObject != null)
        {
            throw new InvalidOperationException(ResourceHelper.GetString("CannotAttachBehaviorMultipleTimesExceptionMessage"));
        }

        Debug.Assert(associatedObject != null, "The previous checks should keep us from ever setting null here.");
        this.AssociatedObject = associatedObject;

        // Nothing to attach in an empty collection
        if (this._oldCollection.Count == 0)
        {
            return;
        }

        // A single behavior is the common case, and a hook can't invalidate any other item, so skip the snapshot
        if (this._oldCollection.Count == 1)
        {
            if (this._oldCollection[0] != null)
            {
                this.AttachBehavior(this._oldCollection[0]);
            }

            return;
        }

        // The behaviors can modify the collection from their hooks, so iterate over a snapshot
        List<DependencyObject> snapshot = this.RentSnapshot();

        try
        {
            for (int i = 0; i < snapshot.Count; i++)
            {
                DependencyObject item = snapshot[i];

                // Skip the nulls of rejected items, and the behaviors a hook removed before they were attached
                if (item != null && this._oldCollection.Contains(item))
                {
                    this.AttachBehavior(item);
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
        if (this._isDetaching)
        {
            return;
        }

        // Keep AssociatedObject set for the hooks, but stop behaviors added by a hook from being attached
        this._isDetaching = true;

        try
        {
            // Same shortcuts as in Attach
            if (this._oldCollection.Count == 1)
            {
                if (this._oldCollection[0] != null)
                {
                    DetachBehavior((IBehavior)this._oldCollection[0]);
                }
            }
            else if (this._oldCollection.Count > 1)
            {
                this.DetachSnapshot();
            }
        }
        finally
        {
            this._isDetaching = false;
        }

        this.AssociatedObject = null;
    }

    /// <summary>
    /// Detaches all the behaviors in the collection, iterating over a snapshot as the hooks can modify the collection.
    /// </summary>
    private void DetachSnapshot()
    {
        List<DependencyObject> snapshot = this.RentSnapshot();

        try
        {
            for (int i = 0; i < snapshot.Count; i++)
            {
                // Skip the nulls of rejected items, and the behaviors a hook removed (which detached them)
                if (snapshot[i] != null && this._oldCollection.Contains(snapshot[i]))
                {
                    DetachBehavior((IBehavior)snapshot[i]);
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
        if (eventArgs.CollectionChange == CollectionChange.Reset)
        {
            this.ResetItems();
            return;
        }

        int eventIndex = (int)eventArgs.Index;

        switch (eventArgs.CollectionChange)
        {
            // A new item: validate it, add it to the mirror (or a null if rejected) and attach it
            case CollectionChange.ItemInserted:
                DependencyObject insertedItem = this[eventIndex];
                InvalidOperationException insertError = GetValidationException(insertedItem, this._oldCollection);

                // A null placeholder for a rejected item keeps the mirror indices aligned with the collection
                this._oldCollection.Insert(eventIndex, insertError == null ? insertedItem : null);

                if (insertError != null)
                {
                    throw insertError;
                }

                this.AttachBehavior(insertedItem);
                break;

            // A replaced item: validate the new one, swap it in the mirror, then detach the old one and attach the new one
            case CollectionChange.ItemChanged:
                DependencyObject newItem = this[eventIndex];
                DependencyObject oldItem = this._oldCollection[eventIndex];
                InvalidOperationException changeError = GetValidationException(newItem, this._oldCollection);

                this._oldCollection[eventIndex] = changeError == null ? newItem : null;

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
                if (this._oldCollection.Contains(newItem))
                {
                    this.AttachBehavior(newItem);
                }

                break;

            // A removed item: look it up in the mirror (the collection no longer has it), drop it and detach it
            case CollectionChange.ItemRemoved:
                DependencyObject removedItem = this._oldCollection[eventIndex];
                this._oldCollection.RemoveAt(eventIndex);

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
        // Nothing to do when clearing an empty collection, as the mirror already matches it
        if (this._oldCollection.Count == 0 && this.Count == 0)
        {
            return;
        }

        // The old behaviors, to detach after the mirror has been rebuilt
        List<DependencyObject> oldItems = this.RentSnapshot();
        List<DependencyObject> newItems = null;
        InvalidOperationException error = null;

        try
        {
            // Rebuild the mirror from the collection first, validating each item and without running any hook
            this._oldCollection.Clear();

            for (int i = 0; i < this.Count; i++)
            {
                DependencyObject item = this[i];
                InvalidOperationException itemError = GetValidationException(item, this._oldCollection);

                // Rejected items get a null placeholder, and the first error is thrown at the end
                this._oldCollection.Add(itemError == null ? item : null);
                error = error ?? itemError;
            }

            // Taken before the hooks run, so that the behaviors they add are not attached twice. A Clear has
            // nothing to attach, unless a hook adds items, which are attached by the insert itself. This is a plain
            // allocation, as a reset that keeps items is rare (only IVector.ReplaceAll can do it) and not worth a second cache.
            newItems = this._oldCollection.Count > 0 ? new List<DependencyObject>(this._oldCollection) : null;

            // Detach the old behaviors, skipping the nulls of rejected items and the ones that are still in the
            // collection (kept by the reset, or added again by a hook, so they are still attached)
            for (int i = 0; i < oldItems.Count; i++)
            {
                if (oldItems[i] != null && !this._oldCollection.Contains(oldItems[i]))
                {
                    DetachBehavior((IBehavior)oldItems[i]);
                }
            }

            if (newItems != null)
            {
                // Attach the new behaviors, unless a detach hook removed them
                for (int i = 0; i < newItems.Count; i++)
                {
                    if (newItems[i] != null && this._oldCollection.Contains(newItems[i]))
                    {
                        this.AttachBehavior(newItems[i]);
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
    private List<DependencyObject> RentSnapshot()
    {
        List<DependencyObject> snapshot = s_snapshotCache ?? new List<DependencyObject>();

        s_snapshotCache = null;
        snapshot.AddRange(this._oldCollection);

        return snapshot;
    }

    /// <summary>
    /// Clears a snapshot and makes it available for reuse.
    /// </summary>
    /// <param name="snapshot">The snapshot to give back.</param>
    private static void ReturnSnapshot(List<DependencyObject> snapshot)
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
        if (this.AssociatedObject != null && !this._isDetaching && behavior.AssociatedObject != this.AssociatedObject)
        {
            behavior.Attach(this.AssociatedObject);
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
    private static InvalidOperationException GetValidationException(DependencyObject item, List<DependencyObject> existingItems)
    {
        if (!(item is IBehavior))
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