# Fusion Host Mode · Bloque 2: personajes y combate

Continuación del trabajo existente, Unity 6000.5.6f1 / Fusion 2.0.13. Sin paquetes, predicción de física, cambios de reglas, commits ni modificaciones de escenas originales.

## Arquitectura

- `OnlineSessionController` mantiene un Runner por proceso y la autoridad de preparación existente. La misma `Authority.Series` inicia la ronda; `SeriesState` no cambia.
- `OnlinePreparationFlow` conduce a la carga de MansionEscapeScene mediante `Runner.LoadScene` y `NetworkSceneManagerDefault`. Ambos participantes confirman la carga antes del spawn.
- `OnlineWorld` activa la arquitectura guardada de la mansión, desactiva los actores de plantilla y el coordinador local, y crea exactamente dos copias de red. Los prefabs locales no se sustituyen. Las identidades A/B y los roles se conservan del sorteo existente.
- El propietario tiene InputAuthority; el Host tiene StateAuthority para ambos actores y las trampas. Ser Host no implica controlar al monstruo.
- `OnlinePlayerInput` recoge los dispositivos del participante y envía `OnlineInput : INetworkInput` desde OnInput. El Host consume GetInput, valida valores y alimenta `ActorControlFrame`. No hay RPC de movimiento.
- La dirección horizontal y el rayo de apuntado proceden de la cámara del propietario. El Host no usa su Camera.main para dirigir al personaje remoto. Cámara, cursor, sensibilidad, audio y opciones son locales.
- Los motores Rigidbody y las habilidades originales solo se ejecutan en el Host. Los proxies son cinemáticos y no resuelven daño, desplazamiento de evasión ni contactos de trampas.
- `OnlineActor` replica velocidad, orientación visual, postura, heridas, captura, capas/estados del Animator, tiempos normalizados y enfriamientos del Host. Conserva los Override Controllers originales, incluido WalkNew de Duelista. Root Motion permanece desactivado.

### Corrección de movimiento pendiente de la ejecución anterior

Los diagnósticos mostraron entrada válida y velocidad horizontal asignada en los dos motores, pero la posición volvía al origen. Fusion 2.0.13 interpola también la raíz del Host con NetworkTransform; esa escritura sobre el Rigidbody entraba en conflicto con la pose interpolada por PhysX.

`OnlinePhysicsTransform` utiliza el `NetworkTRSP` del SDK instalado, captura **Rigidbody.position/rotation** después de los ticks y usa la interpolación nativa de TRSP exclusivamente en los proxies. No modifica la raíz física al renderizar el Host. Este conserva la interpolación de Rigidbody. Los teletransportes usan el marcador de teleport de Fusion para no interpolar entre zonas.

Solo se cambia el componente en los cinco prefabs de red. No se instala el addon de física, no se reemplaza el motor ni se añade simulación predictiva. La llegada inicial utiliza los anclajes de personajes y comprobaciones de cápsula/conectividad existentes; nunca utiliza soportes de objetos.

También se excluye de simulación al actor propio del Client mediante SetIsSimulated(false) y ForceRemoteRenderTimeframe. InputAuthority permanece intacta. Sin esto Fusion elegía buffers de predicción para un actor que deliberadamente no simulamos en el Client, produciendo estado visual atrasado aun con RTT bajo. No confundir este ajuste con implementar predicción/reconciliación del Rigidbody.

## Combate y habilidades

- MonsterAttack sigue controlando animación, ventana de contacto y recuperación. LocalCombat hace las comprobaciones existentes de alcance, obstáculos, defensa, protección y heridas, una sola vez en el Host.
- Parry y evasión reutilizan SurvivorAbilities/SurvivorAbilityState; la evasión sigue pasando por SurvivorDodgeMotion y sus barridos físicos. Se conserva el bloqueo de movimiento del parry.
- El Policía envía apuntado y pulsaciones; el Host valida el impacto desde cámara y arma/cuerpo con los raycasts existentes. Se conservan Q para sacar/guardar, munición ilimitada y 90 s de recarga. No se crea una animación de disparo.
- MonsterAbilities conserva destinos, comprobación de superficie, recargas y límite de trampas. El Host crea/destruye OnlineBearTrap mediante Runner.Spawn/Despawn.
- La trampa evalúa pies y cápsula únicamente en el Host. Se replican cautivo, pie afectado y progreso de liberación. Al capturar, la raíz remota recibe una llegada sin interpolación desde la antigua carrera, para no anclar el pie en una posición anterior. La liberación sigue exigiendo cinco segundos continuos.
- Los RPC solo presentan eventos confirmados: golpe, sangre, parry, disparo, aturdimiento, portal y liberación. El Host ya ejecuta su presentación y no la duplica al recibir su propio RPC. Las manchas y partículas conservan sus límites y caducidad.

