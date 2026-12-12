namespace XtraSync.Tests;

public sealed class DirectionalUpdateTests : TestWorkspace
{
    [Theory]
    [InlineData(MirrorMode.UpdateLeft)]
    [InlineData(MirrorMode.UpdateRight)]
    public async Task UpdateCommandReviewsAndWritesOnlyToItsDestination(MirrorMode mode)
    {
        string source = mode == MirrorMode.UpdateRight ? Left : Right;
        string destination = mode == MirrorMode.UpdateRight ? Right : Left;
        Write(source, "added.txt", "new file");
        Write(source, "replace.txt", "new version", 10);
        Write(source, "keep-newer.txt", "old source");
        Write(source, "equal.txt", "same time");
        Directory.CreateDirectory(Path.Combine(source, "empty"));
        Write(destination, "replace.txt", "old version");
        Write(destination, "keep-newer.txt", "new destination", 10);
        Write(destination, "equal.txt", "different size");
        string destinationOnly = Write(destination, Path.Combine("retained", "keep.txt"), "keep");
        string excluded = Write(destination, "exclude.tmp", "excluded");
        Write(source, "source.tmp");

        var model = CreateViewModel();
        model.DeleteExcludedFromDestination = true;
        model.Exclusions = "*.tmp";
        var command = mode == MirrorMode.UpdateRight ? model.UpdateRightCommand : model.UpdateLeftCommand;
        int reviews = 0;
        model.ConfirmMirror = plan =>
        {
            reviews++;
            Assert.True(plan.UpdateOnly);
            Assert.Equal(source, plan.Source);
            Assert.Equal(destination, plan.Destination);
            Assert.False(plan.DeleteExcludedFromDestination);
            Assert.All(plan.Actions, action => Assert.False(action.Reverse));
            Assert.Equal(3, plan.Actions.Count);
            Assert.False(File.Exists(Path.Combine(destination, "added.txt")));
            Assert.Equal("old version", File.ReadAllText(Path.Combine(destination, "replace.txt")));
            var review = new ReviewDialogViewModel(plan);
            Assert.Equal("Apply update", review.ApplyLabel);
            Assert.Equal(1, review.Statistics.ReplaceFiles);
            Assert.Equal(0, review.Statistics.DeleteFiles);
            Assert.Equal(0, review.Statistics.DeleteFolders);
            Assert.StartsWith("equal.txt", Assert.Single(review.Conflicts));
            return reviews == 2;
        };

        await command.ExecuteAsync(null);
        Assert.False(File.Exists(Path.Combine(destination, "added.txt")));
        await command.ExecuteAsync(null);

        Assert.Equal(2, reviews);
        Assert.StartsWith("Completed with issues: 2 files copied, 0 deleted", model.Status);
        Assert.Equal("new file", File.ReadAllText(Path.Combine(destination, "added.txt")));
        Assert.Equal("new version", File.ReadAllText(Path.Combine(destination, "replace.txt")));
        Assert.Equal(Baseline.AddSeconds(10), File.GetLastWriteTimeUtc(Path.Combine(destination, "replace.txt")));
        Assert.True(Directory.Exists(Path.Combine(destination, "empty")));
        Assert.Equal("new destination", File.ReadAllText(Path.Combine(destination, "keep-newer.txt")));
        Assert.Equal("different size", File.ReadAllText(Path.Combine(destination, "equal.txt")));
        Assert.Equal("keep", File.ReadAllText(destinationOnly));
        Assert.Equal("excluded", File.ReadAllText(excluded));
        Assert.False(File.Exists(Path.Combine(destination, "source.tmp")));
        Assert.False(Directory.Exists(Path.Combine(source, "retained")));
        Assert.Equal("old source", File.ReadAllText(Path.Combine(source, "keep-newer.txt")));
        Assert.Equal("same time", File.ReadAllText(Path.Combine(source, "equal.txt")));
        Assert.Empty(FolderService.Plan(Left, Right, mode, new(Exclusions: "*.tmp")).Actions);
    }

