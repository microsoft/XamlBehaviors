// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A trigger that executes its actions when the <see cref="Image.ImageFailed"/> event of the image it is attached to is raised.
/// The parameter passed to the actions is the <see cref="ExceptionRoutedEventArgs"/> of the event.
/// </summary>
public sealed class ImageFailedTriggerBehavior : EventTrigger<Image>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ImageFailedTriggerBehavior"/> class.
    /// </summary>
    public ImageFailedTriggerBehavior()
    {
    }

    /// <inheritdoc/>
    protected override void RegisterEvent(Image source)
    {
        source.ImageFailed += this.OnEvent;
    }

    /// <inheritdoc/>
    protected override void UnregisterEvent(Image source)
    {
        source.ImageFailed -= this.OnEvent;
    }
}
