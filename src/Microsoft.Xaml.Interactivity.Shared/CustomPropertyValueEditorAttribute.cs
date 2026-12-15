// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.ComponentModel;

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// Enumerates possible values for reusable property value editors.
/// </summary>
[Obsolete("This enumeration is deprecated and will be removed in a future version of the library.")]
[EditorBrowsable(EditorBrowsableState.Never)]
public enum CustomPropertyValueEditor
{
    /// <summary>
    /// Uses the storyboard picker, if supported, to edit this property at design time.
    /// </summary>
    Storyboard,
    /// <summary>
    /// Uses the state picker, if supported, to edit this property at design time.
    /// </summary>
    StateName,
    /// <summary>
    /// Uses the element-binding picker, if supported, to edit this property at design time.
    /// </summary>
    ElementBinding,
    /// <summary>
    /// Uses the property-binding picker, if supported, to edit this property at design time.
    /// </summary>
    PropertyBinding,
}

/// <summary>
/// Associates the given editor type with the property to which the <see cref="CustomPropertyValueEditor"/> is applied.
/// </summary>
/// <remarks>Use this attribute to get improved design-time editing for properties that denote element (by name), storyboards, or states (by name).</remarks>
[Obsolete("This attribute is deprecated and will be removed in a future version of the library.")]
[EditorBrowsable(EditorBrowsableState.Never)]
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class CustomPropertyValueEditorAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CustomPropertyValueEditorAttribute"/> class.
    /// </summary>
    /// <param name="customPropertyValueEditor">The custom property value editor.</param>
    public CustomPropertyValueEditorAttribute(CustomPropertyValueEditor customPropertyValueEditor)
    {
        this.CustomPropertyValueEditor = customPropertyValueEditor;
    }

    /// <summary>
    /// Gets the custom property value editor.
    /// </summary>
    public CustomPropertyValueEditor CustomPropertyValueEditor
    {
        get;
        private set;
    }
}