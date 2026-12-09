// Copyright (c) Microsoft. All rights reserved. 
// Licensed under the MIT license. See LICENSE file in the project root for full license information. 

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using Microsoft.Xaml.Interactivity;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;

namespace ManagedUnitTests;

[TestClass]
public class InteractionTest
{
    [UITestMethod]
    public void SetBehaviors_MultipleBehaviors_AllAttached()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        behaviorCollection.Add(new StubBehavior());
        behaviorCollection.Add(new StubBehavior());
        behaviorCollection.Add(new StubBehavior());

        Button button = new Button();
        Interaction.SetBehaviors(button, behaviorCollection);

        foreach (StubBehavior behavior in behaviorCollection)
        {
            Assert.AreEqual(1, behavior.AttachCount, "Should only have called Attach once.");
            Assert.AreEqual(0, behavior.DetachCount, "Should not have called Detach.");
            Assert.AreEqual(button, behavior.AssociatedObject, "Should be attached to the host of the BehaviorCollection.");
        }
    }

    [UITestMethod]
    public void SetBehaviors_MultipleSets_DoesNotReattach()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection() { new StubBehavior() };

        Button button = new Button();
        Interaction.SetBehaviors(button, behaviorCollection);
        Interaction.SetBehaviors(button, behaviorCollection);

        foreach (StubBehavior behavior in behaviorCollection)
        {
            Assert.AreEqual(1, behavior.AttachCount, "Should only have called Attach once.");
        }
    }

    [UITestMethod]
    public void SetBehaviors_CollectionThenNull_DeatchCollection()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection() { new StubBehavior() };

        Button button = new Button();
        Interaction.SetBehaviors(button, behaviorCollection);
        Interaction.SetBehaviors(button, null);

        foreach (StubBehavior behavior in behaviorCollection)
        {
            Assert.AreEqual(1, behavior.DetachCount, "Should only have called Detach once.");
            Assert.IsNull(behavior.AssociatedObject, "AssociatedObject should be null after Detach.");
        }
    }

    [UITestMethod]
    public void SetBehaviors_NullThenNull_NoOp()
    {
        // As long as this doesn't crash/assert, we're good.

        Button button = new Button();
        Interaction.SetBehaviors(button, null);
        Interaction.SetBehaviors(button, null);
        Interaction.SetBehaviors(button, null);
    }

    [UITestMethod]

    public void SetBehaviors_ManualDetachThenNull_DoesNotDoubleDetach()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        behaviorCollection.Add(new StubBehavior());
        behaviorCollection.Add(new StubBehavior());
        behaviorCollection.Add(new StubBehavior());

        Button button = new Button();
        Interaction.SetBehaviors(button, behaviorCollection);

        foreach (StubBehavior behavior in behaviorCollection)
        {
            behavior.Detach();
        }

        Interaction.SetBehaviors(button, null);

        foreach (StubBehavior behavior in behaviorCollection)
        {
            Assert.AreEqual(1, behavior.DetachCount, "Setting BehaviorCollection to null should not call Detach on already Detached Behaviors.");
            Assert.IsNull(behavior.AssociatedObject, "AssociatedObject should be null after Detach.");
        }
    }

    [UITestMethod]
    public void Unloaded_ElementNotLoaded_DetachedAndAttachedAgainOnLoaded()
    {
        StubBehavior behavior = new StubBehavior();
        Button button = new Button();
        Interaction.SetBehaviors(button, new BehaviorCollection() { behavior });

        Interaction.FrameworkElement_Unloaded(button, null);

        TestUtilities.AssertDetached(behavior);

        Interaction.FrameworkElement_Loaded(button, null);

        Assert.AreEqual(2, behavior.AttachCount, "The behavior should be attached again when the element is loaded.");
        Assert.AreEqual(button, behavior.AssociatedObject, "The behavior should be attached to the element.");
    }

    [UITestMethod]
    public void LoadedAndUnloaded_NoBehaviorCollection_DoNotCreateOne()
    {
        Button button = new Button();

        Interaction.FrameworkElement_Loaded(button, null);
        Interaction.FrameworkElement_Unloaded(button, null);

        Assert.IsNull(button.GetValue(Interaction.BehaviorsProperty), "The Loaded and Unloaded handlers should not create a BehaviorCollection.");
    }

    [UITestMethod]
    public void Unloaded_CollectionAttachedToAnotherElement_NotDetached()
    {
        StubBehavior behavior = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection() { behavior };
        Button owner = new Button();
        Button other = new Button();
        Interaction.SetBehaviors(owner, behaviorCollection);

        // Sharing a collection is not supported, but the failed assignment still leaves it set on the second element
        TestUtilities.AssertThrowsInvalidOperationException(() => Interaction.SetBehaviors(other, behaviorCollection));
        Assert.AreSame(behaviorCollection, other.GetValue(Interaction.BehaviorsProperty), "The failed assignment should leave the collection set on the second element.");

        Interaction.FrameworkElement_Unloaded(other, null);

        Assert.AreEqual(owner, behaviorCollection.AssociatedObject, "An element should not detach a collection that is attached to another element.");
        TestUtilities.AssertAttached(behavior, owner);
    }

    [UITestMethod]
    public void Loaded_CollectionAttachedToAnotherElement_DoesNotThrow()
    {
        StubBehavior behavior = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection() { behavior };
        Button owner = new Button();
        Button other = new Button();
        Interaction.SetBehaviors(owner, behaviorCollection);

        TestUtilities.AssertThrowsInvalidOperationException(() => Interaction.SetBehaviors(other, behaviorCollection));
        Assert.AreSame(behaviorCollection, other.GetValue(Interaction.BehaviorsProperty), "The failed assignment should leave the collection set on the second element.");

        Interaction.FrameworkElement_Loaded(other, null);

        Assert.AreEqual(owner, behaviorCollection.AssociatedObject, "An element should not take over a collection that is attached to another element.");
        TestUtilities.AssertAttached(behavior, owner);
    }

    [TestMethod]
    public Task SetBehaviors_CollectionReplacedOrCleared_OnlyCurrentCollectionFollowsLoadAndUnload()
    {
        if (!Windows.Foundation.Metadata.ApiInformation.IsPropertyPresent("Windows.UI.Xaml.FrameworkElement", "IsLoaded"))
        {
            Assert.Inconclusive("This test requires FrameworkElement.IsLoaded.");
        }

        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new Button();
            StubBehavior replaced = new StubBehavior();
            StubBehavior current = new StubBehavior();
            StubBehavior cleared = new StubBehavior();

            Interaction.SetBehaviors(button, new BehaviorCollection() { replaced });
            Interaction.SetBehaviors(button, new BehaviorCollection() { current });

            int loadedCount = 0;
            int unloadedCount = 0;
            button.Loaded += (sender, args) => loadedCount++;
            button.Unloaded += (sender, args) => unloadedCount++;

            Popup popup = new Popup { Child = button };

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
                Interaction.SetBehaviors(button, new BehaviorCollection() { cleared });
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
            Button button = new Button();
            StubBehavior behavior = new StubBehavior();
            Interaction.SetBehaviors(button, new BehaviorCollection() { behavior });

            bool loaded = false;
            button.Loaded += (sender, args) => loaded = true;

            Popup popup = new Popup { Child = button };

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
        if (!Windows.Foundation.Metadata.ApiInformation.IsPropertyPresent("Windows.UI.Xaml.FrameworkElement", "IsLoaded"))
        {
            Assert.Inconclusive("This platform can't tell whether an element is still loaded when it receives an Unloaded event.");
        }

        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new Button();
            StubBehavior behavior = new StubBehavior();
            Interaction.GetBehaviors(button).Add(behavior);

            // This is added after the handler in Interaction, so it runs after it
            bool unloaded = false;
            button.Unloaded += (sender, args) => unloaded = true;
            bool loaded = false;
            button.Loaded += (sender, args) => loaded = true;

            Popup popup = new Popup { Child = button };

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
        if (!Windows.Foundation.Metadata.ApiInformation.IsPropertyPresent("Windows.UI.Xaml.FrameworkElement", "IsLoaded"))
        {
            Assert.Inconclusive("This platform can't tell whether an element is still loaded when it receives an Unloaded event.");
        }

        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new Button();
            StubBehavior behavior = new StubBehavior();
            Interaction.GetBehaviors(button).Add(behavior);

            bool loaded = false;
            button.Loaded += (sender, args) => loaded = true;

            Popup popup = new Popup { Child = button };

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => loaded && button.IsLoaded, "The element should be loaded.");

                // Simulate an Unloaded event that is raised after the element is already loaded again
                Interaction.FrameworkElement_Unloaded(button, null);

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
        IEnumerable<object> result = Interaction.ExecuteActions(null, null, null);

        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count(), "Calling ExecuteActions with a null ActionCollection should return an empty enumerable.");
    }

    [UITestMethod]
    public void ExecuteActions_MultipleActions_AllActionsExecuted()
    {
        ActionCollection actions = new ActionCollection();
        actions.Add(new StubAction());
        actions.Add(new StubAction());
        actions.Add(new StubAction());

        Button sender = new Button();
        string parameterString = "TestString";

        Interaction.ExecuteActions(sender, actions, parameterString);

        foreach (StubAction action in actions)
        {
            Assert.AreEqual(1, action.ExecuteCount, "Each IAction should be executed once.");
            Assert.AreEqual(sender, action.Sender, "Sender is passed to the actions.");
            Assert.AreEqual(parameterString, action.Parameter, "Parameter is passed to the actions.");
        }
    }

    [UITestMethod]
    public void ExecuteActions_ActionsWithResults_ResultsInActionOrder()
    {
        string[] expectedReturnValues = { "A", "B", "C" };

        ActionCollection actions = new ActionCollection();

        foreach (string returnValue in expectedReturnValues)
        {
            actions.Add(new StubAction(returnValue));
        }

        List<object> results = Interaction.ExecuteActions(null, actions, null).ToList();

        Assert.AreEqual(expectedReturnValues.Length, results.Count, "Should have the same number of results as IActions.");

        for (int resultIndex = 0; resultIndex < results.Count; resultIndex++)
        {
            Assert.AreEqual(expectedReturnValues[resultIndex], results[resultIndex], "Results should be returned in the order of the actions in the ActionCollection.");
        }
    }
}
