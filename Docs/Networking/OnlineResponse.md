# Respuesta online y botón de entrenamiento — 13/11/2026

## Contexto y alcance

El usuario probó dos ordenadores en la misma conexión y confirmó una mejora respecto a ejecutar Editor+build en el mismo portátil, pero percibe aproximadamente medio segundo al empezar a correr o golpear. Es observación humana del usuario; no se atribuye automáticamente a un RTT de 500 ms. Se conserva Host Mode, la física Rigidbody existente y toda la autoridad de gameplay.

## Cambios

- OnlinePlayerInput consulta los dispositivos también cuando Fusion solicita INetworkInput, sin repetir el delta de cámara ni el atajo del cursor. Conserva pulsaciones breves, menús, foco y bloqueo del fotograma de captura. La marca de diagnóstico ahora procede de la captura real; los probes siguen marcando su entrada inyectada en Read.
- OnlineResponseSettings configura una copia en memoria de la sesión: envío de entradas y snapshots a la frecuencia completa seleccionada (64/s frente a 32/s en esta configuración). No cambia la frecuencia de simulación, el FixedUpdate de PhysX, el modo de transferencia redundante ni el archivo global NetworkProjectConfig. El coste de red aumenta, aceptable para dos participantes en las mediciones realizadas.
- OnlineActor publica el estado de destino durante una transición del Animator. Antes esperaba a que terminara el blend del Host y entonces el Client iniciaba otro; se elimina esa espera añadida tanto de locomoción como de las capas de reacción/habilidades. Las animaciones, controladores, contacto del golpe, recuperación, daño y defensas permanecen sin cambios.
- Diagnóstico opcional F4 en Editor/Development Build, oculto por defecto: RTT, frame, eco de entrada y espera captura→envío. No es un indicador de una conexión de otro dispositivo ni una garantía de latencia.
- Modo entrenamiento utiliza el Botón Votivo y sello de tres hojas existentes, tipografía serif, tonos envejecidos y hover/selección rojizos. Mantiene el nombre del GameObject, callback offline y navegación. No se modifica el fondo ni los botones Jugar/Opciones/Salir ni se generan recursos artísticos.

## Comparación controlada

Dos ejecutables reales conectados a Photon, misma build, perfil bilateral 100 ms, sin renderizado, 60 FPS objetivo. La variante anterior se activa únicamente para comparación en Editor/Development con `--netLegacyTiming=1` en ambos procesos. Sin argumentos siempre se utiliza la mejora; no es una opción del menú.

| Medida del Client (monstruo) | Anterior | Actual |
|---|---:|---:|
| RTT mediano observado | 133,5 ms | 133,0 ms |
| Entrada → primer desplazamiento visible >2 cm | 455,5 ms | 283,0 ms |
| Entrada → comienzo de caminar (incluye transición) | 455,5 ms | 267,2 ms |
| Entrada → comienzo visual de ataque | 435,0 ms | 251,4 ms |
| Eco de entrada mediano (ventana de gameplay) | 200,0 ms | 150,7 ms |
| Soltar movimiento → confirmación de parada | 370,5 ms | 220,4 ms |
| Envío SDK mediano del Client | 4,7 KB/s | 9,3 KB/s |

Los tiempos de comienzo corresponden a un inicio medido por corrida: no son medianas de múltiples pulsaciones humanas ni porcentajes garantizados. El eco y RTT sí resumen muestras del CSV. Esta comparación no usa cámara/animación predictiva, extrapolación ni resultados de daño anticipados. El movimiento continúa esperando al Host y la interpolación remota original permanece activa.

Perfiles adicionales con la mejora: a 50 ms configurados, RTT mediano 83,3 ms y eco 100,3 ms; a 150 ms + jitter 25 ms + pérdida configurada 2 %, RTT mediano 183,3 ms y eco 200,5 ms. No se confunde la pérdida configurada con una medición de pérdida real. En el caso 150 el Client era superviviente: su tiempo de observar el ataque del Host no equivale a respuesta de un ataque iniciado por el Client.

## Evidencia

Informes locales en `Logs/OnlineResponse`: Legacy100, Improved100, YoungBoy50, Police150 y Summary.json. Pruebas con poses/clips reales, movimiento de ambos participantes, colisiones, heridas, impacto único, fallo/obstáculo sin sangre, parry, evasión, pistola, portales, trampas, liberación y muerte. Los fixtures de prueba reposicionan actores; no equivalen a una partida humana ni a probar dos equipos físicos.

Entrenamiento: 11 comprobaciones aprobadas en ejecutable con renderizado, incluido el acceso completo hasta la mansión y ausencia de Runner. Vista revisada en `Logs/OnlineResponse/Training/training-menu.png` (1280×720).

