using WhatsTab.Placement;

namespace WhatsTab.Tests;

public class TabGeometryTests
{
    // Dos monitores con escalas distintas y barra de tareas abajo.
    private static readonly MonitorArea Primary = new("p", new(0, 0, 2560, 1440), new(0, 0, 2560, 1380), 1.5, true);
    private static readonly MonitorArea Second = new("s", new(2560, 0, 4480, 1080), new(2560, 0, 4480, 1040), 1, false);
    private static readonly MonitorArea[] Both = [Primary, Second];

    [Theory]
    [InlineData((int)TabEdge.Left, 0, 600, 60, 780)]
    [InlineData((int)TabEdge.Right, 2500, 600, 2560, 780)]
    [InlineData((int)TabEdge.Top, 1190, 0, 1370, 60)]
    [InlineData((int)TabEdge.Bottom, 1190, 1320, 1370, 1380)]
    public void Place_SticksToTheEdgeOfTheWorkArea(int edge, int left, int top, int right, int bottom) =>
        Assert.Equal(new PixelRect(left, top, right, bottom), TabGeometry.Place(new TabPosition((TabEdge)edge, "p"), Both).Bounds);

    [Fact]
    public void Place_UsesThePrimaryWhileTheMonitorIsMissing()
    {
        var position = new TabPosition(TabEdge.Right, "s", 0);
        Assert.Equal(Second, TabGeometry.Place(position, Both).Monitor);
        Assert.Equal(Primary, TabGeometry.Place(position, [Primary]).Monitor);
    }

    [Theory]
    [InlineData(2555, 300, (int)TabEdge.Right, "p")]
    [InlineData(2565, 300, (int)TabEdge.Left, "s")]
    [InlineData(1000, 1435, (int)TabEdge.Bottom, "p")] // Sobre la barra de tareas.
    [InlineData(3500, 5, (int)TabEdge.Top, "s")]
    [InlineData(9000, 500, (int)TabEdge.Right, "s")]   // Fuera de todos los monitores.
    public void Snap_ChoosesTheNearestEdge(int x, int y, int edge, string monitor)
    {
        var position = TabGeometry.Snap(x, y, Both);
        Assert.Equal(((TabEdge)edge, monitor), (position.Edge, position.Monitor));
    }

    [Fact]
    public void Snap_CentersTheTabOnThePointer()
    {
        var bounds = TabGeometry.Place(TabGeometry.Snap(2550, 400, Both), Both).Bounds;
        Assert.InRange((bounds.Top + bounds.Bottom) / 2, 399, 401);
    }
}
