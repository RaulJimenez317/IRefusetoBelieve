# Partida completa online — autoridad y validación

## Alcance

Photon Fusion 2.0.13, Host Mode, dos participantes. `Jugar` abre crear/unirse a sala; `Modo entrenamiento` conserva el flujo offline. No se incorpora predicción, paquetes, cambios de reglas ni una segunda lógica de serie.

## Autoridades

- `OnlineSessionController` conserva un Runner y la misma instancia de `OnlinePreparationState.Series` entre rondas y escenas.
- `OnlineActor` transmite entradas continuas con Fusion y ejecuta los motores Rigidbody y el combate existentes únicamente en el Host. Cada participante conserva su cámara, cursor y opciones.
- `OnlineRound` enlaza `MansionPuzzleWorld`, `LocalCombatState` y `SeriesState`. Replica datos estructurados mediante propiedades Networked/NetworkArray. No envía JSON ni RPC de movimiento por fotograma.
- El Client recibe modelos de lectura para la presentación. No genera códigos, distribuciones, heridas, días ni resultados por su cuenta.
- Las órdenes discretas de acertijos viajan por RPC fiable al Host. Se comprueban identidad del emisor, rol, época de preparación, fase, límites de frecuencia y las comprobaciones físicas originales de alcance/visibilidad. El Client solicita acciones; no comunica resultados definitivos.

## Mundo e inventario

Se reutilizan los 52 puntos y los 11 mecanismos de la escena guardada. El Host valida soporte, espacio y conectividad antes de inicializar una única distribución. Se replican los siete objetos únicos (cinco sueltos y dos recompensas), su activación, posición y rotación.

El inventario conserva tres espacios. Los intercambios utilizan la transacción y validación de suelo originales: el objeto anterior solo se suelta si la operación es segura. Inventario, objetos soltados, códigos y mecanismos permanecen entre días. Las llaves 1 y 2 se consumen en las dos cajas; la llave 3 se conserva. La energía es compartida, pero los códigos, tablas y puertas son independientes para cada ruta.

## Días, HUD y resultados

`LocalCombatState` sigue siendo el único contador de días y propietario del plazo de presentación de muerte/tarjeta. El Host utiliza `RoundDaySpawns`, revalida las llegadas y publica un teletransporte de ambos actores. No existe Día 4.

Se reutiliza `MansionRoundUI` mediante una fachada de lectura de `LocalSeriesSession` (su Update permanece desactivado online). El HUD provisional online deja de crearse. Inventario, curación, objetivos, portales, habilidades, menú sin pausa y resultados consultan los datos reales. Se ocultan los controles de alternar jugador y ver el resultado del oponente en modo online.

La victoria se registra una sola vez mediante `SeriesState.CompleteRound`. Ambos participantes deben confirmar para continuar. La segunda ronda intercambia roles; la decisiva utiliza el sorteo único de la preparación existente. Al cambiar de ronda se eliminan los objetos de red de la ronda anterior, se carga coordinadamente la ceremonia y posteriormente una mansión nueva. La serie mantiene su instancia y sus resultados; la nueva serie los reinicia mediante sus métodos originales.

## Pruebas reproducibles

`OnlineFullGameProbe` solo se activa explícitamente en Editor/Development Build:

- `--fullGameProbe=host|client --probeFolder=<ruta absoluta dentro del proyecto>`.
- `--survivorSeat=1|2` fija el sorteo exclusivamente en la prueba.
- `--netDelayMs=50|100|150`, `--netJitterMs=25`, `--netLoss=0.02` usan el simulador instalado. Para la condición combinada se aplican en ambos procesos; el SDK divide sus valores por Runner.
- Dos procesos reales se conectan a Photon. Los archivos coordinan únicamente fixtures de prueba y barreras; las órdenes de acertijos atraviesan Fusion y sus comprobaciones originales.
- Los fixtures reposicionan actores para probar interacciones, no equivalen a recorrer manualmente toda la mansión.
- `OnlineBlockTwoProbe` continúa comprobando movimiento, combate y habilidades con el nuevo mundo de acertijos activo.

## Límites

Sin migración del Host ni reconexión. Una desconexión cierra la sesión sin adjudicar una victoria artificial. El Host es de confianza; no hay protección antitrampas de un servidor dedicado. Movimiento autoritativo sin predicción: el Client percibe el tiempo de ida y vuelta más interpolación/procesamiento. Una prueba en un equipo con dos procesos no sustituye una prueba en dos ordenadores y conexiones diferentes. Los FPS y el RTT deben medirse por separado.

## Evidencia de esta ejecución

Compilación Windows Development de Unity: **Succeeded, 0 errores, 0 advertencias**. Ningún paquete instalado, ninguna escena/FBX/prefab de personaje original modificado, sin commits.

Las siguientes cifras son comprobaciones por proceso (incluyen barreras de coordinación del harness), no casos NUnit ni partidas humanas:

