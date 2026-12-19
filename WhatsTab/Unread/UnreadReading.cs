namespace WhatsTab.Unread;

internal enum WhatsAppStatus
{
    /// <summary>WhatsApp no está abierto.</summary>
    NotRunning,

    /// <summary>El contador es actual.</summary>
    Connected,

    /// <summary>La ventana está minimizada u oculta: el árbol UIA no se actualiza.</summary>
    Paused,

    /// <summary>WhatsApp está abierto, pero no se puede leer el contador.</summary>
    Unreadable,
}

/// <param name="Count">Chats sin leer; solo tiene valor con <see cref="WhatsAppStatus.Connected"/>.</param>
/// <param name="IsCapped">WhatsApp muestra un tope, como «99+».</param>
internal sealed record UnreadReading(WhatsAppStatus Status, int? Count = null, bool IsCapped = false);
