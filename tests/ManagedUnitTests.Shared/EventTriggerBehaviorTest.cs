// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

#if NET8_0_OR_GREATER
using System.Diagnostics.CodeAnalysis;
#endif
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xaml.Interactivity;
#if WinUI
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
#else
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
#endif

namespace ManagedUnitTests;

[TestClass]
[SkipOnNativeAot("EventTriggerBehavior is not trim-safe.")]
[OSCondition(OperatingSystems.Windows)]
public class EventTriggerBehaviorTest
{
    // Long enough for the Loaded events that the platform queues for the next tick to be raised, when a test checks that nothing happens
    private const int QuietPeriodMilliseconds = 300;

    public TestContext TestContext { get; set; }

    [TestMethod]
    public Task Loaded_ChildOfElementNotInLiveTree_FiresOnceWhenAddedToLiveTree()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            StackPanel parent = new();
            Button button = new();
            parent.Children.Add(button);

            StubAction action = new();
            Interaction.GetBehaviors(button).Add(CreateTrigger(action));

            Popup popup = TestUtilities.CreatePopup(parent);

            try
            {
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(0, action.ExecuteCount, "The action should not be executed while the element is not in the live tree.");

                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => action.ExecuteCount > 0, "The action should be executed when the element is loaded.");
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(1, action.ExecuteCount, "The action should be executed once.");
                Assert.AreSame(button, action.Sender);
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task Loaded_AttachedWhileLoadedEventIsPending_FiresOnce()
    {
        if (!TestUtilities.IsLoadedSupported)
        {
            Assert.Inconclusive("This platform can't tell that the Loaded event of an element is still pending.");
        }

        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new();
            int loadedCount = 0;

            // The event is only pending for an element that has a handler for it
            button.Loaded += (sender, args) => loadedCount++;

            StubAction action = new();
            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                popup.IsOpen = true;

                Assert.AreEqual(0, loadedCount, "The Loaded event should not be raised synchronously.");
                Assert.IsFalse(button.IsLoaded, "The Loaded event of the element should be pending.");

                Interaction.GetBehaviors(button).Add(CreateTrigger(action));

                await TestUtilities.WaitUntilAsync(() => action.ExecuteCount > 0, "The action should be executed when the pending Loaded event is raised.");
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(1, action.ExecuteCount, "The action should be executed once.");
                Assert.AreEqual(1, loadedCount, "The Loaded event should only be raised once.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task Loaded_AttachedToLoadedElement_DoesNotFire()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new();
            int loadedCount = 0;
            button.Loaded += (sender, args) => loadedCount++;

            StubAction action = new();
            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => loadedCount == 1, "The element should be loaded.");

                Interaction.GetBehaviors(button).Add(CreateTrigger(action));
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(0, action.ExecuteCount, "The Loaded event was already raised for the element, so the action should not be executed.");
                Assert.AreEqual(1, loadedCount, "The Loaded event should not be raised again.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task Loaded_ElementLoadedAgain_DoesNotFireAgain()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new();
            int loadedCount = 0;
            button.Loaded += (sender, args) => loadedCount++;

            StubAction action = new();
            Interaction.GetBehaviors(button).Add(CreateTrigger(action));

            // This is added after the handler in Interaction, so it runs after it
            int unloadedCount = 0;
            button.Unloaded += (sender, args) => unloadedCount++;

            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => loadedCount == 1, "The element should be loaded.");
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(1, action.ExecuteCount, "The action should be executed when the element is loaded.");

                popup.IsOpen = false;
                await TestUtilities.WaitUntilAsync(() => unloadedCount == 1, "The element should be unloaded.");

                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => loadedCount == 2, "The element should be loaded again.");
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(2, loadedCount, "The Loaded event should be raised once each time the element is loaded.");

                // The trigger is detached when the element is unloaded and attached again when it is loaded, and it only
                // registers for the Loaded event if the element hasn't been loaded already, which it has at that point
                Assert.AreEqual(1, action.ExecuteCount, "The action is not executed when the element is loaded again.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

#if NET8_0_OR_GREATER
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "The tests that use this are not run on Native AOT.")]
#endif
    private static EventTriggerBehavior CreateTrigger(StubAction action)
    {
        EventTriggerBehavior trigger = new();
        trigger.Actions.Add(action);

        return trigger;
    }
}