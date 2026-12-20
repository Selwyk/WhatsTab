using System.IO;
using System.Text.Json;
using WhatsTab.Placement;

namespace WhatsTab.Panel;

/// <summary>
/// Lo necesario para devolver WhatsApp a la vista aunque WhatsTab se cierre de golpe.
/// Se guarda en %APPDATA%\WhatsTab\window.json antes de ocultar la ventana.
/// </summary>
internal sealed record PanelState
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public static string DefaultPath { get; } = Path.Combine(AppSettings.Folder, "window.json");

    /// <summary>Posición que tenía la ventana antes de que WhatsTab la moviera.</summary>
    public PixelRect? Original { get; init; }

    public bool Hidden { get; init; }

    /// <summary>Tamaño elegido por el usuario, a 96 ppp.</summary>
    public double? Width { get; init; }
    public double? Height { get; init; }

    public static PanelState Load(string path)
    {
        try
        {
            return File.Exists(path)
                ? JsonSerializer.Deserialize<PanelState>(File.ReadAllText(path), JsonOptions) ?? new PanelState()
                : new PanelState();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            Log.Write($"Estado de la ventana no legible: {ex.GetType().Name}");
            return new PanelState();
        }
    }

    /// <summary>Guarda mediante un fichero temporal para no dejarlo a medias.</summary>
    public bool Save(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(this, JsonOptions));
            File.Move(path + ".tmp", path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Write($"No se puede guardar el estado de la ventana: {ex.GetType().Name}");
            return false;
        }
    }
}
