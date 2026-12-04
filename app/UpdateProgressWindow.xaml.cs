using System.ComponentModel;
using System.Windows;
using Wpf.Ui.Controls;

namespace XtraSync;

/// <summary>Shows download progress and indicates when the application is being updated.</summary>
internal partial class UpdateProgressWindow : FluentWindow
{
    private bool canClose;

    internal UpdateProgressWindow(Window? owner, string phase, long downloadSize = 0)
    {
        InitializeComponent();
        Owner = owner;
        WindowStartupLocation = owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        PhaseText.Text = phase;
        Progress.IsIndeterminate = downloadSize <= 0;
        if (downloadSize > 0)
            Progress.Maximum = downloadSize;
    }

    /// <summary>Updates the bar with the number of bytes received.</summary>
    internal void ReportDownload(long bytes)
    {
        if (Progress.IsIndeterminate || !IsVisible)
            return;

        Progress.Value = bytes;
        if (bytes >= Progress.Maximum)
            SetWaitingPhase("Verifying the download…");
    }

    /// <summary>Shows a phase whose duration is unknown.</summary>
    internal void SetWaitingPhase(string message)
    {
        PhaseText.Text = message;
        Progress.IsIndeterminate = true;
    }

    /// <summary>Closes the window when the current process finishes its update work.</summary>
    internal void Dismiss()
    {
        if (IsVisible)
        {
            canClose = true;
            Close();
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        e.Cancel = !canClose;
    }
}
