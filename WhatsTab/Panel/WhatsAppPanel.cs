using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;
using WhatsTab.Placement;
using WhatsTab.Unread;
using static WhatsTab.NativeMethods;

namespace WhatsTab.Panel;

/// <summary>
/// Muestra WhatsApp junto a la pestaña y lo oculta fuera de pantalla. Solo cambia posición, tamaño
/// y foco de su ventana, y nunca la minimiza: el contador dejaría de actualizarse.
/// Todos los métodos se llaman desde el hilo de la interfaz.
/// </summary>
internal sealed class WhatsAppPanel : IDisposable
{
    private static readonly TimeSpan LaunchTimeout = TimeSpan.FromSeconds(30);

    private readonly Func<TabPlacement> _getTab;
    private readonly string _statePath;
    private readonly WhatsAppLocator _locator = new();
    private readonly ForegroundWatcher _foreground;
    private readonly DispatcherTimer _launchTimer;
    private readonly Stopwatch _launchClock = new();
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

    private PanelState _state;
    private IntPtr _hiddenWindow;  // Ventana que ha ocultado esta ejecución.
    private IntPtr _previousFocus; // Última ventana ajena con el foco, para devolvérselo.
    private PixelRect _placed;     // Último rectángulo puesto por WhatsTab.
    private bool _managed;         // Falso hasta el primer uso de la pestaña.

    public WhatsAppPanel(Func<TabPlacement> getTab, string statePath)
    {
        _getTab = getTab;
        _statePath = statePath;
        _state = PanelState.Load(statePath);
        _foreground = new ForegroundWatcher(OnForegroundChanged);
        _launchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _launchTimer.Tick += (_, _) => ContinueLaunch();
        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        RecoverIfLost();
    }

    /// <summary>Clic en la pestaña.</summary>
    public void Toggle()
    {
        var window = _locator.FindWindow();
        if (window == IntPtr.Zero || !IsWindowVisible(window))
        {
            Launch();
            return;
        }
        if (_managed && _hiddenWindow != window && !IsIconic(window) && IsInView(window)) Hide(window);
        else Show(window);
    }

    /// <summary>
    /// Indica si el usuario está viendo WhatsApp. Si otra ventana lo tapa, el clic debe traerlo delante:
    /// ocultar algo que no se ve parecería un fallo.
    /// </summary>
    private static bool IsInView(IntPtr window)
    {
        // La pestaña no toma el foco, así que WhatsApp lo conserva si lo tenía.
        var focus = GetForegroundWindow();
        if (focus == window) return true;
        // Con un diálogo suyo abierto no se oculta: quedaría suelto.
        GetWindowThreadProcessId(focus, out var focusProcess);
        if (focus != IntPtr.Zero && BelongsTo(focus, focusProcess, window)) return false;

        var rect = GetRect(window);
        return new[] { (0.5, 0.5), (0.2, 0.2), (0.8, 0.2), (0.2, 0.8), (0.8, 0.8) }.All(point =>
        {
            var position = new POINT { X = rect.Left + (int)(rect.Width * point.Item1), Y = rect.Top + (int)(rect.Height * point.Item2) };
            return GetAncestor(WindowFromPoint(position), GA_ROOT) == window;
        });
    }

    /// <summary>La pestaña ha cambiado de sitio: si WhatsApp está a la vista, la acompaña.</summary>
    public void FollowTab()
    {
        var window = _locator.FindWindow();
        if (!_managed || window == IntPtr.Zero || window == _hiddenWindow || !IsWindowVisible(window) || IsIconic(window)
            || IsZoomed(window) || !CanMove(window)) return;
        RememberSize(window);
        Place(window);
    }

    /// <summary>
    /// Si una ejecución anterior terminó de golpe, o WhatsApp se ha abierto fuera de pantalla,
    /// lo devuelve a la vista sin darle el foco.
    /// </summary>
    public void RecoverIfLost()
    {
        var window = _locator.FindWindow();
        // Minimizada está en (-32000, -32000), pero no está perdida.
        // Cerrada en la bandeja también se recupera: si no, WhatsApp la reabriría donde quedó.
        if (window == IntPtr.Zero || window == _hiddenWindow || IsIconic(window)) return;
        if (PanelGeometry.IsReachable(GetRect(window), GetWorkAreas()))
        {
            if (_state.Hidden) Update(_state with { Hidden = false });
            return;
        }
        Log.Write("WhatsApp estaba fuera de pantalla: se devuelve a la vista");
        BringBack(window);
    }

