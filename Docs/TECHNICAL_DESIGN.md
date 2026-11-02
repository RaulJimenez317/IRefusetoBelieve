# Diseño técnico inicial — I Refuse to Believe

## Estado y alcance

- Editor: Unity `6000.5.6f1`.
- Plataforma objetivo: PC con Windows.
- Lenguaje: C#.
- Este documento describe una arquitectura inicial alineada con `Docs/GDD.md` y `Docs/ROADMAP.md`.
- La solución de red no está seleccionada. Photon Fusion 2 sigue siendo candidato sujeto a evaluación.
- La estructura propuesta es incremental; no requiere renombrar ni eliminar recursos existentes.

## Estructura de carpetas propuesta

La siguiente estructura es una guía para incorporar carpetas conforme las necesiten las etapas del roadmap. No implica crearlas todas ahora ni mover los recursos existentes.

```text
Assets/
├── Scenes/
│   ├── SampleScene.unity              # Se conserva
│   └── Prototype/                     # Escenas de pruebas futuras
├── Settings/                           # Configuración URP existente
├── TutorialInfo/                       # Recursos del tutorial, se conservan
├── InputSystem_Actions.inputactions    # Acciones existentes; evaluar antes de reutilizar
├── Scripts/
│   ├── Core/                           # Ciclo de partida y estado común
│   ├── Gameplay/
│   │   ├── Match/                      # Partida, días y resultado de partida
│   │   ├── Series/                     # Marcador de serie y transición entre partidas
│   │   ├── Characters/                 # Roles y componentes comunes de personajes
│   │   ├── Combat/                     # Ataques, impactos, heridas y capturas
│   │   ├── Abilities/                  # Habilidades descritas en el GDD
│   │   ├── Mansion/                    # Estado de habitaciones, puertas y mecanismos
│   │   ├── Items/                      # Inventario, objetos y ubicaciones por partida
│   │   └── Escape/                     # Requisitos y finalización del escape
│   ├── Input/                          # Adaptación de acciones de entrada
│   ├── Presentation/                   # UI, audio, animación y efectos
│   └── Networking/                     # Adaptadores de transporte/red futuros
├── Prefabs/
│   ├── Characters/
│   ├── Interactables/
│   └── UI/
├── Art/
│   ├── Materials/
│   ├── Models/
│   └── Textures/
├── Audio/
├── UI/
└── Tests/
    ├── EditMode/
    └── PlayMode/
```

Unity crea archivos `.meta` para las carpetas y recursos; deben conservarse bajo control de versiones. Los recursos actuales no se moverían como parte de esta propuesta.

## Sistemas y responsabilidades

- **Ciclo de serie:** conserva los resultados de cada partida, realiza el intercambio obligatorio de roles para la segunda y solicita asignación aleatoria para la decisiva cuando corresponda.
- **Estado de partida:** mantiene el rol de cada jugador, el contador de capturas, el día actual y la condición de fin de la partida. Se reinicia al comenzar cada partida.
- **Estado persistente de mansión:** conserva entre días de una misma partida los acertijos, accesos, mecanismos, objetos importantes y recursos restantes indicados por el GDD.
- **Generación de partida:** selecciona ubicaciones válidas de objetos al iniciar cada partida y evita ubicaciones imposibles según las reglas de progresión.
- **Personajes y habilidades:** contiene reglas de activación y efectos para los personajes del alcance actual del prototipo, sin incorporar personajes o habilidades nuevas.
- **Combate:** resuelve ataques, impactos, heridas, capturas y protecciones temporales según el GDD. El impacto que captura termina el día; la tercera captura termina la partida.
- **Interacción y exploración:** conecta entrada del jugador con puertas, mecanismos, objetos, escondites y acertijos definidos en el diseño.
- **Escape:** verifica los requisitos de salida establecidos por el GDD y termina la partida cuando se cumplen.
- **Presentación:** muestra estado, inventario, heridas, día, capturas y marcador de serie, además de audio, animaciones e iluminación.
- **Red:** más adelante transportará acciones y estado entre clientes; no debería contener reglas exclusivas del juego.

## Separación de reglas y red

Las reglas del juego deberían expresarse mediante componentes y servicios de gameplay que operen sobre estado explícito de partida y serie. La entrada de jugador solicitaría acciones; la capa de gameplay validaría y aplicaría sus efectos. La interfaz leería el estado y presentaría resultados.

Una interfaz de red futura podría exponer operaciones como iniciar o unirse a una sesión, enviar una acción solicitada y distribuir cambios de estado autorizados. El gameplay no debería depender directamente de clases específicas de Photon u otra biblioteca.

La arquitectura deberá asignar una autoridad única para resolver ataques, impactos, habilidades, consumo o recogida de objetos, capturas y condiciones de victoria. El resultado de la serie se mantendrá separado del estado de cada partida. La implementación concreta de autoridad, predicción, sincronización y alojamiento depende de la solución de red elegida y queda pendiente.

## Decisiones técnicas pendientes

