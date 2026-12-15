// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

#if WinUI
using Microsoft.Windows.ApplicationModel.Resources;
#else
using Windows.ApplicationModel.Resources;
#endif

namespace Microsoft.Xaml.Interactivity;

internal static class ResourceHelper
{
#if NET8_0_OR_GREATER && !MODERN_WINDOWS_UWP
    private static readonly ResourceLoader strings = new(ResourceLoader.GetDefaultResourceFilePath(), "Microsoft.Xaml.Interactivity/Strings");
#endif

    public static string GetString(string resourceName)
    {
#if !NET8_0_OR_GREATER || MODERN_WINDOWS_UWP
        ResourceLoader strings = ResourceLoader.GetForCurrentView("Microsoft.Xaml.Interactivity/Strings");
#endif
        return strings.GetString(resourceName);
    }

    public static string CallMethodActionValidMethodNotFoundExceptionMessage => ResourceHelper.GetString("CallMethodActionValidMethodNotFoundExceptionMessage");

    public static string ChangeDependencyPropertyActionCannotSetValueExceptionMessage => ResourceHelper.GetString("ChangeDependencyPropertyActionCannotSetValueExceptionMessage");

    public static string ChangePropertyActionCannotFindPropertyNameExceptionMessage => ResourceHelper.GetString("ChangePropertyActionCannotFindPropertyNameExceptionMessage");

    public static string ChangePropertyActionCannotSetValueExceptionMessage => ResourceHelper.GetString("ChangePropertyActionCannotSetValueExceptionMessage");

    public static string ChangePropertyActionPropertyIsReadOnlyExceptionMessage => ResourceHelper.GetString("ChangePropertyActionPropertyIsReadOnlyExceptionMessage");

    public static string GoToStateActionTargetHasNoStateGroups => ResourceHelper.GetString("GoToStateActionTargetHasNoStateGroups");

    public static string CannotAttachBehaviorMultipleTimesExceptionMessage => ResourceHelper.GetString("CannotAttachBehaviorMultipleTimesExceptionMessage");

    public static string CannotFindEventNameExceptionMessage => ResourceHelper.GetString("CannotFindEventNameExceptionMessage");

    public static string InvalidLeftOperand => ResourceHelper.GetString("InvalidLeftOperand");

    public static string InvalidRightOperand => ResourceHelper.GetString("InvalidRightOperand");

    public static string InvalidOperands => ResourceHelper.GetString("InvalidOperands");
}