Serie150: 360 comprobaciones antes del cierre en Host y 333 en Client, más un cierre aprobado por proceso; cero fallos y cero excepciones. Verifica inventario de tres espacios, intercambios, persistencia entre días, curación, códigos independientes, escape por las dos rutas en rondas distintas, roles invertidos, decisiva y nueva serie. MansionRoundChecks: 340 comprobaciones de días/inventario/UI, sin fallos, incluidas medidas del HUD en las cuatro resoluciones existentes. No se exportan nuevas carpetas masivas de previews.

Comparación de combate: Legacy100 e Improved100, 86/81 comprobaciones antes de cierre Host/Client en cada variante; YoungBoy50, 81/77; Police150, 84/82. Más los cierres de sesión correspondientes, sin fallos ni excepciones. Las mediciones usan inputs inyectados por el probe y no certifican por sí solas la reducción del muestreo de un teclado físico: esa revisión queda para el usuario con F4.

La compilación Development Windows terminó con 0 errores y 0 advertencias. El primer intento de compilación de scripts detectó el uso estático incorrecto de ClampSelection; se verificó la API instalada, se corrigió mediante la instancia TickRate.Get y se recompiló antes de ejecutar las pruebas.

## Límites y prueba siguiente

No se implementa todavía predicción/reconciliación del Rigidbody ni compensación de impactos. El RTT sigue afectando al Client; estos cambios reducen esperas evitables, no hacen instantánea una acción a distancia. Para dar respuesta inmediata con corrección segura de posiciones se requiere un bloque específico de predicción, con validación de obstáculos, trampas, evasión y teletransportes.

Copiar toda la carpeta de la nueva build a ambos equipos y ejecutar sin argumentos de probe/legacy. Repetir caminar, parar, correr y atacar en ambos roles. F4 está disponible en la build Development de Tools/Online/5 Build Network Combat Player; comparar RTT, frame y eco mientras se juega. La escucha y prueba humana en dos equipos de esta revisión siguen pendientes.

## Archivos

Creado: Assets/Scripts/Networking/OnlineResponseSettings.cs y su .meta; Docs/Networking/OnlineResponse.md.

Modificados: OnlinePlayerInput.cs, OnlineActor.cs, OnlineDiagnostics.cs, OnlineBlockOneProbe.cs, OnlineBlockTwoProbe.cs en Assets/Scripts/Networking; Assets/Scripts/Presentation/MainMenu.cs; Docs/TECHNICAL_DESIGN.md y Docs/ROADMAP.md. Las escenas, prefabs, FBX, imágenes originales, configuraciones globales y paquetes se conservan. Sin commits.

## Revisión posterior: defensa completa y pose propia — 13/11/2026

El usuario probó la mejora anterior y solicitó reducir la demora restante y proteger durante toda la animación de Parry y Dodge. Se conserva íntegramente ese trabajo previo.

### Corrección de las defensas

La ventana de parry era de 0,25 s aunque seguía reproduciéndose el clip. Dodge tenía impulso físico y animación, pero SurvivorAbilities.TryDefend solo implementaba el parry: no rechazaba daño durante la evasión. Ahora DefenseUntil es un plazo separado de ActiveUntil. La presentación y la protección utilizan la duración del clip especial existente; no se alarga el impulso de Dodge (0,4 s), su velocidad ni el barrido contra obstáculos. Las recargas siguen siendo 22/24 s. Un parry continúa bloqueando hasta terminar el clip, pero solo aplica un aturdimiento por uso y sigue rechazando ataques no bloqueables. La interrupción/captura/trampa cancela la acción y su protección. La protección de Dodge se aplica al impacto de combate, no permite ignorar trampas o atravesar obstáculos.

El Host conserva todas las decisiones. La pulsación Q debe llegar al Host: no hay defensa retroactiva ni daño decidido en el Client. No se modifican clips, Animator Controllers, escenas, daño, curación, tiempos del ataque ni reglas de serie. La ampliación de la ventana es una autorización nueva del usuario respecto al valor provisional del GDD.

### Espera de presentación

El proxy propio del Client sigue ahora la última posición confirmada por el Host con suavizado exponencial de 50/s. No extrapola desde el input ni simula física local. Los oponentes mantienen NetworkTRSP.Render y su interpolación original. Un cambio de TeleportKey aplica la posición inmediatamente, evitando recorrer visualmente el trayecto de un portal, respawn o inmovilización. El Host no entra en esta rama.

Comparación en dos ejecutables Photon, perfil bilateral 100, simulación/envío 64 Hz y física 50 Hz. Misma build de gameplay; `--netBufferedOwnedPose=1` permite comparar únicamente la presentación anterior en Development. La build posterior solo amplió/corrigió fixtures de prueba, sin cambios adicionales de producción.

| Client monstruo | Interpolación anterior propia | Última pose confirmada |
|---|---:|---:|
| Inicio visible del desplazamiento >2 cm | 306,0 ms | 260,9 ms |
| Inicio de animación de caminar | 272,6 ms | 275,0 ms |
| Confirmación de parada | 239,1 ms | 238,4 ms |
| RTT mediano observado | 133,2 ms | 132,7 ms |
| Separación de pose renderizada/confirmada al muestrear | 0,069 m | 0,017 m |

