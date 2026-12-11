// Copyright (c) Microsoft. All rights reserved. 
// Licensed under the MIT license. See LICENSE file in the project root for full license information. 

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xaml.Interactivity;
#if NET8_0_OR_GREATER
using WinRT;
#endif
#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
#endif

namespace ManagedUnitTests;

public enum HookKind
{
    Loaded,
    Unloaded
}

/// <summary>
/// The state of a <see cref="RecordingBehavior"/> when one of its hooks was called.
/// </summary>
public sealed class HookCall
{
    public HookKind Kind { get; set; }

    public int ThreadId { get; set; }

    public bool IsAssociatedObjectLoaded { get; set; }

    public bool HasAssociatedObject { get; set; }
}

public sealed class HookException : Exception
{
}

/// <summary>
/// Records its hooks, and can run an action or throw in them. It is also used in markup.
/// </summary>
public class RecordingBehavior : LoadedDependentBehavior<FrameworkElement>
{
    public List<HookCall> Calls { get; } = new List<HookCall>();

    public Action<RecordingBehavior> LoadedAction { get; set; }

    public Action<RecordingBehavior> UnloadedAction { get; set; }

    public bool ThrowOnLoaded { get; set; }

    public bool ThrowOnUnloaded { get; set; }

    public bool ReportedLoaded
    {
        get { return this.IsAssociatedObjectLoaded; }
    }

    protected override void OnAssociatedObjectLoaded()
    {
        this.Record(HookKind.Loaded);

        this.LoadedAction?.Invoke(this);

        if (this.ThrowOnLoaded)
        {
            throw new HookException();
        }
    }

    protected override void OnAssociatedObjectUnloaded()
    {
        this.Record(HookKind.Unloaded);

        this.UnloadedAction?.Invoke(this);

        if (this.ThrowOnUnloaded)
        {
            throw new HookException();
        }
    }

    private void Record(HookKind kind)
    {
        this.Calls.Add(new HookCall
        {
            Kind = kind,
            ThreadId = Environment.CurrentManagedThreadId,
            IsAssociatedObjectLoaded = this.IsAssociatedObjectLoaded,
            HasAssociatedObject = this.AssociatedObject != null
        });
    }
}

public sealed class LoadedOnlyBehavior : LoadedDependentBehavior<FrameworkElement>
{
    public int LoadedCount { get; private set; }

    protected override void OnAssociatedObjectLoaded()
    {
        this.LoadedCount++;
    }
}

public sealed class UnloadedOnlyBehavior : LoadedDependentBehavior<FrameworkElement>
{
    public int UnloadedCount { get; private set; }

    protected override void OnAssociatedObjectUnloaded()
    {
        this.UnloadedCount++;
    }
}

public sealed class ButtonOnlyBehavior : LoadedDependentBehavior<Button>
{
    public int HookCount { get; private set; }

    protected override void OnAssociatedObjectLoaded()
    {
        this.HookCount++;
    }

    protected override void OnAssociatedObjectUnloaded()
    {
        this.HookCount++;
    }
}

[TestClass]
public class LoadedDependentBehaviorTest
{
    // Long enough for the Loaded and Unloaded events that the platform raises for the next tick, when a test checks that nothing else happens
    private const int QuietPeriodMilliseconds = 300;

    public TestContext TestContext { get; set; }

    private enum RemoveMode
    {
        RemoveFromParent,
        ClosePopup
    }

    /// <summary>
    /// Counts the Loaded and Unloaded events of an element. Its handlers are subscribed first, so they run before the ones of a behavior.
    /// </summary>
    private sealed class LifetimeTracker
    {
        public LifetimeTracker(FrameworkElement element)
        {
            element.Loaded += (sender, args) => this.Loaded++;
            element.Unloaded += (sender, args) =>
            {
                this.Unloaded++;

                // Raised for an element that is in the tree again
                if (TestUtilities.IsLoadedSupported && element.IsLoaded)
                {
                    this.StaleUnloaded++;
                }
            };
        }

        public int Loaded { get; private set; }

        public int Unloaded { get; private set; }

        public int StaleUnloaded { get; private set; }
    }

    /// <summary>
    /// Loads and unloads an element by adding it to and removing it from a popup that is open.
    /// </summary>
    private sealed class Stage
    {
        private readonly Border _border = new Border();
        private readonly Popup _popup;

        public Stage()
        {
            this._popup = TestUtilities.CreatePopup(this._border);
        }

