using System.Windows;
using System.Windows.Threading;
using OD.GitHubUpdater;

namespace XtraSync;

public partial class MainWindow
{
    private readonly GitHubUpdater updater = new(new UpdateOptions
    {
        Owner = "odahan",
        Repository = "XtraSync",
        AssetName = "XtraSync.exe"
    });

    private readonly CancellationTokenSource updateLifetime = new();
    private bool checkingForUpdates;
    private bool closingForUpdate;

    /// <summary>Starts the periodic check after the normal window has loaded.</summary>
    internal void EnableUpdateChecks()
    {
        Loaded += CheckForUpdatesOnLoad;
    }

    protected override void OnClosed(EventArgs e)
    {
        updateLifetime.Cancel();
        if (!checkingForUpdates)
            updateLifetime.Dispose();
        base.OnClosed(e);
    }

    private async void CheckForUpdatesOnLoad(object sender, RoutedEventArgs e)
    {
        Loaded -= CheckForUpdatesOnLoad;
        await CheckForUpdatesAsync(manual: false);
    }

    private async void CheckForUpdatesClicked(object sender, RoutedEventArgs e) =>
        await CheckForUpdatesAsync(manual: true);

    private async Task CheckForUpdatesAsync(bool manual)
    {
        if (checkingForUpdates)
            return;

        var viewModel = (MainViewModel)DataContext;
        var cancellation = updateLifetime.Token;
        checkingForUpdates = true;
        CheckForUpdatesButton.IsEnabled = false;
        try
        {
            if (manual)
                UpdateStatus.Text = "Checking for updates…";

            var check = await updater.CheckAsync(force: manual, cancellationToken: cancellation);
            cancellation.ThrowIfCancellationRequested();
            UpdateStatus.Text = "";

            if (check.Update is not { } update)
            {
                if (manual && check.Diagnostic is { } checkError)
                    await UpdateDialog.ShowAsync(this, "Update check failed", checkError.Message);
                else if (manual && check.Status == CheckStatus.UpToDate)
                    await UpdateDialog.ShowAsync(this, "XtraSync is up to date", $"You are running {viewModel.AppVersion}.");
                return;
            }

            string version = update.RemoteVersion.ToString(update.RemoteVersion.Revision > 0 ? 4 : 3);
            if (!viewModel.CanInstallUpdate)
            {
                if (manual)
                    await UpdateDialog.ShowAsync(this, "Update available",
                        $"Version {version} is available. Finish the current operation before installing it.");
                return;
            }

            bool accepted = await UpdateDialog.ShowAsync(this, "Update available",
                $"Download XtraSync {version} and restart?", "Update");
            if (!accepted)
                return;

            cancellation.ThrowIfCancellationRequested();
            var waitWindow = new UpdateProgressWindow(this, $"Downloading XtraSync {version}…", update.AssetSize);
            waitWindow.Show();
            InstallResult result;
            try
            {
                await Dispatcher.Yield(DispatcherPriority.Background);
                result = await updater.InstallAsync(update, canClose: () => Dispatcher.Invoke(() =>
                {
                    if (cancellation.IsCancellationRequested || closingRequested || !viewModel.CanInstallUpdate)
                        return false;

                    viewModel.IsUpdateShutdownPending = true;
                    waitWindow.SetWaitingPhase("Preparing to restart…");
                    return true;
                }), progress: new Progress<long>(waitWindow.ReportDownload), cancellationToken: cancellation);
            }
            finally
            {
                waitWindow.Dismiss();
            }

            if (result.Status == InstallStatus.ReadyToExit)
            {
                closingForUpdate = true;
                Close();
                return;
            }

            viewModel.IsUpdateShutdownPending = false;
            cancellation.ThrowIfCancellationRequested();
            if (result.Diagnostic is { } installError)
                await UpdateDialog.ShowAsync(this, "Update failed", installError.Message);
            else if (!closingRequested)
                await UpdateDialog.ShowAsync(this, "Update postponed", "Finish the current operation, then check for updates again.");
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // Closing the window cancels an outstanding check or download.
        }
        finally
        {
            checkingForUpdates = false;
            if (cancellation.IsCancellationRequested)
            {
                updateLifetime.Dispose();
            }
            else
            {
                viewModel.IsUpdateShutdownPending = false;
                UpdateStatus.Text = "";
                CheckForUpdatesButton.IsEnabled = true;
            }
        }
    }
}
