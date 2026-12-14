// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

// ItemsView only exists in the Windows App SDK
#if WinUI

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A trigger that executes its actions when the <see cref="ItemsView.ItemInvoked"/> event of the <see cref="ItemsView"/> it is attached to is raised.
/// The parameter passed to the actions is the <see cref="ItemsViewItemInvokedEventArgs"/> of the event, or just its
/// <see cref="ItemsViewItemInvokedEventArgs.InvokedItem"/> if <see cref="UseInvokedItem"/> is set.
/// </summary>
/// <remarks>
/// <para>
/// The event is only raised if <see cref="ItemsView.IsItemInvokedEnabled"/> is <see langword="true"/>, which is not the default and which the
/// trigger does not change.
/// </para>
/// <para>
/// The sender passed to the actions is the <see cref="ItemsView"/> that raised the event. Set <see cref="UseInvokedItem"/> to pass the invoked
/// item to an <see cref="InvokeCommandAction"/> without a converter. An <see cref="InvokeCommandAction.InputConverter"/> receives whatever
/// parameter the trigger passes.
/// </para>
/// </remarks>
public sealed class ItemInvokedTriggerBehavior : EventTrigger<ItemsView>
{
    /// <summary>
    /// Identifies the <seealso cref="UseInvokedItem"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty UseInvokedItemProperty = DependencyProperty.Register(
        "UseInvokedItem",
        typeof(bool),
        typeof(ItemInvokedTriggerBehavior),
        null);

    /// <summary>
    /// Initializes a new instance of the <see cref="ItemInvokedTriggerBehavior"/> class.
    /// </summary>
    public ItemInvokedTriggerBehavior()
    {
    }

    /// <summary>
    /// Gets or sets whether the parameter passed to the actions is the <see cref="ItemsViewItemInvokedEventArgs.InvokedItem"/> instead of the
    /// <see cref="ItemsViewItemInvokedEventArgs"/>. This is a dependency property, and it is <see langword="false"/> by default.
    /// </summary>
    public bool UseInvokedItem
    {
        get
        {
            return (bool)this.GetValue(ItemInvokedTriggerBehavior.UseInvokedItemProperty);
        }
        set
        {
            this.SetValue(ItemInvokedTriggerBehavior.UseInvokedItemProperty, value);
        }
    }

    /// <inheritdoc/>
    protected override void RegisterEvent(ItemsView source)
    {
        source.ItemInvoked += this.OnItemInvoked;
    }

    /// <inheritdoc/>
    protected override void UnregisterEvent(ItemsView source)
    {
        source.ItemInvoked -= this.OnItemInvoked;
    }

    /// <summary>Executes the actions with the event arguments, or the invoked item, as the parameter.</summary>
    private void OnItemInvoked(ItemsView sender, ItemsViewItemInvokedEventArgs args)
    {
        this.OnEvent(sender, this.UseInvokedItem ? args.InvokedItem : args);
    }
}

#endif
