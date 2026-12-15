// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
#if NET8_0_OR_GREATER
using System.Diagnostics.CodeAnalysis;
#endif
using System.Reflection;
#if NET8_0_OR_GREATER
using WinRT;
#endif

#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Data;
#endif

namespace Microsoft.Xaml.Interactivity;

internal static class DataBindingHelper
{
    private static readonly ConcurrentDictionary<Type, List<DependencyProperty>> DependenciesPropertyCache = new ConcurrentDictionary<Type, List<DependencyProperty>>();

    /// <summary>
    /// Ensures that all binding expression on actions are up to date.
    /// </summary>
    /// <remarks>
    /// DataTriggerBehavior fires during data binding phase. Since the ActionCollection is a child of the behavior,
    /// bindings on the action  may not be up-to-date. This routine is called before the action
    /// is executed in order to guarantee that all bindings are refreshed with the most current data.
    /// </remarks>
#if NET8_0_OR_GREATER
    [RequiresUnreferencedCode("This method accesses all fields of input action objects.")]
#endif
    public static void RefreshDataBindingsOnActions(ActionCollection actions)
    {
        foreach (DependencyObject action in actions)
        {
            List<DependencyProperty> properties = DependenciesPropertyCache.GetOrAdd(action.GetType(), CollectDependencyProperties);

            foreach (DependencyProperty property in properties)
            {
                DataBindingHelper.RefreshBinding(action, property);
            }
        }
    }

    /// <summary>
    /// Gets all the public <see cref="DependencyProperty"/> fields declared on a type and its base types, up to <see cref="DependencyObject"/>.
    /// </summary>
#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(DependencyProperty))]
#endif
    private static List<DependencyProperty> CollectDependencyProperties(
#if NET8_0_OR_GREATER
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
#endif
        Type type)
    {
        List<DependencyProperty> propertyList = new List<DependencyProperty>();

        while (type != null && type != typeof(DependencyObject))
        {
            foreach (FieldInfo fieldInfo in type.GetRuntimeFields())
            {
                if (fieldInfo.IsPublic && fieldInfo.FieldType == typeof(DependencyProperty))
                {
                    DependencyProperty property = fieldInfo.GetValue(null) as DependencyProperty;
                    if (property != null)
                    {
                        propertyList.Add(property);
                    }
                }
            }

            type = type.GetTypeInfo().BaseType;
        }

        return propertyList;
    }

#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(BindingExpression))]
#endif
    private static void RefreshBinding(DependencyObject target, DependencyProperty property)
    {
        BindingExpression binding = target.ReadLocalValue(property) as BindingExpression;
        if (binding != null && binding.ParentBinding != null)
        {
            BindingOperations.SetBinding(target, property, binding.ParentBinding);
        }
    }
}
