// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
#if NET8_0_OR_GREATER
using WinRT;
#endif

#if WinUI
using Microsoft.UI.Xaml;
#else
using Windows.UI.Xaml;
#endif
#if WINDOWS_UWP && !NET8_0_OR_GREATER
using System.Runtime.InteropServices.WindowsRuntime;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A behavior that listens for a specified event on its source and executes its actions when that event is fired.
/// </summary>
#if NET8_0_OR_GREATER
[RequiresUnreferencedCode("This behavior is not trim-safe. Use one of the event-specific trigger behaviors (for example ClickTriggerBehavior or LoadedTriggerBehavior) instead, or derive from EventTrigger<TSource> to support an event that they don't cover.")]
#endif
public sealed class EventTriggerBehavior : Trigger
{
    /// <summary>
    /// Identifies the <seealso cref="EventName"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty EventNameProperty = DependencyProperty.Register(
        "EventName",
        typeof(string),
        typeof(EventTriggerBehavior),
        new PropertyMetadata("Loaded", new PropertyChangedCallback(EventTriggerBehavior.OnEventNameChanged)));

    /// <summary>
    /// Identifies the <seealso cref="SourceObject"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty SourceObjectProperty = DependencyProperty.Register(
        "SourceObject",
        typeof(object),
        typeof(EventTriggerBehavior),
        new PropertyMetadata(null, new PropertyChangedCallback(EventTriggerBehavior.OnSourceObjectChanged)));

    private object? _resolvedSource;
    private Delegate? _eventHandler;
    private bool _isLoadedEventRegistered;
#if !NET8_0_OR_GREATER
    private bool _isWindowsRuntimeEvent;
    private Func<Delegate, EventRegistrationToken>? _addEventHandlerMethod;
    private Action<EventRegistrationToken>? _removeEventHandlerMethod;
#endif

    /// <summary>
    /// Initializes a new instance of the <see cref="EventTriggerBehavior"/> class.
    /// </summary>
    public EventTriggerBehavior()
    {
    }

    /// <summary>
    /// Gets or sets the name of the event to listen for. This is a dependency property.
    /// </summary>
    /// <remarks>
    /// The behavior doesn't listen for any event if this is <see langword="null"/> or empty. The default is <c>Loaded</c>.
    /// </remarks>
    public string? EventName
    {
        get => (string?)GetValue(EventTriggerBehavior.EventNameProperty);

        set => SetValue(EventTriggerBehavior.EventNameProperty, value);
    }

    /// <summary>
    /// Gets or sets the source object from which this behavior listens for events.
    /// If <seealso cref="SourceObject"/> is not set, the source will default to <seealso cref="Microsoft.Xaml.Interactivity.Behavior.AssociatedObject"/>. This is a dependency property.
    /// </summary>
    public object? SourceObject
    {
        get => GetValue(EventTriggerBehavior.SourceObjectProperty);

        set => SetValue(EventTriggerBehavior.SourceObjectProperty, value);
    }

    /// <summary>
    /// Called after the behavior is attached to the <see cref="Microsoft.Xaml.Interactivity.Behavior.AssociatedObject"/>.
    /// </summary>
    protected override void OnAttached()
    {
        base.OnAttached();
        SetResolvedSource(ComputeResolvedSource());
    }

    /// <summary>
    /// Called when the behavior is being detached from its <see cref="Microsoft.Xaml.Interactivity.Behavior.AssociatedObject"/>.
    /// </summary>
    protected override void OnDetaching()
    {
        base.OnDetaching();
        SetResolvedSource(null);
    }

    private void SetResolvedSource(object? newSource)
    {
        if (AssociatedObject == null || _resolvedSource == newSource)
        {
            return;
        }

        if (_resolvedSource != null)
        {
            UnregisterEvent(_resolvedSource, EventName);
        }

        _resolvedSource = newSource;

        if (newSource != null)
        {
            RegisterEvent(newSource, EventName);
        }
    }

    private object? ComputeResolvedSource()
    {
        // If the SourceObject property is set at all, we want to use it. It is possible that it is data
        // bound and bindings haven't been evaluated yet. Plus, this makes the API more predictable.
        if (ReadLocalValue(EventTriggerBehavior.SourceObjectProperty) != DependencyProperty.UnsetValue)
        {
            return SourceObject;
        }

        return AssociatedObject;
    }

