// Copyright (c) Microsoft. All rights reserved. 
// Licensed under the MIT license. See LICENSE file in the project root for full license information. 

using System;
using System.Threading.Tasks;
using Windows.ApplicationModel.Core;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ManagedUnitTests;

public static class TestUtilities
{
    /// <summary>
    /// Runs an async action on the UI thread, which is needed to create XAML objects and to receive their events.
    /// </summary>
    public static Task RunOnUIThreadAsync(Func<Task> action)
    {
        TaskCompletionSource<object> completion = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);

        _ = CoreApplication.MainView.CoreWindow.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, async () =>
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
        Assert.ThrowsException<InvalidOperationException>(action);
    }

    public static void AssertThrowsArgumentException(Action action)
    {
        Assert.ThrowsException<ArgumentException>(action);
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