- Solución de red y modelo de alojamiento; Photon Fusion 2 es solo una opción a evaluar.
- Autoridad de red para movimiento, combate, objetos, acertijos y victorias.
- Reglas de reconexión, cancelación o repetición ante desconexiones y errores.
- Persistencia técnica del estado dentro de una partida y entre sesiones, si aplica.
- Formato de datos para personajes, habilidades, objetos y ubicaciones configurables.
- Resolución de las ambigüedades documentadas en el GDD antes de implementar esas reglas.
- Necesidad de reorganizar recursos iniciales o sustituir la escena de muestra, que no forma parte de esta propuesta.

## Implementación y pruebas por etapas

1. **Preparación y prototipo local:** inspeccionar y reutilizar la escena de pruebas cuando convenga; preparar movimiento, cámara, controles y escenario temporal. Verificar colisiones y movimiento local.
2. **Combate inicial:** implementar la pareja inicial del alcance del GDD, el ataque, el parry, los impactos, heridas, capturas y habilidad del monstruo. Probar sus reglas localmente antes de conectarlas a red.
3. **Días y serie:** probar persistencia entre días, reinicio entre partidas, intercambio de roles y partida decisiva, manteniendo separado el marcador de serie.
4. **Exploración y escape:** añadir interacción, objetos aleatorios válidos, progresión de acertijos, persistencia de mansión y salida; comprobar que una captura no borre el progreso previsto.
5. **Evaluación e integración de red:** comparar opciones compatibles con Unity `6000.5.6f1`, seleccionar una solo tras aprobación, implementar sesiones para dos clientes y verificar movimiento, estado compartido, autoridad y eventos no duplicados.
6. **Estabilización:** ejecutar el ciclo completo con dos clientes, probar desconexiones y registrar errores y limitaciones observadas.

Las pruebas locales pueden validar reglas y persistencia sin demostrar que el multijugador funciona. La aceptación de red requiere pruebas con dos clientes, tal como establece el roadmap.

## Integración local de animaciones de supervivientes

- El sistema existente conserva `SurvivorLocomotion.controller` con ocho estados y los parámetros `Speed`, `IsRunning`, `IsCrouched` e `IsInjured`. Cada personaje utiliza su propio Override Controller. La Duelista conserva WalkNew como sustitución de Walk.
- `SurvivorAnimationDriver` lee la velocidad horizontal del Rigidbody, la carrera efectiva, `LocalCrouch` y las heridas de `LocalCombat`. No mueve el personaje. Apply Root Motion permanece desactivado; el agachado modifica el collider y la cámara sin comprimir el modelo animado.
- `Assets/Prefabs/Characters/YoungBoySurvivor.prefab` y `PoliceSurvivor.prefab` reutilizan los componentes y ajustes físicos de `Survivor.prefab`, con su propio modelo Idle Humanoid, Avatar, material URP y Override Controller. El prefab y las escenas de la Duelista permanecen como estaban.
- Cada `SurvivorAnimationSet.asset`, dentro de la carpeta Animations de su personaje, conserva las referencias de modelo, controlador, material, Hit y Death. Reserva Parry para Duelista, Dodge para YoungBoy y Pistol Idle/Pistol Run para Police. Son referencias de presentación, sin acciones ni transiciones de habilidad. No existe un clip de disparo; Pistol Idle y Pistol Run no lo sustituyen.
- Los nuevos materiales URP utilizan las texturas BaseColor originales de cada personaje sin modificar los FBX, sus importadores ni las texturas. El acabado fino de superficies queda pendiente de revisión visual.

### Cómo probar sin modificar las escenas

En `Tools > Survivor Animation`:

1. `Validate Character Prefabs` comprueba las referencias guardadas, los Avatars, los materiales, los ocho overrides, la física heredada y los scripts faltantes.
2. `Run YoungBoy Play Mode Checks`, `Run Police Play Mode Checks` y `Run Duelist Play Mode Checks` prueban GameplayTestScene con teclado virtual. En YoungBoy y Police solo se sustituye la presentación durante Play Mode; se conservan los componentes de exploración y combate y sus referencias de escena.
3. `Preview YoungBoy in Mansion` y `Preview Police in Mansion` ejecutan una comprobación breve de locomoción/cámara y dejan el personaje disponible para recorrer manualmente la mansión. Al salir de Play Mode se recupera la Duelista y no se guarda la sustitución.

Los informes se generan en `Logs/<personaje>AnimationChecks.txt`, `Logs/<personaje>MansionAnimationChecks.txt` y `Logs/SurvivorCharacterAssets.txt`. Las pruebas comprueban el clip realmente reproducido, el estado del Animator, el movimiento físico, la raíz estable, el agachado y las heridas aplicadas mediante el combate existente. No certifican la calidad visual de manos, pies ni contactos con escaleras.

Validación ejecutada el 30/10/2026 en Unity `6000.5.6f1`: 13 comprobaciones satisfactorias por personaje en GameplayTestScene (incluida la regresión de Duelista con WalkNew), 8 por personaje para YoungBoy y Police en MansionScene y 2 validaciones de prefab. Se observaron ambos modelos con sus texturas en la vista Game de la mansión. No se realizó un recorrido manual completo con teclado y ratón ni una revisión visual exhaustiva de todas las animaciones. Reapareció la advertencia previa de BoxCollider con escala negativa en la arquitectura; no se modificaron esos colliders.

