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
        InitializeComponent();

        // Items declared in XAML would be plain integers, so the enum values are set from code
        stateSelector.ItemsSource = Enum.GetValues<SampleState>();
        stateSelector.SelectedIndex = 0;
    }
}