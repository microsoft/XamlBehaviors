// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

#if WinUI
using Microsoft.UI.Xaml;
#else
using Windows.UI.Xaml;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A trigger that executes its actions when the <see cref="UIElement.LostFocus"/> event of the element it is attached to is raised.
/// The parameter passed to the actions is the <see cref="RoutedEventArgs"/> of the event.
/// </summary>
public sealed class LostFocusTriggerBehavior : EventTrigger<UIElement>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LostFocusTriggerBehavior"/> class.
    /// </summary>
    public LostFocusTriggerBehavior()
    {
    }

    /// <inheritdoc/>
    protected override void RegisterEvent(UIElement source)
    {
        source.LostFocus += this.OnEvent;
    }

    /// <inheritdoc/>
    protected override void UnregisterEvent(UIElement source)
    {
        source.LostFocus -= this.OnEvent;
    }
}