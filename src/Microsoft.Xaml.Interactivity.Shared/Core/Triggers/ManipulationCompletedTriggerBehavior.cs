// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Input;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A trigger that executes its actions when the <see cref="UIElement.ManipulationCompleted"/> event of the element it is attached to is raised.
/// The parameter passed to the actions is the <see cref="ManipulationCompletedRoutedEventArgs"/> of the event.
/// </summary>
/// <remarks>
/// The event is only raised if <see cref="UIElement.ManipulationMode"/> of the element enables a manipulation.
/// </remarks>
public sealed class ManipulationCompletedTriggerBehavior : EventTrigger<UIElement>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ManipulationCompletedTriggerBehavior"/> class.
    /// </summary>
    public ManipulationCompletedTriggerBehavior()
    {
    }

    /// <inheritdoc/>
    protected override void RegisterEvent(UIElement source)
    {
        source.ManipulationCompleted += this.OnEvent;
    }

    /// <inheritdoc/>
    protected override void UnregisterEvent(UIElement source)
    {
        source.ManipulationCompleted -= this.OnEvent;
    }
}
