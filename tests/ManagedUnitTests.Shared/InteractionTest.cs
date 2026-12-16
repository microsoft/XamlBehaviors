// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using Microsoft.Xaml.Interactivity;
#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
#endif

namespace ManagedUnitTests;

[TestClass]
[OSCondition(OperatingSystems.Windows)]
public class InteractionTest
{
    [UITestMethod]
    public void SetBehaviors_MultipleBehaviors_AllAttached()
    {
        BehaviorCollection behaviorCollection =
        [
            new StubBehavior(),
            new StubBehavior(),
            new StubBehavior(),
        ];

        Button button = new();
        Interaction.SetBehaviors(button, behaviorCollection);

        foreach (StubBehavior behavior in behaviorCollection.Cast<StubBehavior>())
        {
            Assert.AreEqual(1, behavior.AttachCount, "Should only have called Attach once.");
            Assert.AreEqual(0, behavior.DetachCount, "Should not have called Detach.");
            Assert.AreEqual(button, behavior.AssociatedObject, "Should be attached to the host of the BehaviorCollection.");
        }
    }

    [UITestMethod]
    public void SetBehaviors_MultipleSets_DoesNotReattach()
    {
        BehaviorCollection behaviorCollection = [new StubBehavior()];

        Button button = new();
        Interaction.SetBehaviors(button, behaviorCollection);
        Interaction.SetBehaviors(button, behaviorCollection);

        foreach (StubBehavior behavior in behaviorCollection.Cast<StubBehavior>())
        {
            Assert.AreEqual(1, behavior.AttachCount, "Should only have called Attach once.");
        }
    }

    [UITestMethod]
    public void SetBehaviors_CollectionThenNull_DeatchCollection()
    {
        BehaviorCollection behaviorCollection = [new StubBehavior()];

        Button button = new();
        Interaction.SetBehaviors(button, behaviorCollection);
        Interaction.SetBehaviors(button, null);

        foreach (StubBehavior behavior in behaviorCollection.Cast<StubBehavior>())
        {
            Assert.AreEqual(1, behavior.DetachCount, "Should only have called Detach once.");
            Assert.IsNull(behavior.AssociatedObject, "AssociatedObject should be null after Detach.");
        }
    }

    [UITestMethod]
    public void SetBehaviors_NullThenNull_NoOp()
    {
        // As long as this doesn't crash/assert, we're good.

        Button button = new();
        Interaction.SetBehaviors(button, null);
        Interaction.SetBehaviors(button, null);
        Interaction.SetBehaviors(button, null);
    }

    [UITestMethod]

    public void SetBehaviors_ManualDetachThenNull_DoesNotDoubleDetach()
    {
        BehaviorCollection behaviorCollection =
        [
            new StubBehavior(),
            new StubBehavior(),
            new StubBehavior(),
        ];

        Button button = new();
        Interaction.SetBehaviors(button, behaviorCollection);

        foreach (StubBehavior behavior in behaviorCollection.Cast<StubBehavior>())
        {
            behavior.Detach();
        }

        Interaction.SetBehaviors(button, null);

        foreach (StubBehavior behavior in behaviorCollection.Cast<StubBehavior>())
        {
            Assert.AreEqual(1, behavior.DetachCount, "Setting BehaviorCollection to null should not call Detach on already Detached Behaviors.");
            Assert.IsNull(behavior.AssociatedObject, "AssociatedObject should be null after Detach.");
        }
    }

    [UITestMethod]
    public void Unloaded_ElementNotLoaded_DetachedAndAttachedAgainOnLoaded()
    {
        StubBehavior behavior = new();
        Button button = new();
        Interaction.SetBehaviors(button, [behavior]);

        Interaction.FrameworkElement_Unloaded(button, new RoutedEventArgs());

        TestUtilities.AssertDetached(behavior);

        Interaction.FrameworkElement_Loaded(button, new RoutedEventArgs());

        Assert.AreEqual(2, behavior.AttachCount, "The behavior should be attached again when the element is loaded.");
        Assert.AreEqual(button, behavior.AssociatedObject, "The behavior should be attached to the element.");
    }

