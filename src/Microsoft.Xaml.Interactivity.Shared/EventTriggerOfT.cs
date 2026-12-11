// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if WinUI
using Microsoft.UI.Xaml;
#else
using Windows.UI.Xaml;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A base class for triggers that execute their actions when an event of the object they are attached to is raised.
/// </summary>
/// <typeparam name="TSource">The type of the object to attach to, which declares the event.</typeparam>
/// <remarks>
/// <para>
/// Unlike <see cref="EventTriggerBehavior"/>, which finds the event by its name at runtime, a derived type subscribes to a specific event
/// in <see cref="RegisterEvent"/>, so it is safe with trimming and Native AOT. To support an event that none of the built-in triggers
/// covers, derive from this type, subscribe <see cref="OnEvent"/> to the event in <see cref="RegisterEvent"/> and unsubscribe it in <see cref="UnregisterEvent"/>.
/// </para>
/// <para>
/// <see cref="RegisterEvent"/> is called at most once each time the trigger is attached, with the object it is attached to, and
/// <see cref="UnregisterEvent"/> is called exactly once for each call to <see cref="RegisterEvent"/> that returned, with the same object (never
/// <see langword="null"/>). <see cref="UnregisterEvent"/> is not called if the trigger was never attached, if the type of the object is not
/// <typeparamref name="TSource"/> or if <see cref="RegisterEvent"/> threw, so implementations don't need any defensive logic to unsubscribe.
/// These two methods are the only abstract members of this type, and no more will ever be added.
/// </para>
/// </remarks>
public abstract class EventTrigger<TSource> : Trigger<TSource> where TSource : DependencyObject
{
    // The object RegisterEvent succeeded for, which UnregisterEvent has to be called with exactly once
    private TSource _registeredSource;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventTrigger{TSource}"/> class.
    /// </summary>
    protected EventTrigger()
    {
    }

    /// <inheritdoc/>
    protected sealed override void OnAttached()
    {
        base.OnAttached();

        TSource source = this.AssociatedObject;

        this.RegisterEvent(source);

        // RegisterEvent can run the actions (see LoadedTriggerBehavior), which can detach this trigger, or detach it and attach
        // it again, before it returns. In that case OnDetaching had nothing to unregister yet, and the registration just made
        // is stale, so it is undone here instead of being tracked. The other registration (if any) is the one being tracked.
        if (this._registeredSource == null && object.ReferenceEquals(this.AssociatedObject, source))
        {
            this._registeredSource = source;
        }
        else
        {
            this.UnregisterEvent(source);
        }
    }

    /// <inheritdoc/>
    protected sealed override void OnDetaching()
    {
        TSource source = this._registeredSource;

        if (source != null)
        {
            this._registeredSource = null;

            this.UnregisterEvent(source);
        }

        base.OnDetaching();
    }

    /// <summary>
    /// Subscribes to the event of an object, so that <see cref="OnEvent"/> is called when it is raised.
    /// </summary>
    /// <param name="source">The object the trigger is attached to, which is never <see langword="null"/>.</param>
    protected abstract void RegisterEvent(TSource source);

    /// <summary>
    /// Unsubscribes from the event that <see cref="RegisterEvent"/> subscribed to.
    /// </summary>
    /// <param name="source">The object <see cref="RegisterEvent"/> was called with, which is never <see langword="null"/>.</param>
    protected abstract void UnregisterEvent(TSource source);

    /// <summary>
    /// Executes the actions of the trigger. This is meant to be the handler of the event that <see cref="RegisterEvent"/> subscribes to.
    /// </summary>
    /// <param name="sender">The object that raised the event, which is passed to the actions.</param>
    /// <param name="args">The data of the event, which is passed to the actions as the parameter.</param>
    /// <remarks>
    /// The sender of the event is used and not <see cref="Behavior.AssociatedObject"/>, as the latter is <see langword="null"/> by the time
    /// a trigger is detached because the element it is attached to was unloaded.
    /// </remarks>
    protected void OnEvent(object sender, object args)
    {
        Interaction.ExecuteActions(sender, this.Actions, args);
    }
}
