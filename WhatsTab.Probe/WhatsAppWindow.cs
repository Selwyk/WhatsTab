using System.Diagnostics;

namespace WhatsTab.Probe;

/// <summary>Instantánea de la ventana principal de WhatsApp.</summary>
internal sealed record WhatsAppWindow(
    IntPtr Handle, string ClassName, string Title, uint ProcessId, string ProcessName,
    NativeMethods.RECT Rect, bool IsVisible, bool IsMinimized)
{
    // Datos que dependen de la versión de WhatsApp: ajustar aquí si cambian.
    private static readonly string[] ProcessNames = ["WhatsApp.Root", "WhatsApp"];
    private const string MainClassName = "WinUIDesktopWin32WindowClass";
    private const string TitleText = "WhatsApp";

    public static WhatsAppWindow? Find()
    {
        var processes = new Dictionary<uint, string>();
        foreach (var name in ProcessNames)
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                using (process) processes[(uint)process.Id] = name;
            }
        }

        var windows = new List<WhatsAppWindow>();
        NativeMethods.EnumWindows((handle, _) =>
        {
            NativeMethods.GetWindowThreadProcessId(handle, out var pid);
            if (processes.TryGetValue(pid, out var name)) windows.Add(Read(handle, pid, name));
            return true;
        }, IntPtr.Zero);

        // El proceso tiene varias ventanas auxiliares ocultas. Manda la clase (también vale
        // si la ventana está oculta); el título solo sirve de reserva entre las visibles.
        return windows.Where(w => w.ClassName == MainClassName)
                   .OrderByDescending(w => w.Title.Contains(TitleText, StringComparison.OrdinalIgnoreCase))
                   .ThenByDescending(w => w.IsVisible)
                   .FirstOrDefault()
               ?? windows.FirstOrDefault(w =>
                   w.IsVisible && w.Title.Contains(TitleText, StringComparison.OrdinalIgnoreCase));
    }

    private static WhatsAppWindow Read(IntPtr handle, uint pid, string processName)
    {
        NativeMethods.GetWindowRect(handle, out var rect);
        return new WhatsAppWindow(handle, NativeMethods.GetClass(handle), NativeMethods.GetTitle(handle), pid,
            processName, rect, NativeMethods.IsWindowVisible(handle), NativeMethods.IsIconic(handle));
    }

    public override string ToString() => $"""
        HWND:       0x{Handle.ToInt64():X}
        Clase:      {ClassName}
        Título:     "{Title}"
        PID:        {ProcessId} ({ProcessName}.exe)
        Rectángulo: ({Rect.Left}, {Rect.Top}) - ({Rect.Right}, {Rect.Bottom}), {Rect.Right - Rect.Left} x {Rect.Bottom - Rect.Top} px
        Visible:    {(IsVisible ? "sí" : "no")}
        Minimizada: {(IsMinimized ? "sí" : "no")}
        """;
}
