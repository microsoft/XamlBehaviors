// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

#if WinUI
using Microsoft.UI.Xaml.Controls;
#else
using Windows.UI.Xaml.Controls;
#endif

namespace ManagedUnitTests;

/// <summary>
/// A page that declares a <see cref="RecordingBehavior"/> in markup, like the behaviors that need the element to be loaded usually are.
/// </summary>
public sealed partial class LoadedDependentMarkupPage : Page
{
    public LoadedDependentMarkupPage()
    {
        this.InitializeComponent();
    }
}