    [UITestMethod]
    public void LoadedAndUnloaded_NoBehaviorCollection_DoNotCreateOne()
    {
        Button button = new();

        Interaction.FrameworkElement_Loaded(button, new RoutedEventArgs());
        Interaction.FrameworkElement_Unloaded(button, new RoutedEventArgs());

        Assert.IsNull(button.GetValue(Interaction.BehaviorsProperty), "The Loaded and Unloaded handlers should not create a BehaviorCollection.");
    }

    [UITestMethod]
    public void Unloaded_CollectionAttachedToAnotherElement_NotDetached()
    {
        StubBehavior behavior = new();
        BehaviorCollection behaviorCollection = [behavior];
        Button owner = new();
        Button other = new();
        Interaction.SetBehaviors(owner, behaviorCollection);

        // Sharing a collection is not supported, but the failed assignment still leaves it set on the second element
        TestUtilities.AssertThrowsInvalidOperationException(() => Interaction.SetBehaviors(other, behaviorCollection));
        Assert.AreSame(behaviorCollection, other.GetValue(Interaction.BehaviorsProperty), "The failed assignment should leave the collection set on the second element.");

        Interaction.FrameworkElement_Unloaded(other, new RoutedEventArgs());

        Assert.AreEqual(owner, behaviorCollection.AssociatedObject, "An element should not detach a collection that is attached to another element.");
        TestUtilities.AssertAttached(behavior, owner);
    }

    [UITestMethod]
    public void Loaded_CollectionAttachedToAnotherElement_DoesNotThrow()
    {
        StubBehavior behavior = new();
        BehaviorCollection behaviorCollection = [behavior];
        Button owner = new();
        Button other = new();
        Interaction.SetBehaviors(owner, behaviorCollection);

        TestUtilities.AssertThrowsInvalidOperationException(() => Interaction.SetBehaviors(other, behaviorCollection));
        Assert.AreSame(behaviorCollection, other.GetValue(Interaction.BehaviorsProperty), "The failed assignment should leave the collection set on the second element.");

        Interaction.FrameworkElement_Loaded(other, new RoutedEventArgs());

        Assert.AreEqual(owner, behaviorCollection.AssociatedObject, "An element should not take over a collection that is attached to another element.");
        TestUtilities.AssertAttached(behavior, owner);
    }

    [TestMethod]
    public Task SetBehaviors_CollectionReplacedOrCleared_OnlyCurrentCollectionFollowsLoadAndUnload()
    {
        if (!TestUtilities.IsLoadedSupported)
        {
            Assert.Inconclusive("This test requires FrameworkElement.IsLoaded.");
        }

        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new();
            StubBehavior replaced = new();
            StubBehavior current = new();
            StubBehavior cleared = new();

            Interaction.SetBehaviors(button, [replaced]);
            Interaction.SetBehaviors(button, [current]);

            int loadedCount = 0;
            int unloadedCount = 0;
            button.Loaded += (sender, args) => loadedCount++;
            button.Unloaded += (sender, args) => unloadedCount++;

            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => loadedCount == 1, "The element should be loaded.");

