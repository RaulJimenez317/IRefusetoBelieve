# Cementerio: integración de partida — 14/11/2026

## Elección de mapa

Jugar abre la preparación online existente. Al pulsar Crear sala, el Host abre la selección de Mansión, Cementerio o Aleatorio; la sala se crea únicamente al elegir la tarjeta. Las dos primeras tarjetas usan fotografías reales de las escenas; Aleatorio usa un signo «?». El Client se une mediante código y recibe la decisión del Host, sin otro sorteo. La resolución se conserva mientras la sala permanece abierta, incluidas sus rondas, días y nuevas series. Para cambiar de mapa se crea otra sala.

`GameMaps` solo describe mapas y nombres de zonas. `OnlineSessionController` conserva y publica la elección/resolución en el snapshot fiable de preparación; carga el mapa mediante `NetworkRunner.LoadScene`. El token/protocolo de preparación cambia para impedir mezclar esta build con versiones anteriores. `SeriesState` sigue siendo la única lógica de roles/resultados. El modo entrenamiento del menú conserva la mansión como escenario predeterminado.

## Autoría del cementerio

La escena guardada conserva sus 3.930 bloques serializados originales y todas sus posiciones, rotaciones y escalas. Se añade `07 Cemetery game - shared series and puzzles`. El antiguo recorrido independiente queda conservado e inactivo. Las hojas originales de las puertas también se conservan inactivas y sus copias funcionales pertenecen a la plantilla de ronda para poder reiniciarse sin reconstruir la geometría del mapa.

La plantilla incluye copias de los actores, cámara, visuales de objetos, cajas fuertes con bisagras/recompensas y generador actuales; utiliza `LocalSeriesSession`, `MansionPuzzleWorld`, `RoundDaySpawns`, `MansionRoundUI` y el adaptador `OnlineWorld` existentes. Los prefabs online y los tres perfiles siguen siendo los compartidos.

- 26 soportes físicos: dos mesas de ofrendas por cada uno de los 13 sectores. Sus aproximaciones se validan sobre las colisiones finales, no sobre la escena previa a añadir muebles. Se ajustó únicamente una aproximación nueva de la cripta central al comprobar el conjunto definitivo.
- Cinco objetos sueltos únicos: llave 1, martillo, fusible, nota y curación. Se conservan máscaras por punto, inventario de tres espacios, intercambio atómico y persistencia entre días. Las llaves 2 y 3 siguen siendo recompensas de las cajas.
- Once mecanismos: dos cajas fuertes, un generador y dos conjuntos independientes de tablas, teclado, puerta y umbral de escape.
- Primera caja en el archivo del guardián, segunda en la zona oriental de la cripta; generador en el sector este. Se reutilizan los modelos y presentaciones de la mansión.
- Las dos puertas opuestas conservan suelo exterior y sus paredes existentes. La ampliación manual del recinto sur hace que su pared final esté más lejos que la antecámara original; la prueba usa los límites reales de ese mapa.
- Seis comienzos diarios dedicados en los dos claustros superiores. El monstruo vuelve a su comienzo validado.
- Cuatro destinos físicos de portal: atrio, claustros, jardín y cripta, mediante las cuatro entradas del sistema actual. No se crean otras habilidades.

La energía sigue siendo compartida; código aceptado, tablas y desbloqueo pertenecen a cada salida. Llaves 1/2 consumidas, llave 3 reutilizable, días, combate, habilidades, recargas y reglas de serie no se duplican.

## Herramientas y validación

`Assets/Editor/CemeteryGameSetup.cs` añade la plantilla una sola vez, rechaza reconstruirla si ya existe y permite validar sus anclas y generar las dos fotografías. No ejecutar de nuevo la autoría inicial para cambiar decoración. Los cambios futuros se hacen sobre la escena actual y se vuelven a validar.

Evidencia inicial: `Logs/TwoMaps/Anchors.txt` registra 1.489 comprobaciones Edit Mode aprobadas: soporte/espacio, aproximaciones, once mecanismos, apariciones diarias, portales, cápsula real del monstruo en los trece sectores, referencias y 1.000 distribuciones aleatorias. Participan los 26 puntos.

