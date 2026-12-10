// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Globalization;
#if NET8_0_OR_GREATER
using WinRT;
#endif

#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Markup;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// An action that will change a specified dependency property of a <see cref="DependencyObject"/> to a specified value when invoked.
/// </summary>
/// <remarks>
/// <para>
/// Unlike <see cref="ChangePropertyAction"/>, this action does not use reflection, so it is safe with trimming and Native AOT.
/// The framework does not expose the type of a dependency property, so <see cref="Value"/> is not converted and must already have the
/// type that the property expects, or <see cref="Execute"/> throws an <see cref="ArgumentException"/> for a value type. In markup, use the
/// typed element syntax for non-reference types, for example <c>&lt;Visibility&gt;Collapsed&lt;/Visibility&gt;</c> or
/// <c>&lt;x:Double&gt;0.5&lt;/x:Double&gt;</c>, as <c>Value="Collapsed"</c> is a <see langword="string"/>.
/// </para>
/// <para>
/// As the type of the property is not available, the type of its default value is used to validate the <see cref="Value"/>. A property of
/// type <see cref="object"/> whose default value is a value type (for example <c>new PropertyMetadata(0)</c>) therefore only accepts values of
/// that type or <see langword="null"/>. Register such a property with a <see langword="null"/> default to allow any value.
/// </para>
/// <para>
/// In XAML, <c>DependencyProperty</c> can be set with <c>{x:Bind}</c> to the static field, for example
/// <c>DependencyProperty="{x:Bind ui:UIElement.OpacityProperty}"</c>. <see cref="Execute"/> returns <see langword="false"/> until it is assigned.
/// </para>
/// <para>
/// The property must exist on the target, or the framework fails with a non-recoverable error. Set <see cref="TargetObject"/> when the sender
/// is not an object that owns the property.
/// </para>
/// </remarks>
[ContentProperty(Name = "Value")]
public sealed class ChangeDependencyPropertyAction : DependencyObject, IAction
{
    /// <summary>
    /// Identifies the <seealso cref="DependencyProperty"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty DependencyPropertyProperty = DependencyProperty.Register(
        "DependencyProperty",
        typeof(object),
        typeof(ChangeDependencyPropertyAction),
        null);

    /// <summary>
    /// Identifies the <seealso cref="Value"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        "Value",
        typeof(object),
        typeof(ChangeDependencyPropertyAction),
        null);

    /// <summary>
    /// Identifies the <seealso cref="TargetObject"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty TargetObjectProperty = DependencyProperty.Register(
        "TargetObject",
        typeof(DependencyObject),
        typeof(ChangeDependencyPropertyAction),
        null);

    /// <summary>
    /// Gets or sets the dependency property to change. This is a dependency property.
    /// </summary>
    /// <remarks>
    /// <see cref="Execute"/> returns <see langword="false"/> if this is not set, or if a binding supplies something that is not a <see cref="DependencyProperty"/>.
    /// </remarks>
    public DependencyProperty DependencyProperty
    {
#if NET8_0_OR_GREATER
        [DynamicWindowsRuntimeCast(typeof(DependencyProperty))]
#endif
        get
        {
            return this.GetValue(ChangeDependencyPropertyAction.DependencyPropertyProperty) as DependencyProperty;
        }
        set
        {
            this.SetValue(ChangeDependencyPropertyAction.DependencyPropertyProperty, value);
        }
    }

    /// <summary>
    /// Gets or sets the value to set. It is not converted. This is a dependency property.
    /// </summary>
    public object Value
    {
        get
        {
            return this.GetValue(ChangeDependencyPropertyAction.ValueProperty);
        }
        set
        {
            this.SetValue(ChangeDependencyPropertyAction.ValueProperty, value);
        }
    }

    /// <summary>
    /// Gets or sets the object whose property will be changed. This is a dependency property.
    /// </summary>
    /// <remarks>
    /// If <seealso cref="TargetObject"/> is not set, the sender of <seealso cref="Execute"/> will be used.
    /// </remarks>
    public DependencyObject TargetObject
    {
#if NET8_0_OR_GREATER
        [DynamicWindowsRuntimeCast(typeof(DependencyObject))]
#endif
        get
        {
            return (DependencyObject)this.GetValue(ChangeDependencyPropertyAction.TargetObjectProperty);
        }
        set
        {
            this.SetValue(ChangeDependencyPropertyAction.TargetObjectProperty, value);
        }
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentException">
    /// The property has a default value of a value type and <see cref="Value"/> is a non-null value of another type.
    /// </exception>
#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(DependencyObject))]
#endif
    public object Execute(object sender, object parameter)
    {
        DependencyObject targetObject;

        // An explicitly set TargetObject wins, even when null (so a failed binding doesn't fall back to the sender)
        if (this.ReadLocalValue(ChangeDependencyPropertyAction.TargetObjectProperty) != DependencyProperty.UnsetValue)
        {
            targetObject = this.TargetObject;
        }
        else
        {
            targetObject = sender as DependencyObject;
        }

        DependencyProperty property = this.DependencyProperty;
        if (targetObject == null || property == null)
        {
            return false;
        }

        // Reject values the framework would silently ignore or crash on
        object value = this.Value;
        ChangeDependencyPropertyAction.ValidateValue(targetObject, property, value);

        targetObject.SetValue(property, value);
        return true;
    }

    /// <summary>
    /// Ensures that a value is not of another type than the property, when it is a value type.
    /// </summary>
    /// <remarks>
    /// The framework doesn't validate the value: depending on the property, it either ignores a value of another type (a string for a
    /// <see cref="Visibility"/> or an <see cref="int"/> for a <see cref="double"/>), or terminates the process (a string for a
    /// <see cref="bool"/>). The type of the property is not available, but the one of its default value is, so a property of type
    /// <see cref="object"/> with a default value of a value type is validated against that type too. A <see langword="null"/>
    /// value is not validated, as it can be valid for a nullable property that has a default value of a non-null type (like
    /// <c>CheckBox.IsChecked</c>).
    /// </remarks>
    private static void ValidateValue(DependencyObject targetObject, DependencyProperty property, object value)
    {
        // The property type isn't exposed, so the type of its default value is used instead
        object defaultValue = property.GetMetadata(targetObject.GetType())?.DefaultValue;
        if (defaultValue == null)
        {
            return;
        }

        // Only value types are checked: reference types accept the values they accept in code, and null is left to the framework
        Type expectedType = defaultValue.GetType();
        if (value != null && expectedType.IsValueType && value.GetType() != expectedType)
        {
            throw new ArgumentException(string.Format(
                CultureInfo.CurrentCulture,
                ResourceHelper.ChangeDependencyPropertyActionCannotSetValueExceptionMessage,
                value.GetType().Name,
                expectedType.Name));
        }
    }
}
