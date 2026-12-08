// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if WinUI
using Microsoft.UI.Xaml;
#else
#if !NET8_0_OR_GREATER
using Windows.Foundation.Metadata;
#endif
using Windows.UI.Xaml;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// Helpers to query whether a <see cref="FrameworkElement"/> is currently loaded.
/// </summary>
/// <remarks>
/// The <c>Loaded</c> and <c>Unloaded</c> events are not reliable on their own: <c>Unloaded</c> is raised asynchronously,
/// so when an element is removed from the tree and added back in the same tick it can be raised after <c>Loaded</c>,
/// while the element is in fact still loaded. The events can only be used as triggers, and the actual state of the
/// element has to be checked when they are raised (see https://github.com/microsoft/microsoft-ui-xaml/issues/8342).
/// </remarks>
internal static class ElementLoadState
{
#if !NET8_0_OR_GREATER
    // The legacy project targets Windows versions where 'FrameworkElement.IsLoaded' doesn't exist (it requires 10.0.18362)
    private static bool IsLoadedSupported { get; } = ApiInformation.IsPropertyPresent("Windows.UI.Xaml.FrameworkElement", "IsLoaded");
#endif

    /// <summary>
    /// Gets whether the platform confirms that an element is in the live tree and has already raised its <c>Loaded</c> event.
    /// </summary>
    /// <param name="element">The element to check.</param>
    /// <returns>
    /// Whether <paramref name="element"/> is loaded, or <see langword="false"/> if that can't be determined reliably.
    /// This is meant to ignore stale <c>Unloaded</c> events: when unsure, the event has to be treated as legitimate.
    /// </returns>
    public static bool IsConfirmedLoaded(FrameworkElement element)
    {
#if NET8_0_OR_GREATER
        // Always available in WinUI and in the modern UWP project (which requires Windows 10.0.18362)
        return element.IsLoaded;
#else
        return IsLoadedSupported && element.IsLoaded;
#endif
    }
}
