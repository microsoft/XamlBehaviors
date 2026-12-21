// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
#if NET8_0_OR_GREATER
using System.Diagnostics.CodeAnalysis;
#endif
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using Microsoft.Xaml.Interactivity;
#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
#endif

namespace ManagedUnitTests;

// These enums are declared in the test assembly and never referenced from XAML, so XamlReader can't resolve them
internal enum TestState
{
    First,
    Second,
    Third
}

[Flags]
internal enum TestPermissions
{
    None = 0,
    Read = 1,
    Write = 2
}

[TestClass]
[SkipOnNativeAot("DataTriggerBehavior is not trim-safe.")]
[OSCondition(OperatingSystems.Windows)]
public class DataTriggerBehaviorTest
{
    [UITestMethod]
    public void EnumBinding_StringValueMatches_ExecutesActions()
    {
        StubAction action = CreateTrigger(out DataTriggerBehavior trigger);

        trigger.Value = "Second";
        trigger.Binding = TestState.Second;

        Assert.AreEqual(1, action.ExecuteCount);
    }

    [UITestMethod]
    public void EnumBinding_StringValueWithDifferentCase_ExecutesActions()
    {
        StubAction action = CreateTrigger(out DataTriggerBehavior trigger);

        trigger.Value = "second";
        trigger.Binding = TestState.Second;

        Assert.AreEqual(1, action.ExecuteCount);
    }

    [UITestMethod]
    public void EnumBinding_StringValueDoesNotMatch_DoesNotExecuteActions()
    {
        StubAction action = CreateTrigger(out DataTriggerBehavior trigger);

        trigger.Value = "First";
        trigger.Binding = TestState.Second;

        Assert.AreEqual(0, action.ExecuteCount);
    }

    [UITestMethod]
    public void EnumBinding_NotEqualStringValueDoesNotMatch_ExecutesActions()
    {
        StubAction action = CreateTrigger(out DataTriggerBehavior trigger);

        trigger.Value = "First";
        trigger.Binding = TestState.Second;
        trigger.ComparisonCondition = ComparisonConditionType.NotEqual;

        Assert.AreEqual(1, action.ExecuteCount);
    }

    [UITestMethod]
    public void EnumBinding_NumericStringValueMatches_ExecutesActions()
    {
        StubAction action = CreateTrigger(out DataTriggerBehavior trigger);

        trigger.Value = "1";
        trigger.Binding = TestState.Second;

        Assert.AreEqual(1, action.ExecuteCount);
    }

    [UITestMethod]
    public void EnumBinding_IntegerValueMatches_ExecutesActions()
    {
        StubAction action = CreateTrigger(out DataTriggerBehavior trigger);

        // An enum value declared in XAML arrives as its underlying integer
        trigger.Value = 1;
        trigger.Binding = TestState.Second;

        Assert.AreEqual(1, action.ExecuteCount);
    }

    [UITestMethod]
    public void EnumBinding_EnumValueMatches_ExecutesActions()
    {
        StubAction action = CreateTrigger(out DataTriggerBehavior trigger);

        trigger.Value = TestState.Third;
        trigger.Binding = TestState.Third;

        Assert.AreEqual(1, action.ExecuteCount);
    }

    [UITestMethod]
    public void EnumBinding_EnumValueDoesNotMatch_DoesNotExecuteActions()
    {
        StubAction action = CreateTrigger(out DataTriggerBehavior trigger);

        trigger.Value = TestState.First;
        trigger.Binding = TestState.Third;

        Assert.AreEqual(0, action.ExecuteCount);
    }

    [UITestMethod]
    public void EnumBinding_GreaterThanStringValue_ComparesByUnderlyingValue()
    {
        StubAction action = CreateTrigger(out DataTriggerBehavior trigger);

        trigger.Value = "First";
        trigger.Binding = TestState.Second;
        trigger.ComparisonCondition = ComparisonConditionType.GreaterThan;

        Assert.AreEqual(1, action.ExecuteCount);
    }

    [UITestMethod]
    public void EnumBinding_FlagsStringValueMatches_ExecutesActions()
    {
        StubAction action = CreateTrigger(out DataTriggerBehavior trigger);

        trigger.Value = "Read, Write";
        trigger.Binding = TestPermissions.Read | TestPermissions.Write;

        Assert.AreEqual(1, action.ExecuteCount);
    }

    [UITestMethod]
    public void EnumBinding_InvalidStringValue_Throws()
    {
        StubAction action = CreateTrigger(out DataTriggerBehavior trigger);

        trigger.Value = "NotAMember";

        _ = Assert.Throws<ArgumentException>(() => trigger.Binding = TestState.Second);
        Assert.AreEqual(0, action.ExecuteCount);
    }

    [UITestMethod]
    public void FrameworkEnumBinding_StringValueMatches_ExecutesActions()
    {
        StubAction action = CreateTrigger(out DataTriggerBehavior trigger);

        trigger.Value = "Collapsed";
        trigger.Binding = Visibility.Collapsed;

        Assert.AreEqual(1, action.ExecuteCount);
    }

    [UITestMethod]
    public void FrameworkEnumBinding_StringValueWithDifferentCase_ExecutesActions()
    {
        StubAction action = CreateTrigger(out DataTriggerBehavior trigger);

        // XamlReader accepts this, so it has to keep working
        trigger.Value = "collapsed";
        trigger.Binding = Visibility.Collapsed;

        Assert.AreEqual(1, action.ExecuteCount);
    }

    [UITestMethod]
    public void IntBinding_StringValueMatches_ExecutesActions()
    {
        StubAction action = CreateTrigger(out DataTriggerBehavior trigger);

        trigger.Value = "42";
        trigger.Binding = 42;

        Assert.AreEqual(1, action.ExecuteCount);
    }

    [UITestMethod]
    public void NumericBinding_GreaterThanStringValue_ExecutesActions()
    {
        object[] zeroes = [(sbyte)0, (short)0, 0, 0L, 0f, 0d, 0m];

        foreach (object zero in zeroes)
        {
            StubAction action = CreateTrigger(out DataTriggerBehavior trigger);

            trigger.Value = "-1";
            trigger.Binding = zero;
            Assert.AreEqual(0, action.ExecuteCount);

            trigger.ComparisonCondition = ComparisonConditionType.GreaterThan;

            Assert.AreEqual(1, action.ExecuteCount, $"Expected {zero.GetType().Name} zero to be greater than -1.");
        }
    }

    [UITestMethod]
    public void StringBinding_StringValueMatches_ExecutesActions()
    {
        StubAction action = CreateTrigger(out DataTriggerBehavior trigger);

        trigger.Value = "text";
        trigger.Binding = "text";

        Assert.AreEqual(1, action.ExecuteCount);
    }

#if NET8_0_OR_GREATER
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "The tests that use this are not run on Native AOT.")]
#endif
    private static StubAction CreateTrigger(out DataTriggerBehavior trigger)
    {
        StubAction action = new();
        trigger = new DataTriggerBehavior();
        trigger.Actions.Add(action);
        Interaction.GetBehaviors(new Border()).Add(trigger);
        return action;
    }
}