using System.Windows;
using System.IO;
using OD.GitHubUpdater;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace XtraSync;

public partial class App : Application
{
    private static readonly Lazy<ResourceDictionary> NoirPalette = new(() => new ResourceDictionary
    {
        Source = new Uri("pack://application:,,,/XtraSync;component/NoirPalette.xaml")
    });

    public static AppThemeMode CurrentTheme { get; private set; } = AppThemeMode.System;
    internal bool IsApplyingUpdate { get; init; }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var preference = new ThemePreference();
            preference.Load();
            if (IsApplyingUpdate)
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown;
                ApplyTheme(preference.Mode);
                await ApplyUpdateAsync();
                return;
            }

            string? screenshotPath = null;
            int screenshotIndex = Array.IndexOf(e.Args, "--screenshot");
            if (screenshotIndex >= 0)
            {
                if (screenshotIndex + 1 >= e.Args.Length ||
                    string.IsNullOrWhiteSpace(e.Args[screenshotIndex + 1]))
                {
                    throw new ArgumentException("Usage: XtraSync --screenshot <file.png>");
                }

                screenshotPath = Path.GetFullPath(e.Args[screenshotIndex + 1]);
            }

            ApplyTheme(RequestedTheme(e.Args) ?? preference.Mode);

            Window window = screenshotPath is not null && e.Args.Contains("--filters")
                ? new FilterDialog(new FilterSettings())
                : screenshotPath is not null && e.Args.Contains("--review")
                ? ScreenshotCapture.CreateReviewWindow()
                : screenshotPath is not null && e.Args.Contains("--progress")
                ? ScreenshotCapture.CreateProgressWindow()
                : new MainWindow();
            MainWindow = window;
            if (screenshotPath is not null)
            {
                ScreenshotCapture.Configure(window, screenshotPath);
            }
            else if (window is MainWindow mainWindow)
            {
                mainWindow.EnableUpdateChecks();
            }

            window.Show();
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            Shutdown(1);
        }
    }

    private async Task ApplyUpdateAsync()
    {
        var apply = Task.Run(() => GitHubUpdater.ApplyUpdateModeAsync(showFailureMessage: false));
        UpdateProgressWindow? waitWindow = null;
        if (await Task.WhenAny(apply, Task.Delay(200)) != apply)
        {
            waitWindow = new UpdateProgressWindow(null, "Installing the update and restarting XtraSync…");
            waitWindow.Show();
        }

        UpdateDiagnostic? failure;
        try
        {
            failure = await apply;
        }
        finally
        {
            waitWindow?.Dismiss();
        }

        if (failure is not null)
        {
            string title = failure.Code == UpdateErrorCode.NoPendingUpdate ? "No update pending" : "Update failed";
            await UpdateDialog.ShowAsync(null, title, failure.Message);
        }

        Shutdown(failure is null ? 0 : 1);
    }

    /// <summary>Applies a theme immediately and remembers the choice for the next launch.</summary>
    public static void ChangeTheme(AppThemeMode mode)
    {
        ApplyTheme(mode);
        try
        {
            new ThemePreference { Mode = mode }.Save();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The choice still applies to this session when the preference file cannot be written.
        }
    }

    private static void ApplyTheme(AppThemeMode mode)
    {
        CurrentTheme = mode;
        var dictionaries = Current.Resources.MergedDictionaries;
        if (NoirPalette.IsValueCreated)
            dictionaries.Remove(NoirPalette.Value);

        if (mode == AppThemeMode.System)
        {
            ApplicationThemeManager.ApplySystemTheme();
            return;
        }

        ApplicationThemeManager.Apply(mode == AppThemeMode.Light ? ApplicationTheme.Light : ApplicationTheme.Dark,
            WindowBackdropType.None, updateAccent: true);

        if (mode == AppThemeMode.Noir)
            dictionaries.Add(NoirPalette.Value);
    }

    private static AppThemeMode? RequestedTheme(string[] args)
    {
        int index = Array.IndexOf(args, "--theme");
        return index >= 0 && index + 1 < args.Length && Enum.TryParse(args[index + 1], ignoreCase: true, out AppThemeMode mode)
            ? mode
            : null;
    }
}
