# WhatsTab

Pestaña para Windows 11 que muestra cuántos chats sin leer tienes en WhatsApp Desktop y permite
abrirlo y esconderlo con un clic.

WhatsTab no modifica WhatsApp: solo lee su ventana mediante UI Automation y cambia su posición,
tamaño y foco.

## Compilar y ejecutar

Necesitas Windows 11, WhatsApp Desktop y un SDK de .NET capaz de compilar para .NET 8.

```powershell
dotnet build WhatsTab.sln
dotnet test WhatsTab.sln
dotnet run --project WhatsTab
```

## Instalar y desinstalar

Los scripts instalan WhatsTab solo para tu usuario, sin permisos de administrador:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\install.ps1
```

```powershell
powershell -ExecutionPolicy Bypass -File scripts\uninstall.ps1
```

La instalación compila WhatsTab, lo copia en `%LOCALAPPDATA%\Programs\WhatsTab`, crea un acceso
directo en el menú Inicio y lo abre. Para actualizar, vuelve a ejecutar `install.ps1`. La
desinstalación conserva la configuración de `%APPDATA%\WhatsTab`.

## Uso

La primera vez, la pestaña aparece en el borde derecho del monitor principal.

| Acción | Resultado |
| --- | --- |
| Clic | Muestra WhatsApp junto a la pestaña, o lo oculta si ya está a la vista. Si otra ventana lo tapa, lo trae delante; si está cerrado, lo abre |
| Arrastrar | Lleva la pestaña a cualquier borde de cualquier monitor; WhatsTab recuerda el sitio |
| Cambiar a otra aplicación | WhatsApp se queda donde está |
| Abrir WhatsApp desde la barra de tareas, Alt+Tab o una notificación | Lo muestra junto a la pestaña |
| Botón derecho en la pestaña, o clic en el icono de la bandeja | Abre el menú: Configuración, Iniciar con Windows y Salir |
| Salir | Cierra WhatsTab y deja WhatsApp a la vista |

Puedes cambiar el tamaño de la ventana de WhatsApp: WhatsTab lo recuerda.

| Pestaña | Significado |
| --- | --- |
| Número, punto verde | Chats sin leer |
| `–`, punto naranja | WhatsApp está minimizado o cerrado en la bandeja: el contador no se actualiza |
| `?`, punto naranja | WhatsApp está abierto, pero no se puede leer el contador |
| Sin número, punto gris | WhatsApp no está abierto |

## Configuración

En **Configuración** puedes elegir el borde, el monitor, cada cuánto se lee el contador y si
WhatsTab se inicia con Windows. Los cambios se aplican al momento. El inicio con Windows está
desactivado por defecto.

Si el monitor elegido no está conectado, la pestaña pasa al principal y vuelve al suyo al reconectarlo.

Los archivos están en `%APPDATA%\WhatsTab`:

- `settings.json`: opciones de la ventana de configuración. Si lo editas a mano, reinicia WhatsTab.
- `window.json`: posición y tamaño de WhatsApp. Lo gestiona WhatsTab.
- `logs\whatstab.log`: diagnóstico, sin nombres ni mensajes.

## Si WhatsApp queda fuera de la pantalla

WhatsTab oculta WhatsApp colocándolo fuera de los monitores. Si WhatsTab termina de forma
inesperada, WhatsApp puede quedarse ahí aunque lo abras desde el menú Inicio.

- **Lo más sencillo:** abre WhatsTab; lo devolverá a la vista.
- **Sin WhatsTab:** activa WhatsApp en la barra de tareas, pulsa `Alt`+`Espacio`, elige **Mover**,
  pulsa una flecha y mueve el ratón.

## Limitaciones

- No minimices WhatsApp si quieres el contador al día: deja de actualizarse hasta que lo restaures.
- Solo reconoce la interfaz de WhatsApp en español o inglés; el inglés no se ha probado.
- Una actualización de WhatsApp puede impedir la lectura. Los valores que hay que ajustar están en
  `WhatsTab/Unread/Selectors.cs`; [PROBE.md](PROBE.md) explica cómo averiguarlos.
