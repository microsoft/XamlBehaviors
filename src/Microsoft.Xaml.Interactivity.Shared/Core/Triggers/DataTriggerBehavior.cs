// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
#if NET8_0_OR_GREATER
using System.Diagnostics.CodeAnalysis;
#endif
using System.Globalization;

#if WinUI
using Microsoft.UI.Xaml;
#else
using Windows.UI.Xaml;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A behavior that performs actions when the bound data meets a specified condition.
/// </summary>
#if NET8_0_OR_GREATER
[RequiresUnreferencedCode("This behavior is not trim-safe.")]
#endif
public sealed class DataTriggerBehavior : Trigger
{
    /// <summary>
    /// Identifies the <seealso cref="Binding"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty BindingProperty = DependencyProperty.Register(
        "Binding",
        typeof(object),
        typeof(DataTriggerBehavior),
        new PropertyMetadata(null, new PropertyChangedCallback(DataTriggerBehavior.OnValueChanged)));

    /// <summary>
    /// Identifies the <seealso cref="ComparisonCondition"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ComparisonConditionProperty = DependencyProperty.Register(
        "ComparisonCondition",
        typeof(ComparisonConditionType),
        typeof(DataTriggerBehavior),
        new PropertyMetadata(ComparisonConditionType.Equal,
            new PropertyChangedCallback(DataTriggerBehavior.OnValueChanged)));

    /// <summary>
    /// Identifies the <seealso cref="Value"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        "Value",
        typeof(object),
        typeof(DataTriggerBehavior),
        new PropertyMetadata(null, new PropertyChangedCallback(DataTriggerBehavior.OnValueChanged)));

    /// <summary>
    /// Gets or sets the bound object that the <see cref="DataTriggerBehavior"/> will listen to. This is a dependency property.
    /// </summary>
    public object? Binding
    {
        get => GetValue(DataTriggerBehavior.BindingProperty);
        set => SetValue(DataTriggerBehavior.BindingProperty, value);
    }

    /// <summary>
    /// Gets or sets the type of comparison to be performed between <see cref="DataTriggerBehavior.Binding"/> and <see cref="DataTriggerBehavior.Value"/>. This is a dependency property.
    /// </summary>
    public ComparisonConditionType ComparisonCondition
    {
        get => (ComparisonConditionType)GetValue(DataTriggerBehavior.ComparisonConditionProperty);
        set => SetValue(DataTriggerBehavior.ComparisonConditionProperty, value);
    }

    /// <summary>
    /// Gets or sets the value to be compared with the value of <see cref="DataTriggerBehavior.Binding"/>. This is a dependency property.
    /// </summary>
    /// <remarks>
    /// The condition is only evaluated when a property of this behavior changes. A binding that initially resolves to <see langword="null"/>
    /// doesn't change <see cref="DataTriggerBehavior.Binding"/>, so <c>Value="{x:Null}"</c> doesn't match until the bound value changes to
    /// <see langword="null"/> from another value. To also match the initial value, bind to a <see cref="bool"/> property that indicates
    /// whether the value is <see langword="null"/> (and raises change notifications), and compare it with <c>Value="True"</c>.
    /// </remarks>
    public object? Value
    {
        get => GetValue(DataTriggerBehavior.ValueProperty);
        set => SetValue(DataTriggerBehavior.ValueProperty, value);
    }

    private static bool Compare(object? leftOperand, ComparisonConditionType operatorType, object? rightOperand)
    {
        if (leftOperand != null && rightOperand != null)
        {
            Type leftType = leftOperand.GetType();

            if (leftType.IsEnum)
            {
                // XamlReader may not resolve enums declared in the app, so parse the value here. It is already an enum when it comes from x:Bind
                if (rightOperand.GetType() != leftType)
                {
                    rightOperand = Enum.Parse(leftType, rightOperand.ToString() ?? string.Empty, true);
                }
            }
            else
            {
                rightOperand = TypeConverterHelper.Convert(rightOperand, leftType);
            }
        }

        IComparable? leftComparableOperand = leftOperand as IComparable;
        IComparable? rightComparableOperand = rightOperand as IComparable;
        if ((leftComparableOperand != null) && (rightComparableOperand != null))
        {
            return DataTriggerBehavior.EvaluateComparable(leftComparableOperand, operatorType, rightComparableOperand);
        }

        switch (operatorType)
        {
            case ComparisonConditionType.Equal:
                return object.Equals(leftOperand, rightOperand);

            case ComparisonConditionType.NotEqual:
                return !object.Equals(leftOperand, rightOperand);

            case ComparisonConditionType.LessThan:
            case ComparisonConditionType.LessThanOrEqual:
            case ComparisonConditionType.GreaterThan:
            case ComparisonConditionType.GreaterThanOrEqual:
                {
                    if (leftComparableOperand == null && rightComparableOperand == null)
                    {
                        throw new ArgumentException(string.Format(
                            CultureInfo.CurrentCulture,
                            ResourceHelper.InvalidOperands,
                            leftOperand != null ? leftOperand.GetType().Name : "null",
                            rightOperand != null ? rightOperand.GetType().Name : "null",
                            operatorType.ToString()));
                    }
                    else if (leftComparableOperand == null)
                    {
                        throw new ArgumentException(string.Format(
                            CultureInfo.CurrentCulture,
                            ResourceHelper.InvalidLeftOperand,
                            leftOperand != null ? leftOperand.GetType().Name : "null",
                            operatorType.ToString()));
                    }
                    else
                    {
                        throw new ArgumentException(string.Format(
                            CultureInfo.CurrentCulture,
                            ResourceHelper.InvalidRightOperand,
                            rightOperand != null ? rightOperand.GetType().Name : "null",
                            operatorType.ToString()));
                    }
                }

            default:
                return false;
        }
    }

    /// <summary>
    /// Evaluates both operands that implement the IComparable interface.
    /// </summary>
    private static bool EvaluateComparable(IComparable leftOperand, ComparisonConditionType operatorType, IComparable rightOperand)
    {
        object? convertedOperand = null;
        try
        {
            convertedOperand = Convert.ChangeType(rightOperand, leftOperand.GetType(), CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            // FormatException: Convert.ChangeType("hello", typeof(double), ...);
        }
        catch (InvalidCastException)
        {
            // InvalidCastException: Convert.ChangeType(4.0d, typeof(Rectangle), ...);
        }

        if (convertedOperand == null)
        {
            return operatorType == ComparisonConditionType.NotEqual;
        }

        int comparison = leftOperand.CompareTo((IComparable)convertedOperand);
        return operatorType switch
        {
            ComparisonConditionType.Equal => comparison == 0,
            ComparisonConditionType.NotEqual => comparison != 0,
            ComparisonConditionType.LessThan => comparison < 0,
            ComparisonConditionType.LessThanOrEqual => comparison <= 0,
            ComparisonConditionType.GreaterThan => comparison > 0,
            ComparisonConditionType.GreaterThanOrEqual => comparison >= 0,
            _ => false,
        };
    }

    private static void OnValueChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
    {
        DataTriggerBehavior dataTriggerBehavior = (DataTriggerBehavior)dependencyObject;
        if (dataTriggerBehavior.AssociatedObject == null)
        {
            return;
        }

        DataBindingHelper.RefreshDataBindingsOnActions(dataTriggerBehavior.Actions);

        // Some value has changed--either the binding value, reference value, or the comparison condition. Re-evaluate the equation.
        if (DataTriggerBehavior.Compare(dataTriggerBehavior.Binding, dataTriggerBehavior.ComparisonCondition, dataTriggerBehavior.Value))
        {
            _ = Interaction.ExecuteActions(dataTriggerBehavior.AssociatedObject, dataTriggerBehavior.Actions, args);
        }
    }
}