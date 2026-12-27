namespace XtraSync.Tests;

public sealed class SystemFolderExclusionTests : TestWorkspace
{
    [Theory]
    [InlineData(MirrorMode.Left)]
    [InlineData(MirrorMode.Right)]
    [InlineData(MirrorMode.Both)]
    [InlineData(MirrorMode.UpdateLeft)]
    [InlineData(MirrorMode.UpdateRight)]
    public void VolumeSystemFolderIsIgnoredThroughComparisonAndExecution(MirrorMode mode)
    {
        string volume = Path.GetPathRoot(Left)!.Equals(@"Z:\", StringComparison.OrdinalIgnoreCase) ? @"Y:\" : @"Z:\";
        var fs = new SystemFolderFileSystem(volume);
        var settings = new ComparisonSettings(DeleteExcludedFromDestination: true, ErrorPolicy: new(fs));
        string ordinaryFile = Write(Right, Path.Combine("System Volume Information", "ordinary.txt"));

        using var control = new OperationControl();
        Assert.Empty(FolderService.Compare(volume, Right, settings, control));
        Assert.False(control.Problems.HasIssues);

        var plan = FolderService.Plan(volume, Right, mode, settings, control);
        Assert.Empty(plan.Actions);
        Assert.Empty(plan.Conflicts!);
        Assert.False(FolderService.Execute(plan).Problems.HasIssues);
        Assert.True(File.Exists(ordinaryFile));
        Assert.Equal(0, fs.SystemFolderAccesses);
    }

    [Fact]
    public void SameNameUnderAnOrdinaryRootIsStillScanned()
    {
        string relative = Path.Combine("System Volume Information", "ordinary.txt");
        Write(Left, relative);

        var rows = FolderService.Compare(Left, Right, new());

        Assert.Contains(rows, row => row.RelativePath == relative && row.Status == "Left only");
    }

    private sealed class SystemFolderFileSystem(string volume) : FileSystemAccess
    {
        private readonly string systemFolder = Path.Combine(volume, "sYstem vOlume iNformation");

        public int SystemFolderAccesses { get; private set; }

        public override bool DirectoryExists(string path) => path == volume || base.DirectoryExists(path);

        public override IEnumerable<string> Enumerate(string directory)
        {
            RejectSystemFolderAccess(directory);
            return directory == volume ? [systemFolder] : base.Enumerate(directory);
        }

        public override FileAttributes Attributes(string path)
        {
            RejectSystemFolderAccess(path);
            return path == volume ? FileAttributes.Directory : base.Attributes(path);
        }

        private void RejectSystemFolderAccess(string path)
        {
            if (!path.Equals(systemFolder, StringComparison.OrdinalIgnoreCase)) return;
            SystemFolderAccesses++;
            throw new UnauthorizedAccessException(path);
        }
    }
}
