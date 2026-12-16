// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Collections.ObjectModel;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using Microsoft.Xaml.Interactivity;
#if NET8_0_OR_GREATER
using WinRT;
#endif
#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Automation.Peers;
using Windows.UI.Xaml.Automation.Provider;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
#endif

namespace ManagedUnitTests;

[TestClass]
[OSCondition(OperatingSystems.Windows)]
public class EventTriggerBehaviorsTest
{
    // Long enough for the Loaded and Unloaded events that the platform raises on the next tick to arrive, when a test checks that nothing else happens
    private const int QuietPeriodMilliseconds = 300;

    public TestContext TestContext { get; set; }

    [UITestMethod]
    public void Checked_And_Unchecked_ExecuteTheActionsWhenTheStateChanges()
    {
        ToggleButton button = new();
        StubAction checkedAction = new();
        StubAction uncheckedAction = new();
        CheckedTriggerBehavior checkedTrigger = new();
        UncheckedTriggerBehavior uncheckedTrigger = new();
        checkedTrigger.Actions.Add(checkedAction);
        uncheckedTrigger.Actions.Add(uncheckedAction);
        Interaction.GetBehaviors(button).Add(checkedTrigger);
        Interaction.GetBehaviors(button).Add(uncheckedTrigger);

        button.IsChecked = true;

        Assert.AreEqual(1, checkedAction.ExecuteCount);
        Assert.AreEqual(0, uncheckedAction.ExecuteCount);
        Assert.AreSame(button, checkedAction.Sender);
        Assert.IsNotNull(checkedAction.Parameter);

        button.IsChecked = false;

        Assert.AreEqual(1, checkedAction.ExecuteCount);
        Assert.AreEqual(1, uncheckedAction.ExecuteCount);
        Assert.AreSame(button, uncheckedAction.Sender);

        Interaction.GetBehaviors(button).Clear();
        button.IsChecked = true;
        button.IsChecked = false;

        Assert.AreEqual(1, checkedAction.ExecuteCount, "The triggers should not run after they are detached.");
        Assert.AreEqual(1, uncheckedAction.ExecuteCount, "The triggers should not run after they are detached.");
    }

    [UITestMethod]
    public void SelectionChanged_ExecutesTheActionsWhenTheSelectionChanges()
    {
        ListBox list = new();
        list.Items.Add("first");
        list.Items.Add("second");

        StubAction action = new();
        SelectionChangedTriggerBehavior trigger = new();
        trigger.Actions.Add(action);
        Interaction.GetBehaviors(list).Add(trigger);

        list.SelectedIndex = 1;

        Assert.AreEqual(1, action.ExecuteCount);
        Assert.AreSame(list, action.Sender);
        Assert.IsNotNull(action.Parameter);
    }

    [TestMethod]
    public Task ItemClick_ItemClicked_PassesTheEventArgsToTheActionsAndTheCommand()
    {
        return ItemClickTest(useClickedItem: false);
    }

    [TestMethod]
    public Task ItemClick_UseClickedItem_PassesTheClickedItemToTheActionsAndTheCommand()
    {
        return ItemClickTest(useClickedItem: true);
    }

    private static Task ItemClickTest(bool useClickedItem)
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            ListView list = new() { IsItemClickEnabled = true };
            list.Items.Add("first");
            list.Items.Add("second");

            StubAction action = new();
            StubCommand command = new();
            ItemClickTriggerBehavior trigger = new() { UseClickedItem = useClickedItem };
            trigger.Actions.Add(action);
            trigger.Actions.Add(new InvokeCommandAction { Command = command });
            Interaction.GetBehaviors(list).Add(trigger);

