using System.Runtime.InteropServices;
using static WhatsTab.NativeMethods;

namespace WhatsTab.Placement;

/// <summary>Monitor conectado, en píxeles físicos.</summary>
/// <param name="Id">Identificador de Windows que se conserva al reconectar el mismo monitor.</param>
internal sealed record MonitorArea(string Id, PixelRect Bounds, PixelRect WorkArea, double Scale, bool IsPrimary)
{
    public static List<MonitorArea> GetAll()
    {
        var result = new List<MonitorArea>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (monitor, _, _, _) =>
        {
            var info = new MONITORINFOEX { Size = Marshal.SizeOf<MONITORINFOEX>() };
            if (!GetMonitorInfo(monitor, ref info)) return true;
            var scale = GetDpiForMonitor(monitor, 0, out var dpi, out _) == 0 ? dpi / 96.0 : 1;
            result.Add(new MonitorArea(GetId(info.Device), PixelRect.From(info.Monitor), PixelRect.From(info.WorkArea),
                scale, (info.Flags & MONITORINFOF_PRIMARY) != 0));
            return true;
        }, IntPtr.Zero);
        return result;
    }

    // «\\.\DISPLAY1» puede cambiar al reconectar; la ruta del dispositivo identifica el monitor y su conexión.
    private static string GetId(string device)
    {
        var display = new DISPLAY_DEVICE { Size = Marshal.SizeOf<DISPLAY_DEVICE>() };
        return EnumDisplayDevices(device, 0, ref display, EDD_GET_DEVICE_INTERFACE_NAME) && display.DeviceId.Length > 0
            ? display.DeviceId
            : device;
    }
}
