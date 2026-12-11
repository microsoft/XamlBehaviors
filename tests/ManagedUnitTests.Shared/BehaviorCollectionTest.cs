// Copyright (c) Microsoft. All rights reserved. 
// Licensed under the MIT license. See LICENSE file in the project root for full license information. 

using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using Microsoft.Xaml.Interactivity;
#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
#endif

namespace ManagedUnitTests;

[TestClass]
public class BehaviorCollectionTest
{
    [UITestMethod]
    public void VectorChanged_NonBehaviorAdded_ExceptionThrown()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        behaviorCollection.Add(new StubBehavior());

        TestUtilities.AssertThrowsInvalidOperationException(() => behaviorCollection.Add(new TextBlock()));
    }

    [UITestMethod]
    public void VectorChanged_BehaviorChangedToNonBehavior_ExceptionThrown()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        behaviorCollection.Add(new StubBehavior());

        TestUtilities.AssertThrowsInvalidOperationException(() => behaviorCollection[0] = new ToggleSwitch());
    }

    [UITestMethod]
    public void VectorChanged_DuplicateAdd_ExceptionThrown()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        StubBehavior stub = new StubBehavior();
        behaviorCollection.Add(stub);

        TestUtilities.AssertThrowsInvalidOperationException(() => behaviorCollection.Add(stub));

    }

    [UITestMethod]
    public void VectorChanged_AddWhileNotAttached_AttachNotCalled()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        StubBehavior stub = new StubBehavior();
        behaviorCollection.Add(stub);

        TestUtilities.AssertNotAttached(stub);
    }

    [UITestMethod]
    public void VectorChanged_AddWhileAttached_AllAttached()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        behaviorCollection.Attach(new Button());

        behaviorCollection.Add(new StubBehavior());
        behaviorCollection.Add(new StubBehavior());
        behaviorCollection.Add(new StubBehavior());

        foreach (StubBehavior stub in behaviorCollection)
        {
            TestUtilities.AssertAttached(stub, behaviorCollection.AssociatedObject);
        }
    }

    [UITestMethod]
    public void VectorChanged_ReplaceWhileAttached_OldDetachedNewAttached()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        behaviorCollection.Attach(new Button());

        StubBehavior first = new StubBehavior();
        behaviorCollection.Add(first);

        StubBehavior second = new StubBehavior();

        behaviorCollection[0] = second;

        TestUtilities.AssertDetached(first);

        TestUtilities.AssertAttached(second, behaviorCollection.AssociatedObject);
    }


    [UITestMethod]
    public void VectorChanged_RemoveWhileNotAttached_DetachNotCalled()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();

        StubBehavior behavior = new StubBehavior();
        behaviorCollection.Add(behavior);
        behaviorCollection.Remove(behavior);

        TestUtilities.AssertNotDetached(behavior);
    }

    [UITestMethod]
    public void VectorChanged_RemoveWhileAttached_Detached()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        behaviorCollection.Attach(new ToggleSwitch());

        StubBehavior behavior = new StubBehavior();
        behaviorCollection.Add(behavior);
        behaviorCollection.Remove(behavior);

        TestUtilities.AssertDetached(behavior);
    }

    [UITestMethod]
    public void VectorChanged_ResetWhileNotAttached_DetachNotCalled()
    {
        StubBehavior[] behaviorArray = { new StubBehavior(), new StubBehavior(), new StubBehavior() };

        BehaviorCollection behaviorCollection = new BehaviorCollection();
        foreach (StubBehavior behavior in behaviorArray)
        {
            behaviorCollection.Add(behavior);
        }

        behaviorCollection.Clear();

        foreach (StubBehavior behavior in behaviorArray)
        {
            TestUtilities.AssertNotDetached(behavior);
        }
    }

    [UITestMethod]
    public void VectorChanged_ResetWhileAttached_AllDetached()
    {
        StubBehavior[] behaviorArray = { new StubBehavior(), new StubBehavior(), new StubBehavior() };

        BehaviorCollection behaviorCollection = new BehaviorCollection();
        behaviorCollection.Attach(new Button());

        foreach (StubBehavior behavior in behaviorArray)
        {
            behaviorCollection.Add(behavior);
        }

        behaviorCollection.Clear();

        foreach (StubBehavior behavior in behaviorArray)
        {
            TestUtilities.AssertDetached(behavior);
        }
    }

    [UITestMethod]
    public void Attach_MultipleBehaviors_AllAttached()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        behaviorCollection.Add(new StubBehavior());
        behaviorCollection.Add(new StubBehavior());
        behaviorCollection.Add(new StubBehavior());

        Button button = new Button();
        behaviorCollection.Attach(button);

        Assert.AreEqual(button, behaviorCollection.AssociatedObject, "Attach should set the AssociatedObject to the given parameter.");

        foreach (StubBehavior stub in behaviorCollection)
        {
            TestUtilities.AssertAttached(stub, button);
        }
    }

    [UITestMethod]
    public void Attach_Null_AttachNotCalledOnItems()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        behaviorCollection.Add(new StubBehavior());
        behaviorCollection.Add(new StubBehavior());
        behaviorCollection.Add(new StubBehavior());

        behaviorCollection.Attach(null);

        foreach (StubBehavior stub in behaviorCollection)
        {
            TestUtilities.AssertNotAttached(stub);
        }
    }

    [UITestMethod]
    public void Attach_MultipleObjects_ExceptionThrown()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        StubBehavior stub = new StubBehavior();
        behaviorCollection.Attach(new Button());

        TestUtilities.AssertThrowsInvalidOperationException(() => behaviorCollection.Attach(new StackPanel()));
    }

    [UITestMethod]
    public void Attach_NonNullThenNull_ExceptionThrown()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        behaviorCollection.Add(new StubBehavior());

        behaviorCollection.Attach(new Button());

        TestUtilities.AssertThrowsInvalidOperationException(() => behaviorCollection.Attach(null));
    }

    [UITestMethod]
    public void Attach_MultipleTimeSameObject_AttachCalledOnce()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection() { new StubBehavior() };

        Button button = new Button();
        behaviorCollection.Attach(button);
        behaviorCollection.Attach(button);

        // This method hard codes AttachCount == 1.
        TestUtilities.AssertAttached((StubBehavior)behaviorCollection[0], button);
    }

    [UITestMethod]
    public void Detach_NotAttached_DetachNotCalledOnItems()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection() { new StubBehavior() };

        behaviorCollection.Detach();

        TestUtilities.AssertNotDetached((StubBehavior)behaviorCollection[0]);
    }

    [UITestMethod]
    public void Detach_Attached_AllItemsDetached()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        behaviorCollection.Add(new StubBehavior());
        behaviorCollection.Add(new StubBehavior());
        behaviorCollection.Add(new StubBehavior());

        behaviorCollection.Attach(new Button());
        behaviorCollection.Detach();

        Assert.IsNull(behaviorCollection.AssociatedObject, "The AssociatedObject should be null after Detach.");

        foreach (StubBehavior behavior in behaviorCollection)
        {
            TestUtilities.AssertDetached(behavior);
        }
    }

    [UITestMethod]
    public void VectorChanged_RemoveAfterDetachAndAttach_Detached()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        Button button = new Button();
        StubBehavior behavior = new StubBehavior();
        behaviorCollection.Add(behavior);

        behaviorCollection.Attach(button);
        behaviorCollection.Detach();
        behaviorCollection.Attach(button);

        behaviorCollection.Remove(behavior);

        Assert.AreEqual(2, behavior.DetachCount, "The behavior should be detached when the collection is detached and when it's removed.");
        Assert.IsNull(behavior.AssociatedObject, "A detached behavior should have a null AssociatedObject.");
    }

    [UITestMethod]
    public void VectorChanged_ReplaceAfterDetachAndAttach_OldDetachedNewAttached()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        Button button = new Button();
        StubBehavior first = new StubBehavior();
        behaviorCollection.Add(first);

        behaviorCollection.Attach(button);
        behaviorCollection.Detach();
        behaviorCollection.Attach(button);

        StubBehavior second = new StubBehavior();
        behaviorCollection[0] = second;

        Assert.AreEqual(2, first.DetachCount, "The behavior should be detached when the collection is detached and when it's replaced.");
        Assert.IsNull(first.AssociatedObject, "The replaced behavior should be detached.");
        TestUtilities.AssertAttached(second, button);
    }

    [UITestMethod]
    public void VectorChanged_ChangesWhileDetached_AppliedWhenAttachedAgain()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        Button button = new Button();
        StubBehavior removed = new StubBehavior();
        behaviorCollection.Add(removed);

        behaviorCollection.Attach(button);
        behaviorCollection.Detach();

        StubBehavior added = new StubBehavior();
        behaviorCollection.Add(added);
        behaviorCollection.Remove(removed);

        behaviorCollection.Attach(button);

        TestUtilities.AssertAttached(added, button);
        Assert.IsNull(removed.AssociatedObject, "A behavior removed while detached should not be attached again.");
        Assert.AreEqual(1, removed.DetachCount, "A behavior removed while detached should not be detached again.");
    }

    [UITestMethod]
    public void VectorChanged_AddAfterDetachAndAttach_Attached()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection() { new StubBehavior() };
        Button button = new Button();

        behaviorCollection.Attach(button);
        behaviorCollection.Detach();
        behaviorCollection.Attach(button);

        StubBehavior added = new StubBehavior();
        behaviorCollection.Add(added);

        TestUtilities.AssertAttached(added, button);
    }

    [UITestMethod]
    public void VectorChanged_ResetAfterDetachAndAttach_AllDetached()
    {
        StubBehavior[] behaviorArray = { new StubBehavior(), new StubBehavior() };

        BehaviorCollection behaviorCollection = new BehaviorCollection();
        Button button = new Button();

        foreach (StubBehavior behavior in behaviorArray)
        {
            behaviorCollection.Add(behavior);
        }

        behaviorCollection.Attach(button);
        behaviorCollection.Detach();
        behaviorCollection.Attach(button);
        behaviorCollection.Clear();

        foreach (StubBehavior behavior in behaviorArray)
        {
            Assert.AreEqual(2, behavior.DetachCount, "The behavior should be detached when the collection is detached and when it's cleared.");
            Assert.IsNull(behavior.AssociatedObject, "A detached behavior should have a null AssociatedObject.");
        }
    }

    [UITestMethod]
    public void VectorChanged_DuplicateAddAfterDetachAndAttach_ExceptionThrown()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        Button button = new Button();
        StubBehavior behavior = new StubBehavior();
        behaviorCollection.Add(behavior);

        behaviorCollection.Attach(button);
        behaviorCollection.Detach();
        behaviorCollection.Attach(button);

        TestUtilities.AssertThrowsInvalidOperationException(() => behaviorCollection.Add(behavior));
    }

    [UITestMethod]
    public void Add_BehaviorRemovesItselfInOnAttached_RemovedAndDetached()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        Button button = new Button();
        behaviorCollection.Attach(button);

        StubBehavior kept = new StubBehavior();
        HookBehavior remover = new HookBehavior { AttachedHook = behavior => behaviorCollection.Remove(behavior) };
        behaviorCollection.Add(kept);
        behaviorCollection.Add(remover);

        Assert.AreEqual(1, behaviorCollection.Count, "The behavior should have removed itself.");
        Assert.AreSame(kept, behaviorCollection[0]);
        Assert.AreEqual(1, remover.OnDetachingCount, "The behavior should be detached when it removes itself.");
        Assert.IsNull(remover.AssociatedObject);
        TestUtilities.AssertAttached(kept, button);
        AssertEachRemovalDetachesOnlyThatBehavior(behaviorCollection, button);
    }

    [UITestMethod]
    public void Attach_BehaviorRemovesItselfInOnAttached_OthersStillAttached()
    {
        StubBehavior first = new StubBehavior();
        HookBehavior remover = new HookBehavior();
        StubBehavior last = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { first, remover, last };
        remover.AttachedHook = behavior => behaviorCollection.Remove(behavior);

        Button button = new Button();
        behaviorCollection.Attach(button);

        Assert.AreEqual(2, behaviorCollection.Count, "The behavior should have removed itself.");
        Assert.AreEqual(1, remover.OnDetachingCount, "The behavior should be detached when it removes itself.");
        Assert.IsNull(remover.AssociatedObject);
        TestUtilities.AssertAttached(first, button);
        TestUtilities.AssertAttached(last, button);
        AssertEachRemovalDetachesOnlyThatBehavior(behaviorCollection, button);
    }

    [UITestMethod]
    public void Attach_BehaviorRemovesNotYetAttachedBehavior_RemovedOneNeverAttached()
    {
        StubBehavior removed = new StubBehavior();
        HookBehavior remover = new HookBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { remover, removed };
        remover.AttachedHook = behavior => behaviorCollection.Remove(removed);

        behaviorCollection.Attach(new Button());

        Assert.AreEqual(1, behaviorCollection.Count);
        TestUtilities.AssertNotAttached(removed);
        TestUtilities.AssertNotDetached(removed);
    }

    [UITestMethod]
    public void Add_BehaviorAddsAnotherInOnAttached_BothAttached()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        Button button = new Button();
        behaviorCollection.Attach(button);

        StubBehavior added = new StubBehavior();
        HookBehavior adder = new HookBehavior { AttachedHook = behavior => behaviorCollection.Add(added) };
        behaviorCollection.Add(adder);

        Assert.AreEqual(2, behaviorCollection.Count);
        Assert.AreSame(adder, behaviorCollection[0]);
        Assert.AreSame(added, behaviorCollection[1]);
        Assert.AreEqual(1, adder.OnAttachedCount);
        TestUtilities.AssertAttached(added, button);
        AssertEachRemovalDetachesOnlyThatBehavior(behaviorCollection, button);
    }

    [UITestMethod]
    public void Attach_BehaviorAddsAnother_AddedAttachedOnce()
    {
        StubBehavior added = new StubBehavior();
        HookBehavior adder = new HookBehavior();
        StubBehavior other = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { adder, other };
        adder.AttachedHook = behavior => behaviorCollection.Add(added);

        Button button = new Button();
        behaviorCollection.Attach(button);

        Assert.AreEqual(3, behaviorCollection.Count);
        TestUtilities.AssertAttached(other, button);
        TestUtilities.AssertAttached(added, button);
    }

    [UITestMethod]
    public void Attach_BehaviorRemovesEarlierBehavior_LaterBehaviorStillAttached()
    {
        StubBehavior removed = new StubBehavior();
        HookBehavior remover = new HookBehavior();
        StubBehavior last = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { removed, remover, last };
        remover.AttachedHook = behavior => behaviorCollection.Remove(removed);

        Button button = new Button();
        behaviorCollection.Attach(button);

        Assert.AreEqual(2, behaviorCollection.Count);
        TestUtilities.AssertDetached(removed);
        TestUtilities.AssertAttached(last, button);
    }

    [UITestMethod]
    public void Detach_BehaviorRemovesAnotherBehavior_RemovedOneDetachedOnce()
    {
        StubBehavior first = new StubBehavior();
        HookBehavior remover = new HookBehavior();
        StubBehavior removed = new StubBehavior();
        StubBehavior last = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { first, remover, removed, last };
        remover.DetachingHook = behavior => behaviorCollection.Remove(removed);

        behaviorCollection.Attach(new Button());
        behaviorCollection.Detach();

        Assert.IsNull(behaviorCollection.AssociatedObject);
        Assert.AreEqual(3, behaviorCollection.Count);
        TestUtilities.AssertDetached(first);
        TestUtilities.AssertDetached(removed);
        TestUtilities.AssertDetached(last);
        Assert.IsNull(remover.AssociatedObject);
    }

    [UITestMethod]
    public void Detach_BehaviorRemovesEarlierBehavior_LaterBehaviorStillDetached()
    {
        StubBehavior removed = new StubBehavior();
        HookBehavior remover = new HookBehavior();
        StubBehavior last = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { removed, remover, last };
        remover.DetachingHook = behavior => behaviorCollection.Remove(removed);

        behaviorCollection.Attach(new Button());
        behaviorCollection.Detach();

        Assert.AreEqual(2, behaviorCollection.Count);
        TestUtilities.AssertDetached(removed);
        TestUtilities.AssertDetached(last);
        Assert.IsNull(remover.AssociatedObject);
    }

    [UITestMethod]
    public void Detach_BehaviorAddsAnotherBehavior_AddedOneNotAttached()
    {
        StubBehavior added = new StubBehavior();
        HookBehavior adder = new HookBehavior();
        StubBehavior last = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { adder, last };
        adder.DetachingHook = behavior => behaviorCollection.Add(added);

        behaviorCollection.Attach(new Button());
        behaviorCollection.Detach();

        Assert.AreEqual(3, behaviorCollection.Count);
        TestUtilities.AssertNotAttached(added);
        TestUtilities.AssertDetached(last);
    }

    [UITestMethod]
    public void Detach_BehaviorClearsCollection_AllDetached()
    {
        StubBehavior first = new StubBehavior();
        HookBehavior clearer = new HookBehavior();
        StubBehavior last = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { first, clearer, last };
        clearer.DetachingHook = behavior => behaviorCollection.Clear();

        behaviorCollection.Attach(new Button());
        behaviorCollection.Detach();

        Assert.AreEqual(0, behaviorCollection.Count);
        Assert.IsNull(behaviorCollection.AssociatedObject);
        TestUtilities.AssertDetached(first);
        TestUtilities.AssertDetached(last);
    }

    [UITestMethod]
    public void EmptyCollection_AttachClearDetach_StateTrackedAndBehaviorsAddedLaterWork()
    {
        BehaviorCollection behaviorCollection = new BehaviorCollection();
        Button button = new Button();

        behaviorCollection.Attach(button);
        behaviorCollection.Clear();

        Assert.AreSame(button, behaviorCollection.AssociatedObject);

        StubBehavior added = new StubBehavior();
        behaviorCollection.Add(added);

        TestUtilities.AssertAttached(added, button);

        behaviorCollection.Clear();
        behaviorCollection.Detach();

        TestUtilities.AssertDetached(added);
        Assert.IsNull(behaviorCollection.AssociatedObject);

        behaviorCollection.Detach();

        Assert.IsNull(behaviorCollection.AssociatedObject);
    }

    [UITestMethod]
    public void Detach_BehaviorDetachesCollectionAgain_IgnoredAndDetachedOnce()
    {
        HookBehavior detacher = new HookBehavior();
        StubBehavior last = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { detacher, last };
        Button button = new Button();

        // Guarded, so that the pre-fix code fails here instead of overflowing the stack
        detacher.DetachingHook = behavior =>
        {
            if (detacher.OnDetachingCount == 1)
            {
                behaviorCollection.Detach();

                Assert.AreSame(button, behaviorCollection.AssociatedObject, "The nested detach should not clear the AssociatedObject.");
            }
        };

        behaviorCollection.Attach(button);
        behaviorCollection.Detach();

        Assert.AreEqual(1, detacher.OnDetachingCount, "OnDetaching should only be called once.");
        Assert.IsNull(behaviorCollection.AssociatedObject);
        TestUtilities.AssertDetached(last);
    }

    [UITestMethod]
    public void Detach_BehaviorRemovesCollectionFromElement_DetachedOnce()
    {
        HookBehavior remover = new HookBehavior();
        StubBehavior last = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { remover, last };
        Button button = new Button();
        Interaction.SetBehaviors(button, behaviorCollection);

        // Setting the property to null detaches the old collection, which is already being detached
        remover.DetachingHook = behavior =>
        {
            if (remover.OnDetachingCount == 1)
            {
                Interaction.SetBehaviors(button, null);
            }
        };

        behaviorCollection.Detach();

        Assert.AreEqual(1, remover.OnDetachingCount, "OnDetaching should only be called once.");
        Assert.IsNull(behaviorCollection.AssociatedObject);
        Assert.IsNull(button.GetValue(Interaction.BehaviorsProperty));
        TestUtilities.AssertDetached(last);
    }

    [UITestMethod]
    public void Attach_BehaviorRemovesAndAddsAnotherBack_AttachedOnce()
    {
        StubBehavior stub = new StubBehavior();
        HookBehavior hook = new HookBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { hook, stub };
        hook.AttachedHook = behavior =>
        {
            behaviorCollection.Remove(stub);
            behaviorCollection.Add(stub);
        };

        Button button = new Button();
        behaviorCollection.Attach(button);

        Assert.AreEqual(2, behaviorCollection.Count);
        TestUtilities.AssertAttached(stub, button);
    }

    [UITestMethod]
    public void Clear_BehaviorAddsLaterBehaviorBack_StaysAttached()
    {
        HookBehavior first = new HookBehavior();
        StubBehavior later = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { first, later };
        first.DetachingHook = behavior => behaviorCollection.Add(later);

        Button button = new Button();
        behaviorCollection.Attach(button);
        behaviorCollection.Clear();

        Assert.AreEqual(1, behaviorCollection.Count);
        Assert.AreSame(later, behaviorCollection[0]);
        TestUtilities.AssertAttached(later, button);
        TestUtilities.AssertNotDetached(later);
    }

    [UITestMethod]
    public void Detach_BehaviorMovesAnotherToOtherCollection_StaysAttachedToNewOwner()
    {
        HookBehavior mover = new HookBehavior();
        StubBehavior moved = new StubBehavior();
        BehaviorCollection source = new BehaviorCollection { mover, moved };
        BehaviorCollection destination = new BehaviorCollection();
        Button sourceButton = new Button();
        Button destinationButton = new Button();
        destination.Attach(destinationButton);
        mover.DetachingHook = behavior =>
        {
            source.Remove(moved);
            destination.Add(moved);
        };

        source.Attach(sourceButton);
        source.Detach();

        Assert.AreEqual(1, source.Count);
        Assert.AreSame(moved, destination[0]);
        Assert.AreSame(destinationButton, moved.AssociatedObject);
        Assert.AreEqual(2, moved.AttachCount);
        Assert.AreEqual(1, moved.DetachCount);
    }

    [UITestMethod]
    public void Detach_BehaviorThrows_ExceptionPropagatesAndCollectionUsable()
    {
        StubBehavior first = new StubBehavior();
        HookBehavior thrower = new HookBehavior { DetachingHook = behavior => throw new InvalidOperationException("detaching") };
        StubBehavior last = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { first, thrower, last };
        Button button = new Button();
        behaviorCollection.Attach(button);

        InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(() => behaviorCollection.Detach());

        Assert.AreEqual("detaching", exception.Message);
        Assert.AreSame(button, behaviorCollection.AssociatedObject, "A detach that threw leaves the collection attached, as it always did.");
        TestUtilities.AssertDetached(first);

        // The detaching state doesn't leak, so a behavior added afterwards is attached
        StubBehavior added = new StubBehavior();
        behaviorCollection.Add(added);

        TestUtilities.AssertAttached(added, button);
    }

    [UITestMethod]
    public void Detach_Attached_CollectionAssociatedObjectAvailableInOnDetaching()
    {
        Button button = new Button();
        DependencyObject seen = null;
        HookBehavior behavior = new HookBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { behavior };
        behavior.DetachingHook = _ => seen = behaviorCollection.AssociatedObject;
        behaviorCollection.Attach(button);

        behaviorCollection.Detach();

        Assert.AreSame(button, seen);
        Assert.IsNull(behaviorCollection.AssociatedObject);
    }

    [UITestMethod]
    public void Attach_BehaviorThrows_ExceptionPropagatesAndCollectionUsable()
    {
        StubBehavior first = new StubBehavior();
        HookBehavior thrower = new HookBehavior { AttachedHook = behavior => throw new InvalidOperationException("attaching") };
        StubBehavior last = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { first, thrower, last };
        Button button = new Button();

        InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(() => behaviorCollection.Attach(button));

        Assert.AreEqual("attaching", exception.Message);
        Assert.AreSame(button, behaviorCollection.AssociatedObject);
        TestUtilities.AssertAttached(first, button);

        StubBehavior added = new StubBehavior();
        behaviorCollection.Add(added);

        TestUtilities.AssertAttached(added, button);

        behaviorCollection.RemoveAt(3);

        TestUtilities.AssertDetached(added);
    }

    [UITestMethod]
    public void Add_BehaviorThrowsInOnAttached_KeptInCollectionAndStateConsistent()
    {
        StubBehavior first = new StubBehavior();
        HookBehavior thrower = new HookBehavior { AttachedHook = behavior => throw new InvalidOperationException("attaching") };
        BehaviorCollection behaviorCollection = new BehaviorCollection { first };
        Button button = new Button();
        behaviorCollection.Attach(button);

        TestUtilities.AssertThrowsInvalidOperationException(() => behaviorCollection.Add(thrower));

        // The exception came from the hook, not from the validation of the item
        Assert.AreEqual(1, thrower.OnAttachedCount);
        Assert.AreEqual(2, behaviorCollection.Count);
        Assert.AreSame(thrower, behaviorCollection[1]);

        StubBehavior last = new StubBehavior();
        behaviorCollection.Add(last);

        TestUtilities.AssertAttached(last, button);

        behaviorCollection.Detach();

        Assert.AreEqual(1, thrower.OnDetachingCount);
        TestUtilities.AssertDetached(first);
        TestUtilities.AssertDetached(last);
    }

    [UITestMethod]
    public void Clear_BehaviorThrowsInOnDetaching_ExceptionPropagatesAndCollectionUsable()
    {
        StubBehavior first = new StubBehavior();
        HookBehavior thrower = new HookBehavior { DetachingHook = behavior => throw new InvalidOperationException("detaching") };
        StubBehavior last = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { first, thrower, last };
        Button button = new Button();
        behaviorCollection.Attach(button);

        TestUtilities.AssertThrowsInvalidOperationException(() => behaviorCollection.Clear());

        // The exception came from the hook, not from the validation of an item
        Assert.AreEqual(1, thrower.OnDetachingCount);
        Assert.AreEqual(0, behaviorCollection.Count);
        TestUtilities.AssertDetached(first);

        // The collection stays consistent, so a behavior that was in it can be added again
        behaviorCollection.Add(first);

        Assert.AreEqual(2, first.AttachCount);
        Assert.AreSame(button, first.AssociatedObject);
    }

    [UITestMethod]
    public void Clear_BehaviorAddsAnotherDuringDetach_AddedAttachedOnce()
    {
        StubBehavior added = new StubBehavior();
        HookBehavior adder = new HookBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { adder };
        adder.DetachingHook = behavior => behaviorCollection.Add(added);
        Button button = new Button();
        behaviorCollection.Attach(button);

        behaviorCollection.Clear();

        Assert.AreEqual(1, behaviorCollection.Count);
        Assert.AreSame(added, behaviorCollection[0]);
        TestUtilities.AssertAttached(added, button);
    }

    [UITestMethod]
    public void VectorChanged_ReplaceWhileOldBehaviorThrowsInOnDetaching_ExceptionPropagatesAndCollectionUsable()
    {
        HookBehavior thrower = new HookBehavior { DetachingHook = behavior => throw new InvalidOperationException("detaching") };
        BehaviorCollection behaviorCollection = new BehaviorCollection { thrower };
        Button button = new Button();
        behaviorCollection.Attach(button);
        StubBehavior replacement = new StubBehavior();

        TestUtilities.AssertThrowsInvalidOperationException(() => behaviorCollection[0] = replacement);

        // The replacement is valid, so the exception came from the hook
        Assert.AreEqual(1, thrower.OnDetachingCount);
        Assert.AreEqual(1, behaviorCollection.Count);
        Assert.AreSame(replacement, behaviorCollection[0]);

        // The mirror holds the replacement, so removing it doesn't detach the old behavior again
        behaviorCollection.RemoveAt(0);

        Assert.AreEqual(1, thrower.OnDetachingCount);
    }

    [UITestMethod]
    public void VectorChanged_ReplaceWhileOldBehaviorRemovesNewOneInOnDetaching_NewNotAttached()
    {
        HookBehavior remover = new HookBehavior();
        StubBehavior replacement = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { remover };
        remover.DetachingHook = behavior => behaviorCollection.Remove(replacement);
        behaviorCollection.Attach(new Button());

        behaviorCollection[0] = replacement;

        Assert.AreEqual(0, behaviorCollection.Count);
        TestUtilities.AssertNotAttached(replacement);
    }

    [UITestMethod]
    public void VectorChanged_NonBehaviorAdded_StaysInCollectionAndLaterChangesMapCorrectly()
    {
        StubBehavior first = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { first };
        Button button = new Button();
        behaviorCollection.Attach(button);

        TestUtilities.AssertThrowsInvalidOperationException(() => behaviorCollection.Add(new TextBlock()));

        Assert.AreEqual(2, behaviorCollection.Count);

        StubBehavior added = new StubBehavior();
        behaviorCollection.Add(added);

        TestUtilities.AssertAttached(added, button);
        AssertEachRemovalDetachesOnlyThatBehavior(behaviorCollection, button);
    }

    [UITestMethod]
    public void VectorChanged_NonBehaviorInsertedAtFront_LaterChangesMapCorrectly()
    {
        StubBehavior first = new StubBehavior();
        StubBehavior second = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { first, second };

        TestUtilities.AssertThrowsInvalidOperationException(() => behaviorCollection.Insert(0, new TextBlock()));

        Assert.AreEqual(3, behaviorCollection.Count);
        Assert.AreSame(first, behaviorCollection[1]);
        Assert.AreSame(second, behaviorCollection[2]);

        Button button = new Button();
        behaviorCollection.Attach(button);

        TestUtilities.AssertAttached(first, button);
        TestUtilities.AssertAttached(second, button);
        AssertEachRemovalDetachesOnlyThatBehavior(behaviorCollection, button);
    }

    [UITestMethod]
    public void VectorChanged_DuplicateAdd_FirstStaysAttachedAndLaterChangesMapCorrectly()
    {
        StubBehavior first = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { first };
        Button button = new Button();
        behaviorCollection.Attach(button);

        TestUtilities.AssertThrowsInvalidOperationException(() => behaviorCollection.Add(first));

        Assert.AreEqual(2, behaviorCollection.Count);
        TestUtilities.AssertAttached(first, button);
        TestUtilities.AssertNotDetached(first);

        StubBehavior added = new StubBehavior();
        behaviorCollection.Add(added);

        TestUtilities.AssertAttached(added, button);

        behaviorCollection.RemoveAt(2);

        TestUtilities.AssertDetached(added);

        behaviorCollection.RemoveAt(1);

        TestUtilities.AssertNotDetached(first);

        behaviorCollection.RemoveAt(0);

        TestUtilities.AssertDetached(first);
    }

    [UITestMethod]
    public void VectorChanged_ReplaceWithNonBehavior_OldDetachedAndLaterChangesMapCorrectly()
    {
        StubBehavior first = new StubBehavior();
        StubBehavior second = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { first, second };
        Button button = new Button();
        behaviorCollection.Attach(button);

        TestUtilities.AssertThrowsInvalidOperationException(() => behaviorCollection[0] = new ToggleSwitch());

        Assert.AreEqual(2, behaviorCollection.Count);
        TestUtilities.AssertDetached(first);
        TestUtilities.AssertAttached(second, button);

        behaviorCollection.Detach();
        behaviorCollection.Attach(button);

        Assert.AreEqual(2, second.AttachCount);

        behaviorCollection.RemoveAt(1);

        Assert.AreEqual(2, second.DetachCount);
    }

    [UITestMethod]
    public void VectorChanged_ReplaceWithDuplicate_OldDetachedAndDuplicateStaysAttached()
    {
        StubBehavior first = new StubBehavior();
        StubBehavior second = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { first, second };
        Button button = new Button();
        behaviorCollection.Attach(button);

        TestUtilities.AssertThrowsInvalidOperationException(() => behaviorCollection[0] = second);

        TestUtilities.AssertDetached(first);
        TestUtilities.AssertAttached(second, button);

        // The rejected slot is skipped, so the duplicate is only attached and detached once
        behaviorCollection.Detach();
        behaviorCollection.Attach(button);

        Assert.AreEqual(2, second.AttachCount);
        Assert.AreEqual(1, second.DetachCount);

        behaviorCollection.RemoveAt(0);

        Assert.AreEqual(1, second.DetachCount);

        behaviorCollection.RemoveAt(0);

        Assert.AreEqual(2, second.DetachCount);
    }

    [UITestMethod]
    public void VectorChanged_ReplaceWithSameBehavior_ExceptionThrownAndOldDetached()
    {
        StubBehavior first = new StubBehavior();
        BehaviorCollection behaviorCollection = new BehaviorCollection { first };
        Button button = new Button();
        behaviorCollection.Attach(button);

        TestUtilities.AssertThrowsInvalidOperationException(() => behaviorCollection[0] = first);

        Assert.AreEqual(1, behaviorCollection.Count);
        TestUtilities.AssertDetached(first);

        StubBehavior added = new StubBehavior();
        behaviorCollection.Add(added);

        TestUtilities.AssertAttached(added, button);
    }

    // Checks that the events still map to the right behaviors, which means the collection and its mirror are in sync
    private static void AssertEachRemovalDetachesOnlyThatBehavior(BehaviorCollection behaviorCollection, DependencyObject expectedAssociatedObject)
    {
        while (behaviorCollection.Count > 0)
        {
            IBehavior removed = behaviorCollection[0] as IBehavior;
            behaviorCollection.RemoveAt(0);

            if (removed != null)
            {
                Assert.IsNull(removed.AssociatedObject, "The removed behavior should be detached.");
            }

            foreach (IBehavior remaining in behaviorCollection.OfType<IBehavior>())
            {
                Assert.AreSame(expectedAssociatedObject, remaining.AssociatedObject, "A behavior that was not removed should stay attached.");
            }
        }
    }
}
