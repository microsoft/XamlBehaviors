// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;

namespace ManagedUnitTests;

/// <summary>
/// The test app. It is the Microsoft.Testing.Platform host, so it runs the tests when it is launched.
/// </summary>
public partial class UnitTestApp : Application
{
    private Window _window;

    public UnitTestApp()
    {
        this.InitializeComponent();
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        // The window content must not implement INavigate (like a Frame does). NavigateToPageAction navigates the
        // content of the window when it is one, and its tests rely on the sender (and its ancestors) being used instead.
        Grid content = new Grid();
        TaskCompletionSource loaded = new TaskCompletionSource();
        content.Loaded += (sender, e) => loaded.TrySetResult();

        _window = new Window { Content = content };
        _window.Activate();

        // This process has already started the application, so the dispatcher for [UITestMethod] has to be set here.
        // Don't use [assembly: WinUITestTarget] in a test app that is its own host, as it would start a second application.
        UITestMethodAttribute.DispatcherQueue = _window.DispatcherQueue;
        TestUtilities.Window = _window;

        try
        {
            // The tests use the XamlRoot of the window, which is only available once its content is loaded
            await loaded.Task;

            Environment.ExitCode = await MicrosoftTestingPlatformApplication.RunAsync(Environment.GetCommandLineArgs()[1..]);
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            Environment.ExitCode = 1;
        }
        finally
        {
            // Closing the window lets the process exit once the tests are done
            _window.Close();
            Exit();
        }
    }
}