#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
#endif
    private void RegisterEvent(object source, string? eventName)
    {
        // A pattern is used and not string.IsNullOrEmpty, as the legacy BCL has no annotations that make it narrow the name
        if (eventName is null or "")
        {
            return;
        }

        if (eventName != "Loaded")
        {
            Type sourceObjectType = source.GetType();
            EventInfo? info = sourceObjectType.GetEvent(eventName);
            if (info == null)
            {
                return;
            }

            // OnEvent is declared in this type
            MethodInfo methodInfo = typeof(EventTriggerBehavior).GetMethod(nameof(OnEvent), BindingFlags.Instance | BindingFlags.NonPublic)!;

            // The handler type of an event is never null, the property is just declared as nullable
            _eventHandler = methodInfo.CreateDelegate(info.EventHandlerType!, this);

#if NET8_0_OR_GREATER
            info.AddEventHandler(source, _eventHandler);
#else
            _isWindowsRuntimeEvent = EventTriggerBehavior.IsWindowsRuntimeEvent(info);
            if (_isWindowsRuntimeEvent)
            {
                _addEventHandlerMethod = add => (EventRegistrationToken)info.AddMethod.Invoke(_resolvedSource, [add]);
                _removeEventHandlerMethod = token => info.RemoveMethod.Invoke(_resolvedSource, [token]);

                WindowsRuntimeMarshal.AddEventHandler(_addEventHandlerMethod, _removeEventHandlerMethod, _eventHandler);
            }
            else
            {
                info.AddEventHandler(source, _eventHandler);
            }
#endif
        }
        else if (!_isLoadedEventRegistered)
        {
            if (source is FrameworkElement element && !ElementLoadState.HasRaisedLoaded(element))
            {
                _isLoadedEventRegistered = true;
                element.Loaded += OnEvent;
            }
        }
    }

#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
#endif
    private void UnregisterEvent(object source, string? eventName)
    {
        // A pattern is used and not string.IsNullOrEmpty, as the legacy BCL has no annotations that make it narrow the name
        if (eventName is null or "")
        {
            return;
        }

        if (eventName != "Loaded")
        {
            if (_eventHandler == null)
            {
                return;
            }

            // The handler is only set when the event was found, and the name hasn't changed since
            EventInfo info = source.GetType().GetEvent(eventName)!;
#if NET8_0_OR_GREATER
            info.RemoveEventHandler(source, _eventHandler);
#else
            if (_isWindowsRuntimeEvent)
            {
                WindowsRuntimeMarshal.RemoveEventHandler(_removeEventHandlerMethod, _eventHandler);
            }
            else
            {
                info.RemoveEventHandler(source, _eventHandler);
            }
#endif

            _eventHandler = null;
        }
        else if (_isLoadedEventRegistered)
        {
            _isLoadedEventRegistered = false;
            FrameworkElement element = (FrameworkElement)source;
            element.Loaded -= OnEvent;
        }
    }

    private void OnEvent(object? sender, object? eventArgs)
    {
        _ = Interaction.ExecuteActions(_resolvedSource, Actions, eventArgs);
    }

    private static void OnSourceObjectChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
    {
        EventTriggerBehavior behavior = (EventTriggerBehavior)dependencyObject;
        behavior.SetResolvedSource(behavior.ComputeResolvedSource());
    }

    private static void OnEventNameChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
    {
        EventTriggerBehavior behavior = (EventTriggerBehavior)dependencyObject;
        object? source = behavior._resolvedSource;
        if (behavior.AssociatedObject == null || source == null)
        {
            return;
        }

        string? oldEventName = (string?)args.OldValue;
        string? newEventName = (string?)args.NewValue;

        behavior.UnregisterEvent(source, oldEventName);
        behavior.RegisterEvent(source, newEventName);
    }

#if !NET8_0_OR_GREATER
    private static bool IsWindowsRuntimeEvent([NotNullWhen(true)] EventInfo? eventInfo)
    {
        return eventInfo != null &&
            EventTriggerBehavior.IsWindowsRuntimeType(eventInfo.EventHandlerType) &&
            EventTriggerBehavior.IsWindowsRuntimeType(eventInfo.DeclaringType);
    }

    private static bool IsWindowsRuntimeType([NotNullWhen(true)] Type? type)
    {
        if (type != null)
        {
            // This will only work when using built-in WinRT interop, ie. where .winmd files are directly
            // referenced instead of generated projections. That is, this would not work on modern .NET.
            return type.AssemblyQualifiedName.EndsWith("ContentType=WindowsRuntime", StringComparison.Ordinal);
        }

        return false;
    }
#endif
}