`Logs/TwoMaps/CemeteryLocalChecks.txt` registra 350 comprobaciones Play Mode aprobadas del ciclo local completo: recogida/intercambio, persistencia durante tres días, cajas y recompensas, fusible, códigos separados, ambas puertas, escape, resultados, reinicio y HUD en cuatro resoluciones. Son pruebas automatizadas con fixtures de posición, no una persecución ni una partida humana completa.

Build Windows final: `Logs/OnlineBlock2/Player/IRTBOnline.exe`, informe `Logs/OnlineBlock2/Build.txt`: cero errores y cero advertencias. Enviar la carpeta completa, no solo el EXE. El primer empaquetado del cementerio compiló shaders nuevos; ese tiempo de construcción no representa latencia en una partida.

Pruebas con dos ejecutables independientes, transporte real Photon y 100 ms de latencia simulada. Los conteos incluyen los controles de cierre posteriores al resumen interno de cada probe:

| Caso | Host | Client | Fallos | Evidencia en Logs/TwoMaps |
|---|---:|---:|---:|---|
| Serie del cementerio, build corregida | 377 | 350 | 0 | CemeterySeries-20261114-154415 |
| Regresión de serie de mansión | 375 | 352 | 0 | MansionSeries-20261114-153508 |
| Aleatorio, resuelto en Cementerio | 377 | 350 | 0 | RandomSeries-20261114-153719 |
| Combate / Parry en cementerio | 107 | 88 | 0 | CemeteryParry-20261114-154622 |
| Combate / Evasión en cementerio | 101 | 85 | 0 | CemeteryDodge-20261114-154729 |
| Combate / Pistola en cementerio | 89 | 84 | 0 | CemeteryPistol-20261114-154824 |

Los probes de serie cubren los tres perfiles, ambas identidades como superviviente, dos salidas, consumo de llaves, energía compartida/códigos independientes, inventario y objetos persistentes, curación, días, captura, intercambio obligatorio, decisiva, reinicio y una sola instancia de Runner. El Client pasó deliberadamente una elección de mapa diferente al conectar; prevaleció la del Host. Los probes de combate comprueban movimiento, animaciones, impacto/fallo/obstáculo, defensas, disparo, trampas, portal, recargas, captura y cierre.

Regresión local de mansión: 350 aprobaciones en `Logs/MansionRoundChecks.txt`; reglas de preparación: 45 en `Logs/OnlineBlock1/Rules.txt`. La repetición local final del cementerio también terminó en 350 aprobaciones, sin fallos.

UI: 114 controles en `Logs/TwoMaps/LobbyLayouts.txt`, con render targets reales de 1280×720, 1920×1080, 2560×1440 y 3440×1440, sprites, selección de las tres tarjetas, ajuste de texto y botones dentro del viewport. Vistas: `Logs/TwoMaps/Lobby-WIDTHxHEIGHT.png`. Las ventanas de prueba de Windows limitaban las dimensiones al monitor; por eso la comprobación definitiva de resoluciones superiores se hizo con render targets, no se contabilizaron ventanas reducidas como ultrawide.

Se conserva la configuración de 64 ticks/envíos de Fusion y la física Rigidbody existente. El mapa se comunica en la preparación; no se añaden RPC por frame ni una simulación de puzzles paralela. En los probes de combate, las medianas de RTT del Client fueron aproximadamente 133 ms con el retraso simulado; los frames sin gráficos rondaron 16,7 ms. Estas cifras no son un benchmark gráfico ni una garantía para otras conexiones. Se conservan las limitaciones anteriores del movimiento autoritativo y la ausencia de migración/reconexión.

Siguen requiriendo revisión humana las persecuciones, legibilidad durante juego real, balance y rendimiento gráfico en dos ordenadores físicos. Las pruebas usan entradas sintéticas y fixtures que posicionan personajes; no equivalen a recorrer toda la cadena a pie.