Los prefabs de exploración no añaden por sí mismos un monstruo ni referencias de combate a otra escena. Para una integración permanente de combate se deben enlazar los componentes de escena existentes; las opciones anteriores permiten comprobarla sin guardar cambios ni duplicar lógica.

Pendiente de validación manual: recorrer las dos plantas y escaleras con cada personaje, comprobar pies/manos, transiciones, contactos y encuadre con ratón. Hit y Death quedan preparados como recursos, sin transiciones de reacción automáticas. La integración posterior de habilidades se describe a continuación. Las advertencias anteriores de WalkNew y de colliders de la mansión no se corrigen en este bloque.

## Habilidades locales de los tres supervivientes

Este bloque implementa la petición explícita del prototipo: Parry, Dodge y disparo de Police. El disparo difiere de la trampa del Exmilitar descrita en el GDD; se conserva como decisión provisional autorizada para Police, sin modificar el GDD ni definir el equilibrio definitivo.

| Personaje | Configuración inicial del componente SurvivorAbilities |
|---|---|
| Duelista | Q; ventana de 0,25 s; aturdimiento de 1 s; recarga de 22 s por uso, incluido el fallo |
| YoungBoy | Q; evasión de 0,4 s a 8 m/s; recarga de 24 s; sin invulnerabilidad adicional |
| Police | Q; 3 disparos por partida; 12 s entre usos; aturdimiento de 1,25 s; alcance de cámara de 20 m; sin reposición automática de munición |

Los valores son configurables en el Inspector. No hay cambio de armas ni recarga mediante una nueva tecla. La munición y la recarga persisten entre días; una nueva instancia de partida comienza con su estado inicial. No se implementa guardado entre sesiones.

- `SurvivorAbilityState` contiene activación, ventana, consumo y recarga con reloj explícito; no depende de Unity, entrada, física ni red. `SurvivorAbilities` escucha el evento Q de `SurvivorInteractor` y valida los bloqueos existentes de movimiento, captura, fin de partida y exploración completada. No existe todavía un estado adicional de interacción prolongada o muerte independiente en el prototipo.
- `LocalCombat` conserva el alcance, visibilidad, heridas, recuperación entre ataques y capturas existentes. Consulta el parry y `LocalMonsterStatus` antes de aplicar impactos. Un ataque puede declararse no bloqueable mediante `TryAttack(false)`. Un parry no elimina heridas ni protege tras expirar su ventana.
- `LocalMonsterStatus` mantiene un aturdimiento temporal sin acumular duraciones. Actualmente bloquea el ataque del monstruo inmóvil; un futuro controlador móvil deberá consultar también este estado. No se añade IA.
- `SurvivorDodgeMotion` aplica una velocidad temporal después del motor existente, conservando la componente vertical. Un barrido de cápsula limita cada paso frente a colliders sólidos. No teletransporta ni otorga invulnerabilidad. El movimiento normal se recupera al terminar o cancelarse la habilidad.
- Police apunta al centro de la cámara. Dos consultas físicas (cámara y origen en el superviviente) comprueban obstáculos. Solo el `LocalMonsterStatus` referenciado por el combate puede recibir el aturdimiento. Un fallo consume munición y recarga, sin daño letal ni curación.
- `SurvivorAbilityPresentation` controla una capa adicional `Abilities` en el Animator compartido. Parry y Dodge utilizan sus clips existentes; Police utiliza Pistol Idle/Pistol Run durante una presentación breve de 0,5 s. No existe ni se simula un clip de disparo o recarga. Los ocho estados generales y sus overrides se conservan. Apply Root Motion permanece desactivado.
- `SurvivorAbilityHUD` sigue el estilo IMGUI existente: Q, nombre, disponibilidad, recarga, munición, resultado y aturdimiento. El punto de mira es provisional; no se incorporan sonidos, retroceso ni efectos de arma nuevos.

### Probar las habilidades

1. Usar `Tools > Survivor Abilities > Play Duelista`, `Play YoungBoy` o `Play Police`. Se abre `SurvivorAbilitiesTestScene`, una copia independiente del recorrido local con el monstruo inmóvil, y se selecciona la presentación solo durante Play Mode. La cámara de esta escena usa tercera persona, distancia de 3,5 m y FOV 65.
2. Mantener WASD, Shift, C, E, clic izquierdo, rueda y ratón. Q activa la habilidad seleccionada. Enter sigue solicitando el ataque del monstruo cuando el superviviente está dentro del alcance de 1,8 m. En Duelista, probar Q inmediatamente antes de Enter y también fuera de la ventana. En YoungBoy, probar dirección y paredes. En Police, apuntar con el centro de la cámara al monstruo y comprobar impactos, fallos, obstáculos y agotamiento.
3. `Run All Ability Checks` ejecuta casos de reglas con reloj explícito y pruebas de Play Mode con entrada virtual y objetos temporales de aislamiento. El informe está en `Logs/SurvivorAbilityChecks.txt`.
4. Repetir `Run Duelist/YoungBoy/Police Play Mode Checks` para comprobar regresiones de locomoción y heridas. La escena de mansión conserva la Duelista y sus componentes añadidos; no contiene un monstruo nuevo. Los efectos contra el rival se verifican en la escena independiente.

