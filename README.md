# XAML Behaviors

XAML Behaviors is an easy-to-use means of adding common and reusable interactivity to your Windows UWP applications with minimal code. Use of XAML Behaviors is governed by the MIT License

## Build Status

| Platform | Status |
| -------- | ------ |
| Managed | ![Build Managed](https://github.com/microsoft/XamlBehaviors/workflows/Build%20Managed/badge.svg) |

## Getting Started

### Where to get it

- NuGet package for [Managed](https://www.nuget.org/packages/Microsoft.Xaml.Behaviors.Uwp.Managed/)
- [Source Code](https://github.com/Microsoft/XamlBehaviors)

### Resources

- [Documentation](https://github.com/Microsoft/XamlBehaviors/wiki)
- [Samples](/samples)
- [Changelog](https://github.com/Microsoft/XamlBehaviors/wiki/Changelog)
- [![Join the chat at https://gitter.im/Microsoft/XamlBehaviors](https://badges.gitter.im/Microsoft/XamlBehaviors.svg)](https://gitter.im/Microsoft/XamlBehaviors?utm_source=badge&utm_medium=badge&utm_campaign=pr-badge&utm_content=badge)

### More Info

- [Report a bug or ask a question](https://github.com/Microsoft/XamlBehaviors/issues)
- [Contribute](https://github.com/Microsoft/XamlBehaviors/wiki/Contribute-to-XAML-Behaviors)
- [License](http://opensource.org/licenses/MIT)

### Code Example

For an example of using Behaviors in an application, here is a snippet of XAML:

```xml
<Button
    xmlns:Interactivity="using:Microsoft.Xaml.Interactivity"
    xmlns:ui="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
    <Interactivity:Interaction.Behaviors>
        <Interactivity:ClickTriggerBehavior>
            <Interactivity:ChangeDependencyPropertyAction DependencyProperty="{x:Bind ui:Control.BackgroundProperty}">
                <SolidColorBrush Color="Red"/>
            </Interactivity:ChangeDependencyPropertyAction>
        </Interactivity:ClickTriggerBehavior>
    </Interactivity:Interaction.Behaviors>
</Button>
```

There is a trigger for each of the most common events (`Loaded`, `Unloaded`, `Tapped`, `Click`, `Checked`, `SelectionChanged`, ...). To support another event, derive from `EventTrigger<TSource>`. The `x:Bind` to the dependency property needs the XAML to be in a page or a user control.

Event triggers pass the event arguments to their actions. The triggers for events that carry an item (`ItemClickTriggerBehavior`, `SuggestionChosenTriggerBehavior` and, in WinUI, `ItemInvokedTriggerBehavior`) can pass just that item instead, when their `UseClickedItem`, `UseSelectedItem` or `UseInvokedItem` property is set, so an `InvokeCommandAction` gives it to its command without a converter:

```xml
<ListView IsItemClickEnabled="True"
          xmlns:Interactivity="using:Microsoft.Xaml.Interactivity">
    <Interactivity:Interaction.Behaviors>
        <Interactivity:ItemClickTriggerBehavior UseClickedItem="True">
            <Interactivity:InvokeCommandAction Command="{x:Bind ViewModel.OpenItemCommand}"/>
        </Interactivity:ItemClickTriggerBehavior>
    </Interactivity:Interaction.Behaviors>
</ListView>
```

### Using Behaviors SDK

The [documentation](https://github.com/Microsoft/XamlBehaviors/wiki) explains how to install Visual Studio, add the XAML Behaviors NuGet package to your project, and get started using the API.

### Building Behaviors from Source

#### What You Need

- [Visual Studio 2026 w/ Universal Windows Tools](https://visualstudio.microsoft.com/vs/features/universal-windows-platform/)
- [Multilingual App Toolkit](https://developer.microsoft.com/en-us/windows/develop/multilingual-app-toolkit)

#### Clone the Repository

- Go to 'View' -> 'Team Explorer' -> 'Local Git Repositories' -> 'Clone'
- Add the XAML Behaviors repository URL (https://github.com/Microsoft/XamlBehaviors) and hit 'Clone'

#### Build and Create Managed XAML Behaviors NuGet

- If you're using Visual Studio
  - Open the "XamlBehaviors.slnx" solution in Visual Studio
  - Change Build Configuration to Release
  - Build solution with right click > Build, or by clicking F6
- If you're building from CLI (Visual Studio Developer Command prompt):
  - Run `msbuild -restore XamlBehaviors.slnx /p:Configuration=Release`

For UWP:
- Run `msbuild /t:pack src\Microsoft.Xaml.Interactivity.Uwp\Microsoft.Xaml.Interactivity.Uwp.csproj  /p:Configuration=Release`
  - *(Optional)* Add `/p:TimestampPackage=true` to include the timestamp in the NuGet package version

For WinUI:

- Run `msbuild /t:Pack src\Microsoft.Xaml.Interactivity.WinUI\Microsoft.Xaml.Interactivity.WinUI.csproj /p:Configuration=Release`
  - *(Optional)* Add `/p:TimestampPackage=true` to include the timestamp in the NuGet package version
