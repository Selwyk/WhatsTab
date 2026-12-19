using System.Globalization;
using System.Text;
using WhatsTab.Probe;

const string Usage = """
    WhatsTab.Probe - investigación de la ventana de WhatsApp (solo lectura)

      find                                     Muestra los datos de la ventana principal
      watch [--minutes 3] [--out title-log.txt]
                                               Registra los cambios del título
      dump  [--max-depth 60] [--wait 20] [--out uia-dump.txt]
                                               Vuelca el árbol UI Automation
    """;

Console.OutputEncoding = Encoding.UTF8;
NativeMethods.SetProcessDpiAwarenessContext(NativeMethods.PerMonitorAwareV2);

try
{
    var command = args.FirstOrDefault() ?? "";
    var options = ParseOptions(args.Skip(1).ToArray(), command switch
    {
        "find" => [],
        "watch" => ["--minutes", "--out"],
        "dump" => ["--max-depth", "--wait", "--out"],
        _ => throw new ArgumentException(command == "" ? "Falta el comando." : $"Comando desconocido: {command}"),
    });

    if (command == "watch")
    {
        var minutes = Number(options, "--minutes", 3);
        if (minutes <= 0) throw new ArgumentException("--minutes debe ser mayor que 0.");
        TitleWatcher.Run(minutes, options.GetValueOrDefault("--out", "title-log.txt"));
        return 0;
    }

    var maxDepth = (int)Number(options, "--max-depth", 60);
    var wait = (int)Number(options, "--wait", 20);
    var window = WhatsAppWindow.Find();
    if (window is null)
    {
        Console.Error.WriteLine("No se encuentra la ventana de WhatsApp. ¿Está abierto?");
        return 1;
    }
    Console.WriteLine(window);
    if (command == "dump") UiaDumper.Run(window, maxDepth, wait, options.GetValueOrDefault("--out", "uia-dump.txt"));
    return 0;
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine($"{ex.Message}\n\n{Usage}");
    return 2;
}

static Dictionary<string, string> ParseOptions(string[] values, string[] allowed)
{
    var result = new Dictionary<string, string>();
    for (var i = 0; i < values.Length; i += 2)
    {
        if (!allowed.Contains(values[i])) throw new ArgumentException($"Opción desconocida: {values[i]}");
        if (i + 1 >= values.Length) throw new ArgumentException($"Falta el valor de {values[i]}.");
        result[values[i]] = values[i + 1];
    }
    return result;
}

static double Number(Dictionary<string, string> options, string name, double defaultValue)
{
    if (!options.TryGetValue(name, out var text)) return defaultValue;
    if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
        && value is >= 0 and <= 100_000) return value;
    throw new ArgumentException($"Valor no válido para {name}: {text}");
}
