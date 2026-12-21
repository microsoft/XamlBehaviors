// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.Xaml.Interactivity;

namespace XAMLBehaviorsSample;

/// <summary>
/// An action that shows a <see cref="ContentDialogSample"/> over the window of the element that it is executed for.
/// </summary>
/// <remarks>
/// Only one content dialog can be open at a time, so the action does nothing while the dialog that it showed is still open. It returns
/// <see langword="true"/> if it shows the dialog, and <see langword="false"/> if it doesn't.
/// </remarks>
public sealed class ContentDialogPopUp : DependencyObject, IAction
{
    private bool _isDialogOpen;

    /// <inheritdoc/>
    public object? Execute(object? sender, object? parameter)
    {
        // Content dialogs in WinUI 3 must be explicitly associated to a XamlRoot
        if (_isDialogOpen || sender is not UIElement { XamlRoot: { } xamlRoot })
        {
            return false;
        }

        ContentDialogSample dialog = new() { XamlRoot = xamlRoot };

        _ = ShowDialogAsync(dialog);

        return true;
    }

    private async Task ShowDialogAsync(ContentDialogSample dialog)
    {
        _isDialogOpen = true;

        try
        {
            _ = await dialog.ShowAsync();
        }
        finally
        {
            _isDialogOpen = false;
        }
    }
}