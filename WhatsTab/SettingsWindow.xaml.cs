using System.Windows;
using System.Windows.Controls;
using WhatsTab.Placement;

namespace WhatsTab;

/// <summary>Ventana de configuración. Cada cambio se comunica al momento.</summary>
public partial class SettingsWindow : Window
{
    private sealed record Option<T>(T Value, string Label);

    private AppSettings _settings;
    private bool _loading = true; // Los controles avisan de cambios ya al crearse.

    internal SettingsWindow(AppSettings settings)
    {
        _settings = settings;
        InitializeComponent();
        PollSlider.Minimum = AppSettings.MinPollSeconds;
        PollSlider.Maximum = AppSettings.MaxPollSeconds;
        Refresh(settings);
    }

    internal event Action<AppSettings>? SettingsChanged;

    /// <summary>Muestra los valores actuales, por ejemplo tras arrastrar la pestaña.</summary>
    internal void Refresh(AppSettings settings)
    {
        _loading = true;
        _settings = settings;
        Option<TabEdge>[] edges =
        [
            new(TabEdge.Left, "Izquierda"), new(TabEdge.Right, "Derecha"),
            new(TabEdge.Top, "Arriba"), new(TabEdge.Bottom, "Abajo"),
        ];
        EdgeBox.ItemsSource = edges;
        EdgeBox.SelectedItem = edges.First(e => e.Value == settings.Tab.Edge);

        var monitors = new List<Option<string?>> { new(null, "El principal") };
        monitors.AddRange(MonitorArea.GetAll().Select((m, i) => new Option<string?>(m.Id,
            $"Monitor {i + 1}: {m.Bounds.Width} × {m.Bounds.Height}{(m.IsPrimary ? " (principal)" : "")}")));
        var selected = monitors.FirstOrDefault(m => m.Value == settings.Tab.Monitor);
        // Se conserva la preferencia aunque el monitor no esté conectado.
        if (selected is null) monitors.Add(selected = new(settings.Tab.Monitor, "Monitor desconectado"));
        MonitorBox.ItemsSource = monitors;
        MonitorBox.SelectedItem = selected;

        PollSlider.Value = settings.PollSeconds;
        ShowPollSeconds();
        AutostartBox.IsChecked = Autostart.IsEnabled;
        _loading = false;
    }

    private void OnPositionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || EdgeBox.SelectedItem is not Option<TabEdge> edge || MonitorBox.SelectedItem is not Option<string?> monitor) return;
        Apply(_settings with { Tab = _settings.Tab with { Edge = edge.Value, Monitor = monitor.Value } });
    }

    private void OnPollChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading || !IsInitialized) return;
        ShowPollSeconds();
        Apply(_settings with { PollSeconds = PollSlider.Value });
    }

    private void OnAutostartClick(object sender, RoutedEventArgs e)
    {
        Autostart.SetEnabled(AutostartBox.IsChecked == true);
        AutostartBox.IsChecked = Autostart.IsEnabled;
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void ShowPollSeconds() => PollLabel.Content = $"_Leer el contador cada {PollSlider.Value:0} s";

    private void Apply(AppSettings settings)
    {
        if (settings == _settings) return;
        _settings = settings;
        SettingsChanged?.Invoke(settings);
    }
}
