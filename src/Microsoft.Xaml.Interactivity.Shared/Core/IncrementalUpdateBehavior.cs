// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
#if NET8_0_OR_GREATER
using WinRT;
#endif

#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Media;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A behavior that allows incremental updating of <seealso cref="ListView"/> and <seealso cref="GridView"/> contents to support faster updating.
/// By attaching this behavior to elements in the <seealso cref="ItemsControl.ItemTemplate"/> used by these views, some of the updates can be deferred until there is render time available, resulting in a smoother experience.
/// </summary>
public sealed class IncrementalUpdateBehavior : Behavior<FrameworkElement>
{
    /// <summary>
    /// Identifies the <seealso cref="Phase"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty PhaseProperty = DependencyProperty.Register(
        "Phase",
        typeof(int),
        typeof(IncrementalUpdateBehavior),
        new PropertyMetadata(1, new PropertyChangedCallback(IncrementalUpdateBehavior.OnPhaseChanged)));

    /// <summary>
    /// Identifies the <seealso cref="IncrementalUpdater"/> dependency property.
    /// </summary>
    private static readonly DependencyProperty IncrementalUpdaterProperty = DependencyProperty.RegisterAttached(
        "IncrementalUpdater",
        typeof(IncrementalUpdater),
        typeof(IncrementalUpdateBehavior),
        new PropertyMetadata(null, new PropertyChangedCallback(IncrementalUpdateBehavior.OnIncrementalUpdaterChanged)));

    private IncrementalUpdater? _updater;

    /// <summary>
    /// Gets or sets the relative priority of this incremental update. Lower Phase values are addressed first.
    /// </summary>
    public int Phase
    {
        get => (int)GetValue(IncrementalUpdateBehavior.PhaseProperty);
        set => SetValue(IncrementalUpdateBehavior.PhaseProperty, value);
    }

    private static void OnPhaseChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        IncrementalUpdateBehavior behavior = (IncrementalUpdateBehavior)sender;
        IncrementalUpdater? incrementalUpdater = behavior.FindUpdater();
        FrameworkElement? frameworkElement = behavior.AssociatedObject;

        if (incrementalUpdater != null && frameworkElement != null)
        {
            incrementalUpdater.UncachePhaseElement(frameworkElement, (int)args.OldValue);
            incrementalUpdater.CachePhaseElement(frameworkElement, (int)args.NewValue);
        }
    }

    private static IncrementalUpdater? GetIncrementalUpdater(DependencyObject dependencyObject)
    {
        return (IncrementalUpdater?)dependencyObject.GetValue(IncrementalUpdateBehavior.IncrementalUpdaterProperty);
    }

    private static void SetIncrementalUpdater(DependencyObject dependencyObject, IncrementalUpdater value)
    {
        dependencyObject.SetValue(IncrementalUpdateBehavior.IncrementalUpdaterProperty, value);
    }

    private static void OnIncrementalUpdaterChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (args.OldValue != null)
        {
            IncrementalUpdater incrementalUpdater = (IncrementalUpdater)args.OldValue;
            incrementalUpdater.Detach();
        }
        if (args.NewValue != null)
        {
            IncrementalUpdater incrementalUpdater = (IncrementalUpdater)args.NewValue;
            incrementalUpdater.Attach(sender);
        }
    }

    private void OnAssociatedObjectLoaded(object sender, RoutedEventArgs e)
    {
        IncrementalUpdater? incrementalUpdater = FindUpdater();

        // The event can still be raised after the behavior was detached, as it is raised from a snapshot of its handlers
        if (AssociatedObject is { } element)
        {
            incrementalUpdater?.CachePhaseElement(element, Phase);
        }
    }

    private void OnAssociatedObjectUnloaded(object sender, RoutedEventArgs e)
    {
        if (AssociatedObject is { } element)
        {
            _updater?.UncachePhaseElement(element, Phase);
        }

        _updater = null;
    }

#if NET8_0_OR_GREATER
    [DynamicWindowsRuntimeCast(typeof(ListViewBase))]