## Límite entre bloques

La captura se replica y bloquea las acciones. `HoldAfterCapture` impide activar el ciclo local de cambio de día en la sesión online. **No se ha implementado la continuación a Día 2/3, inventario, curación mediante objeto, acertijos, escape, resultados ni reinicio completo de la serie online.** Pertenecen a las fases 5/6; no se ejecutan independientemente en cada cliente.

El HUD online de este bloque muestra únicamente combate, habilidades y abandono/opciones. El HUD local completo y sus reglas se conservan. No hay reconexión ni migración de Host: abandonar/desconectarse cierra la sesión sin adjudicar una victoria.

## Diagnóstico y repetición

`OnlineDiagnostics` muestrea RTT mediante GetPlayerRtt, variación absoluta suavizada entre muestras de RTT (no es jitter de paquetes medido), edad del eco de entrada, tiempo por fotograma, memoria Unity y tráfico acumulado del snapshot de estadísticas. CPU y CSV se recogen solo en las ejecuciones de prueba explícitas. WorkingSet=0 indica que Mono no proporcionó ese dato, no consumo nulo. La API pública de estadísticas utilizada no expone un porcentaje de paquetes perdidos; no se presenta el contador de entradas ausentes como si fuera pérdida de red.

En Development Build se aceptan `--netDelayMs=50`, `--netJitterMs=20` y `--netLoss=0.02`. Se aplican a una copia de configuración en memoria, no al asset global. El retardo configurado por Runner no debe confundirse con el RTT final medido.

Se comprobó el método Create del SDK 2.0.13 instalado: divide DelayMin/Max y LossChanceMin/Max por dos al construir el oscilador de cada Runner. Por ello las ejecuciones finales bilaterales configuran el mismo perfil en ambos procesos. Las primeras pruebas asimétricas (solo Client) se conservan aparte y no se usan como si fueran la prueba bilateral solicitada. La configuración efectiva se verifica después de conectar.

El menú **Tools/Online/5 Build Network Combat Player** genera `Logs/OnlineBlock2/Player/IRTBOnline.exe`. `OnlineBlockTwoProbe` solo se activa explícitamente con `--combatProbe=host` o `client`, `--probeFolder=<ruta absoluta dentro del proyecto>`, `--probeProfile=0|1|2` y `--survivorSeat=1|2`. Usa procesos reales conectados a Photon y entradas individuales. Los archivos compartidos coordinan exclusivamente el arnés de prueba; el juego no depende de ellos.

`--movementOnly=1` ejecuta una secuencia corta de cambios de entrada para medir condiciones adversas. `--captureOnline=1` solicita una captura al entrar. No utilizar nographics si se desean imágenes. Los fixtures de combate utilizan el suelo real del jardín y un obstáculo efímero exclusivo del Host; no editan la mansión ni representan una partida humana completa.

## Validación

Build Windows Development final: `Logs/OnlineBlock2/Build.txt`, **Succeeded, 0 errores y 0 advertencias**. Transporte Photon real, dos procesos independientes por caso, una instancia de Runner por proceso. Resultado agregado de las ejecuciones siguientes: **935 comprobaciones aprobadas, 0 fallos y 0 excepciones de runtime detectadas**. Los totales incluyen cierre y verificaciones adicionales posteriores a la línea TOTAL de cada probe; son aserciones de integración (incluidas barreras/estados), no 935 pruebas unitarias distintas.

| Ejecución | Host / Client: aprobadas | Alcance |
|---|---:|---|
| YoungBoyHost4 | 75 / 72 | Host superviviente, evasión con carrera, todos los ciclos y combate |
| YoungBoyClientWall | 78 / 77 | YoungBoy en Client; Dodge real con Sprint, dirección correcta y detención ante pared autoritativa |
| DuelistClient1 | 82 / 79 | Host monstruo, parry real recibido desde el Client, bloqueo de movimiento |
| PoliceHostRendered | 79 / 76 | Dos ventanas con renderizado, cámaras propias, pistola y combate completo |
| PoliceClientDelay100 | 79 / 76 | Policía remoto, perfil bilateral de 100 ms, combate y habilidades completos |
| Latency50Both | 26 / 28 | Cambios continuos de entrada y cierre, perfil bilateral 50 ms |
| Latency100Both | 26 / 28 | Cambios continuos de entrada y cierre, perfil bilateral 100 ms |
| Latency150BothJitterLoss | 26 / 28 | Perfil bilateral 150 ms, jitter adicional 0–25 ms y pérdida configurada 0,02 |

