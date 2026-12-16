// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Windows.Input;
using Microsoft.Xaml.Interactivity;
#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
#endif

namespace ManagedUnitTests;

public class StubBehavior : DependencyObject, IBehavior
{
    public int AttachCount
    {
        get;
        private set;
    }

    public int DetachCount
    {
        get;
        private set;
    }

    public ActionCollection Actions
    {
        get;
        private set;
    }

    public StubBehavior()
    {
        Actions = [];
    }

    public DependencyObject? AssociatedObject
    {
        get;
        private set;
    }

    public void Attach(DependencyObject dependencyObject)
    {
        AssociatedObject = dependencyObject;
        AttachCount++;
    }

    public void Detach()
    {
        AssociatedObject = null;
        DetachCount++;
    }

    public IEnumerable<object?> Execute(object? sender, object? parameter)
    {
        return Interaction.ExecuteActions(sender, Actions, parameter);
    }
}

public class HookBehavior : Behavior
{
    public Action<HookBehavior>? AttachedHook
    {
        get;
        set;
    }

    public Action<HookBehavior>? DetachingHook
    {
        get;
        set;
    }

    public int OnAttachedCount
    {
        get;
        private set;
    }

    public int OnDetachingCount
    {
        get;
        private set;
    }

    protected override void OnAttached()
    {
        OnAttachedCount++;
        AttachedHook?.Invoke(this);
    }

    protected override void OnDetaching()
    {
        OnDetachingCount++;
        DetachingHook?.Invoke(this);
    }
}

public class StubAction : DependencyObject, IAction
{
    private readonly object? _returnValue;

    public StubAction()
    {
        _returnValue = null;
    }

    public StubAction(object? returnValue)
    {
        _returnValue = returnValue;
    }

    public object? Sender
    {
        get;
        private set;
    }

    public object? Parameter
    {
        get;
        private set;
    }

    public int ExecuteCount
    {
        get;
        private set;
    }

    public object? Execute(object? sender, object? parameter)
    {
        ExecuteCount++;
        Sender = sender;
        Parameter = parameter;
        return _returnValue;
    }
}

public class EventObjectStub : DependencyObject
{
    public string? Name;

    public event EventHandler? StubEvent;

    public EventObjectStub(string? name = null)
    {
        Name = name;
    }

    public void FireStubEvent()
    {
        StubEvent?.Invoke(this, new EventArgs());
    }
}

public partial class StubCommand : ICommand
{
    public event EventHandler? CanExecuteChanged;

    protected virtual void OnCanExecuteChanged(EventArgs e)
    {
        CanExecuteChanged?.Invoke(this, e);
    }

    public int ExecutionCount
    {
        get;
        private set;
    }

    public object? LastParameter
    {
        get;
        private set;
    }

    public bool CanExecute(object? parameter)
    {
        return true;
    }

    public void Execute(object? parameter)
    {
        ExecutionCount++;
        LastParameter = parameter;
    }
}

public partial class NavigableStub : DependencyObject, INavigate
{
    public string? NavigatedTypeFullName
    {
        get;
        private set;
    }

    public bool Navigate(Type sourcePageType)
    {
        NavigatedTypeFullName = sourcePageType.FullName;
        return true;
    }
}