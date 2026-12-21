// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
#if NET8_0_OR_GREATER
using System.Diagnostics.CodeAnalysis;
#endif
using System.Globalization;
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

[TestClass]
[SkipOnNativeAot("DataTriggerBehavior and ChangePropertyAction are not trim-safe.")]
[OSCondition(OperatingSystems.Windows)]
public class TypeConverterHelperTest
{
    [TestMethod]
    public void Convert_MatchingType_ReturnsOriginalBoxedValue()
    {
        object boolean = true;
        object integer = 42;

        Assert.AreSame(boolean, TypeConverterHelper.Convert(boolean, typeof(bool)));
        Assert.AreSame(integer, TypeConverterHelper.Convert(integer, typeof(int)));
    }

    [UITestMethod]
    public void Convert_NumericMarkup_PreservesPrecisionInCommaDecimalCulture()
    {
        WithCommaDecimalCulture(() =>
        {
            Assert.AreEqual(1.5f, TypeConverterHelper.Convert("1.5", typeof(float)));
            Assert.AreEqual(1234567890123456.78m, TypeConverterHelper.Convert("1234567890123456.78", typeof(decimal)));
            Assert.AreEqual(long.MaxValue, TypeConverterHelper.Convert("9223372036854775807", typeof(long)));
            Assert.AreEqual(ulong.MaxValue, TypeConverterHelper.Convert("18446744073709551615", typeof(ulong)));
        });
    }

    [TestMethod]
    public void Convert_ExponentNotation_ParsesDecimal()
    {
        WithCommaDecimalCulture(() =>
        {
            Assert.AreEqual(1000m, TypeConverterHelper.Convert("1e3", typeof(decimal)));
            Assert.AreEqual(0.0000000001m, TypeConverterHelper.Convert(1e-10, typeof(decimal)));
            Assert.AreEqual(0.00001m, TypeConverterHelper.Convert(1e-5f, typeof(decimal)));
        });
    }

    [UITestMethod]
#if NET8_0_OR_GREATER
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "This test is not run on Native AOT.")]
#endif
    public void DataTriggerBehavior_CommaDecimalCulture_MatchesDoubleAndMarkupValues()
    {
        WithCommaDecimalCulture(() =>
        {
            StubAction action = new();
            DataTriggerBehavior trigger = new() { Binding = 1.5 };
            trigger.Actions.Add(action);
            Interaction.GetBehaviors(new Border()).Add(trigger);

            trigger.Value = "1.5";
            Assert.AreEqual(1, action.ExecuteCount);

            trigger.Value = 1.5;
            Assert.AreEqual(2, action.ExecuteCount);
        });
    }

    [UITestMethod]
#if NET8_0_OR_GREATER
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "This test is not run on Native AOT.")]
#endif
    public void ChangePropertyAction_CommaDecimalCulture_ConvertsSingleToDouble()
    {
        WithCommaDecimalCulture(() =>
        {
            Border target = new();
            ChangePropertyAction action = new() { PropertyName = new PropertyPath(nameof(Border.Width)), Value = 1.5f };

            _ = action.Execute(target, null);

            Assert.AreEqual(1.5, target.Width);
        });
    }

    [UITestMethod]
#if NET8_0_OR_GREATER
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "This test is not run on Native AOT.")]
#endif
    public void ChangePropertyAction_OutOfRangeValue_ThrowsArgumentException()
    {
        TextBox target = new();
        ChangePropertyAction action = new() { PropertyName = new PropertyPath(nameof(TextBox.MaxLength)), Value = "3000000000" };

        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(() => action.Execute(target, null));

        _ = Assert.IsInstanceOfType<OverflowException>(exception.InnerException);
    }

    private static void WithCommaDecimalCulture(Action test)
    {
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE", false);
            test();
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }
}