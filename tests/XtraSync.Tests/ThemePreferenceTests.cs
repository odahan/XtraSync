namespace XtraSync.Tests;

public sealed class ThemePreferenceTests : TestWorkspace
{
    private string FilePath => Path.Combine(Root, "settings", "theme.json");

    [Fact]
    public void DefaultsToSystemWhenNothingWasSaved()
    {
        var preference = new ThemePreference(FilePath);
        preference.Load();
        Assert.Equal(AppThemeMode.System, preference.Mode);
    }

    [Theory]
    [InlineData(AppThemeMode.Light)]
    [InlineData(AppThemeMode.Dark)]
    [InlineData(AppThemeMode.Noir)]
    [InlineData(AppThemeMode.System)]
    public void RoundTripsEachMode(AppThemeMode mode)
    {
        new ThemePreference(FilePath) { Mode = mode }.Save();

        var reloaded = new ThemePreference(FilePath);
        reloaded.Load();
        Assert.Equal(mode, reloaded.Mode);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("{\"Mode\":\"Neon\"}")]
    [InlineData("{\"Mode\":42}")]
    [InlineData("[]")]
    public void FallsBackToSystemForDamagedOrUnknownSettings(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, content);

        var preference = new ThemePreference(FilePath) { Mode = AppThemeMode.Dark };
        preference.Load();
        Assert.Equal(AppThemeMode.System, preference.Mode);
    }
}