        public void Add(UIElement element)
        {
            this._border.Child = element;
            this._popup.IsOpen = true;
        }

        public void RemoveFromParent()
        {
            this._border.Child = null;
        }

        public void Close()
        {
            this._popup.IsOpen = false;
        }

        public void Reopen()
        {
            this._popup.IsOpen = true;
        }

        public void Remove(RemoveMode mode)
        {
            if (mode == RemoveMode.RemoveFromParent)
            {
                this.RemoveFromParent();
            }
            else
            {
                this.Close();
            }
        }

        public void AddBack(RemoveMode mode, UIElement element)
        {
            if (mode == RemoveMode.RemoveFromParent)
            {
                this.Add(element);
            }
            else
            {
                this.Reopen();
            }
        }
    }

    private static void AssertWellFormed(RecordingBehavior behavior)
    {
        int threadId = Environment.CurrentManagedThreadId;

        for (int i = 0; i < behavior.Calls.Count; i++)
        {
            HookCall call = behavior.Calls[i];
            HookKind expected = i % 2 == 0 ? HookKind.Loaded : HookKind.Unloaded;

            Assert.AreEqual(expected, call.Kind, "The hooks should strictly alternate, starting with Loaded (call " + i + ").");
            Assert.AreEqual(threadId, call.ThreadId, "The hooks should run on the UI thread (call " + i + ").");
            Assert.IsTrue(call.HasAssociatedObject, "The AssociatedObject should be set in the hooks (call " + i + ").");
            Assert.AreEqual(call.Kind == HookKind.Loaded, call.IsAssociatedObjectLoaded, "IsAssociatedObjectLoaded should be true in the loaded hook and false in the unloaded one (call " + i + ").");
        }

        Assert.AreEqual(behavior.Calls.Count % 2 == 1, behavior.ReportedLoaded, "The behavior should report to be loaded between a loaded hook and the unloaded one.");
    }

    private static void AssertCalls(RecordingBehavior behavior, params HookKind[] expected)
    {
        AssertWellFormed(behavior);

        string actualText = string.Join(",", behavior.Calls.ConvertAll(call => call.Kind.ToString()));
        string expectedText = string.Join(",", Array.ConvertAll(expected, kind => kind.ToString()));

        Assert.AreEqual(expectedText, actualText, "The hooks that were called are not the expected ones.");
    }

    private static async Task WaitForCallsAsync(RecordingBehavior behavior, int count)
    {
        await TestUtilities.WaitUntilAsync(() => behavior.Calls.Count >= count, "The behavior should have had " + count + " hooks called, but it had " + behavior.Calls.Count + ".");
    }

    [TestMethod]
    public Task Attach_ElementAlreadyLoaded_RunsLoadedHookDuringAttach()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            LifetimeTracker tracker = new LifetimeTracker(element);
            RecordingBehavior behavior = new RecordingBehavior();
            Stage stage = new Stage();

