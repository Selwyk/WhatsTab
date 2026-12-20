namespace WhatsTab.Placement;

internal enum TabEdge
{
    Left,
    Right,
    Top,
    Bottom,
}

/// <summary>Lugar elegido por el usuario.</summary>
/// <param name="Monitor">Identificador del monitor, o null para el principal.</param>
/// <param name="Offset">Posición a lo largo del borde: 0 es arriba o a la izquierda; 1, el extremo opuesto.</param>
internal sealed record TabPosition(TabEdge Edge = TabEdge.Right, string? Monitor = null, double Offset = 0.5);

/// <summary>Lugar que ocupa realmente la pestaña.</summary>
internal sealed record TabPlacement(PixelRect Bounds, TabEdge Edge, MonitorArea Monitor);

/// <summary>Cálculos de la pestaña, sin llamadas a Windows para poder probarlos.</summary>
internal static class TabGeometry
{
    private const int Thickness = 40, Length = 120; // A 96 ppp.

    public static bool IsVertical(TabEdge edge) => edge is TabEdge.Left or TabEdge.Right;

    /// <summary>Usa el monitor preferido, o el principal si no está conectado.</summary>
    public static TabPlacement Place(TabPosition position, IReadOnlyList<MonitorArea> monitors)
    {
        var monitor = monitors.FirstOrDefault(m => position.Monitor is not null && m.Id == position.Monitor)
                      ?? monitors.FirstOrDefault(m => m.IsPrimary)
                      ?? monitors[0];
        var area = monitor.WorkArea;
        var (width, height) = GetSize(position.Edge, monitor);
        var offset = Math.Clamp(position.Offset, 0, 1);
        var left = position.Edge switch
        {
            TabEdge.Left => area.Left,
            TabEdge.Right => area.Right - width,
            _ => area.Left + (int)Math.Round((area.Width - width) * offset),
        };
        var top = position.Edge switch
        {
            TabEdge.Top => area.Top,
            TabEdge.Bottom => area.Bottom - height,
            _ => area.Top + (int)Math.Round((area.Height - height) * offset),
        };
        return new TabPlacement(PixelRect.FromSize(left, top, width, height), position.Edge, monitor);
    }

    /// <summary>Borde más cercano al puntero, con la pestaña centrada en él.</summary>
    public static TabPosition Snap(int x, int y, IReadOnlyList<MonitorArea> monitors)
    {
        var monitor = monitors.MinBy(m => DistanceTo(m.Bounds, x, y))!;
        var area = monitor.WorkArea;
        // El puntero puede estar sobre la barra de tareas o fuera de los monitores.
        x = Math.Clamp(x, area.Left, area.Right);
        y = Math.Clamp(y, area.Top, area.Bottom);
        var edge = new (TabEdge Edge, int Distance)[]
        {
            (TabEdge.Right, Math.Abs(area.Right - x)),
            (TabEdge.Left, Math.Abs(x - area.Left)),
            (TabEdge.Top, Math.Abs(y - area.Top)),
            (TabEdge.Bottom, Math.Abs(area.Bottom - y)),
        }.MinBy(e => e.Distance).Edge;

        var (width, height) = GetSize(edge, monitor);
        var offset = IsVertical(edge)
            ? (y - height / 2.0 - area.Top) / Math.Max(1, area.Height - height)
            : (x - width / 2.0 - area.Left) / Math.Max(1, area.Width - width);
        return new TabPosition(edge, monitor.Id, Math.Round(Math.Clamp(offset, 0, 1), 4));
    }

    private static (int Width, int Height) GetSize(TabEdge edge, MonitorArea monitor)
    {
        var thickness = (int)Math.Round(Thickness * monitor.Scale);
        var length = (int)Math.Round(Length * monitor.Scale);
        return IsVertical(edge) ? (thickness, length) : (length, thickness);
    }

    private static long DistanceTo(PixelRect rect, int x, int y)
    {
        long dx = Math.Max(Math.Max(rect.Left - x, 0), x - (rect.Right - 1));
        long dy = Math.Max(Math.Max(rect.Top - y, 0), y - (rect.Bottom - 1));
        return dx * dx + dy * dy;
    }
}
