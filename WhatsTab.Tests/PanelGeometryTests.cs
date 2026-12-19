using WhatsTab.Panel;

namespace WhatsTab.Tests;

public class PanelGeometryTests
{
    private static readonly PixelRect Primary = new(0, 0, 2560, 1350);
    private static readonly PixelRect Second = new(2560, 0, 5120, 1380);

    // Pestaña de 40x120 a 96 ppp, en el borde derecho del área de trabajo.
    private static PixelRect Tab(PixelRect area, double scale)
    {
        int width = (int)(40 * scale), height = (int)(120 * scale);
        return PixelRect.FromSize(area.Right - width, area.Top + (area.Height - height) / 2, width, height);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    public void Beside_TouchesTabAndStaysInWorkArea(double scale)
    {
        foreach (var area in new[] { Primary, Second, new PixelRect(-1920, -200, 0, 840) })
        {
            var tab = Tab(area, scale);
            var rect = PanelGeometry.Beside(tab, area, (int)(900 * scale), (int)(700 * scale));
            Assert.Equal(tab.Left, rect.Right);
            Assert.Equal((int)(900 * scale), rect.Width);
            Assert.Equal(rect, PanelGeometry.MoveInside(rect, area));
        }
    }

    [Fact]
    public void Beside_ShrinksWindowsLargerThanTheMonitor()
    {
        var tab = Tab(Primary, 1);
        Assert.Equal(new PixelRect(0, 0, tab.Left, 1350), PanelGeometry.Beside(tab, Primary, 5000, 5000));
    }

    [Fact]
    public void Hidden_IsUnreachableWithOneAndTwoMonitors()
    {
        foreach (var monitors in new[] { new[] { Primary }, [Primary, Second] })
        {
            var rect = PixelRect.FromSize(PanelGeometry.HiddenLeft(monitors), 100, 900, 700);
            Assert.False(PanelGeometry.IsReachable(rect, monitors));
            Assert.True(PanelGeometry.IsReachable(PanelGeometry.MoveInside(rect, Primary), monitors));
        }
    }

    [Theory]
    [InlineData(-7, 94, true)]       // Margen invisible normal de Windows.
    [InlineData(2500, 94, false)]    // Solo asoman 60 px.
    [InlineData(-32000, -32000, false)]
    public void Reachable_RequiresAUsableArea(int left, int top, bool expected) =>
        Assert.Equal(expected, PanelGeometry.IsReachable(PixelRect.FromSize(left, top, 900, 700), [Primary]));
}
