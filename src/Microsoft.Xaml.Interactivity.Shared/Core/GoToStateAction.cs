// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Globalization;
#if NET8_0_OR_GREATER
using WinRT;
#endif

#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// An action that will transition a <see cref="FrameworkElement"/> to a specified <seealso cref="VisualState"/> when executed.
/// </summary>
/// <remarks>
/// If the <seealso cref="TargetObject"/> property is set, this action will attempt to change the state of the targeted element. If it is not set, the action walks
/// the element tree in an attempt to locate an alternative target that defines states. <see cref="ControlTemplate"/> and <see cref="UserControl"/> are
/// two common results.
/// </remarks>
public sealed class GoToStateAction : DependencyObject, IAction
{
    /// <summary>
    /// Identifies the <seealso cref="UseTransitions"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty UseTransitionsProperty = DependencyProperty.Register(
        "UseTransitions",
        typeof(bool),
        typeof(GoToStateAction),
        new PropertyMetadata(true));

    /// <summary>
    /// Identifies the <seealso cref="StateName"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty StateNameProperty = DependencyProperty.Register(
        "StateName",
        typeof(string),
        typeof(GoToStateAction),
        new PropertyMetadata(null));

    /// <summary>
    /// Identifies the <seealso cref="TargetObject"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty TargetObjectProperty = DependencyProperty.Register(
        "TargetObject",
        typeof(FrameworkElement),
        typeof(GoToStateAction),
        new PropertyMetadata(null));

    /// <summary>
    /// Gets or sets whether or not to use a <see cref="VisualTransition"/> to transition between states. This is a dependency property.
    /// </summary>
    public bool UseTransitions
    {
        get => (bool)GetValue(GoToStateAction.UseTransitionsProperty);
        set => SetValue(GoToStateAction.UseTransitionsProperty, value);
    }

    /// <summary>
    /// Gets or sets the name of the <see cref="VisualState"/>. This is a dependency property.
    /// </summary>
    /// <remarks>
    /// <see cref="Execute"/> returns <see langword="false"/> if this is <see langword="null"/> or empty.
    /// </remarks>
    public string? StateName
    {
        get => (string?)GetValue(GoToStateAction.StateNameProperty);
        set => SetValue(GoToStateAction.StateNameProperty, value);
    }

    /// <summary>
    /// Gets or sets the target object. This is a dependency property.
    /// </summary>
    public FrameworkElement? TargetObject
    {
#if NET8_0_OR_GREATER
        [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
#endif
        get => (FrameworkElement?)GetValue(GoToStateAction.TargetObjectProperty);
        set => SetValue(GoToStateAction.TargetObjectProperty, value);
    }

    /// <summary>
    /// Executes the action.
    /// </summary>
    /// <param name="sender">The <see cref="object"/> that is passed to the action by the behavior. Generally this is <seealso cref="Microsoft.Xaml.Interactivity.IBehavior.AssociatedObject"/> or a target object. It can be <see langword="null"/>.</param>
    /// <param name="parameter">The value of this parameter is determined by the caller. It can be <see langword="null"/>.</param>
    /// <returns>True if the transition to the specified state succeeds; else false.</returns>
#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(Control))]
    [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
#endif
    public object Execute(object? sender, object? parameter)
    {
        // A pattern is used and not string.IsNullOrEmpty, as the legacy BCL has no annotations that make it narrow the state name
        if (StateName is not { Length: > 0 } stateName)
        {
            return false;
        }

        if (ReadLocalValue(GoToStateAction.TargetObjectProperty) != DependencyProperty.UnsetValue)
        {
            if (TargetObject is not Control control)
            {
                return false;
            }

            return VisualStateUtilities.GoToState(control, stateName, UseTransitions);
        }

        if (sender is not FrameworkElement element || !ElementLoadState.IsInLiveTree(element))
        {
            return false;
        }

        Control resolvedControl = VisualStateUtilities.FindNearestStatefulControl(element)
            ?? throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                ResourceHelper.GoToStateActionTargetHasNoStateGroups,
                element.Name));

        return VisualStateUtilities.GoToState(resolvedControl, stateName, UseTransitions);
    }
}