// Copyright (c) Microsoft. All rights reserved. 
// Licensed under the MIT license. See LICENSE file in the project root for full license information. 

using System;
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
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Media;
#endif

namespace ManagedUnitTests;

[TestClass]
public class ChangeDependencyPropertyActionTest
{
    [UITestMethod]
    public void Execute_ExplicitTarget_SetsValueOnTarget()
    {
        Border sender = new Border();
        Border target = new Border();
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction
        {
            DependencyProperty = UIElement.OpacityProperty,
            TargetObject = target,
            Value = 0.25
        };

        object result = action.Execute(sender, null);

        Assert.IsTrue((bool)result);
        Assert.AreEqual(0.25, target.Opacity);
        Assert.AreEqual(1.0, sender.Opacity);
    }

    [UITestMethod]
    public void Execute_NoTarget_SetsValueOnSender()
    {
        Border sender = new Border();
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction
        {
            DependencyProperty = UIElement.VisibilityProperty,
            Value = Visibility.Collapsed
        };

        object result = action.Execute(sender, null);

        Assert.IsTrue((bool)result);
        Assert.AreEqual(Visibility.Collapsed, sender.Visibility);
    }

    [UITestMethod]
    public void Execute_TargetExplicitlyNull_ReturnsFalseAndDoesNotUseSender()
    {
        Border sender = new Border();
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction
        {
            DependencyProperty = UIElement.OpacityProperty,
            TargetObject = null,
            Value = 0.25
        };

        object result = action.Execute(sender, null);

        Assert.IsFalse((bool)result);
        Assert.AreEqual(1.0, sender.Opacity);
    }

    [UITestMethod]
    public void Execute_NullDependencyProperty_ReturnsFalse()
    {
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction { Value = 0.25 };

        Assert.IsFalse((bool)action.Execute(new Border(), null));
    }

    [UITestMethod]
    public void Execute_NullSender_ReturnsFalse()
    {
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction { DependencyProperty = UIElement.OpacityProperty, Value = 0.25 };

        Assert.IsFalse((bool)action.Execute(null, null));
    }

    [UITestMethod]
    public void Execute_SenderIsNotADependencyObject_ReturnsFalse()
    {
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction { DependencyProperty = UIElement.OpacityProperty, Value = 0.25 };

        Assert.IsFalse((bool)action.Execute(new object(), null));
    }

    [UITestMethod]
    public void Execute_ReferenceTypeProperty_SetsAndClearsValue()
    {
        Border target = new Border();
        SolidColorBrush brush = new SolidColorBrush();
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction { DependencyProperty = Border.BackgroundProperty, Value = brush };

        Assert.IsTrue((bool)action.Execute(target, null));
        Assert.AreSame(brush, target.Background);

        action.Value = null;

        Assert.IsTrue((bool)action.Execute(target, null));
        Assert.IsNull(target.Background);
    }

    [UITestMethod]
    public void Execute_StringAndObjectProperties_AcceptValues()
    {
        TextBlock textBlock = new TextBlock();
        Border border = new Border();

        Assert.IsTrue((bool)new ChangeDependencyPropertyAction { DependencyProperty = TextBlock.TextProperty, Value = "text" }.Execute(textBlock, null));
        Assert.IsTrue((bool)new ChangeDependencyPropertyAction { DependencyProperty = FrameworkElement.TagProperty, Value = "tag" }.Execute(border, null));

        Assert.AreEqual("text", textBlock.Text);
        Assert.AreEqual("tag", border.Tag);
    }

    [UITestMethod]
    public void Execute_AttachedProperty_SetsValue()
    {
        Border target = new Border();
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction { DependencyProperty = Grid.RowProperty, Value = 3 };

        Assert.IsTrue((bool)action.Execute(target, null));
        Assert.AreEqual(3, Grid.GetRow(target));
    }

    [UITestMethod]
    public void Execute_ValueIsAStringForAnEnumProperty_Throws()
    {
        Border sender = new Border();
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction { DependencyProperty = UIElement.VisibilityProperty, Value = "Collapsed" };

        TestUtilities.AssertThrowsArgumentException(() => action.Execute(sender, null));
        Assert.AreEqual(Visibility.Visible, sender.Visibility);
    }

