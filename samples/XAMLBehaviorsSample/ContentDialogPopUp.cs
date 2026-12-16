// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using Microsoft.Xaml.Interactivity;
using System;
using Microsoft.UI.Xaml;

namespace XAMLBehaviorsSample;

internal class ContentDialogPopUp : DependencyObject, IAction
{
    public object? Execute(object? sender, object? parameter)
    {
        // Content dialogs in WinUI 3 must be explicitly associated to a XamlRoot
        ContentDialogSample dialog = new() { XamlRoot = (sender as UIElement)?.XamlRoot };
        ShowCD(dialog);
        return null;
    }

    private static async void ShowCD(ContentDialogSample dialog)
    {
        _ = await dialog.ShowAsync();
    }
}