| Ejecución | Host | Client | Fallos finales |
|---|---:|---:|---:|
| Baseline6 | 355 | 332 | 0 |
| Delay150Seat2 | 357 | 330 | 0 |
| FinalSeries150Seat1 | 359 | 336 | 0 |
| CombatDuelistaClient | 85 | 81 | 0 |
| CombatYoungBoyHost50 | 81 | 76 | 0 |
| CombatPoliceClientRendered100Final | 85 | 82 | 0 |
| Latency50 | 28 | 30 | 0 |
| Latency100 | 28 | 30 | 0 |
| Latency150 | 28 | 30 | 0 |

Las tres ejecuciones de serie completan ambas rutas de escape en rondas distintas, dos días de persistencia, curación interrumpida/completada, rechazo de intercambios inseguros, intercambio de roles, decisiva, tres capturas sin Día 4, confirmación bilateral y nueva serie. Los perfiles iniciales 1/2 del harness invierten quién comienza como superviviente. FinalSeries150Seat1 incluye en la compilación final los avisos de curación y rechazo de códigos que llegan al HUD propietario. Todas esas ejecuciones finales registraron cero excepciones de runtime.

Regresión local en Unity: MansionEscapeChecks **184**, MansionRoundChecks **340**, SurvivorAbilityChecks **47**, MonsterChecks **80**, SurvivorHitChecks **48**, LocalSeriesChecks **80**; sin fallos. Las 340 verificaciones de HUD incluyen medidas de texto y viewport a 1280×720, 1920×1080, 2560×1440 y 3440×1440, sin exportar una carpeta masiva de imágenes. Preparación pura: **45**. Acceso de Modo entrenamiento en ejecutable independiente: **8**, misma serie local y 52 soportes, sin Runner.

Comprobación visual efectivamente realizada: menú del ejecutable, clic real en Jugar, apertura de Crear/Unirse y retorno al menú; inspección de las dos capturas renderizadas del HUD a 1280×720. No se afirma una partida humana completa, ni revisión visual humana de todas las resoluciones. Capturas finales:

- `Logs/OnlineFullGame/CombatPoliceClientRendered100Final/host-mansion.png`
- `Logs/OnlineFullGame/CombatPoliceClientRendered100Final/client-mansion.png`

### Mediciones separadas de movimiento

Dos procesos headless, 74–75 muestras por peer, ventana automatizada de movimiento; valores medianos y p95 del diagnóstico SDK. La etiqueta del perfil es la configuración del simulador en **ambos** Runners, no el RTT observado. La pérdida del perfil 150 es configurada, no una medición de pérdidas reales.

| Perfil | RTT Client mediano | Eco de entrada mediano | Eco p95 | Frame mediano |
|---|---:|---:|---:|---:|
| 50 ms | 83.9 ms | 134.1 ms | 198.9 ms | 16.7 ms |
| 100 ms | 149.4 ms | 200.2 ms | 233.2 ms | 16.7 ms |
| 150 ms + jitter 25 ms + pérdida configurada 2 % | 199.7 ms | 267.4 ms | 318.1 ms | 16.7 ms |

En el caso gráfico de dos ventanas simultáneas a 720p y perfil 100, el Client midió aproximadamente 25,6 ms/frame (39 FPS) y RTT mediano 148,3 ms. Es carga de renderizado de dos juegos en el mismo equipo; no equivale a atribuir los FPS al ping. En las mediciones headless se mantuvieron aproximadamente 60 FPS y tráfico SDK del orden de 3–5 KB/s por sentido durante el movimiento. No es un benchmark de GPU de un solo ejecutable ni una garantía de FPS en otros equipos.

El eco de entrada confirma el límite de movimiento autoritativo sin predicción: a RTT alto aumenta la espera visible del Client. Se conserva la autoridad solicitada y se deja la decisión de predicción/reconciliación para una evaluación competitiva posterior; no se afirma que el juego sea inmune al lag.

### Problemas detectados y resueltos durante el trabajo

- HUD consultando un actor ya destruido entre despawn y cambio de escena: se oculta durante ese intervalo, sin recurrir al actor de entrenamiento inactivo.
- Grafo construido desde una altura derivada de un spawn aleatorio: se reutiliza la conectividad canónica de las llegadas y se mantienen los 52+11 controles.
- Cancelación interna de curación confundida con una orden del jugador Host: las cancelaciones autoritativas no atraviesan la identidad del Host.
- Modal del superviviente visible también para el monstruo y control de abandono sobre el marcador: se separa la presentación por propietario y fase.
- Respuestas asíncronas sin feedback de código/curación en el Client: respuesta fiable al propietario y texto de curación publicado desde su plazo real.
- Prioridad de inventario durante apuntado: el Host conserva la exclusión original de SurvivorInteractor.
- El harness se corrigió para esperar ambos observadores antes de enviar el código siguiente, esperar el render del teletransporte y colocar fixtures de combate sobre el destino de jardín validado. Esas correcciones no alteran muebles, alcance ni reglas del juego.

