using WhatsTab.Unread;

namespace WhatsTab;

/// <summary>Lo que muestra la pestaña para cada lectura.</summary>
internal sealed record TabDisplay(string Text, string Tooltip)
{
    public static TabDisplay From(UnreadReading reading) => reading.Status switch
    {
        WhatsAppStatus.Connected => new TabDisplay(
            reading.Count > 99 ? "99+" : $"{reading.Count}{(reading.IsCapped ? "+" : "")}",
            reading switch
            {
                { Count: 0 } => "No hay chats sin leer",
                { Count: 1, IsCapped: false } => "1 chat sin leer",
                _ => $"{(reading.IsCapped ? "Más de " : "")}{reading.Count} chats sin leer",
            }),
        WhatsAppStatus.Paused => new TabDisplay("–", "WhatsApp está minimizado u oculto: el contador no se actualiza"),
        WhatsAppStatus.NotRunning => new TabDisplay("", "WhatsApp no está abierto"),
        _ => new TabDisplay("?", "No se puede leer el contador de WhatsApp"),
    };
}
