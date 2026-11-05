# Revisión del inicio local — 04/11/2026

## Recorrido

MainMenuScene → RoleAssignmentScene → MonsterBriefingScene → cambio de jugador → SurvivorSelectionScene → cuenta regresiva de 3 segundos → MansionEscapeScene.

1. Abre MainMenuScene y entra en Play Mode. Pulsa Jugar.
2. Espera a que termine la ceremonia y pulsa Continuar. Los nombres no cambian de lado.
3. El jugador que recibió Monstruo pulsa Estoy listo. También puede cancelar y volver al menú.
4. La pantalla de cambio de jugador identifica a quién entregar los controles. Pulsa Continuar.
5. El superviviente debe pulsar una de las tres tarjetas. La previsualización inicial no equivale a una elección confirmada. Pulsa Confirmar selección.
6. Ambos quedan identificados como listos locales. Tras la cuenta regresiva se inicializa la mansión utilizando los roles ya sorteados y el personaje elegido.
7. Durante la partida siguen vigentes los controles compartidos y la alternancia de jugador existentes. No hay dos dispositivos conectados.
8. Tras el resultado, Continuar presenta el intercambio para la segunda ronda. La decisiva vuelve a sortear según SeriesState. Nueva serie reinicia resultados y confirmaciones.

Abrir las pantallas de presentación aisladamente mantiene sus demostraciones. Abrir MansionEscapeScene directamente mantiene la preparación local anterior. Las cinco escenas originales no se han guardado ni reconstruido en esta tarea.

## Arquitectura

- LocalStartFlow: coordinador persistente de navegación, nombres por identidad, perfiles, disponibilidad local y cuenta regresiva. Conserva la misma instancia de SeriesState y el historial de generación anterior.
- SeriesState: sin modificaciones; única autoridad de reglas, roles, intercambio y ganador.
- LocalSeriesSession: adopta el estado compartido cuando procede. Mantiene la inicialización de ronda, selección de visual y validaciones existentes.
- Vistas: callbacks de preparación local; conservan recursos y distribución. El coordinador crea únicamente la transición modal y la cuenta regresiva en ejecución.
- SeriesHUD: solicita continuar al coordinador en el flujo conectado y muestra los nombres persistentes; mantiene el comportamiento anterior al abrir pruebas independientes.

## Verificación real

| Suite | Aprobadas | Alcance |
| --- | ---: | --- |
| LocalStartFlowChecks | 96 | Escenas reales, botones mediante API, tres perfiles, misma referencia de estado, bloqueo de confirmaciones, intercambio, decisiva, nueva serie y escalado de UI |
| LocalSeriesChecks | 80 | Reglas, controles virtuales y ciclo existente de rondas |
| MansionEscapeChecks | 180 | Objetos, acertijos, ambas salidas, independencia de teclados y reinicios existentes |

No se ejecutó una partida humana completa ni se probó red. Los resultados de ronda del nuevo test de UI se simulan mediante SeriesState.CompleteRound; no representan escapes manuales. Las suites existentes ejercitan las interacciones por separado.

Un intento de regresión fue interrumpido por una recompilación durante Play Mode y produjo referencias nulas en estados de combate no serializados. Se detuvo esa ejecución y se repitieron las suites tras estabilizar la compilación, sin nuevas excepciones de ese tipo. Los registros se conservaron; no se modificó combate para ocultar ese intento inválido. No se garantiza conservar el estado de una partida durante la recompilación de scripts en Play Mode.

Informes: Previews/LocalStartFlowChecks.txt, ../../Logs/LocalSeriesChecks.txt y ../../Logs/MansionEscapeChecks.txt.

## Capturas

Cada pantalla siguiente dispone de exportaciones a 1280×720, 1920×1080, 2560×1440 y 3440×1440, con el patrón `Previews/Flow-{pantalla}-{ancho}x{alto}.png`.

- [Menú](Previews/Flow-MainMenu-1920x1080.png)
- [Ceremonia](Previews/Flow-Ceremony-1920x1080.png)
- [Monstruo](Previews/Flow-Monster-1920x1080.png)
- [Cambio de jugador](Previews/Flow-Handoff-1920x1080.png)
- [Selección](Previews/Flow-Survivor-1920x1080.png)
- [Cuenta regresiva](Previews/Flow-Countdown-1920x1080.png)
- [Mansión en ejecución: resolución real de Game View](Previews/Flow-Mansion-GameView.png)

## Archivos de código y configuración

Nuevos: Assets/Scripts/Presentation/LocalStartFlow.cs; Assets/Editor/LocalStartFlowChecks.cs; sus metadatos de Unity.

Modificados: Assets/Scripts/Presentation/MainMenu.cs, RoleAssignmentView.cs, MonsterBriefingView.cs, SurvivorSelectionView.cs, SeriesHUD.cs; Assets/Scripts/Prototype/LocalSeriesSession.cs; ProjectSettings/EditorBuildSettings.asset; Docs/TECHNICAL_DESIGN.md y Docs/ROADMAP.md.

Se añadieron las tres pantallas de preparación a Build Settings conservando las entradas anteriores. No se cambiaron FBX, prefabs, paquetes ni escenas. La revisión humana de distribución, navegación con teclado, tiempos y cambio de jugador sigue pendiente antes de considerar aprobado el flujo.