    [UITestMethod]
    public void Execute_ValueIsAStringForABooleanProperty_Throws()
    {
        // The framework terminates the process for this one
        Border sender = new Border();
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction { DependencyProperty = UIElement.IsHitTestVisibleProperty, Value = "False" };

        TestUtilities.AssertThrowsArgumentException(() => action.Execute(sender, null));
        Assert.IsTrue(sender.IsHitTestVisible);
    }

    [UITestMethod]
    public void Execute_ValueHasAnotherValueType_Throws()
    {
        // The framework silently ignores an int for a double
        Border sender = new Border();
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction { DependencyProperty = UIElement.OpacityProperty, Value = 0 };

        TestUtilities.AssertThrowsArgumentException(() => action.Execute(sender, null));
        Assert.AreEqual(1.0, sender.Opacity);
    }

    [UITestMethod]
    public void Execute_NullValueForAValueTypeProperty_Throws()
    {
        // The framework throws for these, none of them terminates the process
        foreach (DependencyProperty property in new[] { UIElement.OpacityProperty, UIElement.IsHitTestVisibleProperty, UIElement.VisibilityProperty })
        {
            ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction { DependencyProperty = property };

            TestUtilities.AssertThrowsArgumentException(() => action.Execute(new Border(), null));
        }
    }

    [UITestMethod]
    public void Execute_NullableValueTypeProperty_AcceptsNullAndValue()
    {
        CheckBox target = new CheckBox { IsChecked = true };
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction { DependencyProperty = ToggleButton.IsCheckedProperty };

        Assert.IsTrue((bool)action.Execute(target, null));
        Assert.IsNull(target.IsChecked);

        action.Value = true;

        Assert.IsTrue((bool)action.Execute(target, null));
        Assert.AreEqual(true, target.IsChecked);
    }

    [UITestMethod]
    public void Execute_CustomEnumProperty_ValidatesAndSetsValue()
    {
        CustomDependencyObject target = new CustomDependencyObject();
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction { DependencyProperty = CustomDependencyObject.ModeProperty, Value = CustomMode.Second };

        Assert.IsTrue((bool)action.Execute(target, null));
        Assert.AreEqual(CustomMode.Second, target.Mode);

        action.Value = "First";

        TestUtilities.AssertThrowsArgumentException(() => action.Execute(target, null));
        Assert.AreEqual(CustomMode.Second, target.Mode);
    }

    [UITestMethod]
    public void Execute_ObjectPropertyWithAValueTypeDefault_OnlyAcceptsThatTypeOrNull()
    {
        // Known limitation: the type of the property is not available, so the one of its default value is enforced
        CustomDependencyObject target = new CustomDependencyObject();
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction { DependencyProperty = CustomDependencyObject.ObjectProperty, Value = 42 };

        Assert.IsTrue((bool)action.Execute(target, null));
        Assert.AreEqual(42, target.GetValue(CustomDependencyObject.ObjectProperty));

        action.Value = null;

        Assert.IsTrue((bool)action.Execute(target, null));
        Assert.IsNull(target.GetValue(CustomDependencyObject.ObjectProperty));

        action.Value = "text";

        TestUtilities.AssertThrowsArgumentException(() => action.Execute(target, null));
        Assert.IsNull(target.GetValue(CustomDependencyObject.ObjectProperty));
    }

    [UITestMethod]
    public void Execute_ObjectPropertyWithANullDefault_AcceptsAnyValue()
    {
        CustomDependencyObject target = new CustomDependencyObject();
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction { DependencyProperty = CustomDependencyObject.AnyProperty, Value = "text" };

        Assert.IsTrue((bool)action.Execute(target, null));
        Assert.AreEqual("text", target.GetValue(CustomDependencyObject.AnyProperty));

        action.Value = 42;

        Assert.IsTrue((bool)action.Execute(target, null));
        Assert.AreEqual(42, target.GetValue(CustomDependencyObject.AnyProperty));
    }

