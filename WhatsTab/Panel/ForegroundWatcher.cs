using System.Windows.Threading;

namespace WhatsTab.Panel;

/// <summary>Avisa cuando el foco pasa a otra ventana y se queda en ella un instante.</summary>
internal sealed class ForegroundWatcher : IDisposable
{
    // Al cambiar de ventana hay pasos intermedios (Alt+Tab, barra de tareas) que conviene ignorar.
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(150);

    // El delegado debe seguir vivo mientras exista el hook.
    private readonly NativeMethods.WinEventProc _callback;
    private readonly DispatcherTimer _timer;
    private readonly IntPtr _hook;

    /// <summary>Debe crearse en el hilo de la interfaz: Windows entrega ahí los avisos.</summary>
    public ForegroundWatcher(Action changed)
    {
        _timer = new DispatcherTimer { Interval = Settle };
        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            changed();
        };
        _callback = (_, _, _, _, _, _, _) =>
        {
            _timer.Stop();
            _timer.Start();
        };
        _hook = NativeMethods.SetWinEventHook(NativeMethods.EVENT_SYSTEM_FOREGROUND, NativeMethods.EVENT_SYSTEM_FOREGROUND,
            IntPtr.Zero, _callback, 0, 0, NativeMethods.WINEVENT_OUTOFCONTEXT);
        if (_hook == IntPtr.Zero) Log.Write("No se puede seguir el foco: WhatsApp no se colocará junto a la pestaña al abrirlo desde Windows");
    }

    public void Dispose()
    {
        _timer.Stop();
        if (_hook != IntPtr.Zero) NativeMethods.UnhookWinEvent(_hook);
    }
}
