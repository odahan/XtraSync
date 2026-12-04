using OD.GitHubUpdater;

namespace XtraSync;

/// <summary>Dispatches the updater's auxiliary mode before starting the normal application.</summary>
internal static class Program
{
    [STAThread]
    internal static int Main(string[] args)
    {
        var app = new App { IsApplyingUpdate = GitHubUpdater.TryHandleUpdateMode(args, null) };
        app.InitializeComponent();
        return app.Run();
    }
}