    [UITestMethod]
#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(ChangeDependencyPropertyAction))]
    [DynamicWindowsRuntimeCast(typeof(Border))]
#endif
    public void Markup_TypedElementValues_AreSetWithXBind()
    {
        ActionMarkupPage page = new ActionMarkupPage();
        Border target = (Border)page.FindName("Target");

        ChangeDependencyPropertyAction visibility = (ChangeDependencyPropertyAction)page.FindName("VisibilityAction");
        ChangeDependencyPropertyAction opacity = (ChangeDependencyPropertyAction)page.FindName("OpacityAction");
        ChangeDependencyPropertyAction isHitTestVisible = (ChangeDependencyPropertyAction)page.FindName("IsHitTestVisibleAction");
        ChangeDependencyPropertyAction padding = (ChangeDependencyPropertyAction)page.FindName("PaddingAction");

        Border sender = new Border();

        Assert.IsTrue((bool)visibility.Execute(sender, null));
        Assert.IsTrue((bool)opacity.Execute(sender, null));
        Assert.IsTrue((bool)isHitTestVisible.Execute(sender, null));
        Assert.IsTrue((bool)padding.Execute(sender, null));

        Assert.AreEqual(Visibility.Collapsed, sender.Visibility);
        Assert.AreEqual(0.25, sender.Opacity);
        Assert.IsFalse(sender.IsHitTestVisible);
        Assert.AreEqual(new Thickness(1, 2, 3, 4), target.Padding, "The TargetObject set in markup should be used.");
        Assert.AreEqual(new Thickness(0), sender.Padding);
    }

    [UITestMethod]
#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(ChangeDependencyPropertyAction))]
#endif
    public void Markup_StringValueForAnEnumProperty_Throws()
    {
        ActionMarkupPage page = new ActionMarkupPage();
        ChangeDependencyPropertyAction action = (ChangeDependencyPropertyAction)page.FindName("StringValueAction");
        Border sender = new Border();

        TestUtilities.AssertThrowsArgumentException(() => action.Execute(sender, null));
        Assert.AreEqual(Visibility.Visible, sender.Visibility);
    }

    [UITestMethod]
    public void DependencyProperty_CanBeBound()
    {
        Border source = new Border { Tag = UIElement.OpacityProperty };
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction { Value = 0.25 };
        BindingOperations.SetBinding(action, ChangeDependencyPropertyAction.DependencyPropertyProperty, new Binding { Source = source, Path = new PropertyPath("Tag") });

        Border target = new Border();

        Assert.AreSame(UIElement.OpacityProperty, action.DependencyProperty);
        Assert.IsTrue((bool)action.Execute(target, null));
        Assert.AreEqual(0.25, target.Opacity);
    }

    [UITestMethod]
    public void DependencyProperty_BoundToAnotherType_ReturnsFalse()
    {
        Border source = new Border { Tag = "Opacity" };
        ChangeDependencyPropertyAction action = new ChangeDependencyPropertyAction { Value = 0.25 };
        BindingOperations.SetBinding(action, ChangeDependencyPropertyAction.DependencyPropertyProperty, new Binding { Source = source, Path = new PropertyPath("Tag") });

        Border target = new Border();

        Assert.IsNull(action.DependencyProperty);
        Assert.IsFalse((bool)action.Execute(target, null));
        Assert.AreEqual(1.0, target.Opacity);
    }

    public enum CustomMode
    {
        First,
        Second
    }

    private sealed class CustomDependencyObject : DependencyObject
    {
        public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(
            "Mode",
            typeof(CustomMode),
            typeof(CustomDependencyObject),
            new PropertyMetadata(CustomMode.First));

        public static readonly DependencyProperty ObjectProperty = DependencyProperty.Register(
            "Object",
            typeof(object),
            typeof(CustomDependencyObject),
            new PropertyMetadata(0));

        public static readonly DependencyProperty AnyProperty = DependencyProperty.Register(
            "Any",
            typeof(object),
            typeof(CustomDependencyObject),
            new PropertyMetadata(null));
        public CustomMode Mode
        {
            get
            {
                return (CustomMode)this.GetValue(CustomDependencyObject.ModeProperty);
            }
        }
    }
}
