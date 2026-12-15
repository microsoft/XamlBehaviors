// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System.Collections.Generic;
using Microsoft.Xaml.Interactivity.Utility;
#if WinUI
using Microsoft.UI.Xaml;
#else
using Windows.UI.Xaml;
#endif

namespace ManagedUnitTests;

/// <summary>
/// Test impementation of VisualTreeHelper.  Enables unit testing of code that
/// uses VisualTreeHelper without needing a real visual tree.
/// </summary>
internal class TestVisualTreeHelper : IVisualTreeHelper
{
    private Dictionary<DependencyObject, DependencyObject> _parents = new Dictionary<DependencyObject, DependencyObject>();

    public void AddChild(DependencyObject parent, DependencyObject child)
    {
        this._parents[child] = parent;
    }

    #region IVisualTreeHelper implementation

    public DependencyObject GetParent(DependencyObject child)
    {
        DependencyObject parent;
        this._parents.TryGetValue(child, out parent);
        return parent;
    }

    #endregion
}