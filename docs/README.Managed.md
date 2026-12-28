# Build status

![AppVeyor build status](https://ci.appveyor.com/api/projects/status/0dptycdhhykyscr4/branch/master?svg=true)

## Getting started

### Resources

- [Documentation](https://github.com/Microsoft/XamlBehaviors/wiki)
- [Samples](/samples)
- [Changelog](https://github.com/Microsoft/XamlBehaviors/wiki/Changelog)
- [Source code](https://github.com/Microsoft/XamlBehaviors)
- [![Join the Microsoft XAML Behaviors chat on Gitter](https://badges.gitter.im/Microsoft/XamlBehaviors.svg)](https://gitter.im/Microsoft/XamlBehaviors?utm_source=badge&utm_medium=badge&utm_campaign=pr-badge&utm_content=badge)

### More info

- [Report a bug or ask a question](https://github.com/Microsoft/XamlBehaviors/issues)
- [Contribute](https://github.com/Microsoft/XamlBehaviors/wiki/Contribute-to-XAML-Behaviors)
- [License](http://opensource.org/licenses/MIT)

## Code example

The following XAML demonstrates how to use Behaviors in an application:

```xaml
<Button>
 <Interactivity:Interaction.Behaviors>
  <Core:EventTriggerBehavior EventName="Click">
   <Core:ChangePropertyAction PropertyName="Background">
    <Core:ChangePropertyAction.Value>
     <SolidColorBrush Color="Red"/>
    </Core:ChangePropertyAction.Value>
   </Core:ChangePropertyAction>
  </Core:EventTriggerBehavior>
 </Interactivity:Interaction.Behaviors>
</Button>
```

## Using Behaviors SDK

The [documentation](https://github.com/Microsoft/XamlBehaviors/wiki) explains how to install Visual Studio, add the XAML Behaviors NuGet package to a project, and start using the API.

## Building Behaviors from source

Requirements:

- [Visual Studio 2026 with Universal Windows Tools](https://visualstudio.microsoft.com/vs/features/universal-windows-platform/)

Clone the repository.

- Go to **View** > **Team Explorer** > **Local Git Repositories** > **Clone**
- Add the XAML Behaviors repository URL (<https://github.com/Microsoft/XamlBehaviors>) and select **Clone**

Build and package the managed XAML Behaviors NuGet packages.

- Open the `XamlBehaviors.slnx` solution in Visual Studio.
- Change the build configuration to **Release**.
- Build (**Ctrl** + **B**).
- Build the packages as described in the [README](../README.md#build-and-create-managed-xaml-behaviors-nuget): run `msbuild -restore XamlBehaviors.slnx /p:Configuration=Release`, then `msbuild /t:pack` for `src\Microsoft.Xaml.Interactivity.Uwp` and `src\Microsoft.Xaml.Interactivity.WinUI`.
