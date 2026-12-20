using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using WhatsTab.Panel;
using WhatsTab.Unread;

namespace WhatsTab;

public partial class App : Application
{
    private const string InstanceName = @"Local\WhatsTab";

    private Mutex? _instance;
    private EventWaitHandle? _exitRequested;
    private UnreadMonitor? _monitor;
    private WhatsAppPanel? _panel;
    private TrayIcon? _tray;
    private SettingsWindow? _settingsWindow;
    private AppSettings _settings = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _exitRequested = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + ".Exit");
        _instance = new Mutex(initiallyOwned: false, InstanceName, out var isFirst);
        // Lo usan los scripts de instalación para cerrar WhatsTab dejando WhatsApp a la vista.
        var exitOnly = e.Args.Contains("--exit");
        if (!isFirst && exitOnly) _exitRequested.Set();
        if (!isFirst || exitOnly)
        {
            Shutdown();
            return;
        }
        ThreadPool.RegisterWaitForSingleObject(_exitRequested, (_, _) => Dispatcher.BeginInvoke(() => Shutdown()), null, Timeout.Infinite, true);

        // La pestaña es tan pequeña que no compensa cargar el controlador gráfico.
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

        _settings = AppSettings.Load(AppSettings.DefaultPath);
        Log.Write($"Inicio, lectura cada {_settings.PollSeconds} s");
        var menu = CreateMenu();
        var tab = new TabWindow(_settings.Tab, menu);
        MainWindow = tab;
        tab.Show();

        _panel = new WhatsAppPanel(() => tab.Placement, PanelState.DefaultPath);
        tab.Clicked += _panel.Toggle;
        tab.Moved += _panel.FollowTab;
        tab.Dragged += position =>
        {
            ApplySettings(_settings with { Tab = position });
            _settingsWindow?.Refresh(_settings);
        };
        DispatcherUnhandledException += (_, args) =>
        {
            Log.Write($"Error no controlado: {args.Exception.GetType().Name}");
            _panel.Release();
        };

        _tray = new TrayIcon((HwndSource)PresentationSource.FromVisual(tab), () =>
        {
            menu.Placement = PlacementMode.MousePoint;
            menu.IsOpen = true;
        });

        _monitor = new UnreadMonitor(TimeSpan.FromSeconds(_settings.PollSeconds), () => new UiaSource());
        _monitor.Changed += reading => Dispatcher.BeginInvoke(() =>
        {
            tab.ShowReading(reading);
            _tray?.SetTooltip($"WhatsTab: {TabDisplay.From(reading).Tooltip}");
        });
        _monitor.WindowFound += () => Dispatcher.BeginInvoke(_panel.RecoverIfLost);
        _monitor.Start();
    }

    private ContextMenu CreateMenu()
    {
        var settings = new MenuItem { Header = "_Configuración…" };
        settings.Click += (_, _) => OpenSettings();
        var autostart = new MenuItem { Header = "_Iniciar con Windows", IsCheckable = true };
        autostart.Click += (_, _) =>
        {
            Autostart.SetEnabled(autostart.IsChecked);
            _settingsWindow?.Refresh(_settings);
        };
        var exit = new MenuItem { Header = "_Salir" };
        exit.Click += (_, _) => Shutdown();

        var menu = new ContextMenu { Items = { settings, autostart, new Separator(), exit } };
        menu.Opened += (_, _) => autostart.IsChecked = Autostart.IsEnabled;
        return menu;
    }

    private void OpenSettings()
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(_settings);
            _settingsWindow.SettingsChanged += ApplySettings;
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
            _settingsWindow.Show();
        }
        _settingsWindow.Activate();
    }

    private void ApplySettings(AppSettings settings)
    {
        _settings = settings;
        settings.Save(AppSettings.DefaultPath);
        if (_monitor is not null) _monitor.Interval = TimeSpan.FromSeconds(settings.PollSeconds);
        (MainWindow as TabWindow)?.SetPosition(settings.Tab);
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        // Al apagar, Windows puede terminar el proceso antes de llegar a OnExit.
        base.OnSessionEnding(e);
        _panel?.Release();
        Log.Write("Fin de la sesión de Windows");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _panel?.Dispose();
        if (_monitor is not null)
        {
            _monitor.Dispose();
            Log.Write("Fin");
        }
        _instance?.Dispose();
        _exitRequested?.Dispose();
        base.OnExit(e);
    }
}
