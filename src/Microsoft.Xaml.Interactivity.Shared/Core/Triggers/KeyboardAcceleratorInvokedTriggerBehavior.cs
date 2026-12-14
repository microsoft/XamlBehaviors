// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if WinUI
using Microsoft.UI.Xaml.Input;
#else
using Windows.UI.Xaml.Input;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A trigger that executes its actions when the <see cref="KeyboardAccelerator.Invoked"/> event of the keyboard accelerator it is attached to is raised.
/// The parameter passed to the actions is the <see cref="KeyboardAcceleratorInvokedEventArgs"/> of the event.
/// </summary>
/// <remarks>
/// A <see cref="KeyboardAccelerator"/> is not a <c>FrameworkElement</c>, so it has no <c>Loaded</c> and <c>Unloaded</c> events: the trigger
/// is attached as soon as it is added to the behaviors of the accelerator, and it is never detached automatically.
/// </remarks>
public sealed class KeyboardAcceleratorInvokedTriggerBehavior : EventTrigger<KeyboardAccelerator>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="KeyboardAcceleratorInvokedTriggerBehavior"/> class.
    /// </summary>
    public KeyboardAcceleratorInvokedTriggerBehavior()
    {
    }

    /// <inheritdoc/>
    protected override void RegisterEvent(KeyboardAccelerator source)
    {
        source.Invoked += this.OnEvent;
    }

    /// <inheritdoc/>
    protected override void UnregisterEvent(KeyboardAccelerator source)
    {
        source.Invoked -= this.OnEvent;
    }
}
