// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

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
/// <see cref="Behavior.OnAttached"/> can't use any of that. This class takes care of the <see cref="FrameworkElement.Loaded"/> and
/// <see cref="FrameworkElement.Unloaded"/> events of the element, including the cases that can't be handled with just those two events: an element
/// that is already loaded when the behavior is attached (so <see cref="FrameworkElement.Loaded"/> won't be raised for it), or an
/// <see cref="FrameworkElement.Unloaded"/> event that is raised for an element that was added back to the tree in the meantime.
/// </para>
/// <para>
/// The two hooks are always paired: each call to <see cref="OnAssociatedObjectLoaded"/> is matched by exactly one call to
/// <see cref="OnAssociatedObjectUnloaded"/>, before the next call to <see cref="OnAssociatedObjectLoaded"/> and at the latest when the behavior is
/// detached while its element is loaded, and the second one is never called without the first. Both are passed the element the behavior is attached
/// to, and <see cref="IsAssociatedObjectLoaded"/> is <see langword="true"/> from right before each call to the first until right before the matching
/// call to the second. The exceptions that the hooks throw propagate to the caller (the event or <see cref="Behavior.Attach"/>/<see cref="Behavior.Detach"/>)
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
/// <see cref="FrameworkElement.Loaded"/> event is still pending can already be reported as loaded when the behavior is attached, and an element
/// that was removed and added back in the same tick can be reported as unloaded while it is in the tree, until it is loaded again.
/// </para>
/// </remarks>
public abstract class LoadedDependentBehavior<T> : Behavior<T> where T : FrameworkElement
{
    // Whether OnDetaching is running OnAssociatedObjectUnloaded (see OnAttached)
    private bool _isDetaching;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoadedDependentBehavior{T}"/> class.
    /// </summary>
    protected LoadedDependentBehavior()
    {
    }

    /// <summary>
    /// Gets a value indicating whether the <see cref="Behavior{T}.AssociatedObject"/> is reported as loaded: whether <see cref="OnAssociatedObjectLoaded"/>
    /// was called and the matching call to <see cref="OnAssociatedObjectUnloaded"/> was not made yet.
    /// </summary>
    /// <remarks>
    /// It becomes <see langword="true"/> right before <see cref="OnAssociatedObjectLoaded"/> is called and <see langword="false"/> right before
    /// the matching call to <see cref="OnAssociatedObjectUnloaded"/>, so it is <see langword="true"/> inside the first and <see langword="false"/>
    /// inside the second, and it is not restored when they throw. When it is <see langword="true"/>, <see cref="Behavior{T}.AssociatedObject"/>
    /// is not <see langword="null"/>. The hooks follow the actual load state of the element, but they can only run when its
    /// <see cref="FrameworkElement.Loaded"/> and <see cref="FrameworkElement.Unloaded"/> events are raised, so <see cref="FrameworkElement.IsLoaded"/>
    /// can be ahead of this property: it is already <see langword="true"/> in the <see cref="FrameworkElement.Loaded"/> handlers that run before the
    /// one of the behavior, and it is <see langword="false"/> as soon as the element is removed from the tree, while this property stays
    /// <see langword="true"/> until <see cref="FrameworkElement.Unloaded"/> is raised.
    /// </remarks>
    protected bool IsAssociatedObjectLoaded { get; private set; }

    /// <summary>
    /// Called when the <see cref="Behavior{T}.AssociatedObject"/> is loaded: when the behavior is attached to an element that is
    /// already loaded (before <see cref="Behavior.Attach"/> returns), or when the element raises <see cref="FrameworkElement.Loaded"/> after the
    /// behavior was attached.
    /// </summary>
    /// <param name="associatedObject">
    /// The element the behavior is attached to (the <see cref="Behavior{T}.AssociatedObject"/>), which is never <see langword="null"/>.
    /// </param>
    /// <remarks>
    /// <see cref="OnAssociatedObjectUnloaded"/> is always called before this method is called again. A hook that detaches
    /// the behavior gets <see cref="OnAssociatedObjectUnloaded"/> called by that call to <see cref="Behavior.Detach"/> (the behavior can't be attached
    /// again from <see cref="OnAssociatedObjectUnloaded"/> while it is detaching, see there).
    /// </remarks>
    protected virtual void OnAssociatedObjectLoaded(T associatedObject)
    {
    }

