namespace WhatsTab.Unread;

internal interface IUnreadSource : IDisposable
{
    /// <summary>Lee el contador de la ventana indicada. No lanza excepciones si la lectura falla.</summary>
    UnreadReading Read(IntPtr window);
}
