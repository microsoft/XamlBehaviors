// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
#if NET8_0_OR_GREATER
using WinRT;
#endif
#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
#else
using Windows.ApplicationModel.Core;
#if !NET8_0_OR_GREATER
using Windows.Foundation.Metadata;
#endif
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
#endif

namespace ManagedUnitTests;

public static class TestUtilities
{
#if WinUI
    /// <summary>
    /// Gets or sets the test window, whose <see cref="XamlRoot"/> a <see cref="Popup"/> needs to be opened.
    /// </summary>
    public static Window Window
    {
        get => field ?? throw new InvalidOperationException("The test window has not been created yet.");
        set;
    }
#endif

    /// <summary>
    /// Gets whether <c>FrameworkElement.IsLoaded</c> is available (the legacy project can run on Windows versions without it).
    /// </summary>
    public static bool IsLoadedSupported { get; } =
#if NET8_0_OR_GREATER
        true;
#else
        ApiInformation.IsPropertyPresent("Windows.UI.Xaml.FrameworkElement", "IsLoaded");
#endif

    /// <summary>
    /// Gets a sender to pass to actions that open a popup. A popup in WinUI can only be opened with a <see cref="XamlRoot"/>.
    /// </summary>
    public static object? GetPopupSender()
    {
#if WinUI
        return Window.Content;
#else
        return null;
#endif
    }

    /// <summary>
    /// Gets the content of the test window, which is the root of the live tree the tests run in (it is a <see cref="Grid"/> in all the test apps).
    /// </summary>
#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(Grid))]
#endif
    public static Grid GetWindowContent()
    {
#if WinUI
        return (Grid)Window.Content;
#else
        return (Grid)Window.Current.Content;
#endif
    }

    /// <summary>
    /// Creates a <see cref="Popup"/> that can be opened to load an element, as the Loaded and Unloaded events need it to be in the tree.
    /// </summary>
    public static Popup CreatePopup(UIElement child)
    {
        Popup popup = new() { Child = child };

#if WinUI
        popup.XamlRoot = Window.Content.XamlRoot;
#endif

        return popup;
    }

    /// <summary>
    /// Runs an async action on the UI thread, which is needed to create XAML objects and to receive their events.
    /// </summary>
    public static Task RunOnUIThreadAsync(Func<Task> action)
    {
        TaskCompletionSource<object?> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

#if WinUI
        bool enqueued = UITestMethodAttribute.DispatcherQueue is { } dispatcherQueue && dispatcherQueue.TryEnqueue(async () =>
#else
        _ = CoreApplication.MainView.CoreWindow.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, async () =>
#endif
        {
            try
            {
                await action();

                completion.SetResult(null);
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });

#if WinUI
        if (!enqueued)
        {
            completion.SetException(new InvalidOperationException("The UI thread dispatcher queue is not available."));
        }
#endif

        return completion.Task;
    }

    /// <summary>
    /// Waits until a condition is met, which is needed for the Loaded and Unloaded events, as they are raised asynchronously.
    /// </summary>
    public static async Task WaitUntilAsync(Func<bool> condition, string failureMessage, int timeoutMilliseconds = 5000)
    {
        for (int elapsed = 0; elapsed < timeoutMilliseconds && !condition(); elapsed += 25)
        {
            await Task.Delay(25);
        }

        Assert.IsTrue(condition(), failureMessage);
    }

    /// <summary>
    /// Handles the difference between InvalidOperationException in managed and native.
    /// </summary>
    public static void AssertThrowsInvalidOperationException(Action action)
    {
        _ = Assert.ThrowsExactly<InvalidOperationException>(action);
    }

    public static void AssertThrowsArgumentException(Action action)
    {
        _ = Assert.ThrowsExactly<ArgumentException>(action);
    }

    public static void AssertDetached(StubBehavior behavior)
    {
        Assert.AreEqual(1, behavior.DetachCount, "The Behavior should be detached.");
        Assert.IsNull(behavior.AssociatedObject, "A Detached Behavior should have a null AssociatedObject.");
    }

    public static void AssertNotDetached(StubBehavior behavior)
    {
        Assert.AreEqual(0, behavior.DetachCount, "The Behavior should not be detached.");
    }

    public static void AssertAttached(StubBehavior behavior, DependencyObject associatedObject)
    {
        Assert.AreEqual(1, behavior.AttachCount, "The behavior should be attached.");
        Assert.AreEqual(associatedObject, behavior.AssociatedObject, "The AssociatedObject of the Behavior should be what it was attached to.");
    }

    public static void AssertNotAttached(StubBehavior behavior)
    {
        Assert.AreEqual(0, behavior.AttachCount, "The behavior should not be attached.");
        Assert.IsNull(behavior.AssociatedObject, "The AssociatedObject should be null for a non-attached Behavior.");
    }
}