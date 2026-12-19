# Informe de tarea — WHATSTAB-FASE-0

**Estado:** done. **Fase:** closed. **Fecha:** 19-12-2026.

## Objetivo y resultado

Averiguar de dónde leer los chats sin leer de WhatsApp. Resultado: UI Automation los expone en la
insignia de «Chats»; el título de la ventana no. Detalle y límites en `PROBE.md`.

## Cambios

- Solución con `WhatsTab` (WPF vacío) y `WhatsTab.Probe` (`find`, `watch`, `dump`).
- `PROBE.md`, `.gitignore` y nombre del proceso corregido en `CLAUDE.md`.
- Único paquete NuGet: FlaUI.UIA3 5.0.0.

## Etapas y criterios

ST-01 a ST-04: `completed`. AC-01 a AC-07: `passed`.

## Pruebas

| ID | Comprobación | Resultado |
| --- | --- | --- |
| T-01 | Compilación | passed, sin advertencias |
| T-02 | `find` frente a una consulta independiente | passed |
| T-03 | `watch` durante 3 minutos | passed, sin cambios de título |
| T-04 | `dump` completo y con límite de profundidad | passed |
| T-05 | Comparación general | passed, cubierta por T-06 a T-08 |
| T-06 | Un chat, un mensaje | passed, insignia `1` |
| T-07 | Un chat, varios mensajes | passed, insignia `1` |
| T-08 | Ventana minimizada | passed como observación: UIA no se actualiza |
| T-09 | Ventana fuera de pantalla | passed, insignia de `2` a `3` |
| T-10 | Cambio de título simulado | passed |

## Decisiones

- AP-01: el usuario aprueba el plan, `git init` y la corrección en `CLAUDE.md`.
- AP-02: el usuario autoriza mover la ventana temporalmente. Se hizo con un script aparte, ya
  eliminado, y la ventana volvió a su posición.

## Riesgos y pendientes

- Los selectores dependen del idioma y de la versión de WhatsApp.
- Sin comprobar: lo indicado en «Sin comprobar» de `PROBE.md`.
- `CLAUDE.md` se ajustó a estos hallazgos al aprobar la Fase 1: `UiaSource` como fuente y no
  minimizar WhatsApp para ocultarlo.

## Cierre

CL-TEMP y CL-GENERATED: `done`. CL-WORKITEM: `not_applicable`. CL-COMMIT: `done` (7400b95, AP-03).

**Aceptación del usuario:** aceptada el 19-12-2026 («Apruebo ambas»).
