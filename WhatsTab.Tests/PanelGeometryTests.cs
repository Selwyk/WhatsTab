using WhatsTab.Panel;
using WhatsTab.Placement;

namespace WhatsTab.Tests;

public class PanelGeometryTests
{
    private static readonly PixelRect Primary = new(0, 0, 2560, 1350);
    private static readonly PixelRect Second = new(2560, 0, 5120, 1380);

    private static TabPlacement Tab(PixelRect area, TabEdge edge, double scale, double offset = 0.5) =>
        TabGeometry.Place(new TabPosition(edge, "m", offset), [new MonitorArea("m", area, area, scale, true)]);

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    public void Beside_TouchesTabAndStaysInWorkArea(double scale)
    {
        int width = (int)(900 * scale), height = (int)(700 * scale);
        foreach (var area in new[] { Primary, Second, new PixelRect(-1920, -200, 0, 1000) })
        foreach (var edge in Enum.GetValues<TabEdge>())
        foreach (var offset in new[] { 0, 0.5, 1 })
        {
            var tab = Tab(area, edge, scale, offset);
            var rect = PanelGeometry.Beside(tab, width, height);
            Assert.Equal(edge switch
            {
                TabEdge.Left => tab.Bounds.Right,
                TabEdge.Right => tab.Bounds.Left,
                TabEdge.Top => tab.Bounds.Bottom,
                _ => tab.Bounds.Top,
            }, edge switch
            {
                TabEdge.Left => rect.Left,
                TabEdge.Right => rect.Right,
                TabEdge.Top => rect.Top,
                _ => rect.Bottom,
            });
            Assert.Equal((width, height), (rect.Width, rect.Height));
            Assert.Equal(rect, PanelGeometry.MoveInside(rect, area));
        }
    }

    [Fact]
    public void Beside_ShrinksWindowsLargerThanTheMonitor()
    {
        Assert.Equal(new PixelRect(0, 0, 2520, 1350), PanelGeometry.Beside(Tab(Primary, TabEdge.Right, 1), 5000, 5000));
        Assert.Equal(new PixelRect(0, 40, 2560, 1350), PanelGeometry.Beside(Tab(Primary, TabEdge.Top, 1), 5000, 5000));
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