Pendiente: ajuste manual del timing y calidad visual de Parry/Dodge, puntería con ratón, presentación de arma sin animación de disparo y equilibrio de munición/recargas. El servidor o autoridad futura deberá validar solicitudes, impactos, recargas, munición y aturdimiento; esta versión es exclusivamente local y no demuestra sincronización multijugador. No se marcan tareas del roadmap que requieran habilidades del monstruo o pruebas con dos clientes.

Validación del bloque ejecutada en Unity `6000.5.6f1`: 30/30 comprobaciones de habilidades, 13/13 de regresión de locomoción/heridas para cada uno de los tres personajes, 8/8 en MansionScene con la Duelista y 2/2 validaciones de prefabs. Se verificaron Parry, Dodge y las dos poses de pistola en la capa de habilidades, el bloqueo físico de Dodge, los rayos de disparo, los estados incompatibles y la persistencia al cambiar de día. Los intervalos largos de recarga y el agotamiento de munición se comprobaron con reloj explícito en las reglas usadas en producción. Estas comprobaciones no equivalen a una partida manual ni a una revisión visual completa de animaciones.

### Corrección y validación de la pose final — 31/10/2026

La revisión manual detectó un fallo que las comprobaciones anteriores no cubrían: el estado y el clip de la capa base avanzaban, pero la capa `Abilities`, con peso 1 permanente y un estado vacío de sobrescritura Humanoid, inmovilizaba la pose final. Antes de corregirlo se reprodujo en MansionScene: seis comprobaciones de pose fallaron, con recorrido angular 0 en los huesos pese a Walk/Running y desplazamiento físico correctos. Se conserva el informe en `Logs/DuelistaMansionAnimationChecks-before-layer-fix.txt`. Los resultados históricos anteriores no demostraban por sí mismos que la locomoción fuese visible.

`SurvivorAbilityPresentation` controla ahora el peso de `Abilities`: 1 durante la presentación especial y 0 fuera de ella o al desactivar el componente. El controlador compartido comienza con peso 0 en esa capa y la herramienta de construcción conserva ese valor. Se mantienen sus estados, transiciones, los ocho estados base y los tres Override Controllers, incluida WalkNew de la Duelista. No se cambian reglas, recargas, HUD, FBX ni importadores.

`SurvivorPoseSample` mide las rotaciones locales finales de 16 huesos realmente usados por el SkinnedMeshRenderer, evitando confundir desplazamiento del Rigidbody con animación. Las pruebas anteriores de locomoción incorporan esa comprobación. Para estados de reposo sin cambios durante el intervalo, una segunda instancia del mismo rig evalúa el clip de forma independiente mediante Playables: se exige coincidencia de pose, sin aceptar cualquier esqueleto congelado. Crouching Idle de YoungBoy no mostró variación rotacional en esos huesos durante sus 2,5 s; Idle y Pistol Idle de Police tienen intervalos de pose mantenida y sí muestran movimiento en otros momentos de sus ciclos. Se conservan estos clips originales.

Las opciones `Tools > Survivor Animation > Run Final Pose and Ability Return Checks` y `Run Mansion Final Pose Checks` crean clones temporales de los jugadores y un suelo aislado dentro de Play Mode, sin guardar escenas. Comprueban clips, tiempo, pose final, locomoción antes y después de Q, liberación de la capa, reutilización de la habilidad y Root Motion desactivado. En GameplayTestScene se aplican heridas mediante el combate existente. Hit y Death se reproducen completos en instancias aisladas del rig; esta verificación no añade reacciones de impacto o muerte al gameplay. No existe un clip de disparo de Police.

Informes: `Logs/SurvivorFinalPoseChecks.txt` y `Logs/MansionFinalPoseChecks.txt`. Las pruebas con clones y suelo aislado no certifican el recorrido físico de toda la mansión. Siguen pendientes la valoración manual del timing, manos, contactos de pies, transiciones visuales y puntería con ratón.

Resultados del 31/10/2026 tras la corrección: 67/67 comprobaciones de pose, clips y retorno a locomoción en GameplayTestScene; 43/43 con los tres personajes en MansionScene; 30/30 de habilidades, combate, colisiones, munición y recargas; las regresiones existentes de locomoción/heridas pasaron 13/13 por personaje y las de MansionScene 8/8 por personaje. La reproducción aislada de Hit/Death registra un tiempo evaluado igual o superior a la longitud de cada clip. No se detectaron nuevos errores de compilación o referencias rotas durante estas ejecuciones.

Se inspeccionaron los tres modelos renderizados en la vista Game de MansionScene, cerca del punto inicial. No se realizó un recorrido humano completo ni una revisión visual de los 34 clips. La pulsación nativa automatizada de Q no dio una confirmación concluyente; las activaciones y el regreso se validaron con entrada virtual del Input System y mediciones de pose. La advertencia previa de BoxCollider de la arquitectura permanece fuera de este cambio. Hit/Death siguen sin disparadores automáticos de gameplay y Police sigue sin clip específico de disparo.

