// Copyright (c) Microsoft. All rights reserved. 
// Licensed under the MIT license. See LICENSE file in the project root for full license information. 

using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using Microsoft.Xaml.Interactivity;
#if WinUI
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
#else
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Media;
#endif

namespace ManagedUnitTests;

[TestClass]
public class ElementLoadStateTest
{
    [UITestMethod]
    public void IsInLiveTree_ElementWithoutParent_False()
    {
        Button button = new Button();

        Assert.IsFalse(ElementLoadState.IsInLiveTree(button));
    }

    [UITestMethod]
    public void IsInLiveTree_ChildOfElementNotInLiveTree_False()
    {
        StackPanel parent = new StackPanel();
        Button child = new Button();
        parent.Children.Add(child);

        Assert.IsFalse(ElementLoadState.IsInLiveTree(child), "The element is not in the live tree.");
    }

    [UITestMethod]
    public void IsInLiveTree_WindowContent_True()
    {
        Assert.IsTrue(ElementLoadState.IsInLiveTree(TestUtilities.GetWindowContent()));
    }

    [TestMethod]
    public Task IsInLiveTree_ElementInOpenPopup_TrueUntilClosed()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new Button();
            bool loaded = false;
            bool unloaded = false;
            button.Loaded += (sender, args) => loaded = true;
            button.Unloaded += (sender, args) => unloaded = true;

            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                Assert.IsFalse(ElementLoadState.IsInLiveTree(button), "The element should not be in the live tree before the popup is opened.");

                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => loaded, "The element should be loaded.");

                Assert.IsTrue(ElementLoadState.IsInLiveTree(button));

                popup.IsOpen = false;
                await TestUtilities.WaitUntilAsync(() => unloaded, "The element should be unloaded.");

                Assert.IsFalse(ElementLoadState.IsInLiveTree(button), "The element should not be in the live tree after the popup is closed.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task IsInLiveTree_DescendantOfElementRemovedFromLiveTree_False()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            StackPanel parent = new StackPanel();
            Button child = new Button();
            parent.Children.Add(child);

            bool loaded = false;
            bool unloaded = false;
            child.Loaded += (sender, args) => loaded = true;
            child.Unloaded += (sender, args) => unloaded = true;

            Popup popup = TestUtilities.CreatePopup(parent);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => loaded, "The element should be loaded.");

                Assert.IsTrue(ElementLoadState.IsInLiveTree(child));

                popup.IsOpen = false;
                await TestUtilities.WaitUntilAsync(() => unloaded, "The element should be unloaded.");

                Assert.IsFalse(ElementLoadState.IsInLiveTree(child), "The element should not be in the live tree after its ancestor is removed from it.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task LoadedEventPending_InLiveTreeButNotRaisedLoaded()
    {
        if (!TestUtilities.IsLoadedSupported)
        {
            Assert.Inconclusive("This test requires FrameworkElement.IsLoaded.");
        }

        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button button = new Button();
            bool loaded = false;

            // The event is only pending for an element that has a handler for it
            button.Loaded += (sender, args) => loaded = true;

            Popup popup = TestUtilities.CreatePopup(button);

            try
            {
                Assert.IsFalse(ElementLoadState.HasRaisedLoaded(button), "The element should not have raised Loaded before it is in the live tree.");

                popup.IsOpen = true;

                Assert.IsFalse(loaded, "The Loaded event should not be raised synchronously.");
                Assert.IsTrue(ElementLoadState.IsInLiveTree(button), "The element should be in the live tree as soon as the popup is opened.");
                Assert.IsFalse(ElementLoadState.HasRaisedLoaded(button), "The element should not have raised Loaded while the event is pending.");

                await TestUtilities.WaitUntilAsync(() => loaded, "The element should be loaded.");

                Assert.IsTrue(ElementLoadState.IsInLiveTree(button));
                Assert.IsTrue(ElementLoadState.HasRaisedLoaded(button), "The element should have raised Loaded once the event has been raised.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task Parent_IsOnlyReturnedForElementsInLiveTree()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            // The panel is not in the live tree, so its children are not either
            StackPanel panel = new StackPanel();
            Button child = new Button();
            panel.Children.Add(child);

            Assert.IsNull(child.Parent, "The logical parent is not returned for an element that is not in the live tree.");
            Assert.IsNull(VisualTreeHelper.GetParent(child));

            bool unloaded = false;
            child.Loaded += (sender, args) => { };
            child.Unloaded += (sender, args) => unloaded = true;

            Popup popup = TestUtilities.CreatePopup(panel);

            try
            {
                popup.IsOpen = true;

                Assert.AreSame(panel, child.Parent, "The logical parent is returned once the element is in the live tree.");
                Assert.IsNotNull(VisualTreeHelper.GetParent(child));

                popup.IsOpen = false;
                await TestUtilities.WaitUntilAsync(() => unloaded, "The element should be unloaded.");

                Assert.IsNull(child.Parent, "The logical parent is not returned after the element leaves the live tree.");
                Assert.IsNull(VisualTreeHelper.GetParent(child));
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [UITestMethod]
    public void HasRaisedLoaded_ChildOfElementNotInLiveTree_False()
    {
        StackPanel parent = new StackPanel();
        Button child = new Button();
        child.Loaded += (sender, args) => { };
        parent.Children.Add(child);

        Assert.IsFalse(ElementLoadState.HasRaisedLoaded(child));
    }
}