            Popup popup = TestUtilities.CreatePopup(list);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => GetContainer(list, 1) != null, "The items should be realized.");

                IInvokeProvider provider = (IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(GetContainer(list, 1)).GetPattern(PatternInterface.Invoke);

                provider.Invoke();

                await TestUtilities.WaitUntilAsync(() => action.ExecuteCount > 0, "The actions should be executed when an item is clicked.");

                Assert.AreEqual(1, action.ExecuteCount);
                Assert.AreSame(list, action.Sender);
                Assert.AreEqual(1, command.ExecutionCount);

                if (useClickedItem)
                {
                    Assert.AreEqual("second", action.Parameter, "The parameter should be the clicked item.");
                    Assert.AreEqual("second", command.LastParameter, "The command should receive the clicked item.");
                }
                else
                {
                    Assert.AreEqual("second", GetClickedItem(action.Parameter), "The parameter should be the event arguments.");
                    Assert.AreSame(action.Parameter, command.LastParameter, "The command should receive the event arguments.");
                }
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(ItemClickEventArgs))]
#endif
    private static object GetClickedItem(object? args)
    {
        Assert.IsNotNull(args, "The parameter should be the event arguments.");

        return ((ItemClickEventArgs)args).ClickedItem;
    }

#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(UIElement))]
#endif
    private static UIElement? GetContainer(ListViewBase list, int index)
    {
        return (UIElement?)list.ContainerFromIndex(index);
    }

#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(ListView))]
#endif
    private static ListView? FindSuggestionsList(AutoSuggestBox box)
    {
        return (ListView?)FindByName(box, "SuggestionsList");
    }

    // Finds an element in the template of a control, including the content of its popups (the visual tree doesn't go through those)
#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
    [DynamicWindowsRuntimeCast(typeof(Popup))]
