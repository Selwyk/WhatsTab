using System.Globalization;
using System.Text.RegularExpressions;

namespace WhatsTab.Unread;

/// <summary>Lo que se ha visto en la interfaz de WhatsApp, sin interpretar.</summary>
internal sealed record UiaSnapshot(bool ChatsButtonFound, bool BadgeFound, string? BadgeText, string? FilterName);

/// <summary>Convierte lo leído en un contador. Ante la duda no devuelve 0, sino «no legible».</summary>
internal static partial class UnreadInterpreter
{
    public static UnreadReading Interpret(UiaSnapshot snapshot)
    {
        if (snapshot.ChatsButtonFound)
        {
            // WhatsApp elimina la insignia cuando no hay chats sin leer.
            if (!snapshot.BadgeFound) return new UnreadReading(WhatsAppStatus.Connected, 0);
            if (ParseNumber(snapshot.BadgeText) is { } badge) return badge;
        }
        return ParseFilter(snapshot.FilterName) ?? new UnreadReading(WhatsAppStatus.Unreadable);
    }

    /// <summary>«No leídos 3» → 3; «No leídos» → 0; cualquier otro texto → null.</summary>
    private static UnreadReading? ParseFilter(string? name)
    {
        if (name is null) return null;
        foreach (var label in Selectors.UnreadFilterNames)
        {
            if (!name.StartsWith(label, StringComparison.OrdinalIgnoreCase)) continue;
            var rest = name[label.Length..];
            return string.IsNullOrWhiteSpace(rest)
                ? new UnreadReading(WhatsAppStatus.Connected, 0)
                : ParseNumber(rest);
        }
        return null;
    }

    private static UnreadReading? ParseNumber(string? text)
    {
        var match = NumberPattern().Match(text ?? "");
        return match.Success && int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var count)
            ? new UnreadReading(WhatsAppStatus.Connected, count, match.Groups[2].Success)
            : null;
    }

    [GeneratedRegex(@"^\s*([0-9]+)(\+)?\s*$")]
    private static partial Regex NumberPattern();
}