                popup.IsOpen = false;
                await TestUtilities.WaitUntilAsync(() => current.DetachCount == 1, "The current collection should be detached when the element is unloaded.");

                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => current.AttachCount == 2, "The current collection should be attached again when the element is loaded again.");

                Assert.AreEqual(1, replaced.DetachCount, "A replaced collection should be detached once, when it is replaced.");
                Assert.AreEqual(1, replaced.AttachCount, "A replaced collection should not be attached again.");

                Interaction.SetBehaviors(button, null);
                Interaction.SetBehaviors(button, [cleared]);
                Interaction.SetBehaviors(button, null);

                popup.IsOpen = false;
                await TestUtilities.WaitUntilAsync(() => unloadedCount == 2, "The Unloaded event should be raised.");
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => loadedCount == 3, "The Loaded event should be raised again.");

                Assert.IsNull(button.GetValue(Interaction.BehaviorsProperty), "The Loaded and Unloaded handlers should not create a BehaviorCollection.");
                Assert.AreEqual(1, cleared.AttachCount, "A cleared collection should not be attached again.");
                Assert.AreEqual(1, cleared.DetachCount, "A cleared collection should be detached once, when it is cleared.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task SetBehaviors_CollectionSetInCode_DetachedAndAttachedWithLoadAndUnload()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new();
            StubBehavior behavior = new();
            Interaction.SetBehaviors(button, [behavior]);

            bool loaded = false;
            button.Loaded += (sender, args) => loaded = true;

            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => loaded, "The element should be loaded.");

                Assert.IsNotNull(behavior.AssociatedObject, "The behavior should be attached while the element is loaded.");

                popup.IsOpen = false;
                await TestUtilities.WaitUntilAsync(() => behavior.DetachCount == 1, "The behavior should be detached when the element is unloaded.");

                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => behavior.AttachCount == 2, "The behavior should be attached again when the element is loaded again.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task Unloaded_ElementAddedBackInTheSameTick_BehaviorsStayConsistentWithElement()
    {
        if (!TestUtilities.IsLoadedSupported)
        {
            Assert.Inconclusive("This platform can't tell whether an element is still loaded when it receives an Unloaded event.");
        }

        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new();
            StubBehavior behavior = new();
            Interaction.GetBehaviors(button).Add(behavior);

            // This is added after the handler in Interaction, so it runs after it
            bool unloaded = false;
            button.Unloaded += (sender, args) => unloaded = true;
            bool loaded = false;
            button.Loaded += (sender, args) => loaded = true;

            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => loaded, "The element should be loaded.");

                // Depending on the order the events are raised in, the Unloaded event can be raised after the element is loaded again
                popup.IsOpen = false;
                popup.IsOpen = true;

                await TestUtilities.WaitUntilAsync(() => unloaded, "The Unloaded event should be raised.");
                await TestUtilities.WaitUntilAsync(() => behavior.AssociatedObject != null, "The behavior should be attached while the element is loaded.");

                Assert.AreEqual(behavior.AttachCount, behavior.DetachCount + 1, "Every detach should have been followed by an attach.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task Unloaded_ElementStillLoaded_BehaviorsStayAttached()
    {
        if (!TestUtilities.IsLoadedSupported)
        {
            Assert.Inconclusive("This platform can't tell whether an element is still loaded when it receives an Unloaded event.");
        }

        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new();
            StubBehavior behavior = new();
            Interaction.GetBehaviors(button).Add(behavior);

            bool loaded = false;
            button.Loaded += (sender, args) => loaded = true;

            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => loaded && button.IsLoaded, "The element should be loaded.");

                // Simulate an Unloaded event that is raised after the element is already loaded again
                Interaction.FrameworkElement_Unloaded(button, new RoutedEventArgs());

                Assert.AreEqual(0, behavior.DetachCount, "A stale Unloaded event should not detach the behaviors.");
                Assert.IsNotNull(behavior.AssociatedObject, "The behavior should still be attached.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [UITestMethod]
    public void ExecuteActions_NullParameters_ReturnsEmptyEnumerable()
    {
        // Mostly just want to test that this doesn't throw any exceptions.
        IEnumerable<object?> result = Interaction.ExecuteActions(null, null, null);

        Assert.IsNotNull(result);
        Assert.IsEmpty(result, "Calling ExecuteActions with a null ActionCollection should return an empty enumerable.");
    }

    [UITestMethod]
    public void ExecuteActions_MultipleActions_AllActionsExecuted()
    {
        ActionCollection actions = [new StubAction(), new StubAction(), new StubAction()];

        Button sender = new();
        string parameterString = "TestString";

        _ = Interaction.ExecuteActions(sender, actions, parameterString);

        foreach (StubAction action in actions.Cast<StubAction>())
        {
            Assert.AreEqual(1, action.ExecuteCount, "Each IAction should be executed once.");
            Assert.AreEqual(sender, action.Sender, "Sender is passed to the actions.");
            Assert.AreEqual(parameterString, action.Parameter, "Parameter is passed to the actions.");
        }
    }

    [UITestMethod]
    public void ExecuteActions_ActionsWithResults_ResultsInActionOrder()
    {
        string[] expectedReturnValues = ["A", "B", "C"];

        ActionCollection actions = [];

        foreach (string returnValue in expectedReturnValues)
        {
            actions.Add(new StubAction(returnValue));
        }

        List<object?> results = [.. Interaction.ExecuteActions(null, actions, null)];

        Assert.HasCount(expectedReturnValues.Length, results, "Should have the same number of results as IActions.");

        for (int resultIndex = 0; resultIndex < results.Count; resultIndex++)
        {
            Assert.AreEqual(expectedReturnValues[resultIndex], results[resultIndex], "Results should be returned in the order of the actions in the ActionCollection.");
        }
    }
}