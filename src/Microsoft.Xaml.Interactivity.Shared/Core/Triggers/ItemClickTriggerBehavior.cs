// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A trigger that executes its actions when the <see cref="ListViewBase.ItemClick"/> event of the <see cref="ListView"/> or <see cref="GridView"/>
/// it is attached to is raised. The parameter passed to the actions is the <see cref="ItemClickEventArgs"/> of the event, or just its
/// <see cref="ItemClickEventArgs.ClickedItem"/> if <see cref="UseClickedItem"/> is set.
/// </summary>
/// <remarks>
/// <para>
/// The event is only raised if <see cref="ListViewBase.IsItemClickEnabled"/> is <see langword="true"/>, which the trigger does not change.
/// </para>
/// <para>
/// The sender passed to the actions is the <see cref="ListViewBase"/> that raised the event. Set <see cref="UseClickedItem"/> to pass the clicked
/// item to an <see cref="InvokeCommandAction"/> without a converter. An <see cref="InvokeCommandAction.InputConverter"/> receives whatever
/// parameter the trigger passes.
/// </para>
/// </remarks>
public sealed class ItemClickTriggerBehavior : EventTrigger<ListViewBase>
{
    /// <summary>
    /// Identifies the <seealso cref="UseClickedItem"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty UseClickedItemProperty = DependencyProperty.Register(
        "UseClickedItem",
        typeof(bool),
        typeof(ItemClickTriggerBehavior),
        null);

    /// <summary>
    /// Initializes a new instance of the <see cref="ItemClickTriggerBehavior"/> class.
    /// </summary>
    public ItemClickTriggerBehavior()
    {
    }

    /// <summary>
    /// Gets or sets whether the parameter passed to the actions is the <see cref="ItemClickEventArgs.ClickedItem"/> instead of the
    /// <see cref="ItemClickEventArgs"/>. This is a dependency property, and it is <see langword="false"/> by default.
    /// </summary>
    public bool UseClickedItem
    {
        get
        {
            return (bool)this.GetValue(ItemClickTriggerBehavior.UseClickedItemProperty);
        }
        set
        {
            this.SetValue(ItemClickTriggerBehavior.UseClickedItemProperty, value);
        }
    }

    /// <inheritdoc/>
    protected override void RegisterEvent(ListViewBase source)
    {
        source.ItemClick += this.OnItemClick;
    }

    /// <inheritdoc/>
    protected override void UnregisterEvent(ListViewBase source)
    {
        source.ItemClick -= this.OnItemClick;
    }

    /// <summary>Executes the actions with the event arguments, or the clicked item, as the parameter.</summary>
    private void OnItemClick(object sender, ItemClickEventArgs e)
    {
        this.OnEvent(sender, this.UseClickedItem ? e.ClickedItem : e);
    }
}
