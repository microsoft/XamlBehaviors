// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if WinUI
using Microsoft.UI.Xaml;
#else
using Windows.UI.Xaml;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A base class for behaviors that can only do their work while their <see cref="Behavior{T}.AssociatedObject"/> is loaded, because they
/// need its ancestors, its composition visuals or its size. Override <see cref="OnAssociatedObjectLoaded"/> to get them ready and
/// <see cref="OnAssociatedObjectUnloaded"/> to release them.
/// </summary>
/// <typeparam name="T">The type of the object to attach to.</typeparam>
/// <remarks>
/// <para>
/// A behavior declared in markup is attached while the page is parsed, before its element is in the visual tree, so
/// <see cref="Behavior.OnAttached"/> can't use any of that. This class takes care of the <c>Loaded</c> and <c>Unloaded</c> events of the element,
/// including the cases that can't be handled with just those two events: an element that is already loaded when the behavior is attached
/// (so <c>Loaded</c> won't be raised for it), or an <c>Unloaded</c> event that is raised for an element that was added back to the tree in the meantime.
/// </para>
/// <para>
/// The two hooks are always paired: each call to <see cref="OnAssociatedObjectLoaded"/> is matched by exactly one call to
/// <see cref="OnAssociatedObjectUnloaded"/>, before the next call to <see cref="OnAssociatedObjectLoaded"/> and at the latest when the behavior is
/// detached while its element is loaded, and the second one is never called without the first. <see cref="Behavior{T}.AssociatedObject"/> is not
/// <see langword="null"/> in either of them. The exceptions that the hooks throw propagate to the caller (the event or <c>Attach</c>/<c>Detach</c>)
/// after the state of the behavior has been updated, so they don't break the pairing: a hook that throws still counts as called.
/// </para>
/// <para>
/// <see cref="Behavior.OnAttached"/> and <see cref="Behavior.OnDetaching"/> are sealed, so that this logic can't be bypassed. Set up what doesn't
/// need the element to be loaded in the constructor or in the property change callbacks, and release what is set up in
/// <see cref="OnAssociatedObjectLoaded"/> in <see cref="OnAssociatedObjectUnloaded"/>, which also runs when the behavior is detached.
/// </para>
/// <para>
/// When the behavior is in the <see cref="Interaction.BehaviorsProperty"/> collection of its element, an actual unload also detaches the
/// collection, so <see cref="OnAssociatedObjectUnloaded"/> is called because of that and the behavior is attached again (so
/// <see cref="OnAssociatedObjectLoaded"/> is called again) when the element is loaded again.
/// If the element is removed from the tree and added back in the same tick, the hooks are called again in order, so that whatever the behavior
/// cached from the tree is up to date.
/// </para>
/// <para>
/// On Windows versions older than 10.0.17763 (which the legacy project can run on) the load state of an element can't be queried reliably.
/// There the pairing is still guaranteed, but the hooks can run more often than needed, an element that was added to the tree and whose
/// <c>Loaded</c> event is still pending can already be reported as loaded when the behavior is attached, and an element that was removed
/// and added back in the same tick can be reported as unloaded while it is in the tree, until it is loaded again.
/// </para>
/// </remarks>
public abstract class LoadedDependentBehavior<T> : Behavior<T> where T : FrameworkElement
{
    private bool _isLoaded;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoadedDependentBehavior{T}"/> class.
    /// </summary>
    protected LoadedDependentBehavior()
    {
    }

    /// <summary>
    /// Gets a value indicating whether the behavior is currently between a call to <see cref="OnAssociatedObjectLoaded"/> and the
    /// call to <see cref="OnAssociatedObjectUnloaded"/> that follows it.
    /// </summary>
    /// <remarks>
    /// This is <see langword="true"/> in <see cref="OnAssociatedObjectLoaded"/> and <see langword="false"/> in
    /// <see cref="OnAssociatedObjectUnloaded"/>, even if either throws. It follows the hooks, not <see cref="FrameworkElement.IsLoaded"/>: the
    /// two differ while the <c>Unloaded</c> event of an element that was removed from the tree is still pending, after an element was removed
    /// and added back in the same tick (until its <c>Loaded</c> event is raised), and on Windows versions older than 10.0.17763.
    /// </remarks>
    protected bool IsAssociatedObjectLoaded
    {
        get { return this._isLoaded; }
    }

