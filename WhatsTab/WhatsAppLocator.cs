using System.Diagnostics;
using System.Text;
using WhatsTab.Unread;

namespace WhatsTab;

/// <summary>Busca la ventana principal de WhatsApp. Solo consulta; nunca la modifica.</summary>
internal sealed class WhatsAppLocator
{
    private IntPtr _window;
    private uint _processId;

    /// <summary>Devuelve la ventana, o cero si no existe.</summary>
    public IntPtr FindWindow()
    {
        if (_window != IntPtr.Zero && IsSameWindow()) return _window;

        _window = IntPtr.Zero;
        var candidate = IntPtr.Zero;
        // La clase es común a muchas aplicaciones WinUI: hay que comprobar el proceso.
        while ((candidate = NativeMethods.FindWindowEx(IntPtr.Zero, candidate, Selectors.WindowClass, null)) != IntPtr.Zero)
        {
            NativeMethods.GetWindowThreadProcessId(candidate, out var processId);
            if (!IsWhatsApp(processId)) continue;
            _processId = processId;
            return _window = candidate;
        }
        return IntPtr.Zero;
    }

    public static bool IsRunning() => Selectors.ProcessNames.Any(name =>
    {
        var processes = Process.GetProcessesByName(name);
        foreach (var process in processes) process.Dispose();
        return processes.Length > 0;
    });

    // Windows reutiliza los HWND, así que se comprueban también la clase y el proceso.
    private bool IsSameWindow()
    {
        NativeMethods.GetWindowThreadProcessId(_window, out var processId);
        var className = new StringBuilder(64);
        return processId == _processId
               && NativeMethods.GetClassName(_window, className, className.Capacity) > 0
               && className.ToString() == Selectors.WindowClass;
    }

    private static bool IsWhatsApp(uint processId)
    {
        try
        {
            using var process = Process.GetProcessById((int)processId);
            return Selectors.ProcessNames.Contains(process.ProcessName, StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return false; // El proceso ha terminado entretanto.
        }
    }
}
