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