#endif
    private static DependencyObject? FindByName(DependencyObject root, string name)
    {
        if (root is FrameworkElement element && element.Name == name)
        {
            return root;
        }

        if (root is Popup popup && popup.Child != null)
        {
            DependencyObject? fromPopup = FindByName(popup.Child, name);

            if (fromPopup != null)
            {
                return fromPopup;
            }
        }

        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            DependencyObject? found = FindByName(VisualTreeHelper.GetChild(root, i), name);

            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    [TestMethod]
    public Task SuggestionChosen_SuggestionChosen_PassesTheEventArgsToTheActionsAndTheCommand()
    {
        return SuggestionChosenTest(useSelectedItem: false);
    }

    [TestMethod]
    public Task SuggestionChosen_UseSelectedItem_PassesTheSelectedItemToTheActionsAndTheCommand()
    {
        return SuggestionChosenTest(useSelectedItem: true);
    }

    private static Task SuggestionChosenTest(bool useSelectedItem)
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            AutoSuggestBox box = new()
            {
                ItemsSource = new ObservableCollection<string> { "first", "second" }
            };

            StubAction action = new();
            StubCommand command = new();
            SuggestionChosenTriggerBehavior trigger = new() { UseSelectedItem = useSelectedItem };
            trigger.Actions.Add(action);
            trigger.Actions.Add(new InvokeCommandAction { Command = command });
            Interaction.GetBehaviors(box).Add(trigger);

            Popup popup = TestUtilities.CreatePopup(box);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => FindSuggestionsList(box) != null, "The suggestions list should be created.");

                box.IsSuggestionListOpen = true;

                ListView? list = FindSuggestionsList(box);

                Assert.IsNotNull(list, "The suggestions list should be created.");

                await TestUtilities.WaitUntilAsync(() => GetContainer(list, 1) != null, "The suggestions should be realized.");

                IInvokeProvider provider = (IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(GetContainer(list, 1)).GetPattern(PatternInterface.Invoke);

                provider.Invoke();

                await TestUtilities.WaitUntilAsync(() => action.ExecuteCount > 0, "The actions should be executed when a suggestion is chosen.");

                Assert.AreEqual(1, action.ExecuteCount);
                Assert.AreSame(box, action.Sender);
                Assert.AreEqual(1, command.ExecutionCount);

                if (useSelectedItem)
                {
                    Assert.AreEqual("second", action.Parameter, "The parameter should be the selected item.");
                    Assert.AreEqual("second", command.LastParameter, "The command should receive the selected item.");
                }
                else
                {
                    Assert.AreEqual("second", GetSelectedItem(action.Parameter), "The parameter should be the event arguments.");
                    Assert.AreSame(action.Parameter, command.LastParameter, "The command should receive the event arguments.");
                }
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(AutoSuggestBoxSuggestionChosenEventArgs))]
#endif
    private static object GetSelectedItem(object? args)
    {
        Assert.IsNotNull(args, "The parameter should be the event arguments.");

        return ((AutoSuggestBoxSuggestionChosenEventArgs)args).SelectedItem;
    }

    [TestMethod]
    public Task QuerySubmitted_QuerySubmitted_PassesTheEventArgsToTheActions()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            AutoSuggestBox box = new() { Text = "query", QueryIcon = new SymbolIcon(Symbol.Find) };
            StubAction action = new();
            QuerySubmittedTriggerBehavior trigger = new();
            trigger.Actions.Add(action);
            Interaction.GetBehaviors(box).Add(trigger);

            Popup popup = TestUtilities.CreatePopup(box);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => FindByName(box, "QueryButton") != null, "The query button should be created.");

                IInvokeProvider provider = (IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(GetQueryButton(box)).GetPattern(PatternInterface.Invoke);

                provider.Invoke();

                await TestUtilities.WaitUntilAsync(() => action.ExecuteCount > 0, "The actions should be executed when the query is submitted.");

                Assert.AreEqual(1, action.ExecuteCount);
                Assert.AreSame(box, action.Sender);
                Assert.AreEqual("query", GetQueryText(action.Parameter), "The parameter should be the event arguments.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(UIElement))]
#endif
    private static UIElement GetQueryButton(AutoSuggestBox box)
    {
        DependencyObject? button = FindByName(box, "QueryButton");

        Assert.IsNotNull(button, "The query button should be created.");

        return (UIElement)button;
    }

#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(AutoSuggestBoxQuerySubmittedEventArgs))]
#endif
    private static string GetQueryText(object? args)
    {
        Assert.IsNotNull(args, "The parameter should be the event arguments.");

        return ((AutoSuggestBoxQuerySubmittedEventArgs)args).QueryText;
    }

    [TestMethod]
    public Task Click_InvokedThroughTheAutomationPeer_ExecutesTheActions()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new();
            StubAction action = new();
            ClickTriggerBehavior trigger = new();
            trigger.Actions.Add(action);
            Interaction.GetBehaviors(button).Add(trigger);

            ButtonAutomationPeer peer = new(button);
            IInvokeProvider provider = (IInvokeProvider)peer.GetPattern(PatternInterface.Invoke);

            provider.Invoke();

            await TestUtilities.WaitUntilAsync(() => action.ExecuteCount > 0, "The action should be executed when the button is clicked.");
            await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

            Assert.AreEqual(1, action.ExecuteCount);
            Assert.AreSame(button, action.Sender);
        });
    }

    [TestMethod]
    public Task SizeChanged_ElementResized_ExecutesTheActions()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Border border = new() { Width = 10, Height = 10 };
            StubAction action = new();
            Popup popup = TestUtilities.CreatePopup(border);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => border.ActualWidth == 10, "The element should be laid out.");
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                SizeChangedTriggerBehavior trigger = new();
                trigger.Actions.Add(action);
                Interaction.GetBehaviors(border).Add(trigger);

                border.Width = 20;
                await TestUtilities.WaitUntilAsync(() => action.ExecuteCount > 0, "The action should be executed when the size changes.");
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(1, action.ExecuteCount);
                Assert.AreSame(border, action.Sender);
                Assert.IsNotNull(action.Parameter);
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task Loaded_ChildOfElementNotInLiveTree_FiresOnceWhenAddedToLiveTree()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            StackPanel parent = new();
            Button button = new();
            parent.Children.Add(button);

            StubAction action = new();
            Interaction.GetBehaviors(button).Add(CreateLoadedTrigger(action));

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
                Assert.IsNotNull(action.Parameter, "The event arguments should be passed to the action.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task Loaded_ElementLoadedAgain_FiresOncePerLoad()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new();
            StubAction action = new();
            Interaction.GetBehaviors(button).Add(CreateLoadedTrigger(action));

            // These are added after the handlers of Interaction and the trigger, so they run after them
            LoadTracker tracker = new(button);

            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => tracker.LoadedCount == 1, "The element should be loaded.");
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(1, action.ExecuteCount, "The action should be executed once when the element is loaded.");

                popup.IsOpen = false;
                await TestUtilities.WaitUntilAsync(() => tracker.UnloadedCount == 1, "The element should be unloaded.");

                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => tracker.LoadedCount == 2, "The element should be loaded again.");
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(2, action.ExecuteCount, "The action should be executed once more when the element is loaded again.");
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
            LoadTracker tracker = new(button);
            StubAction action = new();
            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                popup.IsOpen = true;

                Assert.AreEqual(0, tracker.LoadedCount, "The Loaded event should not be raised synchronously.");
                Assert.IsFalse(button.IsLoaded, "The Loaded event of the element should be pending.");

                Interaction.GetBehaviors(button).Add(CreateLoadedTrigger(action));

                await TestUtilities.WaitUntilAsync(() => action.ExecuteCount > 0, "The action should be executed when the pending Loaded event is raised.");
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(1, action.ExecuteCount, "The action should be executed once.");
                Assert.AreEqual(1, tracker.LoadedCount, "The Loaded event should only be raised once.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task Loaded_AttachedThroughInteractionToLoadedElement_FiresOnceImmediately()
    {
        return LoadedElementTest(attach: (button, trigger) => Interaction.GetBehaviors(button).Add(trigger));
    }

    [TestMethod]
    public Task Loaded_AttachedDirectlyToLoadedElementWithoutOtherHandlers_FiresOnce()
    {
        // Guards against a platform that queues a new Loaded event when the first handler is added to an element that is already loaded, which must not execute the actions again
        return LoadedElementTest(attach: (button, trigger) => trigger.Attach(button));
    }

    [TestMethod]
    public Task Loaded_AttachedDirectlyToLoadedElement_FiresAgainWhenLoadedAgain()
    {
        if (!TestUtilities.IsLoadedSupported)
        {
            Assert.Inconclusive("This test requires FrameworkElement.IsLoaded.");
        }

        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            // Nothing detaches the trigger when the element is unloaded, so it has to stay subscribed even though the element was loaded when it was attached
            Button button = new();
            StubAction action = new();
            LoadedTriggerBehavior trigger = CreateLoadedTrigger(action);
            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => button.IsLoaded, "The element should be loaded.");

                trigger.Attach(button);

                Assert.AreEqual(1, action.ExecuteCount);

                popup.IsOpen = false;
                await TestUtilities.WaitUntilAsync(() => !button.IsLoaded, "The element should be unloaded.");
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => action.ExecuteCount > 1, "The action should be executed when the element is loaded again.");
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(2, action.ExecuteCount);
            }
            finally
            {
                trigger.Detach();
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task Loaded_ThrowingAction_DoesNotLeaveTheSubscriptionBehind()
    {
        if (!TestUtilities.IsLoadedSupported)
        {
            Assert.Inconclusive("This test requires FrameworkElement.IsLoaded.");
        }

        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new();
            ThrowingAction action = new();
            LoadedTriggerBehavior trigger = new();
            trigger.Actions.Add(action);
            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => button.IsLoaded, "The element should be loaded.");

                TestUtilities.AssertThrowsInvalidOperationException(() => trigger.Attach(button));

                trigger.Detach();

                // The event is raised again when the element is loaded again, which must not reach a trigger that is detached
                popup.IsOpen = false;
                await TestUtilities.WaitUntilAsync(() => !button.IsLoaded, "The element should be unloaded.");
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => button.IsLoaded, "The element should be loaded again.");
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(1, action.ExecuteCount, "The detached trigger should not execute its actions.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task Unloaded_ElementUnloaded_FiresOnceWithTheElementAsSender()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new();
            StubAction action = new();
            UnloadedTriggerBehavior trigger = CreateUnloadedTrigger(action);
            Interaction.GetBehaviors(button).Add(trigger);
            LoadTracker tracker = new(button);
            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => tracker.LoadedCount == 1, "The element should be loaded.");
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(0, action.ExecuteCount, "The action should not be executed when the element is loaded.");

                popup.IsOpen = false;
                await TestUtilities.WaitUntilAsync(() => tracker.UnloadedCount == 1, "The element should be unloaded.");
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(1, action.ExecuteCount, "The action should be executed once.");
                Assert.AreSame(button, action.Sender, "The element should be passed even though the trigger was already detached.");
                Assert.IsNotNull(action.Parameter);
                Assert.IsNull(trigger.AssociatedObject, "The trigger should be detached when the element is unloaded.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task Unloaded_ElementLoadedAgain_FiresOncePerUnload()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new();
            StubAction action = new();
            Interaction.GetBehaviors(button).Add(CreateUnloadedTrigger(action));
            LoadTracker tracker = new(button);
            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => tracker.LoadedCount == 1, "The element should be loaded.");

                popup.IsOpen = false;
                await TestUtilities.WaitUntilAsync(() => tracker.UnloadedCount == 1, "The element should be unloaded.");
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(1, action.ExecuteCount);

                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => tracker.LoadedCount == 2, "The element should be loaded again.");
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(1, action.ExecuteCount, "The action should not be executed when the element is loaded again.");

                popup.IsOpen = false;
                await TestUtilities.WaitUntilAsync(() => tracker.UnloadedCount == 2, "The element should be unloaded again.");
                await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

                Assert.AreEqual(2, action.ExecuteCount, "The action should be executed again after the element is unloaded again.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task Unloaded_ElementRemovedAndAddedBackInTheSameTick_IgnoresTheStaleEvent()
    {
        if (!TestUtilities.IsLoadedSupported)
        {
            Assert.Inconclusive("This test requires FrameworkElement.IsLoaded.");
        }

        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new();
            StubAction action = new();
            Interaction.GetBehaviors(button).Add(CreateUnloadedTrigger(action));
            LoadTracker tracker = new(button);
            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => tracker.LoadedCount == 1, "The element should be loaded.");

                // Depending on the platform, closing and opening the popup in the same tick is either a real unload and load, or
                // raises Unloaded after the element is back in the tree, which is a stale event
                for (int i = 0; i < 5; i++)
                {
                    popup.IsOpen = false;
                    popup.IsOpen = true;

                    await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);
                }

                if (tracker.StaleUnloadedCount == 0)
                {
                    Assert.Inconclusive("This platform didn't raise a stale Unloaded event.");
                }

                Assert.AreEqual(tracker.RealUnloadedCount, action.ExecuteCount, "The action should only be executed for the Unloaded events of an element that is not loaded.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task Unloaded_ElementThatWasNeverLoaded_DoesNotFire()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new();
            StubAction action = new();
            Interaction.GetBehaviors(button).Add(CreateUnloadedTrigger(action));

            Border parent = new() { Child = button };
            parent.Child = null;

            await Task.Delay(QuietPeriodMilliseconds, TestContext.CancellationToken);

            Assert.AreEqual(0, action.ExecuteCount);
        });
    }

