// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using Microsoft.Xaml.Interactivity;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace XAMLBehaviorsSample;

public class DragPositionBehavior : DependencyObject, IBehavior
{
    public DependencyObject AssociatedObject
    {
        get;
        set;
    }

    public void Attach(DependencyObject associatedObject)
    {
        if (associatedObject != AssociatedObject)
        {
            AssociatedObject = associatedObject;
            FrameworkElement fe = AssociatedObject as FrameworkElement;
            if (fe != null)
            {
                fe.PointerPressed += OnPointerPressed;
                fe.PointerReleased += OnPointerReleased;
            }
        }
    }

    private UIElement parent = null;
    private Point prevPoint;
    private int pointerId = -1;
    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        FrameworkElement fe = AssociatedObject as FrameworkElement;
        parent = (UIElement)fe.Parent;

        if (fe.RenderTransform is not TranslateTransform)
        {
            fe.RenderTransform = new TranslateTransform();
        }

        prevPoint = e.GetCurrentPoint(parent).Position;
        parent.PointerMoved += OnPointerMoved;
        pointerId = (int)e.Pointer.PointerId;
    }

    private void OnPointerMoved(object o, PointerRoutedEventArgs args)
    {
        if (args.Pointer.PointerId != pointerId)
        {
            return;
        }

        FrameworkElement fe = AssociatedObject as FrameworkElement;
        Point pos = args.GetCurrentPoint(parent).Position;
        TranslateTransform tr = (TranslateTransform)fe.RenderTransform;
        tr.X += pos.X - prevPoint.X;
        tr.Y += pos.Y - prevPoint.Y;
        prevPoint = pos;
    }
    private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        FrameworkElement fe = AssociatedObject as FrameworkElement;
        if (e.Pointer.PointerId != pointerId)
        {
            return;
        }

        parent.PointerMoved -= OnPointerMoved;
        pointerId = -1;
    }
    public void Detach()
    {
        FrameworkElement fe = AssociatedObject as FrameworkElement;
        if (fe != null)
        {
            fe.PointerPressed -= OnPointerPressed;
            fe.PointerReleased -= OnPointerReleased;
        }
        parent = null;
        AssociatedObject = null;
    }
}