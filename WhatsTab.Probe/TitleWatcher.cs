using System.Diagnostics;

namespace WhatsTab.Probe;

/// <summary>Registra los cambios del título de la ventana en consola y en un fichero.</summary>
internal static class TitleWatcher
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(250);

    public static void Run(double minutes, string path)
    {
        using var log = new StreamWriter(path, append: false) { AutoFlush = true };
        void Write(string text)
        {
            var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz}  {text}";
            Console.WriteLine(line);
            log.WriteLine(line);
        }

        Write($"Inicio: {minutes:0.##} min");
        var changes = 0;
        string? previous = null;
        var window = WhatsAppWindow.Find();
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < TimeSpan.FromMinutes(minutes))
        {
            // Si WhatsApp se cierra o recrea su ventana, se vuelve a buscar.
            if (window is null || !NativeMethods.IsWindow(window.Handle)) window = WhatsAppWindow.Find();

            var current = window is null
                ? "<ventana no encontrada>"
                : $"\"{NativeMethods.GetTitle(window.Handle)}\"{(NativeMethods.IsIconic(window.Handle) ? " [minimizada]" : "")}";
            if (current != previous)
            {
                Write(previous is null ? $"Inicial: {current}" : $"Cambio:  {previous} -> {current}");
                if (previous is not null) changes++;
                previous = current;
            }
            Thread.Sleep(Interval);
        }
        Write($"Fin: {changes} cambio(s)");
    }
}
