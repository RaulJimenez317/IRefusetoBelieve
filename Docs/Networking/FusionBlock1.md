# Fusion Host Mode · bloque 1

Alcance: salas y preparación online. No sincroniza personajes ni inicia una ronda jugable online.

## Arquitectura

- `OnlineSessionController`: un `NetworkRunner` persistente, Host/Client explícitos, salas privadas de dos plazas, región elegida en ambos equipos, código y cierre/cancelación. Cada conexión nueva crea un Runner nuevo; no reutiliza uno apagado.
- `OnlinePreparationState`: preparación autoritativa. Contiene una sola instancia de `SeriesState` en el Host. A/B son identidades estables durante la sesión; A corresponde al creador y B al invitado, independientemente del rol.
- `OnlinePreparationMessage` y `OnlinePreparationSnapshot`: protocolo fiable acotado de preparación mediante las API instaladas `SendReliableDataToServer/Player`. El Client recibe una vista de lectura, no ejecuta otra lógica de serie. No transporta movimiento ni combate.
- `OnlinePreparationFlow`: cada equipo presenta localmente ceremonia y su propia pantalla de rol. La confirmación de ceremonia de ambos es necesaria antes de mostrar las fichas. Se conserva la apariencia de las escenas aprobadas.
- `OnlineLobbyView`: uGUI/TMP, estados de conexión y de preparación, código, región, nombres y cancelación. Reutiliza referencias del tema aprobado, sin modificar sus PNG/SVG.

El remitente de Fusion determina la identidad: un mensaje no puede elegir otro asiento. Se validan protocolo, tamaño, fase, época, personaje y duplicados. Los mensajes antiguos de otra fase se rechazan. El Host también pasa por las mismas comprobaciones. Solo sortea `SeriesState.AssignRoles` al comenzar o preparar la decisiva; la segunda ronda utiliza el intercambio original.

`PrepareFollowingRound` es una entrada reservada al futuro adaptador autoritativo: no existe un comando remoto para inventar resultados o avanzar rondas. No se ha conectado el combate local al sistema online.

## Límite de la entrega

Una cuenta regresiva de tres segundos comienza solo al confirmar ambos jugadores. Su plazo pertenece al Host y la UI usa el reloj de simulación de Fusion. Termina en **Preparación completada**; `SeriesState` sigue en `PreparingRound`. No se carga MansionEscapeScene ni se crean actores locales como si ya fueran de red.

Desconectarse durante esta preparación cierra la sesión sin registrar victorias. No se implementa migración de Host ni reconexión a una partida en curso. Esta conducta no define todavía reglas competitivas de desconexión durante gameplay.

## Cómo probar

1. Abrir dos procesos del juego con la misma versión. En ambos: Multijugador.
2. Elegir la misma región (`sa` para la prueba inicial; otras disponibles en la pantalla).
3. En uno, escribir nombre y crear sala. En el otro, escribir nombre y código y unirse.
4. Confirmar la ceremonia en ambos equipos. Comprobar que A/B y nombres no cambian al asignar roles.
5. El monstruo confirma su ficha; el superviviente debe elegir expresamente un personaje antes de confirmar.
6. Confirmar solo uno: no debe avanzar. Confirmar el otro: cuenta regresiva y espera coordinada.
7. Abandonar, comprobar aviso en el otro equipo y crear otra sala. Probar código inexistente, tercero con sala llena y cancelación durante conexión.
8. Cerrar online y comprobar Jugar local: se conserva el recorrido secuencial original.

## Herramientas de verificación

- `Tools > Online > 1 Check Preparation Rules`: casos puros, incluidas las dos asignaciones del Host, los tres perfiles, confirmaciones inválidas y las reglas originales de segunda ronda y decisiva.
- `Tools > Online > 2 Build Two Process Test Player`: ejecutable Development bajo `Logs/OnlineBlock1/Player`; utiliza las escenas actuales de Build Settings, sin guardar escenas ni cambiar su lista.
- `OnlineBlockOneProbe`: solo Editor/Development y solo con argumento explícito `--onlineProbe=host|client|full|missing|cancel|local`, más `--probeFolder=RUTA_ABSOLUTA_DENTRO_DEL_PROYECTO`. Host/Client son procesos separados que intercambian datos a través de Photon; los archivos de prueba solo comunican el código inicial y las evidencias del arnés.

La prueba automatizada de dos procesos invoca botones y API; no sustituye una prueba humana desde dos equipos físicos o redes distintas. Estado final y resultados: consultar el informe de esta entrega y `Logs/OnlineBlock1`.


## Resultados obtenidos

- 45 comprobaciones de reglas puras aprobadas.
- Seis recorridos completos Host/Client en procesos independientes aprobados; se observaron ambas asignaciones del Host y se seleccionaron los tres perfiles en las ejecuciones.
- Sala inexistente (GameNotFound), sala llena (GameIsFull), cancelación, desconexión y recreación de Runner comprobados.
- Ocho comprobaciones de regresión local desde los botones originales hasta la mansión, incluido estado compartido y 52 soportes, aprobadas.
- Verification.json reúne los informes seleccionados: 306 comprobaciones aprobadas contando repeticiones, sin fallos en esos informes. No representa 306 casos únicos.
- El primer intento del arnés intentó acceder al botón antes del enlace de la vista; otro buscó una tarjeta con índice 0 aunque los objetos se nombran desde 1. Se corrigieron ambas esperas/búsquedas y se conservaron los informes preliminares. El primer intento de sala llena llegó después del cierre del Host y obtuvo GameNotFound; se repitió manteniendo la sala abierta y se verificó GameIsFull explícitamente.
- Las imágenes negras generadas en los procesos ocultos no acreditan validación visual; no deben usarse como capturas de presentación. Se inspeccionó el lobby en Play Mode visible y se añadió una cámara local de presentación para evitar el aviso del Editor por ausencia de cámara en esta nueva ruta.

Se conserva pendiente la prueba humana entre dos equipos y la revisión de resoluciones. El bloque no valida movimiento, daño, acertijos o inventario en red.


Construcción final Windows Development: Succeeded, 0 errores y 0 advertencias. Se repitió el recorrido con ese ejecutable en VerifiedBuild: Host 25 y Client 16 comprobaciones aprobadas. Se inspeccionaron manualmente en Play Mode visible la apertura de Multijugador, el lobby, Crear sala, los dos espacios (uno esperando) y Volver al menú. Unity quedó fuera de Play Mode. La advertencia de construcción preliminar por código del Editor pendiente de compilar desapareció tras recompilar y repetir el build.

OnlineBlockOneEditorBridge es una herramienta exclusiva de Editor para solicitar recompilación y consultar reglas/advertencias mediante comandos acotados dentro de Logs/OnlineBlock1. Los ajustes derivados que Unity regeneró al construir se devolvieron a su configuración anterior; se conservaron las modificaciones previas de instalación de Fusion. No se guardaron cambios en escenas o prefabs.