    /// <summary>Deja WhatsApp a la vista. Se llama al salir; repetirlo no tiene efecto.</summary>
    public void Release()
    {
        var window = _locator.FindWindow();
        if (window != IntPtr.Zero && window == _hiddenWindow) BringBack(window);
    }

    private void Show(IntPtr window)
    {
        if (!CanMove(window)) return;
        // La pestaña no toma el foco, así que aún lo tiene la ventana que usaba el usuario. Los avisos
        // de cambio de foco no bastan: Windows no siempre los envía.
        var focus = GetForegroundWindow();
        if (focus != IntPtr.Zero && focus != window) _previousFocus = focus;
        if (IsIconic(window) || IsZoomed(window)) ShowWindow(window, SW_RESTORE);

        if (!_managed)
        {
            _managed = true;
            var rect = GetRect(window);
            if (PanelGeometry.IsReachable(rect, GetWorkAreas())) _state = _state with { Original = rect };
            // Primera vez sin tamaño guardado: vale el que tenga la ventana.
            if (_state.Width is null) RememberSize(window);
        }

        Place(window);
        _hiddenWindow = IntPtr.Zero;
        Update(_state with { Hidden = false });
        if (!SetForegroundWindow(window)) Log.Write("Windows no ha permitido dar el foco a WhatsApp");
        Log.Write("WhatsApp mostrado");
    }

    /// <summary>Coloca la ventana junto a la pestaña, sin cambiar el foco.</summary>
    private void Place(IntPtr window)
    {
        var rect = GetRect(window);
        var margins = GetInvisibleMargins(window, rect);
        var tab = _getTab();
        var scale = tab.Monitor.Scale;
        var width = _state.Width is { } w ? (int)Math.Round(w * scale) : rect.Width - margins.Left - margins.Right;
        var height = _state.Height is { } h ? (int)Math.Round(h * scale) : rect.Height - margins.Top - margins.Bottom;
        var visible = PanelGeometry.Beside(tab, width, height);
        var target = new PixelRect(visible.Left - margins.Left, visible.Top - margins.Top,
            visible.Right + margins.Right, visible.Bottom + margins.Bottom);

        // Dos veces: al entrar en un monitor con otra escala, Windows cambia el tamaño tras la primera.
        Move(window, target, SWP_NOACTIVATE);
        if (GetRect(window) != target) Move(window, target, SWP_NOACTIVATE);
        _placed = GetRect(window);
    }

    private void Hide(IntPtr window)
    {
        if (!CanMove(window)) return;
        var hadFocus = GetForegroundWindow() == window;
        if (IsZoomed(window)) ShowWindow(window, SW_SHOWNOACTIVATE);
        else RememberSize(window);

        // Se guarda antes de mover: si WhatsTab muere justo después, la próxima ejecución lo sabrá.
        // Si no se puede guardar, es más seguro no ocultar.
        if (!Update(_state with { Hidden = true })) return;
        _hiddenWindow = window;
        MoveOffScreen(window);
        Log.Write("WhatsApp ocultado");

        // Sin esto, lo que se teclee seguiría llegando a una ventana que no se ve.
        if (hadFocus) SetForegroundWindow(IsWindowVisible(_previousFocus) && !IsIconic(_previousFocus) ? _previousFocus : GetShellWindow());
    }

