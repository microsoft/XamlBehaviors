// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if !NET8_0_OR_GREATER
using System.Runtime.CompilerServices;
#endif

#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
#else
#if !NET8_0_OR_GREATER
using Windows.Foundation.Metadata;
#endif
using Windows.UI.Xaml;
using Windows.UI.Xaml.Media;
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
    // The legacy project targets Windows versions where these APIs don't exist ('IsLoaded' requires 10.0.17763, 'XamlRoot' 10.0.18362)
    private static bool IsLoadedSupported { get; } = ApiInformation.IsPropertyPresent("Windows.UI.Xaml.FrameworkElement", "IsLoaded");

    private static bool IsXamlRootSupported { get; } = ApiInformation.IsPropertyPresent("Windows.UI.Xaml.UIElement", "XamlRoot");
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

    /// <summary>
    /// Gets whether the <c>Loaded</c> event of an element has already been raised for the time it has been in the live tree.
    /// </summary>
    /// <param name="element">The element to check.</param>
    /// <returns>
    /// Whether a handler registered now for <c>Loaded</c> on <paramref name="element"/> would not get the event of the current load.
    /// </returns>
    /// <remarks>
    /// <c>IsLoaded</c> is the right check for this: it is <see langword="false"/> both when the element is not in the live tree
    /// and when it just entered it and its <c>Loaded</c> event is still pending (it is raised on the next tick), and in both cases
    /// a new handler gets the event. Where <c>IsLoaded</c> is not available, whether the element is in the live tree is the best
    /// approximation, which misses the pending event.
    /// </remarks>
    public static bool HasRaisedLoaded(FrameworkElement element)
    {
#if NET8_0_OR_GREATER
        return element.IsLoaded;
#else
        return IsLoadedSupported ? element.IsLoaded : IsInLiveTree(element);
#endif
    }

    /// <summary>
    /// Gets whether an element is in the live tree, even if its <c>Loaded</c> event is still pending.
    /// </summary>
    /// <param name="element">The element to check.</param>
    /// <returns>Whether <paramref name="element"/> is in the live tree.</returns>
    /// <remarks>
    /// Both <see cref="FrameworkElement.Parent"/> and the parent in the visual tree are only returned for elements in the live
    /// tree, but the latter also covers the root element of a <c>ControlTemplate</c>, which has no <c>Parent</c>. The root
    /// of the live tree has no parent in either, so it is checked for separately.
    /// </remarks>
    public static bool IsInLiveTree(FrameworkElement element)
    {
        if (VisualTreeHelper.GetParent(element) != null)
        {
            return true;
        }

        UIElement rootContent;

#if NET8_0_OR_GREATER
        rootContent = element.XamlRoot?.Content;
#else
        rootContent = IsXamlRootSupported ? GetXamlRootContent(element) : Window.Current?.Content;
#endif

        return rootContent != null && element == rootContent;
    }

#if !NET8_0_OR_GREATER
    // Kept out of line, so that the code that uses 'XamlRoot' is only reached after checking that it is supported
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static UIElement GetXamlRootContent(FrameworkElement element)
    {
        return element.XamlRoot?.Content;
    }
#endif
}
