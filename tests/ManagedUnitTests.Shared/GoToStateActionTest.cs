// Copyright (c) Microsoft. All rights reserved. 
// Licensed under the MIT license. See LICENSE file in the project root for full license information. 

using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using Microsoft.Xaml.Interactivity;
#if NET8_0_OR_GREATER
using WinRT;
#endif
#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Markup;
#endif

namespace ManagedUnitTests;

[TestClass]
public class GoToStateActionTest
{
    private const string StateName = "TestState";

    [UITestMethod]
    public void Execute_ElementInControlNotInLiveTree_False()
    {
        Grid content = CreateStatefulContent(out _);
        GoToStateAction action = new GoToStateAction { StateName = StateName, UseTransitions = false };

        Assert.IsFalse((bool)action.Execute(content, null), "The element is not in the live tree, so the state can't be changed.");
        Assert.IsNull(VisualStateManager.GetVisualStateGroups(content)[0].CurrentState, "The state should not have been set.");
    }

    [TestMethod]
    public Task Execute_ElementInLiveTree_TrueAndStateChanged()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Grid content = CreateStatefulContent(out UserControl control);
            bool loaded = false;
            control.Loaded += (sender, args) => loaded = true;
            GoToStateAction action = new GoToStateAction { StateName = StateName, UseTransitions = false };

            Popup popup = TestUtilities.CreatePopup(control);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => loaded, "The element should be loaded.");

                Assert.IsTrue((bool)action.Execute(content, null), "The element is in the live tree, so the state should be changed.");
                Assert.AreEqual(StateName, VisualStateManager.GetVisualStateGroups(content)[0].CurrentState?.Name);
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task Execute_LoadedEventPending_TrueAndStateChanged()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Grid content = CreateStatefulContent(out UserControl control);
            bool loaded = false;
            control.Loaded += (sender, args) => loaded = true;
            GoToStateAction action = new GoToStateAction { StateName = StateName, UseTransitions = false };

            Popup popup = TestUtilities.CreatePopup(control);

            try
            {
                popup.IsOpen = true;

                Assert.IsFalse(loaded, "The Loaded event should not be raised synchronously.");
                Assert.IsTrue((bool)action.Execute(content, null), "The element is in the live tree, even if it has not raised Loaded yet.");
                Assert.AreEqual(StateName, VisualStateManager.GetVisualStateGroups(content)[0].CurrentState?.Name);

                await TestUtilities.WaitUntilAsync(() => loaded, "The element should be loaded.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    [TestMethod]
    public Task Execute_ElementRemovedFromLiveTree_False()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Grid content = CreateStatefulContent(out UserControl control);
            bool loaded = false;
            bool unloaded = false;
            control.Loaded += (sender, args) => loaded = true;
            control.Unloaded += (sender, args) => unloaded = true;
            GoToStateAction action = new GoToStateAction { StateName = StateName, UseTransitions = false };

            Popup popup = TestUtilities.CreatePopup(control);

            try
            {
                popup.IsOpen = true;
                await TestUtilities.WaitUntilAsync(() => loaded, "The element should be loaded.");

                popup.IsOpen = false;
                await TestUtilities.WaitUntilAsync(() => unloaded, "The element should be unloaded.");

                Assert.IsFalse((bool)action.Execute(content, null), "The element is not in the live tree anymore.");
            }
            finally
            {
                popup.IsOpen = false;
            }
        });
    }

    /// <summary>
    /// Creates a <see cref="UserControl"/> whose content defines a visual state, which is the element that the action gets a sender for.
    /// </summary>
#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(Grid))]
#endif
    private static Grid CreateStatefulContent(out UserControl control)
    {
        // The names of the groups and states can only be set in markup
        Grid content = (Grid)XamlReader.Load(
            "<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>" +
            "<VisualStateManager.VisualStateGroups>" +
            "<VisualStateGroup x:Name='TestGroup' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>" +
            "<VisualState x:Name='" + StateName + "' />" +
            "</VisualStateGroup>" +
            "</VisualStateManager.VisualStateGroups>" +
            "</Grid>");

        control = new UserControl { Content = content };

        return content;
    }
}
