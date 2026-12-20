// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.Xaml.Interactivity;
using Windows.Foundation;

namespace XAMLBehaviorsSample;

/// <summary>
/// A behavior that lets the user drag the element it is attached to around inside of its parent, with the mouse, touch or a pen.
/// </summary>
/// <remarks>
/// <para>
/// The element is moved by changing its <see cref="UIElement.RenderTransform"/>, so its layout is not affected and it stays where it was
/// dropped when the behavior is detached. A transform that the element already has is preserved, never replaced: a <see cref="TranslateTransform"/>
/// or a <see cref="CompositeTransform"/> is reused (the latter keeps its rotation, scale and skew), and any other transform is kept as it is,
/// with a <see cref="TranslateTransform"/> added after it in a <see cref="TransformGroup"/>.
/// </para>
/// <para>
/// Only the left button of the mouse drags the element (a touch or pen contact counts as the left button), and only one pointer at a time.
/// </para>
/// </remarks>
public sealed class DragPositionBehavior : Behavior<UIElement>
{
    private Pointer? _pointer;
    private UIElement? _parent;
    private Transform? _translation;
    private Point _previousPosition;

    /// <inheritdoc/>
    protected override void OnAttached()
    {
        base.OnAttached();

        AssociatedObject.PointerPressed += OnPointerPressed;
        AssociatedObject.PointerMoved += OnPointerMoved;
        AssociatedObject.PointerReleased += OnPointerReleased;
        AssociatedObject.PointerCanceled += OnPointerCanceledOrCaptureLost;
        AssociatedObject.PointerCaptureLost += OnPointerCanceledOrCaptureLost;
    }

    /// <inheritdoc/>
    protected override void OnDetaching()
    {
        base.OnDetaching();

        if (_pointer is not null)
        {
            EndDrag(_pointer);
        }

        // The typed AssociatedObject is null if the behavior was attached to an object of another type, in which case nothing was subscribed
        if (AssociatedObject is { } element)
        {
            element.PointerPressed -= OnPointerPressed;
            element.PointerMoved -= OnPointerMoved;
            element.PointerReleased -= OnPointerReleased;
            element.PointerCanceled -= OnPointerCanceledOrCaptureLost;
            element.PointerCaptureLost -= OnPointerCanceledOrCaptureLost;
        }
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        // Another pointer is already dragging the element, or the behavior was detached by the time the event was raised
        if (_pointer is not null || AssociatedObject is not { } element)
        {
            return;
        }

        if (!e.GetCurrentPoint(element).Properties.IsLeftButtonPressed)
        {
            return;
        }

        // The movement is measured in the coordinate space of the parent, which is the one the transform of the element applies to
        if (VisualTreeHelper.GetParent(element) is not UIElement parent)
        {
            return;
        }

        // The element keeps getting the events of the pointer when it is outside of the element, so that it always gets the one that ends the drag
        if (!element.CapturePointer(e.Pointer))
        {
            return;
        }

        _pointer = e.Pointer;
        _parent = parent;
        _translation = GetTranslation(element);
        _previousPosition = e.GetCurrentPoint(parent).Position;
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_pointer?.PointerId != e.Pointer.PointerId || _parent is null || _translation is null)
        {
            return;
        }

        Point position = e.GetCurrentPoint(_parent).Position;

        Translate(_translation, position.X - _previousPosition.X, position.Y - _previousPosition.Y);

        _previousPosition = position;
    }

    private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        // Releasing another button of the mouse doesn't end the drag
        if (AssociatedObject is { } element && !e.GetCurrentPoint(element).Properties.IsLeftButtonPressed)
        {
            EndDrag(e.Pointer);
        }
    }

    private void OnPointerCanceledOrCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        EndDrag(e.Pointer);
    }

    private void EndDrag(Pointer pointer)
    {
        // This ignores the other pointers, and the capture lost event that releasing the capture below raises
        if (_pointer?.PointerId != pointer.PointerId)
        {
            return;
        }

        _pointer = null;
        _parent = null;
        _translation = null;

        AssociatedObject?.ReleasePointerCapture(pointer);
    }

    /// <summary>
    /// Gets the transform that moves an element, adding it to the <see cref="UIElement.RenderTransform"/> of the element if it is not there yet.
    /// </summary>
    /// <param name="element">The element to move.</param>
    /// <returns>A <see cref="TranslateTransform"/> or a <see cref="CompositeTransform"/>, both of which apply their translation last.</returns>
    private static Transform GetTranslation(UIElement element)
    {
        Transform? transform = element.RenderTransform;

        // An element without a transform reports a new identity MatrixTransform each time, not null
        if (transform is null or MatrixTransform { Matrix.IsIdentity: true })
        {
            CompositeTransform composite = new();

            element.RenderTransform = composite;

            return composite;
        }

        if (transform is TranslateTransform or CompositeTransform)
        {
            return transform;
        }

        TransformGroup group;

        if (transform is TransformGroup existingGroup)
        {
            // The translation has to come after the other transforms of the group, to not be scaled or rotated by them
            if (existingGroup.Children is [.., (TranslateTransform or CompositeTransform) and var last])
            {
                return last;
            }

            group = existingGroup;
        }
        else
        {
            // A transform can only have one parent, so it has to leave the element before it joins the group
            element.RenderTransform = null;

            group = new TransformGroup { Children = { transform } };

            element.RenderTransform = group;
        }

        TranslateTransform translation = new();

        group.Children.Add(translation);

        return translation;
    }

    private static void Translate(Transform transform, double x, double y)
    {
        if (transform is TranslateTransform translate)
        {
            translate.X += x;
            translate.Y += y;
        }
        else if (transform is CompositeTransform composite)
        {
            composite.TranslateX += x;
            composite.TranslateY += y;
        }
    }
}