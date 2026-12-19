using System.IO;
using System.Text.Json;

namespace WhatsTab;

/// <summary>Configuración guardada en %APPDATA%\WhatsTab\settings.json.</summary>
internal sealed record AppSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public static string Folder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WhatsTab");

    /// <summary>Segundos entre lecturas del contador, entre 1 y 60.</summary>
    public double PollSeconds { get; init; } = 3;

    public static AppSettings Load() => Load(Path.Combine(Folder, "settings.json"));

    internal static AppSettings Load(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions) ?? new AppSettings();
                return settings with { PollSeconds = Math.Clamp(settings.PollSeconds, 1, 60) };
            }
            var defaults = new AppSettings();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(defaults, JsonOptions));
            return defaults;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            // No se sobrescribe: el usuario puede querer corregir su fichero.
            Log.Write($"Configuración no válida, se usan los valores por defecto: {ex.GetType().Name}");
            return new AppSettings();
        }
    }
}
