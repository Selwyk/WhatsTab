using WhatsTab.Unread;

namespace WhatsTab.Tests;

public class UnreadInterpreterTests
{
    private static UnreadReading Interpret(bool button, bool badge, string? text, string? filter) =>
        UnreadInterpreter.Interpret(new UiaSnapshot(button, badge, text, filter));

    [Fact]
    public void ButtonWithoutBadge_IsZero() =>
        Assert.Equal(new UnreadReading(WhatsAppStatus.Connected, 0), Interpret(true, false, null, null));

    [Theory]
    [InlineData("1", 1, false)]
    [InlineData(" 12 ", 12, false)]
    [InlineData("99+", 99, true)]
    public void Badge_IsParsed(string text, int count, bool capped) =>
        Assert.Equal(new UnreadReading(WhatsAppStatus.Connected, count, capped), Interpret(true, true, text, null));

    [Theory]
    [InlineData("No leídos 3", 3)]
    [InlineData("No leídos", 0)]
    [InlineData("Unread 4", 4)]
    public void Filter_IsUsedWhenBadgeIsNotConclusive(string filter, int count)
    {
        var expected = new UnreadReading(WhatsAppStatus.Connected, count);
        Assert.Equal(expected, Interpret(false, false, null, filter));
        Assert.Equal(expected, Interpret(true, true, null, filter));
    }

    [Fact]
    public void Badge_WinsOverFilter() =>
        Assert.Equal(2, Interpret(true, true, "2", "No leídos 7").Count);

    // Un árbol incompleto o un texto desconocido nunca debe verse como «0 chats».
    [Theory]
    [InlineData(false, false, null, null)]
    [InlineData(true, true, null, null)]
    [InlineData(true, true, "nuevo", null)]
    [InlineData(true, true, "99999999999", null)]
    [InlineData(false, false, null, "Favoritos")]
    [InlineData(false, false, null, "No leídos abc")]
    public void Doubt_IsUnreadable(bool button, bool badge, string? text, string? filter) =>
        Assert.Equal(new UnreadReading(WhatsAppStatus.Unreadable), Interpret(button, badge, text, filter));
}