Los intentos intermedios fallidos permanecen en Baseline1–5 para diagnóstico y no se suman como ejecuciones aprobadas. Los avisos Photon de cierre al abandonar el Host son esperados; no se ocultan como si fueran reconexión. Durante los renders de pruebas del Editor apareció un aviso D3D12 de crecimiento del upload buffer; la compilación final terminó sin advertencias. Las pruebas gráficas del ejecutable usaron D3D11, sin cambiar la configuración de renderizado del proyecto.

## Cómo probar en dos equipos físicos

1. Construir con `Tools/Online/5 Build Network Combat Player` y copiar **toda** la carpeta `Logs/OnlineBlock2/Player` a ambos equipos. Ambos deben usar la misma compilación; el protocolo de sala es `IRTB-FULL-3`, incompatible deliberadamente con la entrega anterior.
2. Ejecutar `IRTBOnline.exe` sin argumentos de probe ni simulación. Jugar → nombre/región → Crear sala en un equipo; Jugar → misma región/código → Unirse en el otro.
3. Confirmar la ceremonia y el rol correspondiente en cada pantalla. Elegir superviviente, confirmar ambos y esperar la carga coordinada.
4. Recorrer y combatir manualmente, probar E, rueda, tres espacios/reemplazo, curación, trampas, portales, parry, evasión y pistola. Escape abre opciones/salida sin detener al oponente.
5. Completar cajas, generador, nota y ambas rutas. Introducir el código en cada teclado por separado. Completar una ronda, confirmar en ambos equipos y verificar el intercambio y la nueva selección.
6. Probar captura durante tres días, persistencia del inventario/objetos, decisiva, resultado final y nueva serie. Repetir con Host en el otro rol y escuchar posición/volumen con auriculares.
7. Para abandonar: Escape durante juego, o Abandonar sala durante preparación/resultados. Sin migración/reconexión: si sale un participante, la sesión termina sin adjudicar una victoria automática.

Pendiente: dos equipos/redes reales, recorrido humano sin fixtures, escucha competitiva y prueba prolongada con perfilador. Esta validación no equivale a una certificación de producción. No se añadieron servidor dedicado ni mecanismos antitrampas adicionales.

## Archivos de esta entrega

### Creados

- `Assets/Scripts/Networking/OnlineRound.cs` y `.meta`
- `Assets/Scripts/Networking/OnlineFullGameProbe.cs` y `.meta`
- `Assets/Prefabs/Networking/OnlineRound.prefab` y `.meta`
- `Docs/Networking/FusionFullGame.md`

### Modificados

- `Assets/Editor/OnlineBlockTwoSetup.cs`
- `Assets/Resources/OnlineActorCatalog.asset`
- `Assets/Scripts/Core/Exploration/MansionPuzzleState.cs`
- `Assets/Scripts/Core/Series/SeriesState.cs`
- `Assets/Scripts/Networking/OnlineActor.cs`
- `Assets/Scripts/Networking/OnlineActorCatalog.cs`
- `Assets/Scripts/Networking/OnlineBlockOneProbe.cs`
- `Assets/Scripts/Networking/OnlineBlockTwoProbe.cs`
- `Assets/Scripts/Networking/OnlineDiagnostics.cs`
- `Assets/Scripts/Networking/OnlineLobbyView.cs`
- `Assets/Scripts/Networking/OnlinePlayerInput.cs`
- `Assets/Scripts/Networking/OnlinePreparationFlow.cs`
- `Assets/Scripts/Networking/OnlinePreparationMessage.cs`
- `Assets/Scripts/Networking/OnlinePreparationState.cs`
- `Assets/Scripts/Networking/OnlineSessionController.cs`
- `Assets/Scripts/Networking/OnlineWorld.cs`
- `Assets/Scripts/Presentation/Audio/GameAudio.cs`
- `Assets/Scripts/Presentation/InGameMenu.cs`
- `Assets/Scripts/Presentation/MainMenu.cs`
- `Assets/Scripts/Presentation/MansionRoundUI.cs`
- `Assets/Scripts/Presentation/TrapEscapeHUD.cs`
- `Assets/Scripts/Prototype/LocalCombat.cs`
- `Assets/Scripts/Prototype/LocalCombatState.cs`
- `Assets/Scripts/Prototype/LocalSeriesSession.cs`
- `Assets/Scripts/Prototype/MansionPuzzleWorld.cs`
- `Assets/Scripts/Prototype/MonsterAbilities.cs`
- `Assets/Scripts/Prototype/RoundDaySpawns.cs`
- `Docs/ROADMAP.md`
- `Docs/TECHNICAL_DESIGN.md`

Las escenas, sus distribuciones, FBX, rigs, modelos, materiales, prefabs originales de personajes y paquetes permanecen intactos. Los informes/CSV/capturas y el JSON de resumen se guardan dentro de Logs/OnlineFullGame (evidencia local, ignorada por Git). Los cambios automáticos de preloadedAssets producidos por BuildPipeline se devuelven al valor original tras finalizar las construcciones.