    [Fact]
    public void UpdateProtectsTypeConflictsAndEntriesHiddenByTypedFilters()
    {
        Write(Left, "file-over-folder");
        string retainedChild = Write(Right, Path.Combine("file-over-folder", "keep.txt"));
        Write(Left, Path.Combine("folder-over-file", "child.txt"));
        string retainedFile = Write(Right, "folder-over-file");
        Write(Left, Path.Combine("hidden-file", "child.txt"));
        string hiddenFile = Write(Right, "hidden-file");
        Write(Left, "hidden-folder");
        string hiddenChild = Write(Right, Path.Combine("hidden-folder", "keep.txt"));
        Write(Left, "independent.txt");

        var plan = FolderService.Plan(Left, Right, MirrorMode.UpdateRight,
            new(FileExclusions: "hidden-file", FolderExclusions: "hidden-folder"));

        Assert.Equal(4, plan.Conflicts!.Count);
        Assert.Equal(new FileAction("Copy file", "independent.txt"), Assert.Single(plan.Actions));
        FolderService.Execute(plan);
        Assert.True(File.Exists(retainedChild));
        Assert.True(File.Exists(retainedFile));
        Assert.True(File.Exists(hiddenFile));
        Assert.True(File.Exists(hiddenChild));
        Assert.True(File.Exists(Path.Combine(Right, "independent.txt")));
    }

    [Fact]
    public void ShallowUpdateRetainsDirectoriesAndUsesTheSelectedTimestampRules()
    {
        Write(Left, "collision");
        string retainedChild = Write(Right, Path.Combine("collision", "keep.txt"));
        Write(Left, Path.Combine("subfolder", "child.txt"));
        Write(Left, "different.txt", "new version", 10);
        string existingFile = Write(Right, "different.txt", "old");
        Write(Left, "added.txt");

        var plan = FolderService.Plan(Left, Right, MirrorMode.UpdateRight,
            new(IncludeSubfolders: false, CompareTimestamps: false));

        Assert.Equal(2, plan.Conflicts!.Count);
        Assert.Equal(new FileAction("Copy file", "added.txt"), Assert.Single(plan.Actions));
        FolderService.Execute(plan);
        Assert.Equal("old", File.ReadAllText(existingFile));
        Assert.True(File.Exists(retainedChild));
        Assert.False(Directory.Exists(Path.Combine(Right, "subfolder")));
    }

    [Fact]
    public void FailedUpdateCopyPreservesTheExistingDestinationVersion()
    {
        string source = Write(Left, "file.txt", "new version", 10);
        string destination = Write(Right, "file.txt", "old version");
        var fs = new FaultFileSystem
        {
            OpenFault = (path, _) => path == source ? new UnauthorizedAccessException("denied") : null
        };
        var plan = FolderService.Plan(Left, Right, MirrorMode.UpdateRight, new(ErrorPolicy: fs.Policy()));

        var result = FolderService.Execute(plan);

        Assert.Equal(1, result.Problems.FailedFiles);
        Assert.Equal("old version", File.ReadAllText(destination));
        Assert.Empty(Directory.GetFiles(Right, "*.tmp"));
    }

    [Fact]
    public void UpdateRejectsAnUnreviewedChangeToAFileItWouldReplace()
    {
        Write(Left, "file.txt", "source", 10);
        Write(Right, "file.txt", "original");
        var plan = FolderService.Plan(Left, Right, MirrorMode.UpdateRight, new());
        string destination = Write(Right, "file.txt", "changed after preview", 20);

        var exception = Assert.Throws<RunAbortedException>(() => FolderService.Execute(plan));

        Assert.Equal(ErrorCategory.StalePlan, exception.Category);
        Assert.Equal("changed after preview", File.ReadAllText(destination));
    }
}
