// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.ComponentModel;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace XAMLBehaviorsSample;

public sealed partial class InvokeCommandControl : UserControl, INotifyPropertyChanged
{
    public InvokeCommandControl()
    {
        InitializeComponent();

        UpdateCountCommand = new SampleCommand(IncrementCount);
        UpdateGreyCommand = new SampleCommand(() => SetBorderBackground("DarkGreyBrush"));
        UpdatePinkCommand = new SampleCommand(() => SetBorderBackground("PinkBrush"));

        DataContext = this;
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    public int Count { get; private set; }

    public ICommand UpdateCountCommand { get; }
    public ICommand UpdateGreyCommand { get; }
    public ICommand UpdatePinkCommand { get; }

    private void IncrementCount()
    {
        Count++;
        OnPropertyChanged(nameof(Count));
    }

    private void SetBorderBackground(string brushKey)
    {
        border.Background = (Brush)Application.Current.Resources[brushKey];
    }

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private sealed class SampleCommand : ICommand
    {
        private readonly Action _execute;

        public SampleCommand(Action execute)
        {
            _execute = execute;
        }

        /// <inheritdoc/>
        public event EventHandler? CanExecuteChanged
        {
            // CanExecute always returns true, so the event is never raised
            add { }
            remove { }
        }

        /// <inheritdoc/>
        public bool CanExecute(object? parameter)
        {
            return true;
        }

        /// <inheritdoc/>
        public void Execute(object? parameter)
        {
            _execute();
        }
    }
}