#endif
    private IncrementalUpdater? FindUpdater()
    {
        if (_updater != null)
        {
            return _updater;
        }

        DependencyObject? ancestor = AssociatedObject;
        while (ancestor != null)
        {
            DependencyObject? parent = VisualTreeHelper.GetParent(ancestor);

            if (parent is ListViewBase listView)
            {
                IncrementalUpdater? currentUpdater = IncrementalUpdateBehavior.GetIncrementalUpdater(listView);
                if (currentUpdater == null)
                {
                    currentUpdater = new IncrementalUpdater();

                    IncrementalUpdateBehavior.SetIncrementalUpdater(listView, currentUpdater);
                }
                return currentUpdater;
            }
            ancestor = parent;
        }

        return null;
    }

    /// <summary>
    /// Called after the behavior is attached to the <see cref="Microsoft.Xaml.Interactivity.Behavior.AssociatedObject"/>.
    /// </summary>
    protected override void OnAttached()
    {
        base.OnAttached();

        AssociatedObject.Loaded += OnAssociatedObjectLoaded;
        AssociatedObject.Unloaded += OnAssociatedObjectUnloaded;
    }

    /// <summary>
    /// Called when the behavior is being detached from its <see cref="Microsoft.Xaml.Interactivity.Behavior.AssociatedObject"/>.
    /// </summary>
    protected override void OnDetaching()
    {
        base.OnDetaching();

        // The typed AssociatedObject is null if the behavior was attached to an object of another type, in which case nothing was subscribed
        AssociatedObject?.Loaded -= OnAssociatedObjectLoaded;
        AssociatedObject?.Unloaded -= OnAssociatedObjectUnloaded;
        // no need to perform the work that Unloaded would have done - that's just housekeeping on the cache, which is now going away
    }

    private class IncrementalUpdater
    {
        private ListViewBase? _associatedListViewBase;
        private readonly Dictionary<UIElement, ElementCacheRecord> _elementCache = [];

        private class PhasedElementRecord
        {
            private object? _localOpacity;
            private object? _localDataContext;
            private bool _isFrozen;

            public PhasedElementRecord(FrameworkElement frameworkElement)
            {
                FrameworkElement = frameworkElement;
            }

            public FrameworkElement FrameworkElement { get; }

            public void FreezeAndHide()
            {
                if (_isFrozen)
                {
                    return;
                }

                _isFrozen = true;
                _localOpacity = FrameworkElement.ReadLocalValue(FrameworkElement.OpacityProperty);
                _localDataContext = FrameworkElement.ReadLocalValue(FrameworkElement.DataContextProperty);
                FrameworkElement.Opacity = 0.0;
                FrameworkElement.DataContext = FrameworkElement.DataContext;
            }

            public void ThawAndShow()
            {
                if (!_isFrozen)
                {
                    return;
                }

                if (_localOpacity != DependencyProperty.UnsetValue)
                {
                    FrameworkElement.SetValue(FrameworkElement.OpacityProperty, _localOpacity);
                }
                else
                {
                    FrameworkElement.ClearValue(FrameworkElement.OpacityProperty);
                }

                if (_localDataContext != DependencyProperty.UnsetValue)
                {
                    FrameworkElement.SetValue(FrameworkElement.DataContextProperty, _localDataContext);
                }
                else
                {
                    FrameworkElement.ClearValue(FrameworkElement.DataContextProperty);
                }

                _isFrozen = false;
            }
        }

        private class ElementCacheRecord
        {
            public List<int> Phases { get; } = [];

            public List<List<PhasedElementRecord>> ElementsByPhase { get; } = [];
        }

#if NET8_0_OR_GREATER
        [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
#endif
        private void OnContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs e)
        {
            UIElement contentTemplateRoot = e.ItemContainer.ContentTemplateRoot;

            if (_elementCache.TryGetValue(contentTemplateRoot, out ElementCacheRecord? elementCacheRecord))
            {
                if (!e.InRecycleQueue)
                {
                    foreach (List<PhasedElementRecord> phaseRecord in elementCacheRecord.ElementsByPhase)
                    {
                        foreach (PhasedElementRecord phasedElementRecord in phaseRecord)
                        {
                            phasedElementRecord.FreezeAndHide();
                        }
                    }

                    if (elementCacheRecord.Phases.Count > 0)
                    {
                        e.RegisterUpdateCallback((uint)elementCacheRecord.Phases[0], OnContainerContentChangingCallback);
                    }

                    // set the DataContext manually since we inhibit default operation by setting e.Handled=true
                    ((FrameworkElement)contentTemplateRoot).DataContext = e.Item;
                }
                else
                {
                    // clear the DataContext manually since we inhibit default operation by setting e.Handled=true
                    contentTemplateRoot.ClearValue(FrameworkElement.DataContextProperty);

                    foreach (List<PhasedElementRecord> phaseRecord in elementCacheRecord.ElementsByPhase)
                    {
                        foreach (PhasedElementRecord phasedElementRecord in phaseRecord)
                        {
                            phasedElementRecord.ThawAndShow();
                        }
                    }
                }
            }
        }

        private void OnContainerContentChangingCallback(ListViewBase sender, ContainerContentChangingEventArgs e)
        {
            UIElement contentTemplateRoot = e.ItemContainer.ContentTemplateRoot;

            if (_elementCache.TryGetValue(contentTemplateRoot, out ElementCacheRecord? elementCacheRecord))
            {
                int phaseIndex = elementCacheRecord.Phases.BinarySearch((int)e.Phase);

                if (phaseIndex >= 0)
                {
                    foreach (PhasedElementRecord phasedElementRecord in elementCacheRecord.ElementsByPhase[phaseIndex])
                    {
                        phasedElementRecord.ThawAndShow();
                    }

                    phaseIndex++;
                }
                else
                {
                    // don't know why this phase was not found, but by BinarySearch rules, ~phaseIndex is the place
                    // where it would be inserted, thus the item there has the next higher number.
                    phaseIndex = ~phaseIndex;
                }

                if (phaseIndex < elementCacheRecord.Phases.Count)
                {
                    e.RegisterUpdateCallback((uint)elementCacheRecord.Phases[phaseIndex], OnContainerContentChangingCallback);
                }
            }
        }

#if NET8_0_OR_GREATER
        [DynamicWindowsRuntimeCast(typeof(SelectorItem))]
#endif
        private static UIElement? FindContentTemplateRoot(FrameworkElement phaseElement)
        {
            DependencyObject? ancestor = phaseElement;
            while (ancestor != null)
            {
                DependencyObject? parent = VisualTreeHelper.GetParent(ancestor);

                if (parent is SelectorItem item)
                {
                    return item.ContentTemplateRoot;
                }
                ancestor = parent;
            }

            return null;
        }

        public void CachePhaseElement(FrameworkElement phaseElement, int phase)
        {
            if (phase < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(phase));
            }

            if (phase <= 0)
            {
                return;
            }

            UIElement? contentTemplateRoot = IncrementalUpdater.FindContentTemplateRoot(phaseElement);
            if (contentTemplateRoot != null)
            {
                // get the cache for this element
                if (!_elementCache.TryGetValue(contentTemplateRoot, out ElementCacheRecord? elementCacheRecord))
                {
                    elementCacheRecord = new ElementCacheRecord();
                    _elementCache.Add(contentTemplateRoot, elementCacheRecord);
                }

                // get the cache for this phase
                int phaseIndex = elementCacheRecord.Phases.BinarySearch(phase);

                if (phaseIndex < 0)
                {
                    // not found - insert
                    phaseIndex = ~phaseIndex;
                    elementCacheRecord.Phases.Insert(phaseIndex, phase);
                    elementCacheRecord.ElementsByPhase.Insert(phaseIndex, []);
                }

                List<PhasedElementRecord> phasedElementRecords = elementCacheRecord.ElementsByPhase[phaseIndex];

                // first see if the element is already there
                for (int i = 0; i < phasedElementRecords.Count; i++)
                {
                    if (phasedElementRecords[i].FrameworkElement == phaseElement)
                    {
                        return;
                    }
                }

                // insert the element
                phasedElementRecords.Add(new PhasedElementRecord(phaseElement));
            }
        }

        public void UncachePhaseElement(FrameworkElement phaseElement, int phase)
        {
            if (phase <= 0)
            {
                return;
            }

            UIElement? contentTemplateRoot = IncrementalUpdater.FindContentTemplateRoot(phaseElement);
            if (contentTemplateRoot != null)
            {
                // get the cache for this element
                if (_elementCache.TryGetValue(contentTemplateRoot, out ElementCacheRecord? elementCacheRecord))
                {
                    // get the cache for this phase
                    int phaseIndex = elementCacheRecord.Phases.BinarySearch(phase);

                    if (phaseIndex >= 0)
                    {
                        // remove the element: the linear search here is not spectacular but the list should be very short
                        List<PhasedElementRecord> phasedElementRecords = elementCacheRecord.ElementsByPhase[phaseIndex];

                        for (int i = 0; i < phasedElementRecords.Count; i++)
                        {
                            if (phasedElementRecords[i].FrameworkElement == phaseElement)
                            {
                                phasedElementRecords[i].ThawAndShow();

                                phasedElementRecords.RemoveAt(i);

                                if (phasedElementRecords.Count == 0)
                                {
                                    elementCacheRecord.Phases.RemoveAt(phaseIndex);
                                    elementCacheRecord.ElementsByPhase.RemoveAt(phaseIndex);
                                }
                            }
                        }
                    }
                }
            }
        }

#if NET8_0_OR_GREATER
        [DynamicWindowsRuntimeCast(typeof(ListViewBase))]
#endif
        public void Attach(DependencyObject dependencyObject)
        {
            _associatedListViewBase = dependencyObject as ListViewBase;

            _associatedListViewBase?.ContainerContentChanging += OnContainerContentChanging;
        }

        public void Detach()
        {
            _associatedListViewBase?.ContainerContentChanging -= OnContainerContentChanging;
            _associatedListViewBase = null;
        }
    }
}