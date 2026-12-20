using WhatsTab.Placement;

namespace WhatsTab.Tests;

public sealed class AppSettingsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("whatstab-").FullName;
    private string FilePath => Path.Combine(_folder, "settings.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void MissingFile_IsCreatedWithDefaults()
    {
        Assert.Equal(3, AppSettings.Load(FilePath).PollSeconds);
        Assert.Contains("pollSeconds", File.ReadAllText(FilePath));
    }

    [Fact]
    public void TabPosition_SurvivesARestart()
    {
        var settings = new AppSettings { PollSeconds = 7, Tab = new TabPosition(TabEdge.Top, @"\\?\DISPLAY#X", 0.25) };
        settings.Save(FilePath);
        Assert.Equal(settings, AppSettings.Load(FilePath));
    }

    [Theory]
    [InlineData("5", 5)]
    [InlineData("0", 1)]
    [InlineData("1000", 60)]
    public void PollSeconds_IsClamped(string value, double expected)
    {
        File.WriteAllText(FilePath, $$"""{"pollSeconds": {{value}}}""");
        Assert.Equal(expected, AppSettings.Load(FilePath).PollSeconds);
    }
}
