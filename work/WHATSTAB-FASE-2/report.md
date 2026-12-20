# Informe de tarea — WHATSTAB-FASE-2

**Estado:** done. **Fase:** closed.

## Punto de partida (19-12-2026)

- WhatsApp se puede abrir por su identificador: `5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App`.
- Dos monitores, ambos al 125 %. Solo se podrán probar otras escalas si el usuario las cambia.
- UIA se actualiza fuera de pantalla, comprobado durante menos de dos minutos (`PROBE.md`).

## Riesgos

- **Cierre forzado de WhatsTab:** la ventana queda fuera hasta abrir WhatsTab de nuevo. El README
  explicará la recuperación manual.
- **Apagar el equipo:** la Fase 1 no registra «Fin» al apagar Windows, así que no se puede contar con
  el cierre normal. ST-01 debe cubrir también el fin de sesión.
- **Cerrar WhatsApp estando oculto:** podría recordar esa posición y abrirse fuera de pantalla
  aunque WhatsTab no esté. Por comprobar en ST-01; si ocurre, se avisará antes de seguir.
- **Congelación tras mucho tiempo oculto:** por comprobar en ST-04.
- **Foco:** Windows puede rechazar el cambio de foco a otra aplicación.

## Etapas y criterios

ST-01 a ST-04: `completed`. AC-01 a AC-08: `passed`, AC-04 con excepción: WhatsApp estuvo oculto
27 minutos y el contador cambió a los 15, no después de 30.

## Cambios

- `WhatsTab/Panel`: posición, estado guardado, seguimiento del foco y control de la ventana.
- Clic en la pestaña, recuperación al arrancar, al salir y al apagar Windows, y `README.md`.

## Pruebas

| ID | Comprobación | Resultado |
| --- | --- | --- |
| T-01 | Compilación y 36 pruebas unitarias | passed |
| T-02 | Mostrar y ocultar en todos los estados de la ventana | passed |
| T-03 | Cierre forzado y salida normal | passed |
| T-04 | Tamaño recordado | passed |
| T-05 | Cambio de foco | passed |
| T-06 | Contador con WhatsApp oculto | passed, con excepción AP-02 |
| T-07 | Pruebas del usuario | passed |

Sin probar: escalas reales distintas del 125 %, cambio de monitores en marcha, apagado de Windows
con WhatsApp oculto y más de 30 minutos oculto.

## Hallazgos

- Al cerrar la ventana de WhatsApp, el proceso puede seguir en la bandeja. Si WhatsTab muere a la
  fuerza con WhatsApp oculto, este se reabre fuera de pantalla hasta que WhatsTab lo recupera.
- Si termina todo el proceso de WhatsApp estando oculto, se reabre a la vista (T-07).
- Windows no siempre avisa de los cambios de foco entre otras aplicaciones: la ventana a la que se
  devuelve el foco se toma al pulsar la pestaña.
- Durante las pruebas, varios clics automáticos cayeron fuera de la ventana de prueba, al menos uno
  sobre la parte superior de WhatsApp. El guion se corrigió para comprobar antes el destino.

## Decisiones

- AP-01: el usuario aprueba el alcance y el plan.
- AP-02: el usuario acepta AC-04 con 15 minutos de evidencia.

## Cierre

CL-TEMP y CL-GENERATED: `done`. CL-WORKITEM: `not_applicable`. CL-COMMIT: `done` (23060e4, AP-03).

**Aceptación del usuario:** aceptada el 19-12-2026, al pedir el plan de la Fase 3.
