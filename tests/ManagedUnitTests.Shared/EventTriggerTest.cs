// Copyright (c) Microsoft. All rights reserved. 
// Licensed under the MIT license. See LICENSE file in the project root for full license information. 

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
public class EventTriggerTest
{
    [UITestMethod]
    public void Attach_RegistersTheEventOnce()
    {
        EventObjectStub source = new EventObjectStub();
        RecordingEventTrigger trigger = new RecordingEventTrigger();

        trigger.Attach(source);

        Assert.AreEqual(1, trigger.Registered.Count);
        Assert.AreSame(source, trigger.Registered[0]);
        Assert.AreEqual(0, trigger.Unregistered.Count);
    }

    [UITestMethod]
    public void Detach_UnregistersTheEventOnceWithTheSameSource()
    {
        EventObjectStub source = new EventObjectStub();
        RecordingEventTrigger trigger = new RecordingEventTrigger();
        StubAction action = new StubAction();
        trigger.Actions.Add(action);

        trigger.Attach(source);
        trigger.Detach();
        trigger.Detach();

        Assert.AreEqual(1, trigger.Unregistered.Count);
        Assert.AreSame(source, trigger.Unregistered[0]);

        source.FireStubEvent();

        Assert.AreEqual(0, action.ExecuteCount, "The event should not be handled after the trigger is detached.");
    }

    [UITestMethod]
    public void AttachAndDetachAgain_RegistersAndUnregistersEachTime()
    {
        EventObjectStub first = new EventObjectStub();
        EventObjectStub second = new EventObjectStub();
        RecordingEventTrigger trigger = new RecordingEventTrigger();

        trigger.Attach(first);
        trigger.Detach();
        trigger.Attach(second);
        trigger.Detach();

        CollectionAssert.AreEqual(new[] { first, second }, trigger.Registered);
        CollectionAssert.AreEqual(new[] { first, second }, trigger.Unregistered);
    }

    [UITestMethod]
    public void Event_ExecutesTheActionsWithTheSenderAndTheArguments()
    {
        EventObjectStub source = new EventObjectStub();
        RecordingEventTrigger trigger = new RecordingEventTrigger();
        StubAction action = new StubAction();
        trigger.Actions.Add(action);

        trigger.Attach(source);
        source.FireStubEvent();

        Assert.AreEqual(1, action.ExecuteCount);
        Assert.AreSame(source, action.Sender);
        Assert.IsInstanceOfType<EventArgs>(action.Parameter);
    }

    [UITestMethod]
    public void Attach_SourceOfAnotherType_ThrowsAndDetachDoesNotUnregister()
    {
        RecordingEventTrigger trigger = new RecordingEventTrigger();

        TestUtilities.AssertThrowsInvalidOperationException(() => trigger.Attach(new Border()));

        Assert.AreEqual(0, trigger.Registered.Count);

        trigger.Detach();

        Assert.AreEqual(0, trigger.Unregistered.Count);
    }

    [UITestMethod]
    public void Attach_RegisterEventThrows_DetachDoesNotUnregister()
    {
        RecordingEventTrigger trigger = new RecordingEventTrigger { ThrowOnRegister = true };

        TestUtilities.AssertThrowsInvalidOperationException(() => trigger.Attach(new EventObjectStub()));

        Assert.AreEqual(1, trigger.Registered.Count);

        trigger.Detach();

        Assert.AreEqual(0, trigger.Unregistered.Count);
    }

    [UITestMethod]
    public void Detach_DuringRegisterEvent_UnregistersOnce()
    {
        EventObjectStub source = new EventObjectStub();
        StubAction action = new StubAction();
        RecordingEventTrigger trigger = new RecordingEventTrigger { RegisterHook = (t, s) => t.Detach() };
        trigger.Actions.Add(action);

        trigger.Attach(source);

        Assert.IsNull(trigger.AssociatedObject);
        Assert.AreEqual(1, trigger.Registered.Count);
        Assert.AreEqual(1, trigger.Unregistered.Count, "The registration made while the trigger was detached should be undone.");

        source.FireStubEvent();

        Assert.AreEqual(0, action.ExecuteCount);

        trigger.Detach();

        Assert.AreEqual(1, trigger.Unregistered.Count);
    }

    [UITestMethod]
    public void DetachAndAttachAgain_DuringRegisterEvent_KeepsOneRegistration()
    {
        EventObjectStub source = new EventObjectStub();
        StubAction action = new StubAction();
        bool reattached = false;
        RecordingEventTrigger trigger = new RecordingEventTrigger();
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
        Assert.AreEqual(2, trigger.Registered.Count);
        Assert.AreEqual(1, trigger.Unregistered.Count, "The outer registration was made before the trigger was attached again, so it is undone.");

        source.FireStubEvent();

        Assert.AreEqual(1, action.ExecuteCount, "Only the registration of the second attach should be left.");

        trigger.Detach();
        source.FireStubEvent();

        Assert.AreEqual(2, trigger.Unregistered.Count);
        Assert.AreEqual(1, action.ExecuteCount);
    }

    public sealed class RecordingEventTrigger : EventTrigger<EventObjectStub>
    {
        public List<EventObjectStub> Registered { get; } = new List<EventObjectStub>();

        public List<EventObjectStub> Unregistered { get; } = new List<EventObjectStub>();

        public bool ThrowOnRegister { get; set; }

        public Action<RecordingEventTrigger, EventObjectStub> RegisterHook { get; set; }

        protected override void RegisterEvent(EventObjectStub source)
        {
            this.Registered.Add(source);

            if (this.ThrowOnRegister)
            {
                throw new InvalidOperationException("RegisterEvent failed.");
            }

            source.StubEvent += this.OnEvent;
            this.RegisterHook?.Invoke(this, source);
        }

        protected override void UnregisterEvent(EventObjectStub source)
        {
            this.Unregistered.Add(source);
            source.StubEvent -= this.OnEvent;
        }
    }
}
