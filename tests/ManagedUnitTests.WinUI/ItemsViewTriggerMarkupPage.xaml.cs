// Copyright (c) Microsoft. All rights reserved. 
// Licensed under the MIT license. See LICENSE file in the project root for full license information. 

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
