using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using WhatsTab.Panel;
using WhatsTab.Unread;

namespace WhatsTab;

/// <summary>Pestaña pegada al borde derecho del monitor principal.</summary>
public partial class TabWindow : Window
{
    private const int TabWidth = 40, TabHeight = 120; // A 96 ppp.

    /// <summary>Clic con el botón principal.</summary>
    internal event Action? Clicked;

    /// <summary>Posición en píxeles físicos.</summary>
    internal PixelRect Bounds
    {
        get
        {
            NativeMethods.GetWindowRect(new WindowInteropHelper(this).Handle, out var rect);
            return new PixelRect(rect.Left, rect.Top, rect.Right, rect.Bottom);
        }
    }

    public TabWindow()
    {
        InitializeComponent();
        ShowReading(new UnreadReading(WhatsAppStatus.Unreadable));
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
        DockToEdge();

        // Cubren cambios de resolución, escala y barra de tareas.
        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        Dispatcher.BeginInvoke(DockToEdge);
    }

    protected override void OnClosed(EventArgs e)
    {
        // Son eventos estáticos: hay que soltarlos explícitamente.
        SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
        SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
        base.OnClosed(e);
    }

    private void OnDisplayChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(DockToEdge);

    private void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.Desktop) Dispatcher.BeginInvoke(DockToEdge);
    }

    /// <summary>Coloca la pestaña en píxeles físicos, sin depender de la escala con la que arrancó.</summary>
    private void DockToEdge()
    {
        var monitor = NativeMethods.MonitorFromPoint(default, NativeMethods.MONITOR_DEFAULTTOPRIMARY);
        var info = new NativeMethods.MONITORINFO { Size = Marshal.SizeOf<NativeMethods.MONITORINFO>() };
        if (!NativeMethods.GetMonitorInfo(monitor, ref info)) return;
        if (NativeMethods.GetDpiForMonitor(monitor, 0, out var dpi, out _) != 0) dpi = 96;

        var width = (int)Math.Round(TabWidth * dpi / 96.0);
        var height = (int)Math.Round(TabHeight * dpi / 96.0);
        var area = info.WorkArea;
        NativeMethods.SetWindowPos(new WindowInteropHelper(this).Handle, NativeMethods.HWND_TOPMOST,
            area.Right - width, area.Top + (area.Bottom - area.Top - height) / 2, width, height, NativeMethods.SWP_NOACTIVATE);
    }

    private void OnClick(object sender, System.Windows.Input.MouseButtonEventArgs e) => Clicked?.Invoke();

    private void OnExit(object sender, RoutedEventArgs e) => Close();
}