    /// <summary>
    /// Called when the <see cref="Behavior{T}.AssociatedObject"/> is loaded: when the behavior is attached to an element that is
    /// already loaded (before <see cref="Behavior.Attach"/> returns), or when the element raises <c>Loaded</c> after the behavior was attached.
    /// </summary>
    /// <remarks>
    /// <see cref="OnAssociatedObjectUnloaded"/> is always called before this method is called again, and
    /// <see cref="IsAssociatedObjectLoaded"/> is already <see langword="true"/> when this method is called. A hook that detaches
    /// the behavior gets <see cref="OnAssociatedObjectUnloaded"/> called by that call to <see cref="Behavior.Detach"/> (the behavior can't be attached
    /// again from <see cref="OnAssociatedObjectUnloaded"/> while it is detaching).
    /// </remarks>
    protected virtual void OnAssociatedObjectLoaded()
    {
    }

    /// <summary>
    /// Called when the <see cref="Behavior{T}.AssociatedObject"/> is unloaded, or when the behavior is detached while it was
    /// loaded. It is only called after <see cref="OnAssociatedObjectLoaded"/>, and exactly once for each call to it.
    /// </summary>
    /// <remarks>
    /// <see cref="IsAssociatedObjectLoaded"/> is already <see langword="false"/> when this method is called. When called
    /// because the behavior is detaching, <see cref="Behavior{T}.AssociatedObject"/> is still set (<see cref="Behavior.Detach"/> clears it
    /// afterwards), and if this method throws the exception propagates from <see cref="Behavior.Detach"/>
    /// with <see cref="Behavior{T}.AssociatedObject"/> still set but the behavior already unsubscribed from the element.
    /// </remarks>
    protected virtual void OnAssociatedObjectUnloaded()
    {
    }

    /// <summary>
    /// Called after the behavior is attached to the <see cref="Behavior{T}.AssociatedObject"/>. Not overridable: use
    /// <see cref="OnAssociatedObjectLoaded"/> and <see cref="OnAssociatedObjectUnloaded"/>.
    /// </summary>
    protected sealed override void OnAttached()
    {
        // This validates the type of the associated object. If it throws, the events are not subscribed, so nothing has to be undone
        base.OnAttached();

        T element = this.AssociatedObject;

        // The events are subscribed before the hook can run, so that a hook that detaches the behavior unsubscribes them
        // (otherwise they would be left on an element that the behavior is not attached to anymore)
        element.Loaded += this.OnElementLoaded;
        element.Unloaded += this.OnElementUnloaded;

        if (ElementLoadState.HasRaisedLoaded(element))
        {
            this._isLoaded = true;
            this.OnAssociatedObjectLoaded();
        }
    }

    /// <summary>
    /// Called when the behavior is being detached from its <see cref="Behavior{T}.AssociatedObject"/>. Not overridable: use
    /// <see cref="OnAssociatedObjectUnloaded"/>.
    /// </summary>
    protected sealed override void OnDetaching()
    {
        try
        {
            // This is null if the type of the object was invalid, in which case nothing was subscribed or reported
            T element = this.AssociatedObject;

            if (element != null)
            {
                element.Loaded -= this.OnElementLoaded;
                element.Unloaded -= this.OnElementUnloaded;

                if (this._isLoaded)
                {
                    this._isLoaded = false;
                    this.OnAssociatedObjectUnloaded();
                }
            }
        }
        finally
        {
            base.OnDetaching();
        }
    }

    // The events are raised from a snapshot of their handlers, so the handlers can still run after being unsubscribed (when something else
    // detaches the behavior during the same event). The sender is checked, as the behavior might have been detached or attached to another element.
    private void OnElementLoaded(object sender, RoutedEventArgs e)
    {
        if (!ReferenceEquals(sender, this.AssociatedObject))
        {
            return;
        }

        if (this._isLoaded)
        {
            // The element was removed and added back to the tree in the same tick, so what the behavior got from the tree might have changed
            this._isLoaded = false;
            this.OnAssociatedObjectUnloaded();

            // The hook might have detached the behavior, or detached and attached it again, which already reported the element as loaded
            if (this._isLoaded || !ReferenceEquals(sender, this.AssociatedObject))
            {
                return;
            }
        }

        this._isLoaded = true;
        this.OnAssociatedObjectLoaded();
    }

    private void OnElementUnloaded(object sender, RoutedEventArgs e)
    {
        // Besides the stale events (see above), this ignores the events that have no matching Loaded: the Unloaded event of an element is raised
        // after the behavior was detached by Interaction in the same event (the hook was already called), and for an element that was added to a
        // Popup and removed in the same tick (it was never reported as loaded).
        if (!this._isLoaded || !ReferenceEquals(sender, this.AssociatedObject))
        {
            return;
        }

        // The event is raised asynchronously, so the element can be in the tree again by now (and, unless the platform can't tell,
        // that is the actual state: see ElementLoadState)
        if (ElementLoadState.IsConfirmedLoaded(this.AssociatedObject))
        {
            return;
        }

        this._isLoaded = false;
        this.OnAssociatedObjectUnloaded();
    }
}
