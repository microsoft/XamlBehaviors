// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if NET8_0_OR_GREATER
using WinRT;
#endif

#if WinUI
using Microsoft.UI.Xaml;
#else
using Windows.UI.Xaml;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A trigger that executes its actions when the <see cref="FrameworkElement.Unloaded"/> event of the element it is attached to is raised.
/// </summary>
/// <remarks>
/// <para>
/// The actions are executed once each time the element is unloaded, and the parameter passed to them is the <see cref="RoutedEventArgs"/>
/// of the event. The <c>Unloaded</c> event is raised asynchronously, so it can be raised for an element that was removed from the tree and added
/// back in the same tick: such a stale event is ignored. The sender passed to the actions is the element that raised the event, and not the
/// <see cref="Behavior.AssociatedObject"/> of the trigger: a trigger that is attached through <see cref="Interaction"/> is detached when its
/// element is unloaded, so its <see cref="Behavior.AssociatedObject"/> is already <see langword="null"/> when the actions are executed.
/// </para>
/// <para>
/// An element that is added to a <c>Popup</c> that is open and removed in the same tick raises <c>Unloaded</c> without
/// having raised <c>Loaded</c>, and the actions are executed once.
/// </para>
/// </remarks>
public sealed class UnloadedTriggerBehavior : EventTrigger<FrameworkElement>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UnloadedTriggerBehavior"/> class.
    /// </summary>
    public UnloadedTriggerBehavior()
    {
    }

    /// <inheritdoc/>
    protected override void RegisterEvent(FrameworkElement source)
    {
        source.Unloaded += this.OnUnloaded;
    }

    /// <inheritdoc/>
    protected override void UnregisterEvent(FrameworkElement source)
    {
        source.Unloaded -= this.OnUnloaded;
    }

#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
#endif
    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (!ElementLoadState.IsConfirmedLoaded((FrameworkElement)sender))
        {
            this.OnEvent(sender, e);
        }
    }
}
