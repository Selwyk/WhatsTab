using WhatsTab.Unread;

namespace WhatsTab.Tests;

public class TabDisplayTests
{
    [Theory]
    [InlineData(0, false, "0", "No hay chats sin leer")]
    [InlineData(1, false, "1", "1 chat sin leer")]
    [InlineData(7, false, "7", "7 chats sin leer")]
    [InlineData(99, true, "99+", "Más de 99 chats sin leer")]
    [InlineData(120, false, "99+", "120 chats sin leer")]
    public void Connected_ShowsCount(int count, bool capped, string text, string tooltip) =>
        Assert.Equal(new TabDisplay(text, tooltip), TabDisplay.From(new UnreadReading(WhatsAppStatus.Connected, count, capped)));

    [Theory]
    [InlineData((int)WhatsAppStatus.NotRunning)]
    [InlineData((int)WhatsAppStatus.Paused)]
    [InlineData((int)WhatsAppStatus.Unreadable)]
    public void OtherStates_NeverShowANumber(int status) =>
        Assert.DoesNotContain(TabDisplay.From(new UnreadReading((WhatsAppStatus)status)).Text, char.IsDigit);
}
