// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

#if WinUI
using Microsoft.UI.Xaml.Controls;
#else
using Windows.UI.Xaml.Controls;
#endif

namespace ManagedUnitTests;

/// <summary>
/// A page that declares the actions of the tests in markup, as the XAML compiler has to see them to convert their values.
/// </summary>
public sealed partial class ActionMarkupPage : Page
{
    public ActionMarkupPage()
    {
        this.InitializeComponent();
        this.Bindings.Update();
    }
}