## Monstruo único local — 01/11/2026

Esta petición autoriza un único monstruo con portales entre cuatro zonas y trampas de oso, y aturdimiento de 6 segundos por parry o disparo. Sustituye para este prototipo la selección de monstruos separados de la sección 11 del GDD. Los cuatro destinos fijos no son el sistema anterior de colocar dos portales activos. Se registra la diferencia sin reescribir el GDD ni seleccionar una solución de red.

### Recursos e integración

- Los seis FBX de `Assets/Characters/Monster/MonsterAnimations` contienen una malla de 38.506 vértices, skinning con 46 huesos y una jerarquía Mixamo coincidente. `Monster_Iddle.fbx` es el modelo riggeado; el FBX original de Tripo permanece intacto.
- `MonsterSetup` configura los importadores mediante APIs de Unity: Idle crea su Avatar Humanoid válido y los otros cinco copian esa referencia real y su descripción humanoide. No se escriben referencias YAML a mano. Se conservan todos los fotogramas. Reposo, caminar, correr y aturdimiento son ciclos; ataque e impacto no lo son. Rotación e Y se hornean en la pose; XZ conserva extracción, con Apply Root Motion desactivado en el Animator.
- El controlador `Monster.controller` tiene Idle, Walk, Run, Attack, Hit y Stunned con sus seis clips reales. `MonsterAnimationDriver` selecciona y mezcla estados, lee velocidad física y no desplaza el objeto. HitReaction precede al ciclo de aturdimiento.
- `Monster.prefab` usa Rigidbody dinámico, rotación física bloqueada, interpolación y detección continua. La integración inicial utilizó cápsula de 2 m y radio de 0,5 m, con normalización nominal del visual por bounds; las medidas de vértices y el ajuste actual se documentan en «Escala del monstruo y serie local por rondas». Caminar a 4 m/s y correr a 6 m/s son valores iniciales configurables, pendientes de equilibrio manual.
- `MonsterBodyURP.mat` reutiliza la textura BaseColor original sin sobrescribir materiales ni texturas importados. `BearTrap.prefab` contiene base, mecanismo y dos mandíbulas dentadas hechas con primitivas y un material metálico URP propio.

### Responsabilidades y controles provisionales

| Componente | Responsabilidad |
|---|---|
| MonsterInput | WASD, Shift izquierdo, ratón libre, clic izquierdo para atacar, 1–4 para zona, Q para portal, F para trampa; Escape libera/recaptura el cursor |
| MonsterMotor | Velocidad horizontal del Rigidbody, orientación visual y bloqueos por aturdimiento, canalización y estado de partida |
| MonsterAttack / MonsterCombatBinding | Un impacto diferido por ataque y enlace al LocalCombat del rival; sin duplicar heridas, protección, capturas ni victoria |
| MonsterAnimationDriver | Reproducción de clips; Root Motion desactivado |
| MonsterAbilities / MonsterDestination | Solicitudes, recargas, colocación y destinos de escena comprobados contra Physics |
| LocalMonsterStatus | Único aturdimiento; el prefab móvil fija 6 s e ignora intentos adicionales mientras está aturdido |
| BearTrap / SurvivorRestraint / TrapEscapeState | Activación, bloqueo independiente y liberación mediante pulsación continua |
| MonsterHUD | Estado, controles, zona seleccionada, recargas, trampas y resultado local |

`FollowCamera` conserva el seguimiento, giro y acercamiento por obstáculos existentes. Consume la entrada del monstruo cuando ese es su objetivo, sin añadir acciones de ataque a SurvivorInput. La cámara inicial mantiene 3,5 m de distancia y el FOV existente de la escena.

El ataque solicita `LocalCombat.TryAttack` una sola vez tras 0,3 s configurables; conserva el alcance previo de 1,8 m, la comprobación de obstáculos, la herida al primer impacto, captura al segundo y victoria a la tercera captura. Tiene recuperación mínima configurable de 1 s. El ajuste fino entre el impacto físico y el contacto de la animación requiere revisión manual. No se implementa IA. El monstruo móvil no puede moverse ni atacar durante el aturdimiento; la duración no se acumula ni se reinicia. Los monstruos inmóviles de pruebas anteriores conservan sus duraciones originales porque no tienen la sobrescritura de 6 s.

### Portales

1–4 seleccionan Piso 1, Piso 2, Jardín o Sótano; Q canaliza durante 1 s. Mientras canaliza no puede moverse ni atacar. Se valida suelo, pendiente, soporte alrededor de la huella y espacio completo de la cápsula al solicitar y nuevamente al completar. Un destino inválido o que se bloquee cancela la llegada. La recarga inicial es 22 s tras completar. La posición física y velocidades se actualizan mediante Rigidbody. Hay una señal visual provisional; no se reutilizan los sonidos de teclado de puzles como si fueran sonidos de portal.

En `MonsterTestScene` las ubicaciones proceden del spawn y de rutas existentes de los constructores/pruebas; se validaron en Unity, no se eligieron coordenadas sin inspección:

