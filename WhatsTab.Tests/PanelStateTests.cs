using WhatsTab.Panel;
using WhatsTab.Placement;

namespace WhatsTab.Tests;

public sealed class PanelStateTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("whatstab-").FullName;
    private string FilePath => Path.Combine(_folder, "window.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void State_SurvivesARestart()
    {
        var state = new PanelState { Original = new PixelRect(-7, 94, 1230, 1194), Hidden = true, Width = 989.6, Height = 880 };
        Assert.True(state.Save(FilePath));
        Assert.Equal(state, PanelState.Load(FilePath));
    }

    [Fact]
    public void MissingFile_IsEmptyState() => Assert.Equal(new PanelState(), PanelState.Load(FilePath));
}
