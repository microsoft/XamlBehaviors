// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using Microsoft.Xaml.Interactivity;
using System;
using Microsoft.UI.Xaml;

namespace XAMLBehaviorsSample;

internal class ContentDialogPopUp : DependencyObject, IAction
{
    private ContentDialogSample samplecd;

    public object Execute(object sender, object parameter)
    {
        // Content dialogs in WinUI 3 must be explicitly associated to a XamlRoot
        samplecd = new ContentDialogSample { XamlRoot = (sender as UIElement)?.XamlRoot };
        ShowCD();
        return null;
    }

    public async void ShowCD()
    {
        _ = await samplecd.ShowAsync();
    }
}