    private static void MoveOffScreen(IntPtr window)
    {
        var left = PanelGeometry.HiddenLeft(MonitorArea.GetAll().Select(m => m.Bounds));
        SetWindowPos(window, IntPtr.Zero, left, GetRect(window).Top, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
    }

    private void BringBack(IntPtr window)
    {
        if (!CanMove(window)) return;
        var rect = GetRect(window);
        var monitors = GetWorkAreas();
        var original = _state.Original is { } o
            ? PixelRect.FromSize(o.Left, o.Top, rect.Width, rect.Height)
            : PanelGeometry.MoveInside(rect, GetPrimaryWorkArea());
        // El monitor en el que estaba puede haberse desconectado.
        if (!PanelGeometry.IsReachable(original, monitors)) original = PanelGeometry.MoveInside(original, GetPrimaryWorkArea());
        Move(window, original, SWP_NOACTIVATE | SWP_NOZORDER);
        _hiddenWindow = IntPtr.Zero;
        Update(_state with { Hidden = false });
        Log.Write("WhatsApp devuelto a la vista");
    }

    private void OnForegroundChanged()
    {
        var window = _locator.FindWindow();
        var focus = GetForegroundWindow();
        if (focus == IntPtr.Zero) return;

        if (window != IntPtr.Zero && focus == window)
        {
            // Activado desde la barra de tareas, Alt+Tab o una notificación.
            if (!IsIconic(window) && !PanelGeometry.IsReachable(GetRect(window), GetWorkAreas())) Show(window);
            return;
        }

        GetWindowThreadProcessId(focus, out var focusProcess);
        if (focusProcess == Environment.ProcessId) return;
        if (window != IntPtr.Zero && BelongsTo(focus, focusProcess, window)) return;

        _previousFocus = focus;
    }

    /// <summary>Diálogos y ventanas de WhatsApp. El selector de archivos es de otro proceso, pero depende de su ventana.</summary>
    private static bool BelongsTo(IntPtr focus, uint focusProcess, IntPtr window)
    {
        GetWindowThreadProcessId(window, out var process);
        return focusProcess == process || GetAncestor(focus, GA_ROOTOWNER) == window;
    }

    private void Launch()
    {
        if (_launchTimer.IsEnabled) return;
        try
        {
            using var process = Process.Start(new ProcessStartInfo($@"shell:AppsFolder\{Selectors.AppUserModelId}") { UseShellExecute = true });
            _launchClock.Restart();
            _launchTimer.Start();
            Log.Write("Abriendo WhatsApp");
        }
        catch (Win32Exception ex)
        {
            Log.Write($"No se puede abrir WhatsApp: 0x{ex.NativeErrorCode:X8}");
        }
    }

    private void ContinueLaunch()
    {
        var window = _locator.FindWindow();
        if (window != IntPtr.Zero && IsWindowVisible(window))
        {
            _launchTimer.Stop();
            Show(window);
        }
        else if (_launchClock.Elapsed > LaunchTimeout)
        {
            _launchTimer.Stop();
            Log.Write("WhatsApp no ha mostrado su ventana a tiempo");
        }
    }

    private void OnDisplayChanged(object? sender, EventArgs e) => _dispatcher.BeginInvoke(() =>
    {
        // Al cambiar los monitores, la posición oculta puede haber pasado a ser visible.
        var window = _locator.FindWindow();
        if (window != IntPtr.Zero && window == _hiddenWindow && !IsIconic(window)) MoveOffScreen(window);
        else RecoverIfLost();
    });

    private void RememberSize(IntPtr window)
    {
        var rect = GetRect(window);
        // Si el usuario no lo ha cambiado, puede estar reducido por falta de sitio: no es su preferencia.
        if (rect.Width == _placed.Width && rect.Height == _placed.Height) return;
        var margins = GetInvisibleMargins(window, rect);
        var scale = GetDpiForWindow(window) / 96.0;
        if (scale <= 0) return;
        _state = _state with
        {
            Width = (rect.Width - margins.Left - margins.Right) / scale,
            Height = (rect.Height - margins.Top - margins.Bottom) / scale,
        };
    }

    private bool Update(PanelState state)
    {
        _state = state;
        return state.Save(_statePath);
    }

    /// <summary>Evita que WhatsTab se bloquee esperando a una ventana que no responde.</summary>
    private static bool CanMove(IntPtr window)
    {
        if (!IsHungAppWindow(window)) return true;
        Log.Write("WhatsApp no responde: no se mueve su ventana");
        return false;
    }

    private static void Move(IntPtr window, PixelRect rect, uint flags) =>
        SetWindowPos(window, HWND_TOP, rect.Left, rect.Top, rect.Width, rect.Height, flags);

    private static PixelRect GetRect(IntPtr window)
    {
        GetWindowRect(window, out var rect);
        return PixelRect.From(rect);
    }

    /// <summary>Windows añade a la ventana un borde transparente; sin descontarlo quedaría un hueco.</summary>
    private static PixelRect GetInvisibleMargins(IntPtr window, PixelRect rect)
    {
        if (DwmGetWindowAttribute(window, DWMWA_EXTENDED_FRAME_BOUNDS, out var frame, Marshal.SizeOf<RECT>()) != 0) return default;
        return new PixelRect(frame.Left - rect.Left, frame.Top - rect.Top, rect.Right - frame.Right, rect.Bottom - frame.Bottom);
    }

    private static List<PixelRect> GetWorkAreas() => MonitorArea.GetAll().ConvertAll(m => m.WorkArea);

    private static PixelRect GetPrimaryWorkArea() => MonitorArea.GetAll().First(m => m.IsPrimary).WorkArea;

    public void Dispose()
    {
        SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
        _launchTimer.Stop();
        _foreground.Dispose();
        Release();
    }
}