#if WinUI
    [TestMethod]
    public Task ItemInvoked_ItemInvoked_PassesTheEventArgsToTheActionsAndTheCommand()
    {
        return ItemInvokedTest(useInvokedItem: false);
    }

    [TestMethod]
    public Task ItemInvoked_UseInvokedItem_PassesTheInvokedItemToTheActionsAndTheCommand()
    {
        return ItemInvokedTest(useInvokedItem: true);
    }

    private static Task ItemInvokedTest(bool useInvokedItem)
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            ItemsView view = new() { IsItemInvokedEnabled = true, ItemsSource = new ObservableCollection<string> { "first", "second" } };
            StubAction action = new();
            StubCommand command = new();
            ItemInvokedTriggerBehavior trigger = new() { UseInvokedItem = useInvokedItem };
            trigger.Actions.Add(action);
            trigger.Actions.Add(new InvokeCommandAction { Command = command });
            Interaction.GetBehaviors(view).Add(trigger);

            Popup popup = TestUtilities.CreatePopup(view);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => FindContainer(view, "second") != null, "The items should be realized.");

                IInvokeProvider provider = (IInvokeProvider)FrameworkElementAutomationPeer.CreatePeerForElement(FindContainer(view, "second")).GetPattern(PatternInterface.Invoke);

                provider.Invoke();

                await TestUtilities.WaitUntilAsync(() => action.ExecuteCount > 0, "The actions should be executed when an item is invoked.");

                Assert.AreEqual(1, action.ExecuteCount);
                Assert.AreSame(view, action.Sender);
                Assert.AreEqual(1, command.ExecutionCount);

                if (useInvokedItem)
                {
                    Assert.AreEqual("second", action.Parameter, "The parameter should be the invoked item.");
                    Assert.AreEqual("second", command.LastParameter, "The command should receive the invoked item.");
                }
                else
                {
                    Assert.AreEqual("second", GetInvokedItem(action.Parameter), "The parameter should be the event arguments.");
                    Assert.AreSame(action.Parameter, command.LastParameter, "The command should receive the event arguments.");
                }
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(ItemsViewItemInvokedEventArgs))]
#endif
    private static object GetInvokedItem(object? args)
    {
        Assert.IsNotNull(args, "The parameter should be the event arguments.");

        return ((ItemsViewItemInvokedEventArgs)args).InvokedItem;
    }

    // Returns the container of an item. ItemsRepeater sets the data context of each container to its item, which doesn't depend on the order they are in
