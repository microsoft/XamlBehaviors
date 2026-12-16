// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System.Windows.Input;

#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Data;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// Executes a specified <see cref="ICommand"/> when invoked.
/// </summary>
public sealed class InvokeCommandAction : DependencyObject, IAction
{
    /// <summary>
    /// Identifies the <seealso cref="Command"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
        "Command",
        typeof(ICommand),
        typeof(InvokeCommandAction),
        new PropertyMetadata(null));

    /// <summary>
    /// Identifies the <seealso cref="CommandParameter"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
        "CommandParameter",
        typeof(object),
        typeof(InvokeCommandAction),
        new PropertyMetadata(null));

    /// <summary>
    /// Identifies the <seealso cref="InputConverter"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty InputConverterProperty = DependencyProperty.Register(
        "InputConverter",
        typeof(IValueConverter),
        typeof(InvokeCommandAction),
        new PropertyMetadata(null));

    /// <summary>
    /// Identifies the <seealso cref="InputConverterParameter"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty InputConverterParameterProperty = DependencyProperty.Register(
        "InputConverterParameter",
        typeof(object),
        typeof(InvokeCommandAction),
        new PropertyMetadata(null));

    /// <summary>
    /// Identifies the <seealso cref="InputConverterLanguage"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty InputConverterLanguageProperty = DependencyProperty.Register(
        "InputConverterLanguage",
        typeof(string),
        typeof(InvokeCommandAction),
        new PropertyMetadata(string.Empty)); // Empty string means the invariant culture.

    /// <summary>
    /// Gets or sets the command this action should invoke. This is a dependency property.
    /// </summary>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(InvokeCommandAction.CommandProperty);
        set => SetValue(InvokeCommandAction.CommandProperty, value);
    }

    /// <summary>
    /// Gets or sets the parameter that is passed to <see cref="ICommand.Execute(object)"/>.
    /// If this is not set, the parameter from the <seealso cref="Execute(object, object)"/> method will be used.
    /// This is an optional dependency property.
    /// </summary>
    public object? CommandParameter
    {
        get => GetValue(InvokeCommandAction.CommandParameterProperty);
        set => SetValue(InvokeCommandAction.CommandParameterProperty, value);
    }

    /// <summary>
    /// Gets or sets the converter that is run on the parameter from the <seealso cref="Execute(object, object)"/> method.
    /// This is an optional dependency property.
    /// </summary>
    public IValueConverter? InputConverter
    {
        get => (IValueConverter?)GetValue(InvokeCommandAction.InputConverterProperty);
        set => SetValue(InvokeCommandAction.InputConverterProperty, value);
    }

    /// <summary>
    /// Gets or sets the parameter that is passed to the <see cref="IValueConverter.Convert"/>
    /// method of <see cref="InputConverter"/>.
    /// This is an optional dependency property.
    /// </summary>
    public object? InputConverterParameter
    {
        get => GetValue(InvokeCommandAction.InputConverterParameterProperty);
        set => SetValue(InvokeCommandAction.InputConverterParameterProperty, value);
    }

    /// <summary>
    /// Gets or sets the language that is passed to the <see cref="IValueConverter.Convert"/>
    /// method of <see cref="InputConverter"/>.
    /// This is an optional dependency property.
    /// </summary>
    public string InputConverterLanguage
    {
        get => (string)GetValue(InvokeCommandAction.InputConverterLanguageProperty);
        set => SetValue(InvokeCommandAction.InputConverterLanguageProperty, value);
    }

    /// <summary>
    /// Executes the action.
    /// </summary>
    /// <param name="sender">The <see cref="object"/> that is passed to the action by the behavior. Generally this is <seealso cref="Microsoft.Xaml.Interactivity.IBehavior.AssociatedObject"/> or a target object. It can be <see langword="null"/>.</param>
    /// <param name="parameter">The value of this parameter is determined by the caller. It can be <see langword="null"/>.</param>
    /// <returns>True if the command is successfully executed; else false.</returns>
    public object Execute(object? sender, object? parameter)
    {
        if (Command == null)
        {
            return false;
        }

        object? resolvedParameter;
        if (ReadLocalValue(InvokeCommandAction.CommandParameterProperty) != DependencyProperty.UnsetValue)
        {
            resolvedParameter = CommandParameter;
        }
        else if (InputConverter != null)
        {
            resolvedParameter = InputConverter.Convert(
                parameter,
                typeof(object),
                InputConverterParameter,
                InputConverterLanguage);
        }
        else
        {
            resolvedParameter = parameter;
        }

        if (!Command.CanExecute(resolvedParameter))
        {
            return false;
        }

        Command.Execute(resolvedParameter);
        return true;
    }
}