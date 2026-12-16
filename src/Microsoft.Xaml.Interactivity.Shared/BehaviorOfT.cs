// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

#if WinUI
using Microsoft.UI.Xaml;
#else
using Windows.UI.Xaml;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A base class for behaviors making them code compatible with older frameworks,
/// and allow for typed associtated objects.
/// </summary>
/// <typeparam name="T">The object type to attach to</typeparam>
public abstract class Behavior<T> : Behavior where T : DependencyObject
{
    /// <summary>
    /// Gets the object to which this behavior is attached, or <see langword="null"/> while it is detached or if it is not a <typeparamref name="T"/>.
    /// </summary>
    public new T? AssociatedObject => base.AssociatedObject as T;

    /// <summary>
    /// Called after the behavior is attached to the <see cref="Microsoft.Xaml.Interactivity.Behavior.AssociatedObject"/>.
    /// </summary>
    /// <remarks>
    /// Override this to hook up functionality to the <see cref="Microsoft.Xaml.Interactivity.Behavior.AssociatedObject"/>.
    /// Call the base implementation first: it throws an <see cref="InvalidOperationException"/> if the object is not a <typeparamref name="T"/>,
    /// and <see cref="AssociatedObject"/> is not <see langword="null"/> after it returns.
    /// </remarks>
    [MemberNotNull(nameof(AssociatedObject))]
    protected override void OnAttached()
    {
        base.OnAttached();

        if (AssociatedObject == null)
        {
            string? actualType = base.AssociatedObject?.GetType().FullName;
            string? expectedType = typeof(T).FullName;
            string message = string.Format(
                CultureInfo.CurrentCulture,
                ResourceHelper.GetString("InvalidAssociatedObjectExceptionMessage"),
                actualType,
                expectedType);
            throw new InvalidOperationException(message);
        }
    }
}