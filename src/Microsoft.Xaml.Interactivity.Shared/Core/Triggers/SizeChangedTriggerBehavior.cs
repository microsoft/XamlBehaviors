// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if WinUI
using Microsoft.UI.Xaml;
#else
using Windows.UI.Xaml;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A trigger that executes its actions when the <see cref="FrameworkElement.SizeChanged"/> event of the element it is attached to is raised.
/// The parameter passed to the actions is the <see cref="SizeChangedEventArgs"/> of the event.
/// </summary>
public sealed class SizeChangedTriggerBehavior : EventTrigger<FrameworkElement>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SizeChangedTriggerBehavior"/> class.
    /// </summary>
    public SizeChangedTriggerBehavior()
    {
    }

    /// <inheritdoc/>
    protected override void RegisterEvent(FrameworkElement source)
    {
        source.SizeChanged += this.OnEvent;
    }

    /// <inheritdoc/>
    protected override void UnregisterEvent(FrameworkElement source)
    {
        source.SizeChanged -= this.OnEvent;
    }
}
