// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using Microsoft.UI.Xaml.Controls;

namespace XAMLBehaviorsSample;

public enum SampleState
{
    Idle,
    Busy
}

public sealed partial class DataTriggerControl : UserControl
{
    public DataTriggerControl()
    {
        this.InitializeComponent();

        // Items declared in XAML would be plain integers, so the enum values are set from code
        this.stateSelector.ItemsSource = Enum.GetValues<SampleState>();
        this.stateSelector.SelectedIndex = 0;
    }
}