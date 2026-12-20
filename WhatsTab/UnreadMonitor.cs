using WhatsTab.Unread;

namespace WhatsTab;

/// <summary>Lee periódicamente el contador en un hilo propio y avisa cuando cambia.</summary>
internal sealed class UnreadMonitor(TimeSpan interval, Func<IUnreadSource> createSource) : IDisposable
{
    private readonly ManualResetEventSlim _stop = new();
    private Thread? _thread;
    private long _intervalTicks = interval.Ticks;

    /// <summary>Tiempo entre lecturas. Se aplica a partir de la siguiente.</summary>
    public TimeSpan Interval
    {
        get => new(Interlocked.Read(ref _intervalTicks));
        set => Interlocked.Exchange(ref _intervalTicks, value.Ticks);
    }

    /// <summary>Se lanza desde el hilo del monitor.</summary>
    public event Action<UnreadReading>? Changed;

    /// <summary>WhatsApp ha creado una ventana nueva. Se lanza desde el hilo del monitor.</summary>
    public event Action? WindowFound;

    public void Start()
    {
        _thread = new Thread(Run) { IsBackground = true, Name = "UnreadMonitor" };
        _thread.SetApartmentState(ApartmentState.MTA); // Recomendado para clientes UIA.
        _thread.Start();
    }

    private void Run()
    {
        using var source = createSource();
        var locator = new WhatsAppLocator();
        UnreadReading? previous = null;
        var lastWindow = IntPtr.Zero;
        do
        {
            var window = locator.FindWindow();
            if (window != lastWindow)
            {
                lastWindow = window;
                if (window != IntPtr.Zero) WindowFound?.Invoke();
            }
            var reading = ReadOnce(window, source);
            if (reading == previous) continue;
            previous = reading;
            Log.Write($"Estado: {reading.Status}, chats sin leer: {reading.Count?.ToString() ?? "-"}{(reading.IsCapped ? "+" : "")}");
            Changed?.Invoke(reading);
        }
        while (!_stop.Wait(Interval));
    }

    private static UnreadReading ReadOnce(IntPtr window, IUnreadSource source)
    {
        if (window == IntPtr.Zero)
        {
            return new UnreadReading(WhatsAppLocator.IsRunning() ? WhatsAppStatus.Unreadable : WhatsAppStatus.NotRunning);
        }
        if (IsPaused(window)) return new UnreadReading(WhatsAppStatus.Paused);
        var reading = source.Read(window);
        // Si se ha minimizado durante la lectura, el número puede ser antiguo.
        return IsPaused(window) ? new UnreadReading(WhatsAppStatus.Paused) : reading;
    }

    private static bool IsPaused(IntPtr window) =>
        NativeMethods.IsIconic(window) || !NativeMethods.IsWindowVisible(window);

    public void Dispose()
    {
        _stop.Set();
        // No se libera _stop si el hilo sigue ocupado en una llamada UIA.
        if (_thread?.Join(TimeSpan.FromSeconds(1)) ?? true) _stop.Dispose();
    }
}
