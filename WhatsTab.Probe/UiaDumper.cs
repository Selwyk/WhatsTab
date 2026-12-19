using System.Diagnostics;
using System.Text;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Conditions;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;

namespace WhatsTab.Probe;

/// <summary>Vuelca el árbol UIA. Solo lee propiedades: nunca invoca patrones de acción.</summary>
internal static class UiaDumper
{
    private sealed record Node(int Depth, string ControlType, string Name, string AutomationId, string ClassName);

    public static void Run(WhatsAppWindow window, int maxDepth, int waitSeconds, string path)
    {
        using var automation = new UIA3Automation();
        var clock = Stopwatch.StartNew();
        var nodes = Read(automation, window.Handle, maxDepth);

        // Chromium crea su árbol de accesibilidad cuando detecta un cliente UIA, así que la
        // primera lectura puede estar incompleta: se repite hasta que el tamaño se estabiliza.
        while (clock.Elapsed < TimeSpan.FromSeconds(waitSeconds))
        {
            Console.WriteLine($"  {clock.Elapsed.TotalSeconds,5:0.0} s: {nodes.Count} nodos");
            Thread.Sleep(2000);
            var next = Read(automation, window.Handle, maxDepth);
            var hasWeb = next.Any(n => n.ControlType == nameof(ControlType.Document));
            var stable = next.Count == nodes.Count && hasWeb;
            nodes = next;
            if (stable) break;
        }

        using var output = new StreamWriter(path, append: false, Encoding.UTF8);
        output.WriteLine($"# {DateTimeOffset.Now:O} | nodos: {nodes.Count} | profundidad máxima: {maxDepth} | minimizada: {NativeMethods.IsIconic(window.Handle)}");
        output.WriteLine("# Profundidad\tControlType\tName\tAutomationId\tClassName");
        foreach (var n in nodes)
        {
            output.WriteLine($"{n.Depth}\t{new string(' ', n.Depth * 2)}{n.ControlType}\t{Clean(n.Name)}\t{Clean(n.AutomationId)}\t{Clean(n.ClassName)}");
        }
        Console.WriteLine($"{nodes.Count} nodos en {clock.Elapsed.TotalSeconds:0.0} s -> {Path.GetFullPath(path)}");
        Console.WriteLine("AVISO: el fichero puede contener nombres y mensajes. No lo compartas.");
    }

    private static List<Node> Read(UIA3Automation automation, IntPtr handle, int maxDepth)
    {
        var properties = automation.PropertyLibrary.Element;
        // La caché trae las propiedades de todos los hijos en una sola llamada entre procesos.
        // TrueCondition selecciona la vista Raw, es decir, el árbol sin filtrar.
        var cache = new CacheRequest
        {
            AutomationElementMode = AutomationElementMode.Full,
            TreeScope = TreeScope.Element,
            TreeFilter = TrueCondition.Default,
        };
        cache.Add(properties.ControlType);
        cache.Add(properties.Name);
        cache.Add(properties.AutomationId);
        cache.Add(properties.ClassName);

        var nodes = new List<Node>();
        using (cache.Activate())
        {
            Visit(automation.FromHandle(handle), 0);
        }
        return nodes;

        void Visit(AutomationElement element, int depth)
        {
            nodes.Add(new Node(depth,
                element.Properties.ControlType.ValueOrDefault.ToString(),
                element.Properties.Name.ValueOrDefault ?? "",
                element.Properties.AutomationId.ValueOrDefault ?? "",
                element.Properties.ClassName.ValueOrDefault ?? ""));
            if (depth >= maxDepth) return;

            AutomationElement[] children;
            try
            {
                children = element.FindAllChildren();
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or TimeoutException)
            {
                // La interfaz cambia mientras se recorre: el elemento puede haber desaparecido.
                nodes.Add(new Node(depth + 1, "<error>", ex.Message, "", ""));
                return;
            }
            foreach (var child in children) Visit(child, depth + 1);
        }
    }

    private static string Clean(string text) =>
        text.Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
}
