using OD.GitHubUpdater;

namespace XtraSync;

/// <summary>Dispatches the updater's auxiliary mode before starting the normal application.</summary>
internal static class Program
{
    [STAThread]
    internal static int Main(string[] args)
    {
        UpdateDiagnostic? diagnostic = null;
        if (GitHubUpdater.TryHandleUpdateMode(args, null))
        {
            diagnostic = GitHubUpdater.ApplyUpdateModeAsync(showFailureMessage: false).GetAwaiter().GetResult();
            if (diagnostic is null)
                return 0;
        }

        var app = new App { UpdateFailure = diagnostic };
        app.InitializeComponent();
        return app.Run();
    }
}
