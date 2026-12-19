namespace WhatsTab.Unread;

/// <summary>
/// Todo lo que depende de la interfaz de WhatsApp. Si una versión nueva deja de leerse,
/// ejecuta «WhatsTab.Probe dump» y ajusta estos valores (ver PROBE.md).
/// </summary>
internal static class Selectors
{
    public static readonly string[] ProcessNames = ["WhatsApp.Root", "WhatsApp"];
    public const string AppUserModelId = "5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App";
    public const string WindowClass = "WinUIDesktopWin32WindowClass";

    /// <summary>AutomationId del documento web. Aparece dos veces en el árbol: vale el primero.</summary>
    public const string Document = "RootWebArea";

    /// <summary>Nombre del botón «Chats» de la barra lateral.</summary>
    public static readonly string[] ChatsButton = ["Chats"];

    /// <summary>Filtro «No leídos». El identificador es posicional, así que se comprueba también el nombre.</summary>
    public const string UnreadFilterId = "label_item_1";
    public static readonly string[] UnreadFilterNames = ["No leídos", "Unread"];
}