            try
            {
                stage.Add(element);
                await TestUtilities.WaitUntilAsync(() => tracker.Loaded == 1, "The element should be loaded.");

                behavior.Attach(element);

                AssertCalls(behavior, HookKind.Loaded);

                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded);
                Assert.AreEqual(1, tracker.Loaded);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Attach_ElementAlreadyLoadedWithoutOtherLoadedHandlers_RunsLoadedHookOnce()
    {
        if (!TestUtilities.IsLoadedSupported)
        {
            Assert.Inconclusive("This test requires FrameworkElement.IsLoaded.");
        }

        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            RecordingBehavior behavior = new RecordingBehavior();
            Stage stage = new Stage();

            try
            {
                stage.Add(element);
                await TestUtilities.WaitUntilAsync(() => element.IsLoaded, "The element should be loaded.");

                // The behavior is the only one that subscribes to Loaded, so it is the first handler of the element
                behavior.Attach(element);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Reattach_InTheSameTickWithoutOtherLoadedHandlers_PairingIsKept()
    {
        if (!TestUtilities.IsLoadedSupported)
        {
            Assert.Inconclusive("This test requires FrameworkElement.IsLoaded.");
        }

        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            RecordingBehavior behavior = new RecordingBehavior();
            Stage stage = new Stage();

            try
            {
                stage.Add(element);
                await TestUtilities.WaitUntilAsync(() => element.IsLoaded, "The element should be loaded.");

                // The last handler of Loaded is removed and added back, as it could be for a platform that raises the event again for that
                behavior.Attach(element);
                behavior.Detach();
                behavior.Attach(element);
                await Task.Delay(2 * QuietPeriodMilliseconds);

                this.TestContext.WriteLine("Hooks: " + string.Join(",", behavior.Calls.ConvertAll(call => call.Kind.ToString())));

                AssertWellFormed(behavior);
                Assert.IsTrue(behavior.ReportedLoaded, "The element is loaded, so the behavior should be.");
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Attach_ElementAlreadyLoaded_OtherElementsLoadingLater_DoesNotRunHooksAgain()
    {
        if (!TestUtilities.IsLoadedSupported)
        {
            Assert.Inconclusive("This test requires FrameworkElement.IsLoaded.");
        }

        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            RecordingBehavior behavior = new RecordingBehavior();
            Stage stage = new Stage();
            Stage otherStage = new Stage();

            try
            {
                stage.Add(element);
                await TestUtilities.WaitUntilAsync(() => element.IsLoaded, "The element should be loaded.");

                behavior.Attach(element);

                // The platform queues elements that get a handler of Loaded, and raises the event for the queue when other elements are loaded.
                // This checks that the element does not get the event again, which would run the hooks again.
                for (int i = 0; i < 3; i++)
                {
                    Button other = new Button();
                    int otherLoaded = 0;
                    other.Loaded += (sender, args) => otherLoaded++;
                    otherStage.Add(other);
                    await TestUtilities.WaitUntilAsync(() => otherLoaded == 1, "The other element should be loaded.");
                    otherStage.RemoveFromParent();
                    await Task.Delay(100);
                }

                this.TestContext.WriteLine("Hooks: " + string.Join(",", behavior.Calls.ConvertAll(call => call.Kind.ToString())));

                AssertCalls(behavior, HookKind.Loaded);
            }
            finally
            {
                stage.Close();
                otherStage.Close();
            }
        });
    }

    [TestMethod]
    public Task Attach_BeforeLoad_RunsLoadedHookOnceWhenLoaded()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            RecordingBehavior behavior = new RecordingBehavior();
            Stage stage = new Stage();

            try
            {
                behavior.Attach(element);

                AssertCalls(behavior);

                stage.Add(element);
                await WaitForCallsAsync(behavior, 1);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Attach_WhileLoadedEventIsPending_RunsLoadedHookOnce()
    {
        if (!TestUtilities.IsLoadedSupported)
        {
            Assert.Inconclusive("This platform can't tell that the Loaded event of an element is still pending.");
        }

        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();

            // The event is only pending for an element that has a handler for it
            LifetimeTracker tracker = new LifetimeTracker(element);
            RecordingBehavior behavior = new RecordingBehavior();
            Stage stage = new Stage();

            try
            {
                stage.Add(element);

                Assert.IsFalse(element.IsLoaded, "The Loaded event of the element should be pending.");

                behavior.Attach(element);

                AssertCalls(behavior);

                await WaitForCallsAsync(behavior, 1);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded);
                Assert.AreEqual(1, tracker.Loaded);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task ManualAttach_LoadAndUnloadCycles_HooksArePaired()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            RecordingBehavior behavior = new RecordingBehavior();
            Stage stage = new Stage();

            try
            {
                behavior.Attach(element);

                for (int i = 0; i < 3; i++)
                {
                    stage.Add(element);
                    await WaitForCallsAsync(behavior, i * 2 + 1);

                    Assert.IsTrue(behavior.ReportedLoaded);

                    stage.RemoveFromParent();
                    await WaitForCallsAsync(behavior, i * 2 + 2);

                    Assert.IsFalse(behavior.ReportedLoaded);
                }

                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded, HookKind.Loaded, HookKind.Unloaded, HookKind.Loaded, HookKind.Unloaded);
                Assert.AreSame(element, behavior.AssociatedObject, "A behavior that was attached manually should stay attached.");

                behavior.Detach();

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded, HookKind.Loaded, HookKind.Unloaded, HookKind.Loaded, HookKind.Unloaded);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Detach_WhileLoaded_RunsUnloadedHookOnce()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            RecordingBehavior behavior = new RecordingBehavior();
            Stage stage = new Stage();
            bool attachedInHook = false;
            behavior.UnloadedAction = b => attachedInHook = b.AssociatedObject != null;

            try
            {
                behavior.Attach(element);
                stage.Add(element);
                await WaitForCallsAsync(behavior, 1);

                behavior.Detach();

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);
                Assert.IsTrue(attachedInHook, "The AssociatedObject should still be set in the unloaded hook that runs when detaching.");
                Assert.IsNull(behavior.AssociatedObject);

                // The element is not observed anymore
                stage.RemoveFromParent();
                stage.Add(element);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Detach_WhileNotLoaded_DoesNotRunUnloadedHook()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            LifetimeTracker tracker = new LifetimeTracker(element);
            RecordingBehavior behavior = new RecordingBehavior();
            Stage stage = new Stage();

            try
            {
                behavior.Attach(element);
                behavior.Detach();

                stage.Add(element);
                await TestUtilities.WaitUntilAsync(() => tracker.Loaded == 1, "The element should be loaded.");
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Detach_AfterUnload_DoesNotRunUnloadedHookAgain()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            RecordingBehavior behavior = new RecordingBehavior();
            Stage stage = new Stage();

            try
            {
                behavior.Attach(element);
                stage.Add(element);
                await WaitForCallsAsync(behavior, 1);
                stage.RemoveFromParent();
                await WaitForCallsAsync(behavior, 2);

                behavior.Detach();
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Interaction_UnloadDetachesAndLoadAttachesAgain()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            RecordingBehavior behavior = new RecordingBehavior();
            Interaction.GetBehaviors(element).Add(behavior);
            Stage stage = new Stage();

            try
            {
                Assert.AreSame(element, behavior.AssociatedObject);

                stage.Add(element);
                await WaitForCallsAsync(behavior, 1);

                stage.RemoveFromParent();
                await WaitForCallsAsync(behavior, 2);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);
                Assert.IsNull(behavior.AssociatedObject, "Interaction should have detached the behavior when the element was unloaded.");

                stage.Add(element);
                await WaitForCallsAsync(behavior, 3);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded, HookKind.Loaded);
                Assert.AreSame(element, behavior.AssociatedObject, "Interaction should have attached the behavior again when the element was loaded.");

                stage.RemoveFromParent();
                await WaitForCallsAsync(behavior, 4);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded, HookKind.Loaded, HookKind.Unloaded);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Interaction_ElementAlreadyLoaded_RunsLoadedHookWhenAdded()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            LifetimeTracker tracker = new LifetimeTracker(element);
            RecordingBehavior behavior = new RecordingBehavior();
            Stage stage = new Stage();

            try
            {
                stage.Add(element);
                await TestUtilities.WaitUntilAsync(() => tracker.Loaded == 1, "The element should be loaded.");

                Interaction.GetBehaviors(element).Add(behavior);

                AssertCalls(behavior, HookKind.Loaded);

                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Markup_BehaviorInPage_HooksFollowTheLoadState()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            LoadedDependentMarkupPage page = new LoadedDependentMarkupPage();
            RecordingBehavior behavior = (RecordingBehavior)page.FindName("Recorder");
            Stage stage = new Stage();

            try
            {
                AssertCalls(behavior);
                Assert.IsNotNull(behavior.AssociatedObject, "The behavior should have been attached when the page was parsed.");

                stage.Add(page);
                await WaitForCallsAsync(behavior, 1);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded);
                Assert.AreSame(page.FindName("Target"), behavior.AssociatedObject);

                stage.RemoveFromParent();
                await WaitForCallsAsync(behavior, 2);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);

                stage.Add(page);
                await WaitForCallsAsync(behavior, 3);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded, HookKind.Loaded);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    private static async Task RunSameTickRemoveAndAddBack(RemoveMode mode, bool useInteraction)
    {
        await TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            LifetimeTracker tracker = new LifetimeTracker(element);
            RecordingBehavior behavior = new RecordingBehavior();
            Stage stage = new Stage();

            if (useInteraction)
            {
                Interaction.GetBehaviors(element).Add(behavior);
            }
            else
            {
                behavior.Attach(element);
            }

            try
            {
                stage.Add(element);
                await WaitForCallsAsync(behavior, 1);

                for (int i = 0; i < 5; i++)
                {
                    stage.Remove(mode);
                    stage.AddBack(mode, element);
                    await Task.Delay(400);

                    AssertWellFormed(behavior);
                    Assert.IsTrue(behavior.ReportedLoaded, "The element is back in the tree, so the behavior should be loaded (iteration " + i + ").");
                    Assert.IsNotNull(behavior.AssociatedObject);
                }

                if (TestUtilities.IsLoadedSupported)
                {
                    Assert.IsTrue(element.IsLoaded);
                }

                if (tracker.StaleUnloaded == 0 && mode == RemoveMode.ClosePopup && TestUtilities.IsLoadedSupported)
                {
                    Assert.Inconclusive("The platform did not raise any Unloaded event for an element that was already back in the tree.");
                }
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task SameTickRemoveAndAddBack_RemoveFromParent_PairingAndStateAreKept()
    {
        return RunSameTickRemoveAndAddBack(RemoveMode.RemoveFromParent, false);
    }

    [TestMethod]
    public Task SameTickRemoveAndAddBack_ClosePopup_StaleUnloadedIsIgnored()
    {
        return RunSameTickRemoveAndAddBack(RemoveMode.ClosePopup, false);
    }

    [TestMethod]
    public Task SameTickRemoveAndAddBack_RemoveFromParent_Interaction_PairingAndStateAreKept()
    {
        return RunSameTickRemoveAndAddBack(RemoveMode.RemoveFromParent, true);
    }

    [TestMethod]
    public Task SameTickRemoveAndAddBack_ClosePopup_Interaction_StaleUnloadedIsIgnored()
    {
        return RunSameTickRemoveAndAddBack(RemoveMode.ClosePopup, true);
    }

    private static async Task RunUnloadedWithoutLoaded(bool useInteraction)
    {
        await TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            LifetimeTracker tracker = new LifetimeTracker(element);
            RecordingBehavior behavior = new RecordingBehavior();
            Stage stage = new Stage();

            if (useInteraction)
            {
                Interaction.GetBehaviors(element).Add(behavior);
            }
            else
            {
                behavior.Attach(element);
            }

            try
            {
                // The element is added to the popup and removed in the same tick, which raises Unloaded without Loaded
                stage.Add(element);
                stage.RemoveFromParent();
                stage.Close();
                await Task.Delay(2 * QuietPeriodMilliseconds);

                AssertCalls(behavior);

                // It still works afterwards
                stage.Add(element);
                await WaitForCallsAsync(behavior, 1);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded);

                if (tracker.Unloaded == 0)
                {
                    Assert.Inconclusive("The platform did not raise Unloaded for an element that was never loaded.");
                }
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task PopupAddAndRemoveInTheSameTick_UnloadedWithoutLoaded_NoHook()
    {
        return RunUnloadedWithoutLoaded(false);
    }

    [TestMethod]
    public Task PopupAddAndRemoveInTheSameTick_UnloadedWithoutLoaded_Interaction_NoHook()
    {
        return RunUnloadedWithoutLoaded(true);
    }

    [TestMethod]
    public Task Attach_WrongHostType_ThrowsAndDetachIsSafe()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Border element = new Border();
            ButtonOnlyBehavior behavior = new ButtonOnlyBehavior();
            Stage stage = new Stage();

            try
            {
                TestUtilities.AssertThrowsInvalidOperationException(() => behavior.Attach(element));

                behavior.Detach();

                Assert.IsNull(behavior.AssociatedObject);

                stage.Add(element);
                await Task.Delay(2 * QuietPeriodMilliseconds);
                stage.RemoveFromParent();
                await Task.Delay(QuietPeriodMilliseconds);

                Assert.AreEqual(0, behavior.HookCount, "The behavior should not have observed the element.");
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Attach_LoadedHookThrows_StateIsConsistent()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            LifetimeTracker tracker = new LifetimeTracker(element);
            RecordingBehavior behavior = new RecordingBehavior { ThrowOnLoaded = true };
            Stage stage = new Stage();

            try
            {
                stage.Add(element);
                await TestUtilities.WaitUntilAsync(() => tracker.Loaded == 1, "The element should be loaded.");

                Assert.ThrowsExactly<HookException>(() => behavior.Attach(element));

                // The hook that threw counts as called, so it gets its pair
                AssertCalls(behavior, HookKind.Loaded);
                Assert.IsTrue(behavior.ReportedLoaded);

                behavior.ThrowOnLoaded = false;
                behavior.Detach();

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);
                Assert.IsNull(behavior.AssociatedObject, "Detaching should complete.");
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Detach_UnloadedHookThrows_ExceptionPropagatesAndStateIsConsistent()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            RecordingBehavior behavior = new RecordingBehavior { ThrowOnUnloaded = true };
            Stage stage = new Stage();

            try
            {
                behavior.Attach(element);
                stage.Add(element);
                await WaitForCallsAsync(behavior, 1);

                Assert.ThrowsExactly<HookException>(() => behavior.Detach());

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);
                Assert.IsFalse(behavior.ReportedLoaded);

                // The behavior is already unsubscribed, so the element doesn't get any other hook
                stage.RemoveFromParent();
                stage.Add(element);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);

                // Detaching again finishes the job and doesn't call the hook again
                behavior.Detach();

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);
                Assert.IsNull(behavior.AssociatedObject);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Reentrancy_LoadedHookDetachesDuringAttach_UnloadedHookRuns()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            LifetimeTracker tracker = new LifetimeTracker(element);
            RecordingBehavior behavior = new RecordingBehavior { LoadedAction = b => b.Detach() };
            Stage stage = new Stage();

            try
            {
                stage.Add(element);
                await TestUtilities.WaitUntilAsync(() => tracker.Loaded == 1, "The element should be loaded.");

                behavior.Attach(element);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);
                Assert.IsNull(behavior.AssociatedObject);

                stage.RemoveFromParent();
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Reentrancy_LoadedHookDetachesDuringAttach_NoHandlerIsLeftOnTheElement()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            LifetimeTracker tracker = new LifetimeTracker(element);
            RecordingBehavior behavior = new RecordingBehavior();
            bool detach = true;
            behavior.LoadedAction = b =>
            {
                if (detach)
                {
                    detach = false;
                    b.Detach();
                }
            };

            Stage stage = new Stage();

            try
            {
                stage.Add(element);
                await TestUtilities.WaitUntilAsync(() => tracker.Loaded == 1, "The element should be loaded.");

                behavior.Attach(element);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);

                stage.RemoveFromParent();
                await TestUtilities.WaitUntilAsync(() => tracker.Unloaded == 1, "The element should be unloaded.");

                // A handler left on the element by the first attach would run together with the one of this attach
                behavior.Attach(element);
                stage.Add(element);
                await WaitForCallsAsync(behavior, 3);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded, HookKind.Loaded);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Reentrancy_LoadedHookDetachesWhenLoadedIsRaised_UnloadedHookRuns()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            RecordingBehavior behavior = new RecordingBehavior { LoadedAction = b => b.Detach() };
            Stage stage = new Stage();

            try
            {
                behavior.Attach(element);
                stage.Add(element);
                await WaitForCallsAsync(behavior, 2);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);
                Assert.IsNull(behavior.AssociatedObject);

                stage.RemoveFromParent();
                stage.Add(element);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Reentrancy_UnloadedHookDetaches_NoOtherHook()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            RecordingBehavior behavior = new RecordingBehavior { UnloadedAction = b => b.Detach() };
            Stage stage = new Stage();

            try
            {
                behavior.Attach(element);
                stage.Add(element);
                await WaitForCallsAsync(behavior, 1);
                stage.RemoveFromParent();
                await WaitForCallsAsync(behavior, 2);

                Assert.IsNull(behavior.AssociatedObject);

                stage.Add(element);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Reentrancy_UnloadedHookDetachesWhileDetaching_DoesNotAttachAgain()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            RecordingBehavior behavior = new RecordingBehavior();
            behavior.UnloadedAction = b =>
            {
                // The behavior is still attached to the element, so this does nothing
                b.Attach(element);
                b.Detach();
            };

            Stage stage = new Stage();

            try
            {
                behavior.Attach(element);
                stage.Add(element);
                await WaitForCallsAsync(behavior, 1);

                behavior.Detach();

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);
                Assert.IsNull(behavior.AssociatedObject);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Reentrancy_EarlierLoadedHandlerDetachesTheBehavior_NoHook()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            RecordingBehavior behavior = new RecordingBehavior();
            int loaded = 0;

            // The Loaded event is raised from a snapshot of the handlers, so the behavior still gets it after this handler detaches it
            element.Loaded += (sender, args) =>
            {
                loaded++;
                behavior.Detach();
            };

            Stage stage = new Stage();

            try
            {
                behavior.Attach(element);
                stage.Add(element);
                await TestUtilities.WaitUntilAsync(() => loaded == 1, "The element should be loaded.");
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior);
                Assert.IsFalse(behavior.ReportedLoaded);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Reentrancy_EarlierLoadedHandlerMovesTheBehaviorToAnotherElement_NoHookForTheFirstElement()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            Button other = new Button();
            RecordingBehavior behavior = new RecordingBehavior();
            int loaded = 0;

            element.Loaded += (sender, args) =>
            {
                loaded++;
                behavior.Detach();
                behavior.Attach(other);
            };

            Stage stage = new Stage();

            try
            {
                behavior.Attach(element);
                stage.Add(element);
                await TestUtilities.WaitUntilAsync(() => loaded == 1, "The element should be loaded.");
                await Task.Delay(QuietPeriodMilliseconds);

                // The other element is not loaded, so the behavior can't be either
                AssertCalls(behavior);
                Assert.AreSame(other, behavior.AssociatedObject);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Reentrancy_LoadedHookRemovesTheElement_UnloadedHookFollows()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            Stage stage = new Stage();
            RecordingBehavior behavior = new RecordingBehavior { LoadedAction = b => stage.RemoveFromParent() };

            try
            {
                behavior.Attach(element);
                stage.Add(element);
                await WaitForCallsAsync(behavior, 2);
                await Task.Delay(QuietPeriodMilliseconds);

                AssertCalls(behavior, HookKind.Loaded, HookKind.Unloaded);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task Reentrancy_UnloadedHookReattachesDuringRefresh_PairingIsKept()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            LifetimeTracker tracker = new LifetimeTracker(element);
            RecordingBehavior behavior = new RecordingBehavior();
            int reattached = 0;
            behavior.UnloadedAction = b =>
            {
                // Only for the hooks that run while the element is loaded, which are the ones of the refresh for an element that is back in the tree
                if (TestUtilities.IsLoadedSupported && element.IsLoaded && b.AssociatedObject != null && b.Calls.Count < 8)
                {
                    reattached++;
                    b.Detach();
                    b.Attach(element);
                }
            };

            Stage stage = new Stage();

            try
            {
                behavior.Attach(element);
                stage.Add(element);
                await WaitForCallsAsync(behavior, 1);

                for (int i = 0; i < 4; i++)
                {
                    stage.Close();
                    stage.Reopen();
                    await Task.Delay(400);

                    AssertWellFormed(behavior);
                }

                Assert.IsTrue(behavior.ReportedLoaded == element.IsLoaded || !TestUtilities.IsLoadedSupported, "The behavior should follow the element.");

                if (reattached == 0)
                {
                    Assert.Inconclusive("The platform did not raise an unloaded hook while the element was loaded.");
                }
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task OnlyLoadedHookOverridden_Works()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            LoadedOnlyBehavior behavior = new LoadedOnlyBehavior();
            Stage stage = new Stage();

            try
            {
                behavior.Attach(element);
                stage.Add(element);
                await TestUtilities.WaitUntilAsync(() => behavior.LoadedCount == 1, "The loaded hook should run.");
                stage.RemoveFromParent();
                await Task.Delay(QuietPeriodMilliseconds);

                Assert.AreEqual(1, behavior.LoadedCount, "The loaded hook should not run when the element is unloaded.");

                stage.Add(element);
                await TestUtilities.WaitUntilAsync(() => behavior.LoadedCount == 2, "The loaded hook should run again when the element is loaded again.");
                await Task.Delay(QuietPeriodMilliseconds);
                behavior.Detach();

                Assert.AreEqual(2, behavior.LoadedCount);
            }
            finally
            {
                stage.Close();
            }
        });
    }

    [TestMethod]
    public Task OnlyUnloadedHookOverridden_Works()
    {
        return TestUtilities.RunOnUIThreadAsync(async () =>
        {
            Button element = new Button();
            UnloadedOnlyBehavior behavior = new UnloadedOnlyBehavior();
            Stage stage = new Stage();

            try
            {
                behavior.Attach(element);
                stage.Add(element);
                await Task.Delay(QuietPeriodMilliseconds);

                Assert.AreEqual(0, behavior.UnloadedCount);

                stage.RemoveFromParent();
                await TestUtilities.WaitUntilAsync(() => behavior.UnloadedCount == 1, "The unloaded hook should run.");

                stage.Add(element);
                await Task.Delay(QuietPeriodMilliseconds);
                behavior.Detach();

                Assert.AreEqual(2, behavior.UnloadedCount, "Detaching while loaded should run the unloaded hook.");
            }
            finally
            {
                stage.Close();
            }
        });
    }
}
