// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

#if NET8_0_OR_GREATER
using WinRT;
#endif

#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Animation;
#else
using Windows.UI.Xaml;
using Windows.UI.Xaml.Media.Animation;
#endif

namespace Microsoft.Xaml.Interactivity;

#if WinUI
/// <summary>
/// An action that will change the state of the specified <seealso cref="Microsoft.UI.Xaml.Media.Animation.Storyboard"/> when executed.
/// </summary>
#else
/// <summary>
/// An action that will change the state of the specified <seealso cref="Windows.UI.Xaml.Media.Animation.Storyboard"/> when executed.
/// </summary>
#endif
public sealed class ControlStoryboardAction : DependencyObject, IAction
{
    /// <summary>
    /// Identifies the <seealso cref="ControlStoryboardOption"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ControlStoryboardOptionProperty = DependencyProperty.Register(
        "ControlStoryboardOption",
        typeof(ControlStoryboardOption),
        typeof(ControlStoryboardAction),
        new PropertyMetadata(ControlStoryboardOption.Play));

    /// <summary>
    /// Identifies the <seealso cref="Storyboard"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty StoryboardProperty = DependencyProperty.Register(
        "Storyboard",
        typeof(Storyboard),
        typeof(ControlStoryboardAction),
        new PropertyMetadata(null, new PropertyChangedCallback(ControlStoryboardAction.OnStoryboardChanged)));

    private bool _isPaused;

#if WinUI
    /// <summary>
    /// Gets or sets the action to execute on the <see cref="Microsoft.UI.Xaml.Media.Animation.Storyboard"/>. This is a dependency property.
    /// </summary>
#else
    /// <summary>
    /// Gets or sets the action to execute on the <see cref="Windows.UI.Xaml.Media.Animation.Storyboard"/>. This is a dependency property.
    /// </summary>
#endif
    public ControlStoryboardOption ControlStoryboardOption
    {
        get => (ControlStoryboardOption)GetValue(ControlStoryboardAction.ControlStoryboardOptionProperty);
        set => SetValue(ControlStoryboardAction.ControlStoryboardOptionProperty, value);
    }

#if WinUI
    /// <summary>
    /// Gets or sets the targeted <see cref="Microsoft.UI.Xaml.Media.Animation.Storyboard"/>. This is a dependency property.
    /// </summary>
#else
    /// <summary>
    /// Gets or sets the targeted <see cref="Windows.UI.Xaml.Media.Animation.Storyboard"/>. This is a dependency property.
    /// </summary>
#endif
    public Storyboard? Storyboard
    {
#if NET8_0_OR_GREATER
        [DynamicWindowsRuntimeCast(typeof(Storyboard))]
#endif
        get => (Storyboard?)GetValue(ControlStoryboardAction.StoryboardProperty);
        set => SetValue(ControlStoryboardAction.StoryboardProperty, value);
    }

    /// <summary>
    /// Executes the action.
    /// </summary>
    /// <param name="sender">The <see cref="object"/> that is passed to the action by the behavior. Generally this is <seealso cref="Microsoft.Xaml.Interactivity.IBehavior.AssociatedObject"/> or a target object. It can be <see langword="null"/>.</param>
    /// <param name="parameter">The value of this parameter is determined by the caller. It can be <see langword="null"/>.</param>
    /// <returns>True if the specified operation is invoked successfully; else false.</returns>
    public object Execute(object? sender, object? parameter)
    {
        if (Storyboard == null)
        {
            return false;
        }

        switch (ControlStoryboardOption)
        {
            case ControlStoryboardOption.Play:
                Storyboard.Begin();
                break;

            case ControlStoryboardOption.Stop:
                Storyboard.Stop();
                break;

            case ControlStoryboardOption.TogglePlayPause:
                {
                    ClockState currentState = Storyboard.GetCurrentState();

                    if (currentState == ClockState.Stopped)
                    {
                        _isPaused = false;
                        Storyboard.Begin();
                    }
                    else if (_isPaused)
                    {
                        _isPaused = false;
                        Storyboard.Resume();
                    }
                    else
                    {
                        _isPaused = true;
                        Storyboard.Pause();
                    }
                }

                break;

            case ControlStoryboardOption.Pause:
                Storyboard.Pause();
                break;

            case ControlStoryboardOption.Resume:
                Storyboard.Resume();
                break;

            case ControlStoryboardOption.SkipToFill:
                Storyboard.SkipToFill();
                break;

            default:
                return false;
        }

        return true;
    }

    private static void OnStoryboardChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ControlStoryboardAction? action = sender as ControlStoryboardAction;
        action?._isPaused = false;
    }
}