// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using Microsoft.Xaml.Interactivity;
#if WinUI
using Microsoft.UI.Xaml.Controls;
#else
using Windows.UI.Xaml.Controls;
#endif

namespace ManagedUnitTests;

[TestClass]
[OSCondition(OperatingSystems.Windows)]
public class EventTriggerTest
{
    [UITestMethod]
    public void Attach_RegistersTheEventOnce()
    {
        EventObjectStub source = new();
        RecordingEventTrigger trigger = new();

        trigger.Attach(source);

        Assert.HasCount(1, trigger.Registered);
        Assert.AreSame(source, trigger.Registered[0]);
        Assert.IsEmpty(trigger.Unregistered);
    }

    [UITestMethod]
    public void Detach_UnregistersTheEventOnceWithTheSameSource()
    {
        EventObjectStub source = new();
        RecordingEventTrigger trigger = new();
        StubAction action = new();
        trigger.Actions.Add(action);

        trigger.Attach(source);
        trigger.Detach();
        trigger.Detach();

        Assert.HasCount(1, trigger.Unregistered);
        Assert.AreSame(source, trigger.Unregistered[0]);

        source.FireStubEvent();

        Assert.AreEqual(0, action.ExecuteCount, "The event should not be handled after the trigger is detached.");
    }

    [UITestMethod]
    public void AttachAndDetachAgain_RegistersAndUnregistersEachTime()
    {
        EventObjectStub first = new();
        EventObjectStub second = new();
        RecordingEventTrigger trigger = new();

        trigger.Attach(first);
        trigger.Detach();
        trigger.Attach(second);
        trigger.Detach();

        Assert.AreSequenceEqual([first, second], trigger.Registered);
        Assert.AreSequenceEqual([first, second], trigger.Unregistered);
    }

    [UITestMethod]
    public void Event_ExecutesTheActionsWithTheSenderAndTheArguments()
    {
        EventObjectStub source = new();
        RecordingEventTrigger trigger = new();
        StubAction action = new();
        trigger.Actions.Add(action);

        trigger.Attach(source);
        source.FireStubEvent();

        Assert.AreEqual(1, action.ExecuteCount);
        Assert.AreSame(source, action.Sender);
        _ = Assert.IsInstanceOfType<EventArgs>(action.Parameter);
    }

    [UITestMethod]
    public void Attach_SourceOfAnotherType_ThrowsAndDetachDoesNotUnregister()
    {
        RecordingEventTrigger trigger = new();

        TestUtilities.AssertThrowsInvalidOperationException(() => trigger.Attach(new Border()));

        Assert.IsEmpty(trigger.Registered);

        trigger.Detach();

        Assert.IsEmpty(trigger.Unregistered);
    }

    [UITestMethod]
    public void Attach_RegisterEventThrows_DetachDoesNotUnregister()
    {
        RecordingEventTrigger trigger = new() { ThrowOnRegister = true };

        TestUtilities.AssertThrowsInvalidOperationException(() => trigger.Attach(new EventObjectStub()));

        Assert.HasCount(1, trigger.Registered);

        trigger.Detach();

        Assert.IsEmpty(trigger.Unregistered);
    }

    [UITestMethod]
    public void Detach_DuringRegisterEvent_UnregistersOnce()
    {
        EventObjectStub source = new();
        StubAction action = new();
        RecordingEventTrigger trigger = new() { RegisterHook = (t, s) => t.Detach() };
        trigger.Actions.Add(action);

        trigger.Attach(source);

        Assert.IsNull(trigger.AssociatedObject);
        Assert.HasCount(1, trigger.Registered);
        Assert.HasCount(1, trigger.Unregistered, "The registration made while the trigger was detached should be undone.");

        source.FireStubEvent();

        Assert.AreEqual(0, action.ExecuteCount);

        trigger.Detach();

        Assert.HasCount(1, trigger.Unregistered);
    }

    [UITestMethod]
    public void DetachAndAttachAgain_DuringRegisterEvent_KeepsOneRegistration()
    {
        EventObjectStub source = new();
        StubAction action = new();
        bool reattached = false;
        RecordingEventTrigger trigger = new();
        trigger.Actions.Add(action);
        trigger.RegisterHook = (t, s) =>
        {
            if (!reattached)
            {
                reattached = true;
                t.Detach();
                t.Attach(s);
            }
        };

        trigger.Attach(source);

        Assert.AreSame(source, trigger.AssociatedObject);
        Assert.HasCount(2, trigger.Registered);
        Assert.HasCount(1, trigger.Unregistered, "The outer registration was made before the trigger was attached again, so it is undone.");

        source.FireStubEvent();

        Assert.AreEqual(1, action.ExecuteCount, "Only the registration of the second attach should be left.");

        trigger.Detach();
        source.FireStubEvent();

        Assert.HasCount(2, trigger.Unregistered);
        Assert.AreEqual(1, action.ExecuteCount);
    }

    public sealed class RecordingEventTrigger : EventTrigger<EventObjectStub>
    {
        public List<EventObjectStub> Registered { get; } = [];

        public List<EventObjectStub> Unregistered { get; } = [];

        public bool ThrowOnRegister { get; set; }

        public Action<RecordingEventTrigger, EventObjectStub>? RegisterHook { get; set; }

        protected override void RegisterEvent(EventObjectStub source)
        {
            Registered.Add(source);

            if (ThrowOnRegister)
            {
                throw new InvalidOperationException("RegisterEvent failed.");
            }

            source.StubEvent += OnEvent;
            RegisterHook?.Invoke(this, source);
        }

        protected override void UnregisterEvent(EventObjectStub source)
        {
            Unregistered.Add(source);
            source.StubEvent -= OnEvent;
        }
    }
}