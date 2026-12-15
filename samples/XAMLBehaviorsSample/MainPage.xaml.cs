// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace XAMLBehaviorsSample;

/// <summary>
/// An empty page that can be used on its own or navigated to within a Frame.
/// </summary>
public sealed partial class MainPage : Page
{
    private readonly DataTriggerControl _datatrigger;
    private EventTriggerControl _eventtrigger;
    private readonly IncrementalUpdateControl _incrementaltrigger;

    private readonly CallMethodControl _callmethodaction;
    private readonly GoToStateControl _gotostateaction;
    private readonly ChangePropertyControl _changepropertyaction;
    private readonly ControlStoryboardControl _controlstoryboardaction;
    private readonly PlaySoundControl _playsoundaction;
    private readonly NavigateToPageControl _navigatetopageaction;
    private readonly InvokeCommandControl _invokecommandaction;

    private readonly CustomBehaviorControl _custombehavioraction;
    private readonly CustomActionControl _customactionaction;

    public MainPage()
    {
        this.InitializeComponent();

        _datatrigger = new DataTriggerControl();
        _eventtrigger = new EventTriggerControl();
        _incrementaltrigger = new IncrementalUpdateControl();

        _callmethodaction = new CallMethodControl();
        _gotostateaction = new GoToStateControl();
        _changepropertyaction = new ChangePropertyControl();
        _controlstoryboardaction = new ControlStoryboardControl();
        _playsoundaction = new PlaySoundControl();
        _navigatetopageaction = new NavigateToPageControl();
        _invokecommandaction = new InvokeCommandControl();

        _custombehavioraction = new CustomBehaviorControl();
        _customactionaction = new CustomActionControl();
    }

    private bool CheckLastPage(Type desiredPage)
    {
        PageStackEntry lastPage = Frame.BackStack.LastOrDefault();
        return (lastPage != null && lastPage.SourcePageType.Equals(desiredPage)) ? true : false;
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        if (CheckLastPage(typeof(NavigatePageSample)))
        {
            tabView.SelectedIndex = 1;
            ActionsContent.Children.Clear();
            ActionsContent.Children.Add(_navigatetopageaction);
        }
    }

    private void DataTriggerButton_Click(object sender, RoutedEventArgs e)
    {
        BehaviorsContent.Children.Clear();
        BehaviorsContent.Children.Add(_datatrigger);
    }

    private void EventTriggerButton_Click(object sender, RoutedEventArgs e)
    {
        _eventtrigger = new EventTriggerControl();
        BehaviorsContent.Children.Clear();
        BehaviorsContent.Children.Add(_eventtrigger);
    }

    private void IncrementalUpdateButton_Click(object sender, RoutedEventArgs e)
    {
        BehaviorsContent.Children.Clear();
        BehaviorsContent.Children.Add(_incrementaltrigger);
    }

    private void CallMethodButton_Click(object sender, RoutedEventArgs e)
    {
        ActionsContent.Children.Clear();
        ActionsContent.Children.Add(_callmethodaction);
    }

    private void ChangePropertyButton_Click(object sender, RoutedEventArgs e)
    {
        ActionsContent.Children.Clear();
        ActionsContent.Children.Add(_changepropertyaction);
    }

    private void ControlStoryboardButton_Click(object sender, RoutedEventArgs e)
    {
        ActionsContent.Children.Clear();
        ActionsContent.Children.Add(_controlstoryboardaction);
    }

    private void PlaySoundButton_Click(object sender, RoutedEventArgs e)
    {
        ActionsContent.Children.Clear();
        ActionsContent.Children.Add(_playsoundaction);
    }

    private void GoToStateButton_Click(object sender, RoutedEventArgs e)
    {
        ActionsContent.Children.Clear();
        ActionsContent.Children.Add(_gotostateaction);
    }

    private void InvokeCommandButton_Click(object sender, RoutedEventArgs e)
    {
        ActionsContent.Children.Clear();
        ActionsContent.Children.Add(_invokecommandaction);
    }

    private void NavigateToPageButton_Click(object sender, RoutedEventArgs e)
    {
        ActionsContent.Children.Clear();
        ActionsContent.Children.Add(_navigatetopageaction);
    }

    private void CustomBehavior_Click(object sender, RoutedEventArgs e)
    {
        CustomContent.Children.Clear();
        CustomContent.Children.Add(_custombehavioraction);
    }

    private void CustomAction_Click(object sender, RoutedEventArgs e)
    {
        CustomContent.Children.Clear();
        CustomContent.Children.Add(_customactionaction);
    }
}