# Informe de tarea — WHATSTAB-FASE-4

**Estado:** cancelada por el usuario («no son necesarias»). Sin código escrito.

## Enfoque propuesto

- **Solo mover:** la animación desplaza la ventana de WhatsApp con `SetWindowPos`, sin cambiar su
  tamaño. Redimensionar obligaría a WhatsApp a recomponer su contenido en cada paso. Cambiar su
  transparencia o su región modificaría el estilo de su ventana, y eso se descarta.
- **Recorrido:** WhatsApp parte desplazado hacia el borde de la pestaña y llega a su sitio. Al
  ocultar, hace el camino inverso y después salta fuera de la pantalla, como ahora.
- **Duración y curva:** unos 200 ms con desaceleración al final, a 60 pasos por segundo como máximo.
  El cálculo es una función pura con pruebas unitarias.
- **Escala:** el recorrido se limita para que la mayor parte de WhatsApp quede siempre en el monitor
  de destino. Así Windows no le cambia la escala a mitad de camino.
- **Interrupciones:** cualquier orden nueva cancela la animación en curso. Un clic durante el
  deslizamiento lo invierte desde donde esté. Al salir de WhatsTab, WhatsApp queda en su sitio final.
- **Opción:** casilla «Animar WhatsApp» en Configuración, activada por defecto. No se anima si
  Windows tiene desactivados los efectos de animación.

## Riesgos

- WhatsApp es una ventana WebView2 y puede no repintarse a tiempo al moverse deprisa: se verían
  tirones o zonas en blanco. Por eso la primera etapa lo mide; si no es fluido, se propone acortar el
  recorrido o no seguir.
- Con la pestaña en el borde que linda con el otro monitor, parte de WhatsApp asomará un instante
  en ese monitor durante el deslizamiento.
- Las pruebas en pantalla mueven el ratón y las ventanas: aviso antes de cada una.

## Etapas y criterios

ST-01 a ST-04: sin empezar. AC-01 a AC-07: `not_run`.

**Aceptación del usuario:** no revisada.

## Cambio pedido al cancelar

WhatsApp ya no se oculta al perder el foco; solo al pulsar la pestaña. Si está tapado por otra
ventana, el clic lo trae delante. Queda fuera de las etapas de este contrato.

- `dotnet build`: 0 advertencias; 48 pruebas unitarias superadas (no cubren este comportamiento).
- En pantalla, con clics reales (2026-12-23, un monitor): 9 de 9 comprobaciones de visibilidad y
  foco correctas. Cubren pérdida de foco, clic con y sin foco, y WhatsApp tapado del todo o a medias.
- No probado: clic con un diálogo de WhatsApp abierto, y segundo monitor.
