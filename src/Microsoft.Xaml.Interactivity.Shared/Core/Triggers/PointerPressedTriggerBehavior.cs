// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Input;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A trigger that executes its actions when the <see cref="UIElement.PointerPressed"/> event of the element it is attached to is raised.
/// The parameter passed to the actions is the <see cref="PointerRoutedEventArgs"/> of the event.
/// </summary>
public sealed class PointerPressedTriggerBehavior : EventTrigger<UIElement>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PointerPressedTriggerBehavior"/> class.
    /// </summary>
    public PointerPressedTriggerBehavior()
    {
    }

    /// <inheritdoc/>
    protected override void RegisterEvent(UIElement source)
    {
        source.PointerPressed += this.OnEvent;
    }

    /// <inheritdoc/>
    protected override void UnregisterEvent(UIElement source)
    {
        source.PointerPressed -= this.OnEvent;
    }
}