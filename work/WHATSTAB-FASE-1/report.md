# Informe de tarea — WHATSTAB-FASE-1

**Estado:** done. **Fase:** closed. **Fecha:** 19-12-2026.

## Objetivo y resultado

Pestaña en el borde derecho del monitor principal con el número de chats sin leer y el estado de
WhatsApp. Funciona con WhatsApp real.

## Cambios

- `WhatsTab`: lectura por UIA (`Unread/`), monitor cada 3 s, pestaña, configuración JSON y log.
- `WhatsTab.Tests`: 26 pruebas xUnit. Son paquetes solo de desarrollo.
- `CLAUDE.md`: ajustado a los hallazgos de la Fase 0.

## Etapas y criterios

ST-01 a ST-03: `completed`. AC-01 a AC-06: `passed`.

## Pruebas

| ID | Comprobación | Resultado |
| --- | --- | --- |
| T-01 | Compilación | passed, sin advertencias |
| T-02 | Pruebas unitarias | passed, 26 |
| T-03 | Posición y estilos de la ventana | passed, monitor al 125 % |
| T-04 | Contador frente al probe | passed |
| T-05 | Consumo en reposo | passed |
| T-06 | Mensaje, minimizar, restaurar, cerrar y abrir | passed, confirmado por el usuario |
| T-07 | 20000 lecturas seguidas | passed, sin crecimiento sostenido |

## Consumo (Debug)

- CPU: menos de 0,2 % de un núcleo.
- Memoria privada: 45 MB al arrancar, 65 MB a los 24 minutos. Conjunto de trabajo total al
  arrancar, con memoria compartida: 126 MB.

## Decisiones

- Sondeo cada 3 s en vez de eventos UIA: cada lectura tarda alrededor de 1 ms.
- AP-01: el usuario aprueba el plan, AC-05, AC-06 y el proyecto de pruebas.

## Riesgos y pendientes

- La memoria de la aplicación completa no se ha observado durante horas; el margen hasta 80 MB es
  de unos 15 MB.
- Retraso sin cronometrar; el usuario confirma que es correcto.
- Sin probar: escalas distintas del 125 %, cambio de monitor en marcha, chats silenciados y `99+`.
- Los selectores solo contemplan WhatsApp en español e inglés; el inglés no se ha probado.
- `README.md` sigue pendiente.

## Cierre

CL-TEMP y CL-GENERATED: `done`. CL-WORKITEM: `not_applicable`. CL-COMMIT: `done` (96b6d24, AP-02).

**Aceptación del usuario:** aceptada el 19-12-2026, al pedir el plan de la Fase 2.
