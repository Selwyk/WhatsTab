# Informe de tarea — WHATSTAB-FASE-3

**Estado:** terminada (done). **Fase:** closed.

## Cambios

- **Posición:** la pestaña se arrastra a cualquier borde y monitor, y WhatsApp se coloca junto a ella.
- **Bandeja:** icono con `Shell_NotifyIcon`, sin cargar Windows Forms. Comparte menú con la pestaña.
- **Configuración:** borde, monitor, intervalo e inicio con Windows; se aplica al momento.
- **Inicio con Windows:** valor en `HKCU\...\CurrentVersion\Run`, desactivado por defecto. El registro
  es la única fuente del estado.
- **Instalación:** `scripts/install.ps1` y `scripts/uninstall.ps1`, para el usuario actual. Usan
  `WhatsTab.exe --exit` para cerrar la copia en marcha dejando WhatsApp a la vista.

## Errores encontrados y corregidos

- WhatsTab se cerraba al arrancar por una función de iconos no disponible sin declararla en el manifiesto.
- Un clic podía tomarse por arrastre: se usaba la posición actual del ratón y no la del momento de pulsar.
- WhatsTab se cerraba al abrir la configuración.
- La memoria privada llegó a 79–82 MB. Con dibujo por software queda en 31 MB (medida a los 16 s).

## Validación

| Criterio | Resultado | Evidencia |
| --- | --- | --- |
| AC-01 Arrastre y posición guardada | passed | TS-01, TS-02 |
| AC-02 WhatsApp en 4 bordes y 2 monitores | passed | TS-01, TS-02 |
| AC-03 Desconectar y reconectar monitor | passed | TS-05, prueba del usuario |
| AC-04 Escalas 100 %, 150 % y mixtas | passed | TS-05, prueba del usuario |
| AC-05 Bandeja | passed | TS-05, prueba del usuario |
| AC-06 Configuración | passed | TS-01, TS-03 |
| AC-07 Instalación e inicio con Windows | passed | TS-05, prueba del usuario |
| AC-08 Compilación, pruebas, README y memoria | passed | TS-01, TS-04 |

## Riesgos y limitaciones

- Los identificadores de monitor pueden cambiar al reconectar; en ese caso se usa el principal sin
  borrar la preferencia.
- La memoria no se ha observado durante horas con el dibujo por software.

**Aceptación del usuario:** aceptada el 20-12-2026 («Las pruebas han ido bien»).

**Cierre:** temporales borrados; sin Work Item; commit 04a18d1.
