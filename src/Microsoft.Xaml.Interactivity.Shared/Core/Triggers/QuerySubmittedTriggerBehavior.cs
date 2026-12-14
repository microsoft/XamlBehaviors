// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if WinUI
using Microsoft.UI.Xaml.Controls;
#else
using Windows.UI.Xaml.Controls;
#endif

namespace Microsoft.Xaml.Interactivity;

/// <summary>
/// A trigger that executes its actions when the <see cref="AutoSuggestBox.QuerySubmitted"/> event of the <see cref="AutoSuggestBox"/> it is
/// attached to is raised. The parameter passed to the actions is the <see cref="AutoSuggestBoxQuerySubmittedEventArgs"/> of the event, which has
/// the <see cref="AutoSuggestBoxQuerySubmittedEventArgs.QueryText"/> and the <see cref="AutoSuggestBoxQuerySubmittedEventArgs.ChosenSuggestion"/>.
/// </summary>
/// <remarks>
/// The event is raised when the user commits a query, either by pressing Enter or by clicking the query button or a suggestion. The chosen
/// suggestion is <see langword="null"/> if the user submitted the text without choosing one. The sender passed to the actions is the
/// <see cref="AutoSuggestBox"/> that raised the event.
/// </remarks>
public sealed class QuerySubmittedTriggerBehavior : EventTrigger<AutoSuggestBox>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="QuerySubmittedTriggerBehavior"/> class.
    /// </summary>
    public QuerySubmittedTriggerBehavior()
    {
    }

    /// <inheritdoc/>
    protected override void RegisterEvent(AutoSuggestBox source)
    {
        source.QuerySubmitted += this.OnEvent;
    }

    /// <inheritdoc/>
    protected override void UnregisterEvent(AutoSuggestBox source)
    {
        source.QuerySubmitted -= this.OnEvent;
    }
}
