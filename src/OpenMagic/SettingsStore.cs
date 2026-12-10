using System.Text.Json;

namespace OpenMagic;

internal static class SettingsStore
{
    private const long MaxFileBytes = 4096;

    public static string PathOnDisk { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OpenMagic", "settings.json");

    public static Settings Load()
    {
        try
        {
            var info = new FileInfo(PathOnDisk);
            if (!info.Exists || info.Length > MaxFileBytes)
            {
                return new Settings();
            }

            var loaded = JsonSerializer.Deserialize<Settings>(File.ReadAllText(PathOnDisk));
            return (loaded ?? new Settings()).Sanitized();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new Settings();
        }
    }

    public static void Save(Settings settings)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PathOnDisk)!);
            var tmp = PathOnDisk + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(settings.Sanitized()));
            File.Move(tmp, PathOnDisk, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Settings stay in memory for this session.
        }
    }
}
