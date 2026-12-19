# WhatsTab

Aplicación de escritorio para Windows 11 que muestra una pequeña pestaña pegada a un
borde de la pantalla con el número de chats sin leer de WhatsApp Desktop. Al pulsar
la pestaña, la ventana de WhatsApp aparece junto a ella (efecto panel deslizante);
al perder el foco, se vuelve a ocultar.

## Restricción principal (innegociable)

WhatsApp NO se modifica de ninguna forma: nada de inyección de código, parches, DLLs,
extensiones, hooks dentro de su proceso ni cambios en sus ficheros. Solo se interactúa
con su ventana mediante APIs públicas de Windows (Win32 y UI Automation).
WhatsApp debe seguir funcionando exactamente igual sin WhatsTab.

## Contexto técnico

- WhatsApp Desktop actual es un wrapper WebView2 de web.whatsapp.com
  (proceso `WhatsApp.Root.exe` con subprocesos `msedgewebview2.exe`).
- NO usar `SetParent` ni reparenting de la ventana de WhatsApp: con WebView2 da
  problemas de foco, input y DPI. El "marco" es simulado: nuestra app es la pestaña
  y controla posición y visibilidad de la ventana de WhatsApp con `SetWindowPos` /
  `ShowWindow`.
- La interfaz de WhatsApp cambia con frecuencia: todo lo que dependa de su
  estructura (títulos, árbol UIA) debe estar aislado y ser fácil de ajustar.

## Stack

- C# / .NET 8, WPF.
- P/Invoke a user32: `EnumWindows`, `GetWindowThreadProcessId`, `SetWindowPos`,
  `ShowWindow`, `SetForegroundWindow`, `SetWinEventHook`, `GetWindowText`, etc.
  Agrupar las firmas en una clase `NativeMethods`.
- UI Automation con FlaUI (UIA3) para leer el contenido de WhatsApp.
- Sin dependencias innecesarias; justificar cualquier paquete NuGet nuevo.

## Estructura de la solución

- `WhatsTab` — la aplicación WPF.
- `WhatsTab.Probe` — consola de investigación (título de ventana, volcado del árbol UIA).
- Documentación: `README.md` (compilación, uso, configuración, limitaciones) y
  `PROBE.md` (hallazgos de la investigación).

## Diseño

- Lectura de no leídos detrás de una interfaz `IUnreadSource`, implementada con
  `UiaSource`: insignia de «Chats» y, si falla, el filtro «No leídos». El título de la
  ventana no incluye el contador (ver `PROBE.md`).
- Selectores UIA centralizados en un único sitio (clase o fichero de configuración).
- Preferir eventos (cambio de nombre de ventana, `EVENT_SYSTEM_FOREGROUND`, eventos
  UIA) a polling. Si hay polling, intervalo configurable (por defecto 3 s).
- Configuración en JSON en `%APPDATA%\WhatsTab`.
- Log sencillo a fichero en `%APPDATA%\WhatsTab\logs` para diagnosticar fallos de detección.

## Funcionalidad

### Pestaña
- Ventana WPF sin bordes, Topmost, sin icono en la barra de tareas
  (`WS_EX_TOOLWINDOW`), semitransparente, pequeña (~40×120 px en lateral).
- Configurable: borde (izquierda, derecha, arriba, abajo) y posición a lo largo del
  borde; arrastrable para recolocarla.
- Soporte multi-monitor y DPI por monitor (PerMonitorV2).
- Muestra el número de chats sin leer (badge) y el estado (WhatsApp no abierto /
  conectado). Tooltip con los nombres de los chats con no leídos si están disponibles.

### Ventana de WhatsApp
- Clic en la pestaña: si WhatsApp no está abierto, lanzarlo; si lo está, colocar su
  ventana pegada a la pestaña (respetando el área de trabajo del monitor), mostrarla
  y darle el foco, con animación de deslizamiento opcional.
- Al perder WhatsApp el foco o al volver a pulsar la pestaña: ocultarla moviéndola fuera
  de pantalla. No minimizarla: el árbol UIA se congela y el contador deja de actualizarse.
- Recordar el tamaño preferido de la ventana de WhatsApp.
- Detectar si el usuario cierra WhatsApp y reflejarlo en la pestaña.

### Varios
- Icono en la bandeja del sistema con menú: Configuración, Iniciar con Windows, Salir.

## Criterios de aceptación

- WhatsApp no se modifica y sigue funcionando igual sin WhatsTab.
- El contador coincide con los chats sin leer de WhatsApp (retraso máximo ~5 s).
- Mostrar/ocultar funciona de forma fiable con 1 y 2 monitores y escalas distintas
  (100 % y 150 %).
- Consumo en reposo: <1 % CPU y <80 MB RAM.

## Forma de trabajar

- Trabajar por fases; no empezar una fase sin confirmación de la anterior.
- Código limpio y comentado donde haya interop Win32.
- Antes de dar algo por terminado, compilar (`dotnet build`) sin warnings nuevos.
- Si un hallazgo contradice algo de este fichero, avisar antes de seguir.
