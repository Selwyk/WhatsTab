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

## Uso

La pestaña aparece en el borde derecho del monitor principal.

| Acción | Resultado |
| --- | --- |
| Clic | Muestra WhatsApp junto a la pestaña, o lo oculta si lo estás usando. Si está cerrado, lo abre |
| Cambiar a otra aplicación | Oculta WhatsApp, si ya has usado la pestaña |
| Abrir WhatsApp desde la barra de tareas, Alt+Tab o una notificación | Lo muestra junto a la pestaña |
| Botón derecho → Salir | Cierra WhatsTab y deja WhatsApp a la vista |

Puedes cambiar el tamaño de la ventana de WhatsApp: WhatsTab lo recuerda.

| Pestaña | Significado |
| --- | --- |
| Número, punto verde | Chats sin leer |
| `–`, punto naranja | WhatsApp está minimizado o cerrado en la bandeja: el contador no se actualiza |
| `?`, punto naranja | WhatsApp está abierto, pero no se puede leer el contador |
| Sin número, punto gris | WhatsApp no está abierto |

## Configuración

Los archivos están en `%APPDATA%\WhatsTab`:

- `settings.json`: `pollSeconds`, segundos entre lecturas (de 1 a 60, 3 por defecto). Reinicia
  WhatsTab para aplicar los cambios.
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
- La pestaña está fija en el borde derecho del monitor principal.
- Una actualización de WhatsApp puede impedir la lectura. Los valores que hay que ajustar están en
  `WhatsTab/Unread/Selectors.cs`; [PROBE.md](PROBE.md) explica cómo averiguarlos.