Los inicios son una medición por variante; no se presentan como medianas ni mejora universal. Se reduce aproximadamente 45 ms de espera visual de posición en esta comparación; no se demuestra mejora adicional de animación, parada ni RTT. El perfil 150/jitter 25/pérdida configurada 2 % completó el combate, pero su Client registró 589,5 ms al iniciar movimiento y eco mediano 383,6 ms con RTT 183,2 ms: la respuesta autoritativa puede seguir siendo elevada bajo variación/pérdida. No se oculta esta limitación ni se afirma que ya exista predicción. Las métricas de ese perfil coincidieron con pruebas del Editor en el mismo equipo; no son un benchmark aislado de rendimiento gráfico ni una prueba de dos redes físicas. Los 50/s de suavizado no son una frecuencia adicional de envío.

### Verificación ejecutada

- AbilityChecks: 53 comprobaciones locales en Play Mode aprobadas. Incluyen límites exactos, defensa tardía del parry, evasión después del impulso y expiración/interrupción, sin cambiar recargas.
- HitChecks: 49 comprobaciones aprobadas con los tres modelos/clips reales, impactos, heridas, muerte, captura y recuperación del Día 2. La primera corrida falló porque exigía daño a YoungBoy durante Dodge; se conservó en Logs/OnlineDefenseResponse/HitPreviousExpectation.txt y se adaptó a la regla autorizada, verificando defensa primero e impacto válido después del clip.
- MansionRoundChecks: 340 comprobaciones locales aprobadas de días, inventario y HUD. Sin exportar nuevas colecciones de previews.
- Buffered100: 28/30 verificaciones Host/Client, incluidos cierres; comparación de movimiento, sin combate.
- LatestDuelista100: 102/86 verificaciones Host/Client, incluidos cierres. Combate, parry tardío, stun, movimiento bloqueado, ausencia de daño/sangre por defensa, regreso a locomoción, trampas, portal y captura.
- YoungBoy150R2: 98/84 verificaciones Host/Client, incluidos cierres. Host monstruo, Client YoungBoy. Defensa en la segunda mitad del clip confirmada por Animator, alcance/visibilidad comprobados, rechazo de daño/sangre, expiración y captura posterior. Impulso de 0,4 s y colisión con pared conservados. La corrida anterior YoungBoy150 se interrumpió al detectar que el fixture enviaba el ataque final antes del cooldown gastado por su contacto de prueba; se corrigió la espera de State.CanAttack en el probe, sin tocar tiempos de producción, y se repitió.
- Series100: 360/333 verificaciones antes del cierre, más un cierre aprobado por participante. Cuatro rondas cargadas, los tres supervivientes, días/respawns, inventario/acertijos, ambas salidas independientes, intercambio, decisiva y nueva serie sin Runner duplicado.
- Build Windows Development final: Succeeded, 0 errores y 0 advertencias. Ambas pruebas completas de combate y la serie finalizaron; no se dejan ejecutables de prueba activos.

Son pruebas automatizadas en dos procesos reales conectados a Photon, con intenciones y fixtures de posiciones. No se afirma haber realizado una partida humana, inspección visual manual nueva o prueba en dos ordenadores físicos. Los fallos de expectativas/secuenciación de pruebas se documentan arriba, no se presentan como corridas aprobadas. Evidencias: Logs/OnlineDefenseResponse/Summary.json y reportes de cada subcarpeta; Logs/SurvivorAbilityChecks.txt, Logs/SurvivorHitChecks.txt y Logs/MansionRoundChecks.txt.

### Archivos y siguiente comprobación

Cambios de esta revisión: Assets/Scripts/Prototype/SurvivorAbilityState.cs, SurvivorAbilities.cs; Assets/Scripts/Networking/OnlinePhysicsTransform.cs, OnlineResponseSettings.cs y OnlineBlockTwoProbe.cs; Assets/Editor/SurvivorAbilityChecks.cs y SurvivorHitChecks.cs; este informe, Docs/TECHNICAL_DESIGN.md y Docs/ROADMAP.md. No se crearon componentes de gameplay adicionales. Se restauró únicamente el cambio de preloadedAssets generado por BuildPipeline y se conservaron los cambios anteriores pendientes de Git. Sin commits ni paquetes nuevos.

Copiar la carpeta completa Logs/OnlineBlock2/Player a ambos equipos. Ejecutar sin argumentos de prueba. Alternar quién hospeda; probar Q antes del golpe, durante la primera y última parte de Parry/Dodge, y comprobar que el golpe vuelve a ser efectivo después. Comparar correr/parar, cámara, paredes, trampas y portal con F4 disponible en Development. Sigue pendiente aprobación humana de la respuesta y valorar predicción/reconciliación como un bloque separado si el RTT real sigue siendo demasiado perceptible.
