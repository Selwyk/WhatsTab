namespace WhatsTab.Panel;

/// <summary>Cálculos de posición, sin llamadas a Windows para poder probarlos.</summary>
internal static class PanelGeometry
{
    // Parte mínima a la vista para poder agarrar la ventana con el ratón.
    private const int MinVisibleWidth = 100, MinVisibleHeight = 40;
    private const int HiddenGap = 200;

    /// <summary>Rectángulo pegado a la izquierda de la pestaña y centrado con ella, sin salirse del área.</summary>
    public static PixelRect Beside(PixelRect tab, PixelRect workArea, int width, int height)
    {
        width = Math.Min(width, tab.Left - workArea.Left);
        height = Math.Min(height, workArea.Height);
        var top = Math.Clamp(tab.Top + (tab.Height - height) / 2, workArea.Top, workArea.Bottom - height);
        return PixelRect.FromSize(tab.Left - width, top, width, height);
    }

    /// <summary>Desplaza el rectángulo lo mínimo para que quepa en el área; lo reduce si es mayor.</summary>
    public static PixelRect MoveInside(PixelRect rect, PixelRect area)
    {
        var width = Math.Min(rect.Width, area.Width);
        var height = Math.Min(rect.Height, area.Height);
        return PixelRect.FromSize(
            Math.Clamp(rect.Left, area.Left, area.Right - width),
            Math.Clamp(rect.Top, area.Top, area.Bottom - height), width, height);
    }

    /// <summary>Indica si el usuario puede ver y mover la ventana en algún monitor.</summary>
    public static bool IsReachable(PixelRect rect, IEnumerable<PixelRect> workAreas) => workAreas.Any(area =>
        Math.Min(rect.Right, area.Right) - Math.Max(rect.Left, area.Left) >= MinVisibleWidth &&
        Math.Min(rect.Bottom, area.Bottom) - Math.Max(rect.Top, area.Top) >= MinVisibleHeight);

    /// <summary>Coordenada X a la derecha de todos los monitores.</summary>
    public static int HiddenLeft(IEnumerable<PixelRect> monitors) => monitors.Max(m => m.Right) + HiddenGap;
}