| Zona | Punto de suelo aproximado |
|---|---|
| Piso 1 | (0; 0; 0) |
| Piso 2 | (-7; 5,6; -7) |
| Jardín | (30; 0; 0) |
| Sótano | (-16; -5,6; 40) |

`Logs/MonsterPortalPlacement.txt` registra las comprobaciones de colocación. En otra escena hay que colocar cuatro objetos MonsterDestination, asignar sus zonas y enlazarlos en el array de MonsterAbilities. El prefab no contiene coordenadas ni referencias a escenas. No se ha validado una ruta caminada completa desde cada llegada hasta todos los puntos del mapa.

### Trampas

F canaliza 1,5 s para colocar delante del monstruo, sobre suelo plano con soporte y volumen libres. Se revalida al completar. La colocación usa Rigidbody.position: el Transform interpolado puede seguir mostrando la zona anterior justo después de un portal. Máximo inicial: dos trampas activas; recarga: 18 s. Ambos son configurables. Una trampa se activa solo por un superviviente y no inflige heridas ni cuenta como captura.

SurvivorRestraint bloquea movimiento, carrera, cambios de postura, habilidades e interacciones, sin sobrescribir MovementLocked del combate. Conserva cámara y ratón. El HUD indica «Mantén clic izquierdo para liberarte». TrapEscapeState requiere 5 s continuos; soltar, liberar el cursor o perder el foco reinicia el progreso. Al terminar se libera el personaje y se desactiva el trigger. Una captura o fin de partida también libera el bloqueo; no se borran otras trampas al cambiar de día. Los objetos de la instancia local se descartan con la escena/partida. El reinicio de ronda/serie se incorpora en LocalSeriesSession, descrito más abajo; no hay persistencia entre sesiones.

Los cambios en supervivientes son guardas pequeñas: consulta de IsRestrained en el motor, postura, habilidades y despacho de interacciones, y lectura mantenida del clic. No se cambian velocidades, heridas, Avatars, FBX, controles de habilidades ni el controlador compartido de animaciones. Police sigue sin animación específica de disparo.

### Escena y comprobación manual

Se crea `Assets/Scenes/MonsterTestScene.unity` como copia independiente de la mansión. MansionScene, GameplayTestScene y SampleScene no se guardan ni se reconstruyen. El monstruo aparece en el spawn existente; la Duelista permanece como objetivo pasivo en una posición validada. Referencias inactivas de exploración permiten reutilizar LocalCombat sin crear puzles ni salidas funcionales nuevos. No se implementa selección de personajes definitiva.

Para probar manualmente: abrir MonsterTestScene y entrar en Play Mode. Recorrer con WASD/Shift/ratón, atacar con clic izquierdo y probar 1–4/Q y F. En `Tools > Monster > Manual Preview`, las opciones Control Monster/Duelista/YoungBoy/Police cambian el control solo en la instancia de Play Mode. Cuando se controla al superviviente, Enter solicita el ataque animado del monstruo inmóvil para ensayar parry y heridas; no es IA ni control multijugador. Se pueden colocar trampas como monstruo y cambiar al superviviente para pisarlas. El cambio de personaje de esta herramienta reinicia su configuración de habilidad y no representa un flujo definitivo de partida. Al salir de Play Mode no se guardan estos cambios.

`Tools > Monster > 3 Run Monster Play Mode Checks` ejecuta pruebas físicas y de entrada virtual, clips completos con movimiento real de huesos, ataques, aturdimiento y recuperación, cuatro llegadas, destinos bloqueados, colocación/recarga/límite de trampas y liberación real de los tres supervivientes. Usa un suelo temporal de aislamiento; no certifica todas las escaleras, habitaciones o puertas de la mansión. El informe queda en `Logs/MonsterChecks.txt`. La opción Diagnostics permite aislar entrada y ataque. La prueba separa sus dispositivos virtuales del ratón físico del Editor para evitar que un clic de menú inicie un ataque antes del caso.

Pendientes de revisión manual: contacto de golpe, encuadre y visibilidad del modelo, manos/pies, ambas escaleras, rutas estrechas, lectura de la trampa y efectos de portal. No hay sonido adecuado específico de estas habilidades, implementación de red ni validación con dos clientes. La futura autoridad deberá validar ataques, aturdimiento, canalización, llegadas, trampas y pulsación de escape; no bastará con aceptar eventos del cliente.

### Resultado de validación de este bloque

En Unity `6000.5.6f1` se ejecutaron 67/67 comprobaciones del monstruo, 30/30 de la suite existente de habilidades de supervivientes y 67/67 de pose final/retorno a locomoción de los tres supervivientes, sin fallos. El conjunto del monstruo incluye entrada virtual real de clic izquierdo, WASD/Shift, selección 1–4/Q y F; rechazo de llegada bloqueada durante la canalización; cámara con obstáculos y control por ratón mientras los tres supervivientes están atrapados. Los seis clips del monstruo se evaluaron completos y se midió movimiento de huesos usados por el SkinnedMeshRenderer. No son pruebas manuales de una partida ni validación de red.