### Fallos detectados y corregidos durante esta integración

- Una aproximación nueva de la cripta central quedó desconectada tras añadir el conjunto final de mesas: se ajustó solo ese marcador.
- Las aproximaciones genéricas de cajas no permitían ver sus recompensas: se conservaron las relaciones de posición que funcionan con las bisagras de las cajas de la mansión.
- El antiguo recorrido independiente estaba anidado dentro de la estructura: se dejó su grupo inactivo, conservándolo completo. La prueba de combate detectó inicialmente el actor adicional; la validación final comprueba que únicamente esté activo el par de la ronda compartida. Se repitieron serie y combate en la build corregida.
- Las fotos se importaron inicialmente como múltiples sprites sin recortes: se fijó la importación Single y se verificaron los sprites reales y sus capturas. Se separó también el título del sello del panel.

### Archivos de esta etapa

Creados: `Assets/Scripts/Networking/GameMaps.cs`, `OnlineMapLobbyProbe.cs`, `Assets/Editor/CemeteryGameSetup.cs`, `OnlineMapLobbyChecks.cs`, sus `.meta`, `Assets/Resources/Maps/` (dos PNG y sus metadatos), `Tools/Test-TwoMapOnline.ps1` y este documento.

Modificados: `Assets/Scenes/CemeteryScene.unity`, `ProjectSettings/EditorBuildSettings.asset`; `Assets/Scripts/Networking/OnlineSessionController.cs`, `OnlinePreparationMessage.cs`, `OnlineLobbyView.cs`, `OnlineFullGameProbe.cs`, `OnlineBlockTwoProbe.cs`; `Assets/Scripts/Presentation/MansionRoundUI.cs`; `Assets/Scripts/Prototype/MansionPuzzleWorld.cs` (mensaje contextual de escape); `Assets/Editor/CemeteryStructureChecks.cs`, `MansionRoundChecks.cs`; `Docs/TECHNICAL_DESIGN.md` y `Docs/ROADMAP.md`.

Las otras escenas, los prefabs compartidos y los FBX no se modificaron. La comparación con Git registra cero bloques originales eliminados, 1.043 transforms originales sin cambios de pose/escala y 437 bloques de collider originales intactos: `Logs/TwoMaps/Preservation.txt`. Las desactivaciones del recorrido anterior y las hojas originales son deliberadas; sus copias funcionales se reinician con la ronda. No guardar la plantilla de ronda activa.

## Cómo probar

1. Usar la misma carpeta completa de la nueva build en ambos equipos y la misma región Photon.
2. Host: Jugar, elegir mapa, Crear sala. Client: introducir código y Unirse.
3. Completar ceremonia y confirmaciones. Comprobar mapa y rol de cada uno; el Host puede ser cualquiera de los dos roles.
4. En cementerio buscar llave 1, abrir ambas cajas sucesivamente, recoger llave 3, martillo, fusible y nota, activar generador y resolver cada salida por separado.
5. Revisar también capturas, persistencia de objetos, apariciones superiores, portales, trampas, habilidades de los tres supervivientes y continuación a la segunda ronda.

La mansión, los recursos originales, las cuatro pantallas aprobadas y las reglas de juego se conservan. No se instalan dependencias ni se hacen commits.

## Revisión posterior de posiciones y controles

La revisión de Docs/Gameplay/MechanismRevision.md sustituye la colocación inicial de mecanismos y el formulario de creación: ahora se mide la geometría real de la puerta sur (su hijo visible está alrededor de Z=−71,82, aunque el pivote sigue en Z=−35), se agrupan los conjuntos de salida, se reutiliza el prefab Keypad URP y se coloca el generador junto a la pared con interacción frontal. No utilizar la antigua herramienta Finish Mechanism Presentation para restaurar coordenadas anteriores; queda protegida al detectar los teclados nuevos. La velocidad del monstruo vuelve a 4/6 m/s por petición posterior. El token de build es IRTB-MAPS-5.
