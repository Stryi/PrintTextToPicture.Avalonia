using System.Text.Json;

namespace PrintTextToPicture.AvaloniaApp;

internal sealed record AppSettings
{
    public string SourceDirectory { get; init; } = string.Empty;
    public string DestinationDirectory { get; init; } = string.Empty;
    public bool Overwrite { get; init; } = true;
    public bool ResizeToFit { get; init; } = true;
    public bool AddText { get; init; } = true;
    public int MaxWidth { get; init; } = 1920;
    public int MaxHeight { get; init; } = 1080;
    public int Quality { get; init; } = 75;
}

internal static class AppSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PrintTextToPicture.Avalonia",
        "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath))
                return new AppSettings();

            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath)) ?? new AppSettings();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        var settingsPath = SettingsPath;
        var settingsDirectory = Path.GetDirectoryName(settingsPath)!;
        Directory.CreateDirectory(settingsDirectory);

        var temporaryPath = settingsPath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(settings, JsonOptions));
        File.Move(temporaryPath, settingsPath, overwrite: true);
    }
}