Se observaron el monstruo y los tres supervivientes renderizados con sus materiales y HUD en la vista Game de la copia de la mansión. Se ejecutaron las opciones de previsualización de Duelista, YoungBoy y Police sin guardar cambios; no se realizó un recorrido manual con esos personajes. La pulsación nativa automatizada de F no produjo una confirmación concluyente; no se cuenta como prueba superada. La colocación/control se verificó con entrada virtual y Physics. La auditoría estática `Logs/MonsterReferenceAudit.txt` comprobó existencia de GUIDs del prefab, trampa, controlador, materiales y referencias añadidas respecto a MansionScene; no certifica todos los fileID ni la calidad visual.

Las primeras ejecuciones detectaron la consulta de colocación sobre Transform interpolado y contaminación de la prueba por clics nativos del Editor. Se conservaron los informes anteriores en Logs; se corrigió la consulta para usar Rigidbody.position y se aislaron los dispositivos de prueba. Un error inicial de la herramienta de inspección al consultar un Animator ausente en el modelo estático también fue corregido; el registro histórico no se limpió. Las últimas ejecuciones no añadieron errores de compilación ni referencias rotas. La advertencia previa de BoxCollider con escala negativa en la arquitectura permanece pendiente y no se ocultó.

## Escala del monstruo y serie local por rondas — 01/11/2026

### Medidas y ajuste físico

Se midieron vértices de las mallas skinned con el Idle evaluado en tiempo 0 mediante Playables. BakeMesh usa compensación de escala; no se confunden los bounds de importación ni se cuenta dos veces la escala del modelo. Las medidas dependen de esa pose de referencia y no equivalen a la altura anatómica sin ropa/accesorios.

| Personaje | Altura visual de referencia |
|---|---:|
| Duelista | 1,6622 m |
| YoungBoy | 1,7447 m |
| Police | 1,6990 m |
| Monstruo antes | 1,7247 m |
| Monstruo después | 2,0424 m |

El objetivo es 1,2 veces la media de los supervivientes (1,7020 m), conservando proporciones mediante escala uniforme del visual. El prefab Monster mantiene escala raíz 1 y radio de cápsula 0,5 m; su altura pasa a 2,0924 m y el centro sube aproximadamente 0,0462 m para conservar el apoyo inferior. El visual se alinea con ese apoyo y se eleva el pivote de cámara según el aumento visual. Se mantienen cámara a 3,5 m, velocidades 4/6 m/s, alcance de ataque 1,8 m, Avatar, controlador y Apply Root Motion desactivado. No se cambian FBX, importadores ni supervivientes.

Los cambios del prefab se heredan al abrir las escenas que lo utilizan; no se reescriben los archivos de escenas anteriores. La colocación de trampas tiene en cuenta el centro de la cápsula. La comprobación de destinos ya consideraba altura y centro. Informe: `Logs/MonsterHeightAdjustment.txt`. La valoración manual en escaleras, vanos, pies y encuadre sigue siendo necesaria.

### Terminología y reglas

La «partida por rondas» solicitada se corresponde con la **serie** del GDD; cada ronda es una **partida** del GDD y puede contener sus días. Se conserva esta distinción internamente: SeriesState lleva resultados e identidades de jugadores; LocalCombatState mantiene heridas, días, capturas y victoria de la ronda actual.

- Primera ronda: la autoridad local asigna aleatoriamente qué jugador es superviviente; el otro es monstruo.
- Segunda ronda: intercambio obligatorio de roles, con estado de ronda nuevo.
- Si el mismo jugador gana las dos primeras, termina la serie por dos victorias consecutivas.
- Si gana una cada uno, hay tercera decisiva con una nueva asignación aleatoria. Su ganador gana la serie, aunque sus victorias no sean consecutivas; esta excepción está explícita en la petición y coincide con el GDD.
- El escape válido gana la ronda para la identidad asignada al superviviente. Tres capturas ganan para la identidad asignada al monstruo. Una captura aislada termina el día, no la ronda.
- No hay derrota por tiempo: no está definida ni implementada y el GDD descarta el cronómetro fijo.

### Componentes y autoridad

- `Assets/Scripts/Core/Series/SeriesState.cs`: reglas C# sin Unity, UI, entrada, física o red. Estados explícitos Start, AssigningRoles, PreparingRound, Playing, RoundResult, SwitchingRoles, PreparingDecider y FinalResult. Registra un único resultado por ronda, rechaza resultados con número de ronda antiguo y conserva el marcador hasta Restart. La asignación aleatoria entra como dato de la autoridad, no como un sorteo independiente de cada cliente.
- `LocalSeriesSession`: adaptador de autoridad local. Usa Random.Range una vez al asignar roles y observa únicamente el resultado del LocalCombat existente. No contiene reglas de movimiento ni reimplementa heridas/escape. Prepara una instancia nueva de la plantilla inactiva por ronda y destruye la anterior; al empezar otra serie elimina también resultados y referencias de ronda.
- El cambio de día conserva la misma instancia: progreso de exploración, objetos, recursos y trampas siguen existiendo. Al cambiar de ronda se restauran las posiciones iniciales fijas del recorrido, objetos, puertas, heridas, capturas, recursos, habilidades y aturdimiento mediante componentes nuevos. Las trampas nuevas pertenecen al contenedor de la ronda y se desactivan con él antes de su destrucción. No se implementa generación aleatoria de objetos ni guardado entre sesiones.
- `SeriesHUD`: interfaz compacta de ronda, rol observado, victorias, resultados, intercambio, decisiva y nueva partida. Lee el estado y envía solicitudes; no decide ganadores. Los HUD de habilidades se conservan. Solo en la nueva escena se sustituye la presentación antigua del recorrido por indicaciones compactas en este panel para evitar solapamientos.
- `FollowCamera.Bind` permite cambiar el objetivo conservando el seguimiento y la protección por obstáculos. LocalCrouch expone su pivote. MonsterMotor tiene un bloqueo de sesión independiente del aturdimiento. No se cambia el motor físico del superviviente ni las velocidades.

