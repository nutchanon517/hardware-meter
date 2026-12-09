using System.Text.Json;
using System.Text.Json.Serialization;
using HardwareMeter.Core.Logging;

namespace HardwareMeter.Core.Settings;

/// <summary>
/// Loads and saves <see cref="AppSettings"/> as a JSON file. A missing, unreadable or corrupt file loads as
/// the defaults; settings missing from the file keep their defaults.
/// </summary>
public sealed class JsonSettingsStore(string path, IErrorLog? log = null) : ISettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    /// <summary>The default file: %LOCALAPPDATA%\HardwareMeter\settings.json.</summary>
    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HardwareMeter", "settings.json");

    public AppSettings Load()
    {
        if (!File.Exists(path))
            return new AppSettings();
        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Options);
            if (settings is { OverlayHotkey: not null, OpenDetails: not null, ComponentFilter.Count: > 0 }
                && Enum.IsDefined(settings.OverlayCorner) && Enum.IsDefined(settings.CompactComponent)
                && settings.Thresholds?.AreValid() == true)
                return settings;
            log?.Error($"Settings file {path} is invalid; using the defaults.");
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            log?.Error($"Settings file {path} could not be read; using the defaults.", e);
        }
        return new AppSettings();
    }

    // Written to a temporary file first, so a crash mid-write never leaves a half-written settings file.
    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(settings, Options));
        File.Move(temporary, path, overwrite: true);
    }
}
