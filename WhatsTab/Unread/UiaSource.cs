using FlaUI.Core.AutomationElements;
using FlaUI.Core.Conditions;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;

namespace WhatsTab.Unread;

/// <summary>
/// Lee la insignia de «Chats» mediante UI Automation, sin invocar ninguna acción.
/// Debe usarse siempre desde el mismo hilo, que no puede ser el de la interfaz.
/// </summary>
internal sealed class UiaSource : IUnreadSource
{
    private readonly UIA3Automation _automation = new();
    private readonly ConditionBase _chatsButton;
    private readonly ConditionBase _badge;
    private readonly ConditionBase _text;

    // Elementos reutilizados entre lecturas para no recorrer el árbol cada vez.
    private IntPtr _window;
    private AutomationElement? _document;
    private AutomationElement? _button;
    private AutomationElement? _section;

    public UiaSource()
    {
        // Si WhatsApp se bloquea, una llamada UIA no debe dejar parado el monitor.
        _automation.ConnectionTimeout = TimeSpan.FromSeconds(2);
        _automation.TransactionTimeout = TimeSpan.FromSeconds(3);

        var conditions = _automation.ConditionFactory;
        _chatsButton = new AndCondition(
            conditions.ByControlType(ControlType.Button),
            new OrCondition(Selectors.ChatsButton.Select(name => (ConditionBase)conditions.ByName(name)).ToArray()));
        _badge = conditions.ByControlType(ControlType.StatusBar);
        _text = conditions.ByControlType(ControlType.Text);
    }

    public UnreadReading Read(IntPtr window)
    {
        try
        {
            if (window != _window || !IsCacheValid()) Locate(window);
            return UnreadInterpreter.Interpret(Capture());
        }
        catch (Exception ex)
        {
            // La interfaz puede cambiar a mitad de la lectura; la siguiente empieza de cero.
            Forget();
            Log.Write($"Lectura UIA fallida: {ex.GetType().Name} 0x{ex.HResult:X8}");
            return new UnreadReading(WhatsAppStatus.Unreadable);
        }
    }

    private bool IsCacheValid()
    {
        if (_button is null || _section is null) return false;
        try
        {
            return Selectors.ChatsButton.Contains(_button.Properties.Name.ValueOrDefault);
        }
        catch (Exception)
        {
            return false; // El elemento ya no existe.
        }
    }

    private void Locate(IntPtr window)
    {
        Forget();
        _window = window;
        _document = _automation.FromHandle(window).FindFirstDescendant(f => f.ByAutomationId(Selectors.Document));
        _button = _document?.FindFirstDescendant(_chatsButton);
        // El botón y su insignia comparten contenedor.
        _section = _button?.Parent;
    }

    private UiaSnapshot Capture()
    {
        var badge = _section?.FindFirstDescendant(_badge);
        var badgeText = badge?.FindAllDescendants(_text)
            .Select(t => t.Properties.Name.ValueOrDefault)
            .FirstOrDefault(t => !string.IsNullOrWhiteSpace(t));

        // La reserva solo se consulta si la insignia no es concluyente.
        var needsFilter = _section is null || (badge is not null && badgeText is null);
        var filter = needsFilter
            ? _document?.FindFirstDescendant(f => f.ByAutomationId(Selectors.UnreadFilterId))?.Properties.Name.ValueOrDefault
            : null;
        return new UiaSnapshot(_section is not null, badge is not null, badgeText, filter);
    }

    private void Forget()
    {
        _window = IntPtr.Zero;
        _document = _button = _section = null;
    }

    public void Dispose() => _automation.Dispose();
}