    /// <summary>
    /// Called when the <see cref="Behavior{T}.AssociatedObject"/> is unloaded, or when the behavior is detached while it was
    /// loaded. It is only called after <see cref="OnAssociatedObjectLoaded"/>, and exactly once for each call to it.
    /// </summary>
    /// <param name="associatedObject">
    /// The element <see cref="OnAssociatedObjectLoaded"/> was called with, which is never <see langword="null"/>. It is still the
    /// <see cref="Behavior{T}.AssociatedObject"/>, also when the behavior is detaching (<see cref="Behavior.Detach"/> clears it afterwards).
    /// </param>
    /// <remarks>
    /// When called because the behavior is detaching, the behavior is detached when <see cref="Behavior.Detach"/> returns, whatever this method does:
    /// if it calls <see cref="Behavior.Detach"/> and then <see cref="Behavior.Attach"/>, that attach does nothing (no events are subscribed and
    /// <see cref="OnAssociatedObjectLoaded"/> is not called). If this method throws, the exception propagates from <see cref="Behavior.Detach"/>
    /// with <see cref="Behavior{T}.AssociatedObject"/> still set but the behavior already unsubscribed from the element.
    /// </remarks>
    protected virtual void OnAssociatedObjectUnloaded(T associatedObject)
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

        // An attach from OnAssociatedObjectUnloaded while the behavior is detaching does nothing, as the outer Detach clears AssociatedObject
        // when the hook returns (whatever this subscribed or reported would be left on a detached behavior)
        if (_isDetaching)
        {
            return;
        }

        T element = AssociatedObject;

        // The events are subscribed before the hook can run, so that a hook that detaches the behavior unsubscribes them
        // (otherwise they would be left on an element that the behavior is not attached to anymore)
        element.Loaded += OnElementLoaded;
        element.Unloaded += OnElementUnloaded;

        if (ElementLoadState.HasRaisedLoaded(element))
        {
            IsAssociatedObjectLoaded = true;
            OnAssociatedObjectLoaded(element);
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
            T? element = AssociatedObject;

            if (element != null)
            {
                element.Loaded -= OnElementLoaded;
                element.Unloaded -= OnElementUnloaded;

                if (IsAssociatedObjectLoaded)
                {
                    IsAssociatedObjectLoaded = false;
                    _isDetaching = true;

                    try
                    {
                        OnAssociatedObjectUnloaded(element);
                    }
                    finally
                    {
                        _isDetaching = false;
                    }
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
        if (AssociatedObject is not { } element || !ReferenceEquals(sender, element))
        {
            return;
        }

        if (IsAssociatedObjectLoaded)
        {
            // The element was removed and added back to the tree in the same tick, so what the behavior got from the tree might have changed
            IsAssociatedObjectLoaded = false;
            OnAssociatedObjectUnloaded(element);

            // The hook might have detached the behavior, or detached and attached it again, which already reported the element as loaded
            if (IsAssociatedObjectLoaded || !ReferenceEquals(sender, AssociatedObject))
            {
                return;
            }
        }

        IsAssociatedObjectLoaded = true;
        OnAssociatedObjectLoaded(element);
    }

    private void OnElementUnloaded(object sender, RoutedEventArgs e)
    {
        // Besides the stale events (see above), this ignores the events that have no matching Loaded: the Unloaded event of an element is raised
        // after the behavior was detached by Interaction in the same event (the hook was already called), and for an element that was added to a
        // Popup and removed in the same tick (it was never reported as loaded).
        if (!IsAssociatedObjectLoaded || AssociatedObject is not { } element || !ReferenceEquals(sender, element))
        {
            return;
        }

        // The event is raised asynchronously, so the element can be in the tree again by now (and, unless the platform can't tell,
        // that is the actual state: see ElementLoadState)
        if (ElementLoadState.IsConfirmedLoaded(element))
        {
            return;
        }

        IsAssociatedObjectLoaded = false;
        OnAssociatedObjectUnloaded(element);
    }
}