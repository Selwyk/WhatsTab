using System.IO;

namespace WhatsTab;

/// <summary>Log de diagnóstico. No debe recibir nombres, teléfonos ni mensajes.</summary>
internal static class Log
{
    private const long MaxBytes = 512 * 1024;
    private static readonly object Gate = new();
    private static readonly string FilePath = Path.Combine(AppSettings.Folder, "logs", "whatstab.log");
    private static string? _last;

    public static void Write(string message)
    {
        lock (Gate)
        {
            if (message == _last) return; // Un fallo repetido en cada lectura se anota una vez.
            _last = message;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                if (File.Exists(FilePath) && new FileInfo(FilePath).Length > MaxBytes)
                {
                    File.Move(FilePath, FilePath + ".old", overwrite: true);
                }
                File.AppendAllText(FilePath, $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz}  {message}{Environment.NewLine}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Sin log la aplicación sigue siendo útil.
            }
        }
    }
}
