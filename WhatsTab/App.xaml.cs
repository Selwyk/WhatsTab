using System.Windows;
using WhatsTab.Unread;

namespace WhatsTab;

public partial class App : Application
{
    private Mutex? _instance;
    private UnreadMonitor? _monitor;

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

        _monitor = new UnreadMonitor(TimeSpan.FromSeconds(settings.PollSeconds), () => new UiaSource());
        _monitor.Changed += reading => Dispatcher.BeginInvoke(() => tab.ShowReading(reading));
        _monitor.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_monitor is not null)
        {
            _monitor.Dispose();
            Log.Write("Fin");
        }
        _instance?.Dispose();
        base.OnExit(e);
    }
}
