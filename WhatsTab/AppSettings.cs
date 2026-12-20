using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using WhatsTab.Placement;

namespace WhatsTab;

/// <summary>Configuración guardada en %APPDATA%\WhatsTab\settings.json.</summary>
internal sealed record AppSettings
{
    public const double MinPollSeconds = 1, MaxPollSeconds = 60;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    public static string Folder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WhatsTab");

    public static string DefaultPath { get; } = Path.Combine(Folder, "settings.json");

    /// <summary>Segundos entre lecturas del contador.</summary>
    public double PollSeconds { get; init; } = 3;

    public TabPosition Tab { get; init; } = new();

    public static AppSettings Load(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                var defaults = new AppSettings();
                defaults.Save(path);
                return defaults;
            }
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions) ?? new AppSettings();
            return settings with
            {
                PollSeconds = Math.Clamp(settings.PollSeconds, MinPollSeconds, MaxPollSeconds),
                Tab = settings.Tab ?? new TabPosition(),
            };
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            // No se sobrescribe al leer: el usuario puede querer corregir su fichero.
            Log.Write($"Configuración no válida, se usan los valores por defecto: {ex.GetType().Name}");
            return new AppSettings();
        }
    }

    public void Save(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(this, JsonOptions));
            File.Move(path + ".tmp", path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Write($"No se puede guardar la configuración: {ex.GetType().Name}");
        }
    }
}
