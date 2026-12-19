using System.Windows;
using WhatsTab.Panel;
using WhatsTab.Unread;

namespace WhatsTab;

public partial class App : Application
{
    private Mutex? _instance;
    private UnreadMonitor? _monitor;
    private WhatsAppPanel? _panel;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _instance = new Mutex(initiallyOwned: false, @"Local\WhatsTab", out var isFirst);
        if (!isFirst)
        {
            Shutdown();
            return;
        }

        var settings = AppSettings.Load();
        Log.Write($"Inicio, lectura cada {settings.PollSeconds} s");
        var tab = new TabWindow();
        MainWindow = tab;
        tab.Show();

        _panel = new WhatsAppPanel(() => tab.Bounds, PanelState.DefaultPath);
        tab.Clicked += _panel.Toggle;
        DispatcherUnhandledException += (_, args) =>
        {
            Log.Write($"Error no controlado: {args.Exception.GetType().Name}");
            _panel.Release();
        };

        _monitor = new UnreadMonitor(TimeSpan.FromSeconds(settings.PollSeconds), () => new UiaSource());
        _monitor.Changed += reading => Dispatcher.BeginInvoke(() => tab.ShowReading(reading));
        _monitor.WindowFound += () => Dispatcher.BeginInvoke(_panel.RecoverIfLost);
        _monitor.Start();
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
        _panel?.Dispose();
        if (_monitor is not null)
        {
            _monitor.Dispose();
            Log.Write("Fin");
        }
        _instance?.Dispose();
        base.OnExit(e);
    }
}
