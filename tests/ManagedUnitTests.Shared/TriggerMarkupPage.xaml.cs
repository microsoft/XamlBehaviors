// Copyright (c) Microsoft. All rights reserved. 
// Licensed under the MIT license. See LICENSE file in the project root for full license information. 

#if WinUI
using Microsoft.UI.Xaml.Controls;
#else
using Windows.UI.Xaml.Controls;
#endif

namespace ManagedUnitTests;

/// <summary>
/// A page that declares every built-in event trigger in markup, to check that the XAML compiler can use them.
/// </summary>
public sealed partial class TriggerMarkupPage : Page
{
    public TriggerMarkupPage()
    {
        this.InitializeComponent();
    }
}
