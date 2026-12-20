using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using WhatsTab.Placement;
using WhatsTab.Unread;

namespace WhatsTab;

/// <summary>Pestaña pegada a un borde de un monitor. Se puede arrastrar a otro sitio.</summary>
public partial class TabWindow : Window
{
    private TabPosition _position;
    private NativeMethods.POINT _pressedAt;
    private bool _dragging;

    internal TabWindow(TabPosition position, ContextMenu menu)
    {
        InitializeComponent();
        _position = position;
        Placement = TabGeometry.Place(position, MonitorArea.GetAll());
        TabBorder.ContextMenu = menu;
        ShowReading(new UnreadReading(WhatsAppStatus.Unreadable));
    }

    /// <summary>Clic con el botón principal, sin arrastrar.</summary>
    internal event Action? Clicked;

    /// <summary>El usuario ha soltado la pestaña en otro sitio.</summary>
    internal event Action<TabPosition>? Dragged;

    /// <summary>La pestaña ha cambiado de sitio por cualquier motivo.</summary>
    internal event Action? Moved;

    internal TabPlacement Placement { get; private set; }

    internal void SetPosition(TabPosition position)
    {
        if (position == _position) return;
        _position = position;
        Dock();
    }

    internal void ShowReading(UnreadReading reading)
    {
        var display = TabDisplay.From(reading);
        CountText.Text = display.Text;
        TabBorder.ToolTip = display.Tooltip;
        AutomationProperties.SetName(this, $"WhatsTab: {display.Tooltip}");
        StatusDot.Fill = reading.Status switch
        {
            WhatsAppStatus.Connected => Brushes.LimeGreen,
            WhatsAppStatus.NotRunning => Brushes.Gray,
            _ => Brushes.Orange,
        };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var handle = new WindowInteropHelper(this).Handle;
        var style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE).ToInt64();
        NativeMethods.SetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE,
            new IntPtr(style | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE));
        Dock();

        // Cubren monitores, resolución, escala y barra de tareas.
        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        // Windows propone su propio tamaño al cambiar de escala; se corrige después.
        Dispatcher.BeginInvoke(() => MoveTo(Placement));
    }

    protected override void OnClosed(EventArgs e)
    {
        // Son eventos estáticos: hay que soltarlos explícitamente.
        SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
        SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
        base.OnClosed(e);
    }

    private void OnDisplayChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(Dock);

    private void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.Desktop) Dispatcher.BeginInvoke(Dock);
    }

    /// <summary>Coloca la pestaña en su sitio, o en el monitor principal si el suyo no está.</summary>
    private void Dock()
    {
        var monitors = MonitorArea.GetAll();
        if (monitors.Count == 0) return; // Puede ocurrir un instante al cambiar de monitores.
        var placement = TabGeometry.Place(_position, monitors);
        var changed = placement != Placement;
        MoveTo(placement);
        if (changed) Moved?.Invoke();
    }

    private void MoveTo(TabPlacement placement)
    {
        Placement = placement;
        // Se redondean las esquinas del lado interior.
        TabBorder.CornerRadius = placement.Edge switch
        {
            TabEdge.Left => new CornerRadius(0, 8, 8, 0),
            TabEdge.Right => new CornerRadius(8, 0, 0, 8),
            TabEdge.Top => new CornerRadius(0, 0, 8, 8),
            _ => new CornerRadius(8, 8, 0, 0),
        };
        var vertical = TabGeometry.IsVertical(placement.Edge);
        StatusDot.HorizontalAlignment = vertical ? HorizontalAlignment.Center : HorizontalAlignment.Right;
        StatusDot.VerticalAlignment = vertical ? VerticalAlignment.Bottom : VerticalAlignment.Center;
        StatusDot.Margin = vertical ? new Thickness(0, 0, 0, 12) : new Thickness(0, 0, 12, 0);

        // En píxeles físicos, para no depender de la escala con la que arrancó.
        var bounds = placement.Bounds;
        NativeMethods.SetWindowPos(new WindowInteropHelper(this).Handle, NativeMethods.HWND_TOPMOST,
            bounds.Left, bounds.Top, bounds.Width, bounds.Height, NativeMethods.SWP_NOACTIVATE);
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        _pressedAt = NativeMethods.GetMessagePoint();
        _dragging = false;
        TabBorder.CaptureMouse();
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!TabBorder.IsMouseCaptured) return;
        var cursor = NativeMethods.GetMessagePoint();
        var scale = Placement.Monitor.Scale;
        _dragging |= Math.Abs(cursor.X - _pressedAt.X) > SystemParameters.MinimumHorizontalDragDistance * scale
                     || Math.Abs(cursor.Y - _pressedAt.Y) > SystemParameters.MinimumVerticalDragDistance * scale;
        if (!_dragging) return;
        // La pestaña va saltando al borde más cercano: se ve dónde quedará al soltar.
        var monitors = MonitorArea.GetAll();
        var placement = TabGeometry.Place(TabGeometry.Snap(cursor.X, cursor.Y, monitors), monitors);
        if (placement != Placement) MoveTo(placement);
    }

    private void OnMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!TabBorder.IsMouseCaptured) return;
        var dragged = _dragging;
        _dragging = false; // Antes de soltar, para que OnLostCapture no lo trate como cancelado.
        TabBorder.ReleaseMouseCapture();
        if (!dragged)
        {
            Clicked?.Invoke();
            return;
        }
        var cursor = NativeMethods.GetMessagePoint();
        var monitors = MonitorArea.GetAll();
        _position = TabGeometry.Snap(cursor.X, cursor.Y, monitors);
        MoveTo(TabGeometry.Place(_position, monitors));
        Dragged?.Invoke(_position);
        Moved?.Invoke();
    }

    private void OnLostCapture(object sender, MouseEventArgs e)
    {
        // Arrastre interrumpido, por ejemplo por Ctrl+Alt+Supr: vuelve a su sitio.
        if (!_dragging) return;
        _dragging = false;
        Dock();
    }
}