En red, la autoridad futura deberá resolver las condiciones de victoria, identificar la serie, validar el número de ronda, sortear roles una sola vez, publicar resultados y coordinar el reinicio del mundo. Los métodos locales no demuestran sincronización ni protección frente a clientes maliciosos. Photon Fusion 2 continúa sin instalar ni seleccionar como decisión definitiva.

### Escena y herramientas locales

`Assets/Scenes/LocalSeriesTestScene.unity` reutiliza el recorrido real de llave, puerta y salida de SurvivorAbilitiesTestScene, sustituyendo el rival provisional por el prefab del monstruo. La plantilla permanece inactiva y nunca se juega directamente. Esta escena independiente permite verificar el flujo sin fingir que los puzles o las dos salidas visuales de la mansión ya tienen una cadena de escape completa.

1. Abrir LocalSeriesTestScene y entrar en Play Mode. Pulsar Continuar para recorrer inicio, asignación y preparación hasta empezar la ronda.
2. F1/F2, o `Tools > Local Match > Observe Player 1/2`, alternan la identidad de jugador observada y el único conjunto de controles activo. No son dos jugadores simultáneos ni conexiones de red. Se conservan WASD/Shift/ratón y los controles propios de cada rol.
3. Como superviviente, recoger con E, abrir la puerta e interactuar con la salida con clic izquierdo. Como monstruo, atacar con clic izquierdo. Enter, al observar al superviviente, solicita un ataque animado del rival para probar defensas; es una herramienta local sin IA.
4. Tras el resultado, Continuar muestra el intercambio o la decisiva y prepara la siguiente ronda. Nueva partida aparece en el resultado final.
5. `Tools > Local Match > Observed Player Survivor` permite asignar Duelista, YoungBoy o Police al perfil de la identidad observada para las pruebas de Editor. El perfil se aplica cuando esa identidad es superviviente y se conserva entre rondas durante esa ejecución. Cambiarlo a mitad de ronda reinicia la habilidad como la herramienta de prueba anterior; no es una selección competitiva definitiva ni una función disponible en builds.

`Tools > Local Match > 4 Run Rules and Round Lifecycle Checks` ejecuta casos de reglas y pruebas de Play Mode con los componentes reales. Informe: `Logs/LocalSeriesChecks.txt`. Las acciones del recorrido se solicitan por API con comprobaciones físicas de alcance/visibilidad; no son una partida manual con teclado y ratón. Debe complementarse con las regresiones de monstruo, habilidades y pose final existentes.

Validación de este bloque en Unity `6000.5.6f1`: **80/80** comprobaciones de serie y ciclo de rondas, **67/67** regresiones del monstruo ya ampliado y **67/67** de pose final/retorno de habilidades de los tres supervivientes. Se ejercitaron resultados por escape real y tres capturas reales, dos victorias consecutivas, decisiva, asignaciones aleatorias iniciales/decisivas (100 muestras de la autoridad local, sin pretender demostrar equidad estadística), resultados duplicados/antiguos rechazados y dos reinicios completos. Antes de reiniciar se gastó munición y se activó aturdimiento; se verificó una instancia nueva con estados limpios y la eliminación de un objeto de trampa temporal perteneciente a la ronda. La colocación de trampas y sus recargas se validaron en la regresión del monstruo. No se detectaron errores nuevos de compilación ni referencias rotas en estas ejecuciones.

Pendientes: partida manual completa con ambos roles y los tres perfiles, revisión visual de pies/impacto/cámara del monstruo ampliado en escaleras y puertas, integración con el escape completo de la mansión y pruebas de red. Las escenas previas, FBX, Avatars y recursos de los supervivientes, GDD, paquetes y ProjectSettings se conservan. Los valores de velocidad, alcance y escala siguen sujetos a ajuste de equilibrio autorizado; no existe una nueva decisión de tiempo de derrota pendiente para que funcione este prototipo.

Se revisaron visualmente Inicio, Asignación, Preparación y la ronda activa mediante los botones de la interfaz; se observó el monstruo ampliado junto a la Duelista. La pulsación nativa automatizada de F2 no dio una confirmación concluyente y no se cuenta como superada; F1/F2 sí se comprobaron mediante teclado virtual en la suite. El control por API también fue comprobado. No se realizó una partida humana completa ni un recorrido manual de la mansión.
