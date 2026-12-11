// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if WinUI
using Microsoft.UI.Xaml;
#else
using Windows.UI.Xaml;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A trigger that executes its actions when the <see cref="FrameworkElement.Loaded"/> event of the element it is attached to is raised.
/// </summary>
/// <remarks>
/// <para>
/// The actions are executed once each time the element is loaded, including when it is loaded again after it was unloaded. If the trigger is
/// attached to an element that is already loaded (which is also what happens when a trigger declared in markup is attached again after its
/// element was unloaded and loaded again), the actions are executed immediately, and the parameter passed to them is <see langword="null"/>
/// (when the element is loaded after the trigger was attached it is the <see cref="RoutedEventArgs"/> of the event). This is different from an
/// <see cref="EventTriggerBehavior"/> for the <c>Loaded</c> event, which doesn't execute its actions when the element is loaded again.
/// </para>
/// <para>
/// On Windows versions older than 10.0.17763, where <c>FrameworkElement.IsLoaded</c> is not available, a trigger that is attached from code
/// while the <c>Loaded</c> event of the element is still pending (because it was just added to the tree) can execute its actions twice.
/// </para>
/// </remarks>
public sealed class LoadedTriggerBehavior : EventTrigger<FrameworkElement>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LoadedTriggerBehavior"/> class.
    /// </summary>
    public LoadedTriggerBehavior()
    {
    }

    /// <inheritdoc/>
    protected override void RegisterEvent(FrameworkElement source)
    {
        // The event is subscribed to before the state of the element is checked, so that the order of the two never matters: an element that
        // is not loaded yet always gets the event, and one that already is gets the immediate call below. A handler added while the event is
        // being raised doesn't get that raise, so there are no duplicates.
        source.Loaded += this.OnEvent;

        if (ElementLoadState.HasRaisedLoaded(source))
        {
            try
            {
                this.OnEvent(source, null);
            }
            catch
            {
                // If RegisterEvent throws, UnregisterEvent is not called, so the subscription can't be left behind
                source.Loaded -= this.OnEvent;

                throw;
            }
        }
    }

    /// <inheritdoc/>
    protected override void UnregisterEvent(FrameworkElement source)
    {
        source.Loaded -= this.OnEvent;
    }
}
