// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls.Primitives;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A trigger that executes its actions when the <see cref="ButtonBase.Click"/> event of the button it is attached to is raised.
/// The parameter passed to the actions is the <see cref="RoutedEventArgs"/> of the event.
/// </summary>
public sealed class ClickTriggerBehavior : EventTrigger<ButtonBase>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ClickTriggerBehavior"/> class.
    /// </summary>
    public ClickTriggerBehavior()
    {
    }

    /// <inheritdoc/>
    protected override void RegisterEvent(ButtonBase source)
    {
        source.Click += this.OnEvent;
    }

    /// <inheritdoc/>
    protected override void UnregisterEvent(ButtonBase source)
    {
        source.Click -= this.OnEvent;
    }
}