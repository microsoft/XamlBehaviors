// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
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
/// An action that will change a specified property to a specified value when invoked.
/// </summary>
#if NET8_0_OR_GREATER
[RequiresUnreferencedCode("This action is not trim-safe, as it uses reflection to set the property. Use ChangeDependencyPropertyAction for dependency properties, or write your own purpose-specific action.")]
#endif
[ContentProperty(Name = "Value")]
public sealed class ChangePropertyAction : DependencyObject, IAction
{
    /// <summary>
    /// Identifies the <seealso cref="PropertyName"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty PropertyNameProperty = DependencyProperty.Register(
        "PropertyName",
        typeof(PropertyPath),
        typeof(ChangePropertyAction),
        new PropertyMetadata(null));

    /// <summary>
    /// Identifies the <seealso cref="TargetObject"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty TargetObjectProperty = DependencyProperty.Register(
        "TargetObject",
        typeof(object),
        typeof(ChangePropertyAction),
        new PropertyMetadata(null));

    /// <summary>
    /// Identifies the <seealso cref="Value"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        "Value",
        typeof(object),
        typeof(ChangePropertyAction),
        new PropertyMetadata(null));

    /// <summary>
    /// Gets or sets the name of the property to change. This is a dependency property.
    /// </summary>
    public PropertyPath? PropertyName
    {
#if NET8_0_OR_GREATER
        [DynamicWindowsRuntimeCast(typeof(PropertyPath))]
#endif
        get => (PropertyPath?)GetValue(ChangePropertyAction.PropertyNameProperty);
        set => SetValue(ChangePropertyAction.PropertyNameProperty, value);
    }

    /// <summary>
    /// Gets or sets the value to set. This is a dependency property.
    /// </summary>
    [SuppressMessage("Microsoft.Naming", "CA1721:PropertyNamesShouldNotMatchGetMethods")]
    public object? Value
    {
        get => GetValue(ChangePropertyAction.ValueProperty);
        set => SetValue(ChangePropertyAction.ValueProperty, value);
    }

    /// <summary>
    /// Gets or sets the object whose property will be changed.
    /// If <seealso cref="TargetObject"/> is not set or cannot be resolved, the sender of <seealso cref="Execute"/> will be used. This is a dependency property.
    /// </summary>
    public object? TargetObject
    {
        get => GetValue(ChangePropertyAction.TargetObjectProperty);
        set => SetValue(ChangePropertyAction.TargetObjectProperty, value);
    }

    /// <summary>
    /// Executes the action.
    /// </summary>
    /// <param name="sender">The <see cref="object"/> that is passed to the action by the behavior. Generally this is <seealso cref="Microsoft.Xaml.Interactivity.IBehavior.AssociatedObject"/> or a target object. It can be <see langword="null"/>.</param>
    /// <param name="parameter">The value of this parameter is determined by the caller. It can be <see langword="null"/>.</param>
    /// <returns>True if updating the property value succeeds; else false.</returns>
    public object Execute(object? sender, object? parameter)
    {
        object? targetObject;
        if (ReadLocalValue(ChangePropertyAction.TargetObjectProperty) != DependencyProperty.UnsetValue)
        {
            targetObject = TargetObject;
        }
        else
        {
            targetObject = sender;
        }

        PropertyPath? propertyName = PropertyName;

        if (targetObject == null || propertyName == null)
        {
            return false;
        }

        UpdatePropertyValue(targetObject, propertyName);
        return true;
    }

    private void UpdatePropertyValue(object targetObject, PropertyPath propertyName)
    {
        Type targetType = targetObject.GetType();
        PropertyInfo? propertyInfo = targetType.GetRuntimeProperty(propertyName.Path);
        ValidateProperty(targetType.Name, propertyInfo);

        Exception? innerException = null;
        try
        {
            object? result = null;
            Type propertyType = propertyInfo.PropertyType;
            TypeInfo propertyTypeInfo = propertyType.GetTypeInfo();
            if (Value == null)
            {
                // The result can be null if the type is generic (nullable), or the default value of the type in question
                result = propertyTypeInfo.IsValueType ? Activator.CreateInstance(propertyType) : null;
            }
            else if (propertyTypeInfo.IsAssignableFrom(Value.GetType().GetTypeInfo()))
            {
                result = Value;
            }
            else
            {
                // ToString is not supposed to return null for a non-null value
                string valueAsString = Value.ToString() ?? string.Empty;
                result = propertyTypeInfo.IsEnum ? Enum.Parse(propertyType, valueAsString, false) :
                    TypeConverterHelper.Convert(valueAsString, propertyType.FullName);
            }

            propertyInfo.SetValue(targetObject, result, []);
        }
        catch (FormatException e)
        {
            innerException = e;
        }
        catch (ArgumentException e)
        {
            innerException = e;
        }

        if (innerException != null)
        {
            throw new ArgumentException(string.Format(
                CultureInfo.CurrentCulture,
                ResourceHelper.ChangePropertyActionCannotSetValueExceptionMessage,
                Value != null ? Value.GetType().Name : "null",
                PropertyName,
                propertyInfo.PropertyType.Name),
                innerException);
        }
    }

    /// <summary>
    /// Ensures the property is not null and can be written to.
    /// </summary>
    private void ValidateProperty(string targetTypeName, [NotNull] PropertyInfo? propertyInfo)
    {
        if (propertyInfo == null)
        {
            throw new ArgumentException(string.Format(
                CultureInfo.CurrentCulture,
                ResourceHelper.ChangePropertyActionCannotFindPropertyNameExceptionMessage,
                PropertyName,
                targetTypeName));
        }
        else if (!propertyInfo.CanWrite)
        {
            throw new ArgumentException(string.Format(
                CultureInfo.CurrentCulture,
                ResourceHelper.ChangePropertyActionPropertyIsReadOnlyExceptionMessage,
                PropertyName,
                targetTypeName));
        }
    }
}