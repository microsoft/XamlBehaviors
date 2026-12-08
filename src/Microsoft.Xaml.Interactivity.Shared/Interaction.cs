// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
#if NET8_0_OR_GREATER
using WinRT;
#endif

#if WinUI
using Microsoft.UI.Xaml;
#else
using Windows.UI.Xaml;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// Defines a <see cref="BehaviorCollection"/> attached property and provides a method for executing an <seealso cref="ActionCollection"/>.
/// </summary>
public sealed class Interaction
{
    /// <remarks>
    /// CA1053: Static holder types should not have public constructors
    /// </remarks>
    private Interaction()
    {
    }

    /// <summary>
    /// Gets or sets the <see cref="BehaviorCollection"/> associated with a specified object.
    /// </summary>
    [SuppressMessage("Microsoft.Security", "CA2104:DoNotDeclareReadOnlyMutableReferenceTypes")]
    public static readonly DependencyProperty BehaviorsProperty = DependencyProperty.RegisterAttached(
        "Behaviors",
        typeof(BehaviorCollection),
        typeof(Interaction),
        new PropertyMetadata(null, new PropertyChangedCallback(OnBehaviorsChanged)));

    /// <summary>
    /// Gets the <see cref="BehaviorCollection"/> associated with a specified object.
    /// </summary>
    /// <param name="obj">The <see cref="DependencyObject"/> from which to retrieve the <see cref="BehaviorCollection"/>.</param>
    /// <returns>A <see cref="BehaviorCollection"/> containing the behaviors associated with the specified object.</returns>
    public static BehaviorCollection GetBehaviors(DependencyObject obj)
    {
        if (obj == null)
        {
            throw new ArgumentNullException(nameof(obj));
        }
        BehaviorCollection behaviorCollection = (BehaviorCollection)obj.GetValue(BehaviorsProperty);
        if (behaviorCollection == null)
        {
            // The Loaded and Unloaded handlers are registered when the property changes
            behaviorCollection = new BehaviorCollection();
            obj.SetValue(BehaviorsProperty, behaviorCollection);
        }

        return behaviorCollection;
    }

    /// <summary>
    /// Sets the <see cref="BehaviorCollection"/> associated with a specified object.
    /// </summary>
    /// <param name="obj">The <see cref="DependencyObject"/> on which to set the <see cref="BehaviorCollection"/>.</param>
    /// <param name="value">The <see cref="BehaviorCollection"/> associated with the object.</param>
    public static void SetBehaviors(DependencyObject obj, BehaviorCollection value)
    {
        if (obj == null)
        {
            throw new ArgumentNullException(nameof(obj));
        }
        obj.SetValue(BehaviorsProperty, value);
    }

    /// <summary>
    /// Executes all actions in the <see cref="ActionCollection"/> and returns their results.
    /// </summary>
    /// <param name="sender">The <see cref="object"/> which will be passed on to the action.</param>
    /// <param name="actions">The set of actions to execute.</param>
    /// <param name="parameter">The value of this parameter is determined by the calling behavior.</param>
    /// <returns>Returns the results of the actions.</returns>
    public static IEnumerable<object> ExecuteActions(object sender, ActionCollection actions, object parameter)
    {
        List<object> results = new List<object>();

        if (actions == null || global::Windows.ApplicationModel.DesignMode.DesignModeEnabled)
        {
            return results;
        }

        foreach (DependencyObject dependencyObject in actions)
        {
            IAction action = (IAction)dependencyObject;
            results.Add(action.Execute(sender, parameter));
        }

        return results;
    }

#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
#endif
    private static void OnBehaviorsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        BehaviorCollection oldCollection = (BehaviorCollection)args.OldValue;
        BehaviorCollection newCollection = (BehaviorCollection)args.NewValue;

        if (oldCollection == newCollection)
        {
            return;
        }

        if (oldCollection != null && oldCollection.AssociatedObject != null)
        {
            oldCollection.Detach();
        }

        // The handlers are registered for every collection (not only the ones created by GetBehaviors) and before attaching
        // the behaviors, so that the handlers of the behaviors always run after the ones here when the element is loaded.
        // They are only added or removed when the element gets or loses its first collection: removing the last handler
        // and adding it back would unregister and register the event again, which queues a new Loaded event.
        FrameworkElement frameworkElement = sender as FrameworkElement;

        if (frameworkElement != null)
        {
            if (oldCollection == null)
            {
                frameworkElement.Loaded += FrameworkElement_Loaded;
                frameworkElement.Unloaded += FrameworkElement_Unloaded;
            }
            else if (newCollection == null)
            {
                frameworkElement.Loaded -= FrameworkElement_Loaded;
                frameworkElement.Unloaded -= FrameworkElement_Unloaded;
            }
        }

        if (newCollection != null && sender != null)
        {
            newCollection.Attach(sender);
        }
    }

#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
#endif
    internal static void FrameworkElement_Loaded(object sender, RoutedEventArgs e)
    {
        FrameworkElement frameworkElement = sender as FrameworkElement;

        if (frameworkElement != null &&
            frameworkElement.GetValue(BehaviorsProperty) is BehaviorCollection behaviorCollection &&
            behaviorCollection.AssociatedObject == null)
        {
            behaviorCollection.Attach(frameworkElement);
        }
    }

#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
#endif
    internal static void FrameworkElement_Unloaded(object sender, RoutedEventArgs e)
    {
        FrameworkElement frameworkElement = sender as FrameworkElement;

        // The Unloaded event is raised asynchronously, so it can be raised after the element has been added back to the tree.
        // That is not an actual unload, and since Loaded wouldn't be raised again the behaviors would stay detached.
        if (frameworkElement != null &&
            !ElementLoadState.IsConfirmedLoaded(frameworkElement) &&
            frameworkElement.GetValue(BehaviorsProperty) is BehaviorCollection behaviorCollection &&
            behaviorCollection.AssociatedObject == frameworkElement)
        {
            behaviorCollection.Detach();
        }
    }
}