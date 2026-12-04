using System.IO;
using System.Text.Json;

namespace XtraSync;

public enum AppThemeMode
{
    System,
    Light,
    Dark,
    Noir
}

/// <summary>Stores the chosen appearance in the current user's local application data.</summary>
public sealed class ThemePreference
{
    private readonly string filePath;

    public AppThemeMode Mode { get; set; } = AppThemeMode.System;

    public ThemePreference() : this(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "XtraSync", "theme.json"))
    {
    }

    public ThemePreference(string filePath)
    {
        this.filePath = filePath;
    }

    /// <summary>Loads the preference without preventing startup when the file is unavailable or damaged.</summary>
    public void Load()
    {
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(filePath));
            Mode = ReadMode(document.RootElement);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            Mode = AppThemeMode.System;
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllText(filePath, JsonSerializer.Serialize(new { Mode = Mode.ToString() }));
    }

    private static AppThemeMode ReadMode(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(nameof(Mode), out var value) &&
        value.ValueKind == JsonValueKind.String && Enum.TryParse(value.GetString(), ignoreCase: true, out AppThemeMode mode)
            ? mode
            : AppThemeMode.System;
}
