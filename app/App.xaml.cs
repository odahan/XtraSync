using System.Windows;
using System.IO;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace XtraSync;

public partial class App : Application
{
    public static AppThemeMode CurrentTheme { get; private set; } = AppThemeMode.System;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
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

            var preference = new ThemePreference();
            preference.Load();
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

            window.Show();
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            Shutdown(1);
        }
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
        if (mode == AppThemeMode.System)
        {
            ApplicationThemeManager.ApplySystemTheme();
            return;
        }

        ApplicationThemeManager.Apply(mode == AppThemeMode.Dark ? ApplicationTheme.Dark : ApplicationTheme.Light,
            WindowBackdropType.None, updateAccent: true);
    }

    private static AppThemeMode? RequestedTheme(string[] args)
    {
        int index = Array.IndexOf(args, "--theme");
        return index >= 0 && index + 1 < args.Length && Enum.TryParse(args[index + 1], ignoreCase: true, out AppThemeMode mode)
            ? mode
            : null;
    }
}
