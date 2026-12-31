using System;
using Microsoft.UI.Xaml;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;

namespace ComputeSharp.D2D1.WinUI.Tests;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// The window hosting the tests that need to run on the UI thread.
    /// </summary>
    private Window? window;

    /// <summary>
    /// Creates a new <see cref="App"/> instance.
    /// </summary>
    public App()
    {
        InitializeComponent();
    }

    /// <inheritdoc/>
    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        this.window = new Window();
        this.window.Activate();

        UITestMethodAttribute.DispatcherQueue = this.window.DispatcherQueue;

        // If the test run fails to complete, make sure the application still reports an error
        Environment.ExitCode = 1;

        try
        {
            // Run all tests, and forward the result of the test run as the exit code of the application
            Environment.ExitCode = await MicrosoftTestingPlatformApplication.RunAsync(Environment.GetCommandLineArgs()[1..]);
        }
        finally
        {
            this.window.Close();

            Exit();
        }
    }
}