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
            var fe = AssociatedObject as FrameworkElement;
            if (fe != null)
            {
                fe.PointerPressed += fe_PointerPressed;
                fe.PointerReleased += fe_PointerReleased;
            }
        }
    }

    private UIElement parent = null;
    private Point prevPoint;
    private int pointerId = -1;
    private void fe_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var fe = AssociatedObject as FrameworkElement;
        parent = (UIElement)fe.Parent;

        if (!(fe.RenderTransform is TranslateTransform))
            fe.RenderTransform = new TranslateTransform();
        prevPoint = e.GetCurrentPoint(parent).Position;
        parent.PointerMoved += move;
        pointerId = (int)e.Pointer.PointerId;
    }

    private void move(object o, PointerRoutedEventArgs args)
    {
        if (args.Pointer.PointerId != pointerId)
            return;

        var fe = AssociatedObject as FrameworkElement;
        var pos = args.GetCurrentPoint(parent).Position;
        var tr = (TranslateTransform)fe.RenderTransform;
        tr.X += pos.X - prevPoint.X;
        tr.Y += pos.Y - prevPoint.Y;
        prevPoint = pos;
    }
    private void fe_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        var fe = AssociatedObject as FrameworkElement;
        if (e.Pointer.PointerId != pointerId)
            return;
        parent.PointerMoved -= move;
        pointerId = -1;
    }
    public void Detach()
    {
        var fe = AssociatedObject as FrameworkElement;
        if (fe != null)
        {
            fe.PointerPressed -= fe_PointerPressed;
            fe.PointerReleased -= fe_PointerReleased;
        }
        parent = null;
        AssociatedObject = null;
    }
}