using System.Windows;
using Wpf.Ui.Controls;
using MessageBox = Wpf.Ui.Controls.MessageBox;
using MessageBoxResult = Wpf.Ui.Controls.MessageBoxResult;

namespace XtraSync;

/// <summary>Shows update prompts using the application's active WPF-UI theme.</summary>
internal static class UpdateDialog
{
    internal static async Task<bool> ShowAsync(Window? owner, string title, string message, string? action = null)
    {
        var dialog = new MessageBox
        {
            Owner = owner,
            WindowStartupLocation = owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner,
            Title = title,
            Content = new System.Windows.Controls.TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, MaxWidth = 460 },
            PrimaryButtonText = action ?? "",
            PrimaryButtonAppearance = ControlAppearance.Primary,
            CloseButtonText = action is null ? "OK" : "Later"
        };
        return await dialog.ShowDialogAsync() == MessageBoxResult.Primary;
    }
}
