// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls.Primitives;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A trigger that executes its actions when the <see cref="ToggleButton.Checked"/> event of the button it is attached to is raised.
/// The parameter passed to the actions is the <see cref="RoutedEventArgs"/> of the event.
/// </summary>
public sealed class CheckedTriggerBehavior : EventTrigger<ToggleButton>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CheckedTriggerBehavior"/> class.
    /// </summary>
    public CheckedTriggerBehavior()
    {
    }

    /// <inheritdoc/>
    protected override void RegisterEvent(ToggleButton source)
    {
        source.Checked += this.OnEvent;
    }

    /// <inheritdoc/>
    protected override void UnregisterEvent(ToggleButton source)
    {
        source.Checked -= this.OnEvent;
    }
}
