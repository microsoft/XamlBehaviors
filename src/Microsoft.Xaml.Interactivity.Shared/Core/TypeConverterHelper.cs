// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Globalization;
#if NET8_0_OR_GREATER
using WinRT;
#endif

#if WinUI
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
#else
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Markup;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// Converts values supplied by markup or bindings to the destination type.
/// </summary>
internal static class TypeConverterHelper
{
    private const string ContentControlFormatString = "<ContentControl xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:c='using:{0}'><c:{1}>{2}</c:{1}></ContentControl>";

    /// <summary>
    /// Converts a value to the destination type using XAML syntax.
    /// </summary>
    /// <param name="source">The value to convert.</param>
    /// <param name="destinationType">The type to convert the value to.</param>
    /// <returns>The converted value.</returns>
    /// <exception cref="ArgumentNullException">The destination type is null.</exception>
    public static object? Convert(object source, Type destinationType)
    {
        if (destinationType is null)
        {
            throw new ArgumentNullException(nameof(destinationType));
        }

        if (source.GetType() == destinationType)
        {
            return source;
        }

        // XamlReader can't resolve CLR numeric types. Parse directly into the destination type to preserve precision.
        if (Type.GetTypeCode(destinationType) is >= TypeCode.SByte and <= TypeCode.Decimal)
        {
            // A localized decimal comma would be parsed as a group separator by the invariant parser.
            string number = source is IFormattable formattable
                ? formattable.ToString(null, CultureInfo.InvariantCulture)
                : source.ToString() ?? string.Empty;

            // Unlike Convert.ToDecimal, also accept the exponent notation that markup and float/double values can use.
            return destinationType == typeof(decimal)
                ? decimal.Parse(number, NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture)
                : System.Convert.ChangeType(number, destinationType, CultureInfo.InvariantCulture);
        }

        string value = source.ToString() ?? string.Empty;

        if (destinationType == typeof(string))
        {
            return value;
        }
        else if (destinationType == typeof(bool))
        {
            return bool.Parse(value);
        }

        // Both callers supply closed runtime types with a full name.
        return ConvertFromXaml(value, destinationType.FullName!);
    }

    /// <summary>Uses <see cref="XamlReader"/> to convert a string to a type not handled directly.</summary>
#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(ContentControl))]
#endif
    private static object? ConvertFromXaml(string value, string destinationTypeFullName)
    {
        string scope = TypeConverterHelper.GetScope(destinationTypeFullName);
        string type = TypeConverterHelper.GetType(destinationTypeFullName);
        string contentControlXaml = string.Format(CultureInfo.InvariantCulture, TypeConverterHelper.ContentControlFormatString, scope, type, value);

        if (XamlReader.Load(contentControlXaml) is ContentControl contentControl)
        {
            return contentControl.Content;
        }

        return null;
    }

    private static String GetScope(string name)
    {
        int indexOfLastPeriod = name.LastIndexOf('.');
        if (indexOfLastPeriod != name.Length - 1)
        {
            return name.Substring(0, indexOfLastPeriod);
        }

        return name;
    }

    private static String GetType(string name)
    {
        int indexOfLastPeriod = name.LastIndexOf('.');
        if (indexOfLastPeriod != name.Length - 1)
        {
            return name.Substring(++indexOfLastPeriod);
        }

        return name;
    }
}