Los casos completos incluyen caminar y movimiento de huesos del pie, carrera, Crouch Idle/Walk, postura de pie, Injured Idle/Walk/Run después de habilidad, Death, ataque fuera de alcance, ataque contra obstáculo físico exclusivo del Host, impacto válido, solicitudes repetidas sin daño adicional, sangre cero en fallos y un solo efecto por impacto. También portal a anclaje real, una trampa de red, recarga, cautiverio sin empuje, liberación continua, despawn y cierre. No son una partida humana de escape: los fixtures de combate utilizan el jardín real y colocación autoritativa de prueba.

Regresión local en Unity Play Mode: habilidades **47/47**, monstruo **80/80**, reacción al golpe **48/48**, serie/rondas **80/80**. El primer test de serie falló por usar F1/F2 cuando el HUD existente ya utiliza F2/F3; se corrigió exclusivamente el test y se repitió. El ejecutable final repitió el flujo local completo hasta la mansión: **8/8**, misma SeriesState, 52 soportes y ningún Runner. Evidencias locales en Logs/*Checks.txt y Logs/OnlineBlock2/LocalRegression13 (también se conserva LocalRegression12).

### Mediciones

Valores del **Client** durante el tramo estable de cada prueba; CSV originales por peer y resumen en `Logs/OnlineBlock2/Summary.json` y Summary.csv. El eco es la edad de la entrada propia al volver en el estado del Host, no una medición aislada de latencia unidireccional. Frame es un valor suavizado, no un perfil GPU ni el máximo frame instantáneo.

| Condición | RTT medio / p95 ms | Eco medio / p95 ms | Frame medio ms |
|---|---:|---:|---:|
| Sin demora artificial, YoungBoy | 24 / 49 | 72 / 117 | 16,71 |
| Sin demora artificial, Duelista | 27 / 50 | 88 / 153 | 16,69 |
| SDK 50 ms bilateral | 92 / 115 | 146 / 184 | 16,69 |
| SDK 100 ms bilateral | 138 / 166 | 203 / 251 | 16,70 |
| SDK 150 ms bilateral + jitter/pérdida | 190 / 200 | 257 / 285 | 16,69 |
| Policía con dos ventanas renderizadas | 32 / 56 | 200 / 406 | 26,54 |

Headless estuvo limitado a 60 FPS por el arnés: no demuestra el rendimiento gráfico. En la ejecución gráfica, Host 24,66 ms y Client 26,54 ms medios (~41/~38 FPS); no hubo un aumento equivalente del RTT. Se identificó coste/contención de renderizado de dos ventanas, sin determinar todavía si el límite principal es CPU de render o GPU. No se modificó la iluminación, calidad ni geometría para mejorar artificialmente el resultado.

CPU media del Client headless ~2,3–2,6 % de la capacidad total de la máquina; gráfico ~15,2 %. Memoria Unity ~250–251 MiB headless y ~322 MiB gráfica. Una muestra externa del SO sobre procesos headless registró máximos de 343–365 MiB residentes (Logs/OnlineBlock2/OSMemory10.csv); WorkingSet de Mono devolvía cero y no se utilizó como consumo real. Tráfico medio del Client headless aproximadamente 2,5–3,4 KB/s entrantes y 3,3–4,8 KB/s salientes según perfil. No se realizó una sesión de Unity Profiler/GPU ni una medición formal de allocs por frame.

**Evaluación sin predicción:** la interpolación y las reglas son funcionales, pero el eco de 257 ms a RTT ~190 ms es perceptible y no acredita respuesta competitiva equivalente al Host. No se ha añadido predicción de forma improvisada ni compensación histórica de impactos. Conviene probar en dos equipos y después aprobar un bloque específico de predicción/reconciliación y compensación, antes de considerar estable la experiencia competitiva de alta latencia. Las pruebas de red adversa no sustituyen un estudio humano de parry/esquiva a esos pings.

### Inspección visual real y pendientes

Se observaron las dos ventanas del build Windows durante preparación y combate: vistas propias de monstruo y Policía, personaje herido y reacción del monstruo. Se revisaron las imágenes de entrada `Logs/OnlineBlock2/PoliceHostRendered/host-mansion.png` y `client-mansion.png`, ambas de 1280×720 con contenido renderizado real. No son las imágenes negras de los probes de preparación antiguos. No se afirma una partida manual completa ni una escucha humana de la mezcla espacial en dos ordenadores.

Quedan revisión humana de ratón/teclado, cámara al recuperar foco, todos los contactos y transiciones, audio espacial y rendimiento en equipos separados. El HUD online es una presentación de combate provisional; no incorpora inventario/objetivos/resultados de fases 5/6.

Las ejecuciones fallidas anteriores se conservan en sus carpetas: evidencian el bloqueo inicial de transform, temporización del arnés, duración normalizada de transición y lectura demasiado temprana de la llegada a la trampa. No se borraron para presentar solo éxitos. El cierre por excepción/watchdog del arnés evita procesos de prueba huérfanos.

## Archivos de esta continuación

Nuevos, con sus .meta: `Assets/Scripts/Networking/OnlinePhysicsTransform.cs`, `OnlineDiagnostics.cs`. Documentación nueva: este informe.

Actualizados:

- `Assets/Scripts/Networking/OnlineActor.cs`: estado/presentación, proxies sin predicción, transiciones fijas, efectos y captura de trampa.
- `OnlinePlayerInput.cs`: entrada local, diagnóstico de eco, rayos solo cuando se utilizan, cursor y limpieza de modal.
- `OnlineSessionController.cs`: configuración aislada, catálogo de prefabs, cierre y retorno seguro.
- `OnlineWorld.cs`: llegadas de personajes existentes y enlace de transform físico.
- `OnlineTrap.cs`: pie capturado, presentación, limpieza y sonido confirmado.
- `OnlineCombatHUD.cs`: protección contra referencias despawneadas; conserva opciones locales.
- `OnlineBlockTwoProbe.cs`: pruebas independientes, reproducción real de clips, casos de combate y métricas, no código que conceda daño de prueba.
- `Assets/Scripts/Prototype/BearTrap.cs`, `SurvivorRestraint.cs`, `SurvivorAbilities.cs`: datos/eventos cosméticos para replicar pie, liberación y normal real del disparo, sin cambiar reglas.
- `Assets/Scripts/Prototype/RoundDaySpawns.cs`: reutilización síncrona de la primera validación; el ciclo local ordinario conserva su revalidación.
- `Assets/Editor/OnlineBlockTwoSetup.cs`, `LocalSeriesChecks.cs`: preparación de los prefabs de red y corrección de teclas obsoletas del test.
- `Assets/Prefabs/Networking/OnlineSurvivor.prefab`, `OnlineYoungBoySurvivor.prefab`, `OnlinePoliceSurvivor.prefab`, `OnlineMonster.prefab`, `OnlineBearTrap.prefab`: adaptador TRSP en las copias online.
- `Docs/TECHNICAL_DESIGN.md`, `Docs/ROADMAP.md`.

Se conservaron los adaptadores y archivos del Bloque 2 ya existentes al retomar; no se reconstruyeron. Sin cambios de escenas, FBX, Avatars, animaciones, imágenes, materiales, prefabs locales, paquetes o reglas de SeriesState/LocalCombatState. Los cambios permanecen sin commit.

## Prueba humana en dos ordenadores

1. Copiar la misma carpeta completa del build Windows a ambos equipos, incluidos Data y DLL. No mezclar builds de preparación del Bloque 1 con este build.
2. Abrir Multijugador, elegir la misma región y crear/unirse mediante el código. Completar ceremonia y preparación en cada equipo.
3. Comprobar que solo el personaje propio responde y que el otro se ve moverse. Probar ambos resultados aleatorios de roles; A/B no cambian de identidad.
4. Probar caminar/correr/agacharse, cámara y hombro; ataque fallido, pared interpuesta, golpe, parry, evasión y pistola; portal y trampa con liberación continua.
5. Revisar visualmente mezcla espacial de sonidos, sangre, pies, captura y transiciones. La sesión se detiene en la captura, por el límite de este bloque.
6. Abandonar, verificar el retorno y crear una sala nueva. Repetir sobre redes diferentes. Estos pasos humanos no se sustituyen por los probes automatizados.

Referencias: SDK local en Assets/Photon/Fusion; [entrada de Fusion](https://doc.photonengine.com/fusion/v2/manual/input/player-input) y [código de controladores de red](https://doc.photonengine.com/fusion/v2/concepts-and-patterns/networked-controller-code). La inspección de API y el adaptador TRSP corresponden al DLL instalado 2.0.13, no al tutorial de física de Fusion 2.1.
