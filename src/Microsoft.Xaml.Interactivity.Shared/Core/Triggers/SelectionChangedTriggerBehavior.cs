// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if WinUI
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
#else
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A trigger that executes its actions when the <see cref="Selector.SelectionChanged"/> event of the control it is attached to is raised.
/// The parameter passed to the actions is the <see cref="SelectionChangedEventArgs"/> of the event.
/// </summary>
public sealed class SelectionChangedTriggerBehavior : EventTrigger<Selector>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SelectionChangedTriggerBehavior"/> class.
    /// </summary>
    public SelectionChangedTriggerBehavior()
    {
    }

    /// <inheritdoc/>
    protected override void RegisterEvent(Selector source)
    {
        source.SelectionChanged += this.OnEvent;
    }

    /// <inheritdoc/>
    protected override void UnregisterEvent(Selector source)
    {
        source.SelectionChanged -= this.OnEvent;
    }
}
