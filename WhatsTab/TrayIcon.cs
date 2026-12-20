using System.Runtime.InteropServices;
using System.Windows.Interop;
using static WhatsTab.NativeMethods;

namespace WhatsTab;

/// <summary>
/// Icono de bandeja con Shell_NotifyIcon, para no cargar Windows Forms solo por esto.
/// Recibe los avisos en una ventana de nivel superior que ya existe.
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    private const int IconId = 1;
    private const int CallbackMessage = 0x8000 + 1; // WM_APP + 1
    // El Explorador lo difunde al (re)iniciarse: hay que volver a crear el icono.
    private static readonly uint TaskbarCreated = RegisterWindowMessage("TaskbarCreated");

    private readonly HwndSource _window;
    private readonly Action _openMenu;
    private readonly IntPtr _icon;
    private string _tooltip = "WhatsTab";

    public TrayIcon(HwndSource window, Action openMenu)
    {
        _window = window;
        _openMenu = openMenu;
        // 32512 es el icono principal que el compilador incluye en el ejecutable.
        _icon = LoadImage(GetModuleHandle(null), 32512, IMAGE_ICON,
            GetSystemMetrics(SM_CXSMICON), GetSystemMetrics(SM_CYSMICON), 0);
        if (_icon == IntPtr.Zero) Log.Write("No se encuentra el icono de la aplicación");
        window.AddHook(OnMessage);
        Add();
    }

    public void SetTooltip(string text)
    {
        _tooltip = text.Length < 128 ? text : text[..127];
        var data = CreateData();
        Shell_NotifyIcon(NIM_MODIFY, ref data);
    }

    private void Add()
    {
        var data = CreateData();
        if (!Shell_NotifyIcon(NIM_ADD, ref data))
        {
            Log.Write("No se puede crear el icono de bandeja");
            return;
        }
        data.Version = NOTIFYICON_VERSION_4;
        Shell_NotifyIcon(NIM_SETVERSION, ref data);
    }

    private NOTIFYICONDATA CreateData() => new()
    {
        Size = Marshal.SizeOf<NOTIFYICONDATA>(),
        Window = _window.Handle,
        Id = IconId,
        Flags = NIF_MESSAGE | NIF_ICON | NIF_TIP | NIF_SHOWTIP,
        CallbackMessage = CallbackMessage,
        Icon = _icon,
        Tip = _tooltip,
        Info = "",
        InfoTitle = "",
    };

    private IntPtr OnMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == CallbackMessage)
        {
            // Con la versión 4, la palabra baja de lParam indica qué ha hecho el usuario.
            if ((lParam.ToInt64() & 0xFFFF) is WM_CONTEXTMENU or NIN_SELECT or NIN_KEYSELECT)
            {
                // Sin esto, el menú no se cerraría al pulsar fuera.
                SetForegroundWindow(window);
                _openMenu();
            }
            handled = true;
        }
        else if ((uint)message == TaskbarCreated) Add();
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        var data = CreateData();
        Shell_NotifyIcon(NIM_DELETE, ref data);
        _window.RemoveHook(OnMessage);
        if (_icon != IntPtr.Zero) DestroyIcon(_icon);
    }
}
