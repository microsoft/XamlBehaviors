// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using Microsoft.Testing.Extensions;
using Windows.ApplicationModel.Activation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace ManagedUnitTests;

/// <summary>
/// The test app. It is the Microsoft.Testing.Platform host, so it runs the tests when it is launched.
/// </summary>
public sealed partial class App : Application
{
    public App()
    {
        this.InitializeComponent();
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs e)
    {
        // The window content must not implement INavigate (like a Frame does). NavigateToPageAction navigates the
        // content of the window when it is one, and its tests rely on the sender (and its ancestors) being used instead.
        Window.Current.Content ??= new Grid();

        Window.Current.Activate();

        try
        {
            string[] arguments = PackagedAppExtensions.GetTestApplicationArguments(e.Arguments);

            Environment.ExitCode = await MicrosoftTestingPlatformApplication.RunAsync(arguments);
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            Environment.ExitCode = 1;
        }
        finally
        {
            Exit();
        }
    }
}