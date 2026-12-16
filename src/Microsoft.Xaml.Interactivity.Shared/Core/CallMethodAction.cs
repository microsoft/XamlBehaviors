// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Diagnostics;
#if NET8_0_OR_GREATER
using System.Diagnostics.CodeAnalysis;
#endif
using System.Globalization;
using System.Reflection;

#if WinUI
using Microsoft.UI.Xaml;
#else
using Windows.UI.Xaml;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// An action that calls a method on a specified object when invoked.
/// </summary>
#if NET8_0_OR_GREATER
[RequiresUnreferencedCode("This action is not trim-safe.")]
#endif
public sealed class CallMethodAction : DependencyObject, IAction
{
    /// <summary>
    /// Identifies the <seealso cref="MethodName"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty MethodNameProperty = DependencyProperty.Register(
        "MethodName",
        typeof(string),
        typeof(CallMethodAction),
        new PropertyMetadata(null, new PropertyChangedCallback(CallMethodAction.OnMethodNameChanged)));

    /// <summary>
    /// Identifies the <seealso cref="TargetObject"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty TargetObjectProperty = DependencyProperty.Register(
        "TargetObject",
        typeof(object),
        typeof(CallMethodAction),
        new PropertyMetadata(null, new PropertyChangedCallback(CallMethodAction.OnTargetObjectChanged)));

    private Type? _targetObjectType;
    private readonly List<MethodDescriptor> _methodDescriptors = [];
    private MethodDescriptor? _cachedMethodDescriptor;

    /// <summary>
    /// Gets or sets the name of the method to invoke. This is a dependency property.
    /// </summary>
    /// <remarks>
    /// <see cref="Execute"/> returns <see langword="false"/> if this is <see langword="null"/> or empty.
    /// </remarks>
    public string? MethodName
    {
        get => (string?)GetValue(CallMethodAction.MethodNameProperty);

        set => SetValue(CallMethodAction.MethodNameProperty, value);
    }

    /// <summary>
    /// Gets or sets the object that exposes the method of interest. This is a dependency property.
    /// </summary>
    /// <remarks>
    /// If this is not set, the sender of <see cref="Execute"/> is used instead.
    /// </remarks>
    public object? TargetObject
    {
        get => GetValue(CallMethodAction.TargetObjectProperty);

        set => SetValue(CallMethodAction.TargetObjectProperty, value);
    }

    /// <summary>
    /// Executes the action.
    /// </summary>
    /// <param name="sender">The <see cref="object"/> that is passed to the action by the behavior. Generally this is <seealso cref="Microsoft.Xaml.Interactivity.IBehavior.AssociatedObject"/> or a target object. It can be <see langword="null"/>.</param>
    /// <param name="parameter">The value of this parameter is determined by the caller. It can be <see langword="null"/>.</param>
    /// <returns>True if the method is called; else false.</returns>
    public object Execute(object? sender, object? parameter)
    {
        object? target;
        if (ReadLocalValue(CallMethodAction.TargetObjectProperty) != DependencyProperty.UnsetValue)
        {
            target = TargetObject;
        }
        else
        {
            target = sender;
        }

        if (target == null || string.IsNullOrEmpty(MethodName))
        {
            return false;
        }

        UpdateTargetType(target.GetType());

        MethodDescriptor? methodDescriptor = FindBestMethod(parameter);
        if (methodDescriptor == null)
        {
            if (TargetObject != null)
            {
                throw new ArgumentException(string.Format(
                    CultureInfo.CurrentCulture,
                    ResourceHelper.CallMethodActionValidMethodNotFoundExceptionMessage,
                    MethodName,
                    _targetObjectType));
            }

            return false;
        }

        ParameterInfo[] parameters = methodDescriptor.Parameters;
        if (parameters.Length == 0)
        {
            _ = methodDescriptor.MethodInfo.Invoke(target, parameters: null);
            return true;
        }
        else if (parameters.Length == 2)
        {
            _ = methodDescriptor.MethodInfo.Invoke(target, [target, parameter]);
            return true;
        }

        return false;
    }

    private MethodDescriptor? FindBestMethod(object? parameter)
    {
        TypeInfo? parameterTypeInfo = parameter?.GetType().GetTypeInfo();

        if (parameterTypeInfo == null)
        {
            return _cachedMethodDescriptor;
        }

        MethodDescriptor? mostDerivedMethod = null;

        // Loop over the methods looking for the one whose type is closest to the type of the given parameter.
        foreach (MethodDescriptor currentMethod in _methodDescriptors)
        {
            TypeInfo currentTypeInfo = currentMethod.SecondParameterTypeInfo;

            if (currentTypeInfo.IsAssignableFrom(parameterTypeInfo))
            {
                if (mostDerivedMethod == null || !currentTypeInfo.IsAssignableFrom(mostDerivedMethod.SecondParameterTypeInfo))
                {
                    mostDerivedMethod = currentMethod;
                }
            }
        }

        return mostDerivedMethod ?? _cachedMethodDescriptor;
    }

    private void UpdateTargetType(Type? newTargetType)
    {
        if (newTargetType == _targetObjectType)
        {
            return;
        }

        _targetObjectType = newTargetType;

        UpdateMethodDescriptors();
    }

    private void UpdateMethodDescriptors()
    {
        _methodDescriptors.Clear();
        _cachedMethodDescriptor = null;

        if (string.IsNullOrEmpty(MethodName) || _targetObjectType == null)
        {
            return;
        }

        // Find all public methods that match the given name  and have either no parameters,
        // or two parameters where the first is of type Object.
        foreach (MethodInfo method in _targetObjectType.GetRuntimeMethods())
        {
            if (string.Equals(method.Name, MethodName, StringComparison.Ordinal)
                && method.ReturnType == typeof(void)
                && method.IsPublic)
            {
                ParameterInfo[] parameters = method.GetParameters();
                if (parameters.Length == 0)
                {
                    // There can be only one parameterless method of the given name.
                    _cachedMethodDescriptor = new MethodDescriptor(method, parameters);
                }
                else if (parameters.Length == 2 && parameters[0].ParameterType == typeof(object))
                {
                    _methodDescriptors.Add(new MethodDescriptor(method, parameters));
                }
            }
        }

        // We didn't find a parameterless method, so we want to find a method that accepts null
        // as a second parameter, but if we have more than one of these it is ambigious which
        // we should call, so we do nothing.
        if (_cachedMethodDescriptor == null)
        {
            foreach (MethodDescriptor method in _methodDescriptors)
            {
                TypeInfo typeInfo = method.SecondParameterTypeInfo;
                if (!typeInfo.IsValueType || (typeInfo.IsGenericType && typeInfo.GetGenericTypeDefinition() == typeof(Nullable<>)))
                {
                    if (_cachedMethodDescriptor != null)
                    {
                        _cachedMethodDescriptor = null;
                        return;
                    }
                    else
                    {
                        _cachedMethodDescriptor = method;
                    }
                }
            }
        }
    }

    private static void OnMethodNameChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        CallMethodAction callMethodAction = (CallMethodAction)sender;
        callMethodAction.UpdateMethodDescriptors();
    }

    private static void OnTargetObjectChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        CallMethodAction callMethodAction = (CallMethodAction)sender;

        Type? newType = args.NewValue?.GetType();
        callMethodAction.UpdateTargetType(newType);
    }

    [DebuggerDisplay("{MethodInfo}")]
    private class MethodDescriptor
    {
        public MethodDescriptor(MethodInfo methodInfo, ParameterInfo[] methodParameters)
        {
            MethodInfo = methodInfo;
            Parameters = methodParameters;
        }

        public MethodInfo MethodInfo
        {
            get;
            private set;
        }

        public ParameterInfo[] Parameters
        {
            get;
            private set;
        }

        // Only the descriptors of the methods with two parameters are asked for this
        public TypeInfo SecondParameterTypeInfo => Parameters[1].ParameterType.GetTypeInfo();
    }
}