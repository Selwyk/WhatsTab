# WhatsTab.Probe

Consola de investigación para averiguar de dónde puede leerse el número de chats sin leer
de WhatsApp Desktop. Solo lee: no mueve, enfoca ni pulsa nada en WhatsApp.

## Uso

Requisitos: Windows 11, WhatsApp abierto y un SDK de .NET capaz de compilar para .NET 8.

```powershell
dotnet build WhatsTab.sln
dotnet run --project WhatsTab.Probe -- find
dotnet run --project WhatsTab.Probe -- watch --minutes 3
dotnet run --project WhatsTab.Probe -- dump --max-depth 60 --out uia-dump.txt
```

| Comando | Qué hace | Opciones (valor por defecto) |
| --- | --- | --- |
| `find` | Muestra HWND, clase, título, PID, rectángulo y visibilidad | — |
| `watch` | Registra con hora los cambios del título y de minimizado | `--minutes` (3), `--out` (`title-log.txt`) |
| `dump` | Vuelca el árbol UIA | `--max-depth` (60), `--wait` (20 s máximo), `--out` (`uia-dump.txt`) |

Códigos de salida: `0` correcto, `1` ventana no encontrada, `2` argumentos no válidos.

El volcado es un TSV con las columnas profundidad, ControlType, Name, AutomationId y ClassName.
`dump` repite la lectura hasta que el árbol se estabiliza, porque Chromium puede tardar en
crear su árbol de accesibilidad.

> **Privacidad:** `uia-dump*.txt` contiene nombres, teléfonos y mensajes. Está excluido de git;
> no lo compartas y bórralo al terminar.

## Hallazgos

Fecha: 19-12-2026. WhatsApp Desktop 2.2648.101.0, interfaz en español.

### Ventana (comprobado)

- Proceso `WhatsApp.Root.exe`, no `WhatsApp.exe`.
- Clase `WinUIDesktopWin32WindowClass`, título `WhatsApp`.
- El proceso tiene más ventanas de nivel superior, ocultas: hay que filtrar por clase.

### Árbol UIA (comprobado, con la ventana visible)

- El contenido web es accesible: unos 1100 nodos y profundidad máxima 30.
- En la vista Raw el documento web aparece dos veces. Hay que leer solo el primero para no
  contar doble.
- La barra lateral tiene un `Button` por sección (`Chats`, `Archivado`...). Cuando una sección
  tiene insignia, la acompaña un `StatusBar`. En «Archivado» contiene un `Text` con el número `1`.
- `AutomationId` útiles: `side` (panel de chats), `pane-side` (lista) y `label_item_1`
  (filtro «No leídos»).
- `ClassName` contiene clases CSS generadas: no sirve como selector.
- Los nombres dependen del idioma de la interfaz.

### Con un chat y un mensaje sin leer, ventana visible (comprobado)

- **El título sigue siendo `WhatsApp`**, sin `(N)`: `WindowTitleSource` no sirve en esta versión.
- El botón «Chats» pasa a tener un `StatusBar` con un `Text` `1`. Sin mensajes no había insignia.
- El filtro `label_item_1` pasa de `No leídos` a `No leídos 1`.
- La fila del chat incluye un `Text` `1 mensaje no leído`.
- **La insignia y el filtro cuentan chats, no mensajes:** con 3 mensajes en el mismo chat siguen en `1`.
- El número de filas de la lista expuestas varía entre lecturas (29 y 19): recorrerlas no es un
  método fiable para contar.

### Con la ventana minimizada (comprobado)

- **El árbol UIA se congela.** Llegó un mensaje de otro chat y siguió mostrando `1` chat y
  4 mensajes. Al restaurar la ventana pasó a `2` chats y 13 mensajes.
- Por tanto, la insignia suma varios chats, pero minimizar WhatsApp detiene el contador.

### Con la ventana fuera de pantalla, sin minimizar (comprobado)

- **El árbol UIA sigue actualizándose:** la insignia pasó de `2` a `3` con la ventana a la
  derecha del escritorio virtual. La prueba duró menos de dos minutos.
- Se movió con un script temporal (`SetWindowPos`, sin activar ni redimensionar) y volvió
  exactamente a su posición. El probe no mueve ventanas.

### Recomendación para la Fase 1

1. **Fuente principal:** `UiaSource`, leyendo la insignia del botón «Chats».
2. **Reserva:** el número del filtro `label_item_1`. También depende de UIA, así que no cubre un
   fallo general de accesibilidad.
3. **Descartar `WindowTitleSource`** en esta versión: el título no cambia.
4. **Ocultar moviendo la ventana fuera de pantalla, no minimizándola.** Si el usuario la
   minimiza, el contador debe mostrarse como no actualizado.
5. Leer solo el primer `Document` y centralizar los selectores, que dependen del idioma.

### Sin comprobar

- Si los chats silenciados cuentan. «Archivado» tiene su propia insignia.
- Retraso exacto entre la llegada de un mensaje y el cambio de la insignia.
- Comportamiento tras horas fuera de pantalla, con la sesión bloqueada o tras suspender el equipo.
- WhatsApp cerrado a la bandeja, otros idiomas y contadores altos (por ejemplo, `99+`).
- Consumo: el volcado completo tarda demasiado para repetirlo cada pocos segundos; la Fase 1
  debe buscar solo los elementos necesarios o usar eventos UIA.

## Plantilla de observación

| Prueba | Chats sin leer reales | Mensajes sin leer reales | Título | Insignia de «Chats» (UIA) | ¿Coincide? |
| --- | --- | --- | --- | --- | --- |
| Sin mensajes, ventana visible | 0 (inferido de la interfaz) | 0 (inferido) | `WhatsApp` | Sin insignia | Por confirmar |
| Un chat con un mensaje | 1 | 1 | `WhatsApp` | `1` | Sí |
| Un chat con varios mensajes | 1 | 3 (leído de la fila) | `WhatsApp` | `1` | Sí |
| Varios chats | 2 | 13 (leído de las filas) | `WhatsApp` | `2` | Sí |
| Mensajes nuevos con la ventana minimizada | 2 | 13 (leído al restaurar) | `WhatsApp` | `1` | No |
| Mensajes nuevos con la ventana fuera de pantalla | 3 | 16 (leído de las filas) | `WhatsApp` | `3` | Sí |
| Chat silenciado o archivado con mensajes | | | | | |

- Versión de WhatsApp e idioma: 2.2648.101.0, español
- Retraso aproximado hasta reflejar un mensaje nuevo: sin medir
- Estrategia recomendada y motivo: `UiaSource` con la insignia de «Chats»; el título no incluye el contador
