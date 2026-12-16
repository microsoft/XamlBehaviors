// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Diagnostics.CodeAnalysis;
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
/// A helper class that enables converting values specified in markup (strings) to their object representation.
/// </summary>
internal static class TypeConverterHelper
{
    private const string ContentControlFormatString = "<ContentControl xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:c='using:{0}'><c:{1}>{2}</c:{1}></ContentControl>";

    /// <summary>
    /// Converts string representation of a value to its object representation.
    /// </summary>
    /// <param name="value">The value to convert.</param>
    /// <param name="destinationTypeFullName">The full name of the destination type.</param>
    /// <returns>Object representation of the string value.</returns>
    /// <exception cref="ArgumentNullException">destinationTypeFullName cannot be null.</exception>
#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(ContentControl))]
#endif
    public static Object? Convert(string value, [NotNull] string? destinationTypeFullName)
    {
        // A pattern is used and not string.IsNullOrEmpty, as the legacy BCL has no annotations that make it narrow the name
        if (destinationTypeFullName is null or "")
        {
            throw new ArgumentNullException(nameof(destinationTypeFullName));
        }

        string scope = TypeConverterHelper.GetScope(destinationTypeFullName);

        // Value types in the "System" namespace must be special cased due to a bug in the xaml compiler
        if (string.Equals(scope, "System", StringComparison.Ordinal))
        {
            if (string.Equals(destinationTypeFullName, typeof(string).FullName, StringComparison.Ordinal))
            {
                return value;
            }
            else if (string.Equals(destinationTypeFullName, typeof(bool).FullName, StringComparison.Ordinal))
            {
                return bool.Parse(value);
            }
            else if (string.Equals(destinationTypeFullName, typeof(int).FullName, StringComparison.Ordinal))
            {
                return int.Parse(value, CultureInfo.InvariantCulture);
            }
            else if (string.Equals(destinationTypeFullName, typeof(double).FullName, StringComparison.Ordinal))
            {
                return double.Parse(value, CultureInfo.InvariantCulture);
            }
        }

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