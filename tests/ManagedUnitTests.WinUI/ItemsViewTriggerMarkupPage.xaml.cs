// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using Microsoft.UI.Xaml.Controls;

namespace ManagedUnitTests;

/// <summary>
/// A page that declares the WinUI-only <c>ItemInvokedTriggerBehavior</c> in markup, to check that the XAML compiler can use it.
/// </summary>
public sealed partial class ItemsViewTriggerMarkupPage : Page
{
    public ItemsViewTriggerMarkupPage()
    {
        this.InitializeComponent();
    }
}