#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(ItemContainer))]
#endif
    private static UIElement? FindContainer(DependencyObject root, object item)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(root, i);

            if (child is ItemContainer container && object.Equals(container.DataContext, item))
            {
                return container;
            }

            UIElement? nested = FindContainer(child, item);

            if (nested != null)
            {
                return nested;
            }
        }

        return null;
    }

    [UITestMethod]
#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(DependencyObject))]
#endif
    public void Markup_ItemInvokedTrigger_IsCreatedAndAttachedToItsHost()
    {
        ItemsViewTriggerMarkupPage page = new();

        AssertAttached<ItemInvokedTriggerBehavior>((DependencyObject)page.FindName("ItemsViewHost"));
        Assert.IsTrue(GetTrigger<ItemInvokedTriggerBehavior>((DependencyObject)page.FindName("ItemsViewHost")).UseInvokedItem, "The property should be set from markup.");
    }
#endif

    [UITestMethod]
#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(DependencyObject))]
#endif
    public void Markup_EveryTrigger_IsCreatedAndAttachedToItsHost()
    {
        TriggerMarkupPage page = new();

        DependencyObject frameworkElementHost = (DependencyObject)page.FindName("FrameworkElementHost");
        AssertAttached<LoadedTriggerBehavior>(frameworkElementHost);
        AssertAttached<UnloadedTriggerBehavior>(frameworkElementHost);
        AssertAttached<SizeChangedTriggerBehavior>(frameworkElementHost);

        DependencyObject uiElementHost = (DependencyObject)page.FindName("UIElementHost");
        AssertAttached<TappedTriggerBehavior>(uiElementHost);
        AssertAttached<GotFocusTriggerBehavior>(uiElementHost);
        AssertAttached<LostFocusTriggerBehavior>(uiElementHost);
        AssertAttached<PointerEnteredTriggerBehavior>(uiElementHost);
        AssertAttached<PointerExitedTriggerBehavior>(uiElementHost);
        AssertAttached<PointerPressedTriggerBehavior>(uiElementHost);
        AssertAttached<PointerMovedTriggerBehavior>(uiElementHost);
        AssertAttached<PointerCanceledTriggerBehavior>(uiElementHost);
        AssertAttached<PointerCaptureLostTriggerBehavior>(uiElementHost);
        AssertAttached<ManipulationStartedTriggerBehavior>(uiElementHost);
        AssertAttached<ManipulationCompletedTriggerBehavior>(uiElementHost);

        AssertAttached<ClickTriggerBehavior>((DependencyObject)page.FindName("ButtonHost"));

        DependencyObject toggleButtonHost = (DependencyObject)page.FindName("ToggleButtonHost");
        AssertAttached<CheckedTriggerBehavior>(toggleButtonHost);
        AssertAttached<UncheckedTriggerBehavior>(toggleButtonHost);

        AssertAttached<SelectionChangedTriggerBehavior>((DependencyObject)page.FindName("SelectorHost"));
        AssertAttached<ItemClickTriggerBehavior>((DependencyObject)page.FindName("ListViewHost"));
        Assert.IsTrue(GetTrigger<ItemClickTriggerBehavior>((DependencyObject)page.FindName("ListViewHost")).UseClickedItem, "The property should be set from markup.");
        AssertAttached<SuggestionChosenTriggerBehavior>((DependencyObject)page.FindName("AutoSuggestBoxHost"));
        Assert.IsTrue(GetTrigger<SuggestionChosenTriggerBehavior>((DependencyObject)page.FindName("AutoSuggestBoxHost")).UseSelectedItem, "The property should be set from markup.");
        AssertAttached<QuerySubmittedTriggerBehavior>((DependencyObject)page.FindName("AutoSuggestBoxHost"));

        DependencyObject imageHost = (DependencyObject)page.FindName("ImageHost");
        AssertAttached<ImageOpenedTriggerBehavior>(imageHost);
        AssertAttached<ImageFailedTriggerBehavior>(imageHost);

        // A keyboard accelerator is not a FrameworkElement, so it has no Loaded event: its triggers are attached right away
        AssertAttached<KeyboardAcceleratorInvokedTriggerBehavior>((DependencyObject)page.FindName("AcceleratorHost"));
    }

    [UITestMethod]
    public void EveryTrigger_IsPublicSealedAndCreatableForItsHost()
    {
        AssertTrigger<LoadedTriggerBehavior, FrameworkElement>();
        AssertTrigger<UnloadedTriggerBehavior, FrameworkElement>();
        AssertTrigger<SizeChangedTriggerBehavior, FrameworkElement>();
        AssertTrigger<TappedTriggerBehavior, UIElement>();
        AssertTrigger<GotFocusTriggerBehavior, UIElement>();
        AssertTrigger<LostFocusTriggerBehavior, UIElement>();
        AssertTrigger<PointerEnteredTriggerBehavior, UIElement>();
        AssertTrigger<PointerExitedTriggerBehavior, UIElement>();
        AssertTrigger<PointerPressedTriggerBehavior, UIElement>();
        AssertTrigger<PointerMovedTriggerBehavior, UIElement>();
        AssertTrigger<PointerCanceledTriggerBehavior, UIElement>();
        AssertTrigger<PointerCaptureLostTriggerBehavior, UIElement>();
        AssertTrigger<ManipulationStartedTriggerBehavior, UIElement>();
        AssertTrigger<ManipulationCompletedTriggerBehavior, UIElement>();
        AssertTrigger<ClickTriggerBehavior, ButtonBase>();
        AssertTrigger<CheckedTriggerBehavior, ToggleButton>();
        AssertTrigger<UncheckedTriggerBehavior, ToggleButton>();
        AssertTrigger<SelectionChangedTriggerBehavior, Selector>();
        AssertTrigger<ItemClickTriggerBehavior, ListViewBase>();
        AssertTrigger<SuggestionChosenTriggerBehavior, AutoSuggestBox>();
        AssertTrigger<QuerySubmittedTriggerBehavior, AutoSuggestBox>();
#if WinUI
        AssertTrigger<ItemInvokedTriggerBehavior, ItemsView>();
#endif
        AssertTrigger<ImageOpenedTriggerBehavior, Image>();
        AssertTrigger<ImageFailedTriggerBehavior, Image>();
        AssertTrigger<KeyboardAcceleratorInvokedTriggerBehavior, KeyboardAccelerator>();
    }

    [UITestMethod]
    public void Trigger_AttachedToAnElementOfAnotherType_Throws()
    {
        ClickTriggerBehavior trigger = new();

        TestUtilities.AssertThrowsInvalidOperationException(() => trigger.Attach(new Border()));

        trigger.Detach();
    }

    private static Task LoadedElementTest(Action<Button, LoadedTriggerBehavior> attach)
    {
        if (!TestUtilities.IsLoadedSupported)
        {
            Assert.Inconclusive("This test requires FrameworkElement.IsLoaded.");
        }

        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            // The element has no handler for Loaded, so the trigger registers the first one
            Button button = new();
            StubAction action = new();
            LoadedTriggerBehavior trigger = CreateLoadedTrigger(action);
            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => button.IsLoaded, "The element should be loaded.");
                await Task.Delay(QuietPeriodMilliseconds);

                attach(button, trigger);

                Assert.AreEqual(1, action.ExecuteCount, "The action should be executed right away for an element that is already loaded.");
                Assert.AreSame(button, action.Sender);
                Assert.IsNull(action.Parameter, "There are no event arguments when the action is executed on attach.");

                await Task.Delay(QuietPeriodMilliseconds);

                Assert.AreEqual(1, action.ExecuteCount, "The action should not be executed again.");
            }
            finally
            {
                trigger.Detach();
                popup.IsOpen = false;
            }
        });
    }

    private static LoadedTriggerBehavior CreateLoadedTrigger(StubAction action)
    {
        LoadedTriggerBehavior trigger = new();
        trigger.Actions.Add(action);

        return trigger;
    }

    private static UnloadedTriggerBehavior CreateUnloadedTrigger(StubAction action)
    {
        UnloadedTriggerBehavior trigger = new();
        trigger.Actions.Add(action);

        return trigger;
    }

    private static TTrigger GetTrigger<TTrigger>(DependencyObject host) where TTrigger : Trigger
    {
        foreach (DependencyObject behavior in Interaction.GetBehaviors(host))
        {
            if (behavior is TTrigger trigger)
            {
                return trigger;
            }
        }

        throw new AssertFailedException(typeof(TTrigger).Name + " should be declared.");
    }

    private static void AssertAttached<TTrigger>(DependencyObject host) where TTrigger : Trigger
    {
        int count = 0;

        foreach (DependencyObject behavior in Interaction.GetBehaviors(host))
        {
            if (behavior is TTrigger trigger)
            {
                count++;

                Assert.AreSame(host, trigger.AssociatedObject, typeof(TTrigger).Name + " should be attached to its host.");
                Assert.AreEqual(1, trigger.Actions.Count, typeof(TTrigger).Name + " should have the action declared in markup.");
            }
        }

        Assert.AreEqual(1, count, typeof(TTrigger).Name + " should be declared once.");
    }

    private static void AssertTrigger<TTrigger, THost>()
        where TTrigger : EventTrigger<THost>, new()
        where THost : DependencyObject
    {
        TypeInfo type = typeof(TTrigger).GetTypeInfo();

        Assert.IsTrue(type.IsPublic, typeof(TTrigger).Name + " should be public.");
        Assert.IsTrue(type.IsSealed, typeof(TTrigger).Name + " should be sealed.");
        Assert.AreEqual(typeof(EventTrigger<THost>), type.BaseType, typeof(TTrigger).Name + " should derive from EventTrigger for its host.");
        Assert.IsNotNull(new TTrigger());
    }

    private sealed class LoadTracker
    {
        public LoadTracker(FrameworkElement element)
        {
            element.Loaded += (sender, args) => LoadedCount++;
            element.Unloaded += (sender, args) =>
            {
                UnloadedCount++;

                // IsLoaded is still true for a stale Unloaded event, the element is already back in the tree
                if (TestUtilities.IsLoadedSupported && element.IsLoaded)
                {
                    StaleUnloadedCount++;
                }
                else
                {
                    RealUnloadedCount++;
                }
            };
        }

        public int LoadedCount { get; private set; }

        public int UnloadedCount { get; private set; }

        public int StaleUnloadedCount { get; private set; }

        public int RealUnloadedCount { get; private set; }
    }

    private sealed class ThrowingAction : DependencyObject, IAction
    {
        public int ExecuteCount { get; private set; }

        public object? Execute(object? sender, object? parameter)
        {
            ExecuteCount++;

            // Only the first call throws, so a trigger that is left subscribed fails the test instead of crashing the app
            if (ExecuteCount == 1)
            {
                throw new InvalidOperationException("The action failed.");
            }

            return null;
        }
    }
}