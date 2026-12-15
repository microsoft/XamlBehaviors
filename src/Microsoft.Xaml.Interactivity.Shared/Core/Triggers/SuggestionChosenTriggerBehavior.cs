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
/// A trigger that executes its actions when the <see cref="AutoSuggestBox.SuggestionChosen"/> event of the <see cref="AutoSuggestBox"/> it is
/// attached to is raised. The parameter passed to the actions is the <see cref="AutoSuggestBoxSuggestionChosenEventArgs"/> of the event, or just its
/// <see cref="AutoSuggestBoxSuggestionChosenEventArgs.SelectedItem"/> if <see cref="UseSelectedItem"/> is set.
/// </summary>
/// <remarks>
/// <para>
/// The event is raised when the user chooses a suggestion, and also for each suggestion that the user moves to with the keyboard, so that the
/// text of the box can follow it. It is not raised when the text is changed or submitted. To act only on the suggestion the user commits, use
/// a <see cref="QuerySubmittedTriggerBehavior"/> instead, and check the <see cref="AutoSuggestBoxQuerySubmittedEventArgs.ChosenSuggestion"/> of its
/// event arguments, which is <see langword="null"/> if the user submitted the text without choosing a suggestion.
/// </para>
/// <para>
/// The sender passed to the actions is the <see cref="AutoSuggestBox"/> that raised the event. Set <see cref="UseSelectedItem"/> to pass the
/// suggestion to an <see cref="InvokeCommandAction"/> without a converter. An <see cref="InvokeCommandAction.InputConverter"/> receives whatever
/// parameter the trigger passes.
/// </para>
/// </remarks>
public sealed class SuggestionChosenTriggerBehavior : EventTrigger<AutoSuggestBox>
{
    /// <summary>
    /// Identifies the <seealso cref="UseSelectedItem"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty UseSelectedItemProperty = DependencyProperty.Register(
        "UseSelectedItem",
        typeof(bool),
        typeof(SuggestionChosenTriggerBehavior),
        null);

    /// <summary>
    /// Initializes a new instance of the <see cref="SuggestionChosenTriggerBehavior"/> class.
    /// </summary>
    public SuggestionChosenTriggerBehavior()
    {
    }

    /// <summary>
    /// Gets or sets whether the parameter passed to the actions is the <see cref="AutoSuggestBoxSuggestionChosenEventArgs.SelectedItem"/> instead of the
    /// <see cref="AutoSuggestBoxSuggestionChosenEventArgs"/>. This is a dependency property, and it is <see langword="false"/> by default.
    /// </summary>
    public bool UseSelectedItem
    {
        get
        {
            return (bool)this.GetValue(SuggestionChosenTriggerBehavior.UseSelectedItemProperty);
        }
        set
        {
            this.SetValue(SuggestionChosenTriggerBehavior.UseSelectedItemProperty, value);
        }
    }

    /// <inheritdoc/>
    protected override void RegisterEvent(AutoSuggestBox source)
    {
        source.SuggestionChosen += this.OnSuggestionChosen;
    }

    /// <inheritdoc/>
    protected override void UnregisterEvent(AutoSuggestBox source)
    {
        source.SuggestionChosen -= this.OnSuggestionChosen;
    }

    /// <summary>Executes the actions with the event arguments, or the selected item, as the parameter.</summary>
    private void OnSuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
    {
        this.OnEvent(sender, this.UseSelectedItem ? args.SelectedItem : args);
    }
}
