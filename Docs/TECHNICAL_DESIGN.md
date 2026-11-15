# Diseño técnico inicial — I Refuse to Believe

## Piezas focales de la mansión

`MansionEscapeScene` incorpora nueve muebles nuevos construidos con geometría y materiales existentes. El taller recibe un banco iluminado, las galerías reciben exhibiciones distintas, la biblioteca una estantería alta, el estudio un escritorio, la cocina y el depósito estanterías de provisiones y dos dormitorios armarios abiertos. El altar existente recibe un retablo y textiles. El estudio privado recibe un panel de planos sobre su aparador. Estos dos últimos acabados mantienen la huella física existente.

Se conservan los 46 soportes y 11 accesos. Cada mueble nuevo tiene un collider ajustado y solo se conservó al validar la accesibilidad. Pasaron 180 comprobaciones de integración. Las comparativas usan cámaras fijas con los encuadres anteriores y una aproximación a tercera persona con el personaje visible y acortamiento ante obstáculos. Los informes están en `Logs/MansionLandmarks.txt`, `Logs/QualityLandmarks`, `Logs/QualityLandmarksBeforeThird` y `Logs/QualityLandmarksThird`. Queda pendiente el recorrido manual, especialmente la vista del altar desde el pasillo.

## Composición de mobiliario en la mansión

La pasada de mobiliario en `MansionEscapeScene` edita 97 objetos existentes en 21 estancias y sectores. Cada composición conserva piezas acordes con su función, como utensilios y reservas en cocina, servicio de té en salones y cajas y baúles en depósitos. En capilla, vestíbulo y rellano se reducen las capas de mobiliario secundario. Los adornos repetidos quedan inactivos en la escena para poder recuperarlos. Los accesorios recolocados se apoyan en las superficies medidas de los muebles existentes.

`MansionFurnishingPass` protege los mecanismos y los soportes de objetos. La validación física comprobó los 46 soportes y 11 accesos a mecanismos. Pasaron 180 comprobaciones de integración, incluidas las dos rutas de escape. Las 23 vistas comparables están en `Logs/QualityViewsFurniture`. Queda pendiente revisar a pie la composición desde los recorridos de juego.

## Renovación visual de la mansión · bloque 2

La pasada de ambientación se guarda en `MansionEscapeScene`. En el sótano, Reservas, Taller y Paso de servicio combinan placas físicas, conducciones decorativas y temperaturas de luz distintas. Las galerías oeste y este, la cámara norte y el estudio privado se diferencian mediante rótulos, iluminación y relieve reutilizado. Las placas se apoyan en superficies encontradas desde los puntos de aproximación existentes. Las dos salidas tienen rótulos distintos y una luz de alcance corto sin sombras por puerta.

Las llaves, el martillo, el fusible y la nota reutilizan sus modelos con variantes de material de baja emisión. Las cajas fuertes y el generador tienen placas. Las marcas en los soportes identifican superficies de búsqueda y permanecen visibles aunque el soporte esté vacío. Las letras se dibujan en el mundo con oclusión por profundidad. El conjunto visual carece de colliders propios.

Se retocaron 14 luces existentes y se añadieron dos. La auditoría registra 95 luces, una con sombras, y 2864 colliders, la misma cantidad que antes. Las 180 comprobaciones de integración pasaron, incluidas accesibilidad de soportes, teclados independientes y escape por ambas rutas. Se renderizaron las 23 zonas desde los mismos puntos de las vistas anteriores. Quedan pendientes el recorrido humano, la lectura de placas desde ángulos oblicuos y la medición de rendimiento. Los informes están en `Logs/MansionAtmosphere.txt`, `Logs/QualityViewsBlock2`, `Logs/ProjectQualityAudit.txt` y `Logs/MansionEscapeChecks.txt`.

## Renovación local · flujo de serie y revisión técnica

La entrada para jugar es `MansionEscapeScene`. En la preparación, el jugador asignado como superviviente elige a Duelista, YoungBoy o Police. La elección queda asociada a su identidad durante la serie. Al iniciar la ronda, la sesión toma el visual y el conjunto de animación del prefab existente y conserva el actor, el Rigidbody y las referencias de la mansión. Iniciar una nueva serie restablece las elecciones. Esc libera el cursor y el HUD ofrece un botón para entregar el control al otro jugador. El modo local comparte un único conjunto de controles.

El menú muestra sorteo, preparación, intercambio, ronda decisiva y resultados con la causa de victoria. La interfaz solicita transiciones a `LocalSeriesSession`, que sigue usando `SeriesState`. El generador alimenta los dos teclados y la aceptación del código sigue siendo individual. El panel de exploración admite desplazamiento y borra las cifras parciales al cambiar de teclado. El aviso de trampa aparece separado del panel de habilidad y solo se muestra al controlar al superviviente atrapado.

Los teclados usan los tres clips existentes de `Assets/Puzzles/Keypad/Sounds` para pulsación, aceptación y rechazo. Se reproducen desde el mecanismo con volumen 0,25 y caída de distancia entre 1 y 8 m. El sonido es presentación local. Para continuar el trabajo de audio faltan pasos por superficie, respiración, impactos, ataques, puertas, objetos, portales, trampas, ambiente y capas de música.

El collider de la pared espejada del bloque `Existing shell gaps - repaired` conserva el volumen físico en las tres escenas de mansión. Se movió a un contenedor con escala positiva. En la comparación del Editor coincidieron centro, tamaño y los puntos más cercanos de las muestras. Se conserva el collider original del prefab en su estado inactivo.

En `Tools > Quality Review` están la auditoría de escenas, la ejecución de regresiones y las vistas desde los puntos de acceso de las 23 zonas. Los informes quedan en `Logs`. La auditoría cuenta 93 luces en la mansión con una sola luz con sombras. El inventario de luces y renderizadores sirve para orientar una medición posterior con el Profiler. Las vistas dejan como prioridades de arte el contraste de los objetos en el sótano, la lectura de las salidas y la diferenciación de las alas superiores.

## Estado y alcance

- Editor: Unity `6000.5.6f1`.
- Plataforma objetivo: PC con Windows.
- Lenguaje: C#.
- Este documento describe una arquitectura inicial alineada con `Docs/GDD.md` y `Docs/ROADMAP.md`.
- Photon Fusion 2.0.13 Host Mode es la solución aprobada. El bloque inicial integra salas y preparación; la sincronización de gameplay permanece pendiente.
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

Pendientes: partida manual completa con ambos roles y los tres perfiles, revisión visual de pies/impacto/cámara del monstruo ampliado en escaleras y puertas y pruebas de red. La integración local con el escape completo se describe en el siguiente bloque de MansionEscapeScene. Las escenas previas, FBX, Avatars y recursos de los supervivientes, GDD, paquetes y ProjectSettings se conservan. Los valores de velocidad, alcance y escala siguen sujetos a ajuste de equilibrio autorizado; no existe una nueva decisión de tiempo de derrota pendiente para que funcione este prototipo.

Se revisaron visualmente Inicio, Asignación, Preparación y la ronda activa mediante los botones de la interfaz; se observó el monstruo ampliado junto a la Duelista. La pulsación nativa automatizada de F2 no dio una confirmación concluyente y no se cuenta como superada; F1/F2 sí se comprobaron mediante teclado virtual en la suite. El control por API también fue comprobado. No se realizó una partida humana completa ni un recorrido manual de la mansión.

## Exploración, acertijos y dos salidas — 02/11/2026

### Alcance y reglas autorizadas

`MansionEscapeScene` es una escena independiente basada en la mansión conservada en `MonsterTestScene`, con su arquitectura, muebles, personajes y portales. No sustituye ni guarda cambios en MansionScene, MonsterTestScene, LocalSeriesTestScene, GameplayTestScene o SampleScene. La plantilla de mansión está inactiva en edición; la autoridad local la instancia al preparar cada ronda.

Cadena aprobada explícitamente: llave 1 distribuida en la mansión → caja fuerte de biblioteca → llave 2 → caja fuerte del estudio privado superior → llave 3. El martillo, el fusible y la nota se distribuyen fuera de las cajas fuertes. Las dos llaves de cajas fuertes, la llave final, el martillo y la nota se conservan; solo se consume el fusible al instalarlo. No se han añadido curación, IA, nuevas habilidades ni reglas de combate.

El generador existente del sótano recibe el fusible y habilita las cerraduras eléctricas. La combinación es de cuatro cifras, admite ceros iniciales y se genera una vez por ronda. El texto de la nota y ambos teclados consultan la misma combinación: no existen códigos separados. La nota debe haberse recogido para habilitar el escape. El inventario no tiene límite ni función de descarte en este bloque; seleccionar un objeto permite consultarlo, pero no obliga a seleccionarlo para utilizarlo en un mecanismo compatible.

Ambas salidas físicas consultan los mismos requisitos globales: ambas cajas abiertas, tres llaves obtenidas, nota recogida y electricidad. La combinación es la misma, pero cada teclado conserva su propio estado de código aceptado; introducirla en uno no completa el otro. Cada puerta exige su propio teclado resuelto y conserva sus propias tablas y estado de apertura. El mismo martillo permite retirar las tablas originales de cualquiera de ellas. Abrir una no consume la llave ni deshabilita la otra. Tras abrir una puerta, interactuar con la confirmación situada en su umbral completa el escape; no se construyó un nivel exterior adicional. La victoria utiliza `LocalCombatState.FinishEscape()` y el resultado lo registra `LocalSeriesSession`, sin un segundo marcador.

### Responsabilidades

| Componente | Responsabilidad |
|---|---|
| `Core/Exploration/MansionPuzzleState` | Reglas puras, inventario y progreso compartido de la ronda; apertura individual de las dos puertas. |
| `Core/Exploration/MansionSpawnPlan` | Asignación aleatoria con búsqueda y retroceso, máscaras de tipo y rechazo de soportes duplicados; permite repetir solo si no hay otra distribución válida. |
| `MansionPuzzleWorld` | Autoridad local: valida solicitudes, alcance, línea de visión, rol observado, captura/trampa, recogidas y mecanismos; genera distribución y código. |
| `MansionPuzzleTarget` | Referencias de un recogible o mecanismo, punto de interacción, aproximación y bloqueos físicos específicos. |
| `MansionSpawnPoint` | Habitación, transform/rotación, soporte, máscara de objetos permitidos, aproximación y ocupación. Gizmos verdes/rojos/amarillos. |
| `MansionWalkability` | Muestreo físico conservador y conexiones por barridos de cápsula desde el punto inicial. |
| `MansionPuzzleHUD` | Inventario, consulta de nota, indicaciones y teclado numérico provisional. No decide victorias. |
| `MansionEscapeSetup` / `MansionEscapeChecks` | Construcción explícita de copia independiente, revalidación de puntos y comprobaciones de Play Mode. |

Se reutiliza `SurvivorInteractor`: E solicita recoger, clic izquierdo solicita usar el mecanismo cercano y la rueda cambia el objeto seleccionado. La lectura de controles, el Rigidbody, cámara, agachado, Animator y habilidades no se reemplazan. El teclado de código libera temporalmente el cursor y suspende la entrada del superviviente; al cerrar o aceptar recupera el control. Una captura cierra el panel y debe recuperar la entrada al comenzar el día siguiente. No se permite recoger o utilizar mecanismos estando atrapado, durante una captura, al observar al monstruo o tras el resultado.

Los scripts de interacción y HUD del recorrido antiguo se deshabilitan únicamente en la nueva copia. `LocalExploration` se conserva como referencia del adaptador de combate anterior, sin controlar los acertijos nuevos. El HUD de habilidades permanece y el de exploración utiliza una zona separada de pantalla.

### Distribución y validación

Hay **46 soportes visibles, dos por cada una de 23 zonas**:

| Grupo | Zonas con dos puntos cada una | Total |
|---|---|---:|
| Planta baja | Study, Library, Chapel, Kitchen, Central Hall, Rear Hall, Lounge, Dining Room, Greenhouse | 18 |
| Planta superior | Guest Bedroom, Upper Landing, Private Lounge, Private Study, Archive, Store Room | 12 |
| Alas | West upper gallery room, East upper gallery room, Front lower antechamber, Front upper chamber | 8 |
| Exterior | Patio | 2 |
| Sótano | West storage, East storage, Circulation | 6 |

Se añadieron pequeños pedestales de madera/hierro en ubicaciones libres, fuera de ejes centrales y aproximaciones a mecanismos. No se movieron paredes ni muebles existentes. Las llaves 2 y 3 se revelan sobre la carcasa de sus cajas como presentación provisional, con soporte físico comprobado; no se vació ni reconstruyó el interior de los modelos. Los cuatro objetos libres se asignan a soportes distintos, con una distribución diferente a la ronda anterior cuando hay alternativas. La autoridad conserva únicamente la firma anterior y el código anterior para evitar repeticiones inmediatas, no el inventario ni los mecanismos. No se promete que nunca se repita una distribución histórica. Si se restringen las máscaras, el planificador retrocede para no consumir el único punto válido de otro objeto; si solo existe una distribución válida, puede reutilizarla.

Antes de iniciar una ronda se comprueban soportes, espacio, cantidad de zonas/puntos, mecanismos necesarios y acceso físico. El grafo utiliza muestras de suelo de 1 m y barridos conservadores con radio 0,52 m, ignorando únicamente a los actores. Rechaza puertas/paredes y desniveles no conectados; no es un NavMesh ni una certificación de recorrido humano continuo. La cadena es acíclica: todas las posiciones libres y aproximaciones se comprueban con las cajas y salidas cerradas. Los objetos pequeños y sus efectos no añaden colliders que bloqueen recorridos.

Si una validación falla, la autoridad no entra en Ronda en curso y muestra el motivo; la copia fallida se desactiva. No se habilita una ronda incompleta ni se ocultan errores. Los puntos válidos se comprueban de nuevo al preparar cada ronda; un cambio posterior de geometría requiere revalidación. La captura no recrea la raíz y conserva todos los avances. La siguiente ronda instancia la plantilla original, cerrando cajas/puertas, restableciendo tablas, generador, código, inventario y objetos. El marcador de serie pertenece a la autoridad exterior.

### Recursos reutilizados y provisionales

Llaves: `Puzzles/KeysLocks/key_lock/prefab/prf_key_01.prefab`, con tres copias de material identificables. Martillo: `Puzzles/Hammer/Model/hammer.prefab`. Se mantienen los modelos existentes de cerraduras y teclados en ambas salidas, las cajas fuertes y el generador propios de ModelsHome, las tablas y las puertas arquitectónicas originales de la copia. Solo se crearon materiales nuevos bajo `ModelsHome/Escape`; los originales y sus texturas no se sobrescriben.

Fusible: cuerpo cerámico, dos terminales metálicos y etiqueta mediante primitivas; al instalarlo aparece en el generador. Nota: papel provisional mediante primitiva; el código se lee en el inventario. Pedestales: primitivas de madera y hierro. La rotura de tablas genera fragmentos visuales breves sin colisión, manteniendo desactivadas las tablas reales. No se descargaron modelos ni se instalaron paquetes.

### Agregar habitaciones o puntos

1. Trabajar en MansionEscapeScene fuera de Play Mode y conservar el trabajo antes de editar. Activar temporalmente su plantilla para inspeccionar la geometría.
2. Crear un soporte físico apropiado y un objeto con `MansionSpawnPoint`: `room` debe identificar inequívocamente la zona, `support` referencia su collider, el transform marca posición/rotación del objeto y `approach` marca el suelo donde puede situarse el personaje. La máscara `allowedItems` utiliza los seis bits del enum; 63 permite todos.
3. Añadir el punto al array `MansionPuzzleWorld.points`. Mantener al menos dos soportes distintos por zona, separados y alejados de puertas, escaleras, mecanismos y pasos importantes. Al agregar una zona, incrementar `expectedRoomCount`. Si está fuera del área existente, ampliar `navigationBounds` en el Inspector.
4. Ejecutar `Tools > Mansion Escape > 3 Validate Edited Spawn Points`. Valida accesos y soportes, actualiza sus indicadores y guarda solo esta escena si pasan. Restablecer la plantilla inactiva para el flujo de rondas. Los Gizmos son ayudas, no sustituyen esta validación.
5. Si una aproximación no admite la cápsula, revisar su posición o ejecutar `5 Fit Spawn Approaches To Character Capsule`, que ajusta solamente los marcadores de aproximación y, cuando procede, la cara de interacción. Revalidar después. `4 Align Safe Rewards To Existing Supports` alinea las recompensas con las carcasas existentes; no modifica los modelos originales.
6. Ejecutar `2 Run Puzzle And Round Checks` y recorrer manualmente la zona en ambos sentidos con los personajes. Una superficie aparentemente válida no demuestra por sí sola acceso o legibilidad.

### Verificación y pendientes

Informes: `Logs/MansionEscapeAuthoring.txt`, `Logs/MansionEscapePointValidation.txt` y `Logs/MansionEscapeChecks.txt`. Las pruebas combinan reglas puras y Play Mode con física real, interacciones por API, recolocación del actor y entrada virtual. Se conservan los primeros informes fallidos y las ejecuciones intermedias; no representan resultados finales.

Ejecución final: **156/156 comprobaciones** de reglas y Play Mode, incluidos 100 planes con semillas distintas, máscaras restrictivas, distribución única, rechazo de asignación imposible y rechazo de una ronda con un punto inválido. Este último caso emite deliberadamente un diagnóstico de error esperado; no representa un fallo de la suite. Se probaron cuatro preparaciones válidas de mansión, tres perfiles, escapes por ambas rutas, puertas físicas cerradas/abiertas con cápsula de radio 0,52 m, entrada virtual E/clic/rueda, dos capturas con persistencia (una con el panel abierto), restauración de controles, bloqueo por trampa/rol y reinicio completo. Regresión del recorrido anterior: **80/80** comprobaciones de LocalSeriesChecks. No se declara completado un recorrido humano ni la validación en red.

Se abrió la escena en Unity y se utilizaron los botones reales para avanzar por inicio, asignación y preparación; se observaron la mansión activa, ambos personajes y el cambio de rol mediante el menú de prueba. Se revisó visualmente que el HUD de exploración y el de habilidades ocupan áreas separadas. Esto no incluye un recorrido manual completo ni una revisión visual de todos los modelos o de todas las pantallas del acertijo.

Prueba manual: abrir MansionEscapeScene, entrar en Play Mode y pulsar Continuar hasta preparar ronda. Observar al superviviente mediante F1/F2 o los menús Observe Player. Buscar llave 1, abrir la caja de biblioteca, recoger llave 2, abrir la caja del estudio superior y recoger llave 3. Buscar martillo, fusible y nota; instalar el fusible en el generador del sótano; seleccionar la nota con la rueda; introducir sus cuatro cifras en un teclado. Romper las tablas y desbloquear cualquiera de las dos puertas; confirmar el escape en su umbral. Repetir por la otra ruta en una ronda nueva, verificar que cambian los objetos/código y que la captura conserva el progreso. Probar los tres perfiles con la herramienta de selección existente y ambos roles.

Quedan pendientes la revisión humana de búsqueda, cámara, apoyos de modelos, lectura de indicaciones en varias resoluciones y equilibrio de distancias/tiempo de búsqueda. La advertencia anterior de BoxCollider con escala negativa se conserva y no fue ocultada ni corregida en este bloque. No hay conexiones, sincronización, seguridad de autoridad remota ni pruebas con dos clientes; la futura red deberá validar comandos y sincronizar distribución, inventario, mecanismos, código y resultado desde una única autoridad.

### Corrección tras prueba manual: teclados independientes y reacción de impacto

La prueba manual del usuario confirmó el recorrido principal y señaló que el código se aceptaba globalmente. Se sustituyó ese booleano por dos estados consultados mediante `CodeAccepted(route)` y `SubmitCode(route, code)`. El generador, el único fusible, el inventario, la nota, la combinación y la cadena de cajas fuertes siguen siendo comunes. Energizar el generador permite utilizar ambos teclados; cada uno debe aceptar el código por separado. Abrir una puerta no abre la otra. La creación de una nueva instancia de ronda reinicia ambos teclados y ambas puertas. El HUD identifica principal/sótano y el panel indica qué salida se está operando. No se modificaron escenas, distribución, recursos de los puzles ni condiciones de victoria.

Los clips de impacto existían en `SurvivorAnimationSet`, pero no tenían un estado de reproducción ni una notificación de combate. `LocalCombat.HitReceived` se emite únicamente si `LocalCombatState.TryAttack` acepta un impacto. No se emite por fallos, defensa o protección. El daño, la velocidad y las capturas se registran antes de notificar la presentación, sin retrasar las reglas.

Se añadió `HitReacting` al Animator compartido y `Hit` a su capa de presentación Abilities. Tiene una transición inmediata; las transiciones de habilidades y retorno excluyen `HitReacting` para no sobrescribirlo. Cada Override Controller utiliza su propio Hit (HitReaction de Duelista, Hit de YoungBoy y Police). Los ocho estados base, sus condiciones, WalkNew y los clips especiales se conservan. Apply Root Motion continúa desactivado.

`SurvivorAbilityPresentation` mantiene el peso de esa capa solo durante una habilidad o reacción. Durante Hit, la base sigue recibiendo velocidad, agachado y herida reales de `SurvivorAnimationDriver`. Al terminar la reacción libera la capa y vuelve al estado base vigente. Una habilidad interrumpida visualmente no se reanuda por mantener activa su presentación anterior; una nueva activación sí puede presentarse. Cambiar la configuración del personaje descarta la reacción del perfil anterior; de lo contrario podía ocultar Dodge o Pistol Idle al cambiar de modelo durante Hit. Si llega otro impacto válido mientras aún se reproduce Hit, se reinicia esa reacción; los impactos rechazados no la reinician. Al cambiar de día se cancela la reacción de la captura anterior, sin prolongar la transición ni retener el control. No se introdujo una segunda gravedad de heridas: el prototipo conserva primer impacto con velocidad al 80 %, segundo impacto como captura y tercera captura como victoria del monstruo.

Herramientas: `Tools > Survivor Animation > Configure Valid Hit Reaction` aplica solo el estado, parámetro, condiciones y referencias de Hit mediante APIs de Unity; es idempotente y no reconstruye escenas. `Run Valid Hit Reaction Checks` comprueba combate real, estado/clip activo, tiempo y movimiento de los huesos finales de los tres modelos. La regresión `Run Final Pose and Ability Return Checks` espera el fin del nuevo Hit antes de comprobar locomoción herida; no elimina ni omite sus comprobaciones de poses.

Validación en Unity 6000.5.6f1: **169/169** comprobaciones de acertijos/rondas con los dos sentidos de resolución de teclados, apertura de ambas puertas, escapes por ambas rutas y reinicio; **36/36** de impactos reales, clips activos, movimiento de huesos, retorno a locomoción y captura con los tres perfiles; **67/67** de poses finales/retorno de habilidades y **30/30** de reglas e integración de habilidades. Las ocho referencias anteriores de cada Override Controller se conservaron, incluida WalkNew. Informes: `Logs/MansionEscapeChecks.txt`, `Logs/SurvivorHitChecks.txt`, `Logs/SurvivorFinalPoseChecks.txt` y `Logs/SurvivorAbilityChecks.txt`.

La primera regresión de habilidades detectó dos fallos visuales al cambiar de perfil durante Hit; se corrigió la conservación de la reacción anterior y se repitió la suite sin fallos. Ese informe se conserva en `Logs/SurvivorAbilityChecks-before-profile-hit-fix.txt`. No se modificaron FBX, Avatars, prefabs, escenas ni reglas de `LocalCombatState`. La verificación automatizada no sustituye una revisión visual humana del contacto del golpe, las transiciones en movimiento o la interfaz de ambos teclados. Repetir en MansionEscapeScene con cada superviviente: recibir un impacto en reposo/marcha/carrera/agachado, comprobar Hit y retorno, probar Q y una captura; en rondas nuevas resolver primero una salida y luego la otra, verificando los indicadores independientes.

## Flujo local conectado de preparación — 04/11/2026

`MainMenu.Play` crea `LocalStartFlow`, un coordinador persistente de presentación local. Conserva la misma instancia de `SeriesState` al atravesar la ceremonia, la introducción del monstruo, el cambio de jugador, la selección de superviviente y la entrada a `MansionEscapeScene`. No copia los resultados ni crea reglas alternativas de victoria.

La preparación es secuencial en un único dispositivo: el monstruo confirma, aparece una pantalla que solicita entregar los controles al superviviente y este elige explícitamente un personaje y confirma. Ambas confirmaciones son locales, sin conexiones de red. Solo entonces comienza una cuenta regresiva de tres segundos. El coordinador conserva nombres y perfiles por identidad; las vistas mantienen sus modos de demostración cuando se abren aisladamente.

Al cargar la mansión, `LocalSeriesSession` adopta el estado compartido y reutiliza su selección e inicialización existentes, incluidas las validaciones de acertijos. El historial de la distribución y el código anterior se conserva entre escenas para mantener el criterio existente de regeneración. Los cambios de día no cargan las pantallas de preparación ni reinician los acertijos.

Al continuar desde el resultado de una ronda, `SeriesState.Continue` decide el intercambio o la decisiva. Solo la primera ronda, una nueva serie y la decisiva solicitan una asignación aleatoria; el intercambio no sortea. La preparación de cada nueva ronda restablece ambas confirmaciones. El resultado final sigue usando el HUD existente. Abrir `MansionEscapeScene` directamente conserva la herramienta local previa.

No existe control simultáneo de dos jugadores, autenticación ni sincronización de disponibilidad. La conexión futura a Photon debe sustituir el origen local de las solicitudes y estados, sin convertir las animaciones en autoridad de roles o resultados. La selección y la disponibilidad de esta etapa no demuestran networking.

Validación del flujo conectado: `Tools > Local Match > 5 Run Connected UI Flow Checks` ejecuta las transiciones reales y botones en Play Mode, simula los resultados de ronda mediante la API de reglas y renderiza la UI a cuatro resoluciones. La última ejecución aprobó 96 comprobaciones. Se volvieron a ejecutar las suites existentes de serie (80) y mansión (180). No son partidas manuales ni pruebas de dos clientes. Informes y capturas en `Docs/UI/Previews` y `Logs`.

## Días, bolsa de tres espacios y presentación de ronda — 04/11/2026

Implementado en MansionEscapeScene sobre los sistemas existentes. LocalCombatState mantiene el único contador de días y el plazo de transición de un segundo; la presentación lee ese mismo plazo. Día 1 se presenta al comenzar; las dos primeras capturas presentan Día 2 y Día 3. La tercera finaliza la ronda sin Día 4.

RoundDaySpawns utiliza diez anclas dedicadas, dos en cada una de cinco habitaciones superiores. Valida suelo, cápsula y conectividad con MansionWalkability. El superviviente cambia aleatoriamente de ancla cuando existen alternativas y el monstruo vuelve a su origen. Un fallo físico bloquea el inicio/reanudación. No se reutilizan soportes de objetos ni se mueven muebles.

MansionPuzzleState es la única autoridad de inventario: tres espacios, sin colección paralela. Llave 1 y Llave 2 se consumen al abrir las dos cajas existentes; Llave 3 permanece para ambas puertas. SharedRequirements comprueba las cajas abiertas, energía, nota y llave final. Los teclados y puertas conservan sus estados independientes.

MansionPuzzleWorld implementa selección y confirmación de reemplazo. Valida el suelo y el volumen del objeto saliente en el XZ exacto del intercambio; si no hay posición segura, cancela toda la operación. Reutiliza el objeto físico original, sin duplicarlo. Inventario, objetos soltados y mecanismos persisten entre días; se regeneran mediante la inicialización existente de cada ronda.

MansionRoundUI y RoundUITheme presentan HUDs uGUI/TMP de ambos roles, tres espacios, recargas reales, munición, trampas, teclado, reemplazo y resultados según rol. Los HUD IMGUI permanecen como respaldo y se ocultan únicamente cuando la nueva presentación toma el control. Los resultados consultan SeriesState; no registran una segunda victoria. El flujo LocalStartFlow y sus reglas no se modifican.

Ver Docs/UI/RoundInterfaces.md para archivos, recursos, pruebas, capturas y pasos manuales. Las pruebas automatizadas verifican reglas y componentes en Play Mode; queda pendiente la aprobación artística y el recorrido humano completo. No se implementa networking ni se acredita compatibilidad con dos clientes.

## Corrección de HUD y cruce de salida — 08/11/2026

MansionRoundUI ancla los tres espacios abajo a la derecha y las habilidades circulares abajo a la izquierda; muestra una lista breve de objetivos arriba y retira los contadores de capturas/golpes. El relleno radial consulta las recargas reales. Las indicaciones contextuales son blancas.

LocalCombatState mantiene un único plazo: tras una captura, pausa de 1,2 s y tarjeta de 3 s; Día 1 dura 3 s. Los controles siguen bloqueados por la misma autoridad. No cambia daño, captura, victoria ni persistencia.

MansionPuzzleWorld detecta el cruce hacia fuera por cada umbral existente, sobre el suelo, antes del borde exterior sin soporte. Solo una puerta ya abierta admite escape; el segmento debe estar libre, dentro del ancho/altura del vano y no ser un teletransporte. Utiliza el mismo State.Escape y FinishEscape y detiene la velocidad; la serie registra un solo resultado. Se conserva el método de clic para compatibilidad de herramientas. No se modifican las escenas ni la arquitectura de la casa.

Ver Docs/UI/HUDCorrections.md para auditoría física, archivos y resultados. La prueba nueva usa W virtual y Rigidbody para los tres perfiles por ambas puertas. No sustituye una partida humana completa.

## Pulido de HUD y presentación del portal — 08/11/2026

MansionRoundUI reutiliza los recursos aprobados para placas de objetivos, marcador de dos jugadores, día y destinos de portal. El marcador lee nombres del coordinador local y victorias/ronda de SeriesState. La paleta introduce carbón frío, borgoña, oro moderado y verde espectral reservado al portal/completados. El inventario y las habilidades conservan sus esquinas y los avisos de interacción siguen blancos.

PortalZoneGlyph dibuja cuatro siluetas vectoriales originales en uGUI. MonsterAbilities expone únicamente IsPortalCasting y PendingPortalZone como datos de lectura: la UI muestra el destino comprometido mientras se abre el portal, aunque cambie SelectedZone. No se alteran autoridad, controles, destinos, tiempos ni validadores físicos.

Ver Docs/UI/HUDArtPolish.md. Validación repetida: 291 comprobaciones del HUD/ronda y 67 del monstruo sin fallos; 52 capturas finales en cuatro resoluciones y revisión visual de ambos roles y la apertura del portal. La aprobación artística y prueba humana siguen pendientes; no hay build ni networking acreditados.

## Captura con Death y selector inferior derecho — 08/11/2026

El selector de destinos conserva sus recursos y comportamiento, anclado ahora a la esquina inferior derecha; el inventario del otro rol ocupa la misma región y las habilidades permanecen a la izquierda.

SurvivorDeathSetup añade un estado Death y el bool Captured a la capa Abilities del controlador compartido. Sus transiciones tienen prioridad sobre Hit y habilidades; los tres Override Controllers añaden únicamente su propio clip Death. Se verificó la conservación de las trece asignaciones anteriores por personaje, incluida WalkNew.

LocalCombat decide el plazo a partir del clip al aplicar el segundo impacto. LocalCombatState conserva un único deadline: pausa de max(1,2 s, Death.length + 0,12 s) seguida de la tarjeta de tres segundos. SurvivorAbilityPresentation solo representa la captura y mantiene la pose final durante la tarjeta. En la tercera captura se registra la victoria inmediatamente; MansionRoundUI difiere únicamente su presentación hasta completar Death. No hay Día 4 ni cambios de daño, heridas, protecciones o resultados.

Pruebas y limitaciones visuales: Docs/UI/CaptureDeath.md. Verificados clips y huesos de los tres perfiles mediante Play Mode automatizado; queda pendiente la evaluación humana de contacto/encuadre. No se guardaron escenas ni se alteraron FBX o rigs.

## Death apoyada y cierre visual de salidas — 08/11/2026

Los tres Death importaban Root Transform Position Y sin Bake Into Pose, extrayendo la caída vertical que el Rigidbody no aplicaba al usar Root Motion apagado. Prueba controlada primero en Duelista y auditorías iguales antes/después confirmaron la causa. Se activa lockRootHeightY mediante ModelImporter en Duelista, YoungBoy y Police, conservando rig, Avatar, duración, offsets y demás clips. La caída pasa a la pose sin mover el objeto físico.

MansionEscapeScene añade dos antecámaras pequeñas tras los umbrales existentes: anchura libre 4 m, fondo 5 m, altura 3,2 m, suelo/paredes/techo con colisiones y una luz tenue cálida sin sombras por ruta. Usa dos copias oscuras de materiales ya importados. No cambia progresión, requisitos ni victoria. Los prf_lock_01 identificados como herrajes de esas puertas se incluyen en el mismo conjunto que se oculta al abrirlas, evitando piezas suspendidas.

El configurador comprobó que los 10.454 Transforms originales conservaran posición, rotación y escala. Los mecanismos y muebles no se reubicaron. Ver Docs/UI/ExitAntechambersAndDeath.md y los informes Logs/DeathGrounding-*.txt y ExitAntechamberAuthoring.txt. La validación distingue muestras de esqueleto, física real y capturas de cámaras temporales de una partida humana completa.


## Pulido de combate, inspección e inventario — 09/11/2026

MonsterAttack separa el comienzo del bloqueo de movimiento (28 % de Attack) del impacto (35 %) y de la recuperación, que conserva un segundo desde la mitad del clip. No se alteran alcance, heridas, protecciones, captura ni velocidades. La configuración se guarda explícitamente en Monster.prefab.

SurvivorInput expone ShoulderHeld para clic derecho mantenido. FollowCamera compone un único modo de hombro: inspección sin habilidad (2,4 m / 0,45 m / FOV 58) o apuntado del Policía con prioridad (2,1 m / 0,5 m / FOV 55). Soltar el clic derecho no cancela Q y cancelar Q mientras se mantiene el botón vuelve a inspección. Se mantiene el barrido físico y la restitución de cámara/FOV. Pistol Idle y Pistol Run tienen Loop Time y Loop Pose, sin cambios de Avatar, rig, fotogramas ni Root Motion.

MansionRoundUI muestra código y finalidad del objeto seleccionado en blanco sobre los tres espacios inferiores derechos. Conserva las instrucciones contextuales en el centro. La nota tiene una copia de material rojo apagado e icono ligeramente rojizo, sin recolorear los documentos decorativos.

MansionSafePresentation es presentación: la autoridad de llaves y cajas sigue en MansionPuzzleState. Las dos cajas de MansionEscapeScene conservan posición/rotación/escala raíz y tienen carcasa hueca con colliders por pared, repisa y puerta con bisagra lateral de 0,7 s. DoorParts vincula puerta/tirador/remaches en Awake de la instancia, preservando el prefab HomeSafe. La llave se revela al terminar y su punto coincide con el centro visible. Reach mantiene el radio de 2,2 m y la oclusión; para recogibles prueba dos alturas dentro de la cápsula, también agachado. No ignora cajas, muebles ni paredes.

Ver Docs/GameplayPolish.md para archivos y pruebas: ocho suites, 910 aprobadas, cero fallos; 52/52 soportes y 11/11 accesos conservados. Son pruebas automatizadas y revisión de renders aislados; la partida humana y aprobación artística quedan pendientes. GameplayVerificationMedia hace optativa la exportación de imágenes, conservando las comprobaciones responsive sin llenar Previews.

## Contacto y presentación de trampas — 09/11/2026

BearTrap exige contacto de una suela humanoide con su placa de presión redondeada; el trigger solo descubre candidatos. TrapFootContact utiliza la altura inferior de cada pie del Avatar y la escala real del modelo, compensa la interpolación del Rigidbody y comprueba pasos cortos sin convertir teletransportes en pisadas. El collider provisional de 1 m se reduce a 0,56 × 0,22 × 0,66 m; la zona efectiva es la placa de 0,19 × 0,32 m más 4,5 cm de calzado. No se cambian colliders de personajes ni mobiliario.

TrapEscapeHUD representa el progreso existente de SurvivorRestraint con un anillo uGUI; conserva cinco segundos continuos y reinicio al soltar, sin otro temporizador ni raycasts de UI. La captura utiliza la interrupción de SurvivorAbilities para cancelar también el apuntado del Policía, sin alterar recargas. El HUD anterior se conserva y cede su mensaje para no duplicarlo.

TrapCharacterPresentation añade poses procedurales provisionales sobre el rig, con restauración por fotograma e IK para pies y brazos. No escribe física ni modifica clips, rigs o Controllers. Hit, Death y aturdimiento mantienen prioridad. La colocación representa el plazo real de MonsterAbilities con una copia visual sin collider; al finalizar se crea la trampa mediante las validaciones existentes. TrapVisualAnimator anima dos subconjuntos del mesh original sobre copias propias, preservando triángulos/UV/material URP y los recursos importados.

Detalle, verificaciones y límites artísticos: Docs/TrapRefinement.md. Se requiere aprobación humana de las poses, el contacto fino y el encuadre; no existen todavía clips específicos de colocar, quedar atrapado o liberarse.

Revisión posterior por capturas omitidas al correr: modelo +15 % uniforme, trigger 0,644 × 0,253 × 0,759 m y contacto redondeado de 0,414 × 0,529 m dentro de las mandíbulas. El barrido se recorta a la altura válida antes de minimizar la distancia sobre el segmento completo. Se añade contacto del centro inferior de la cápsula solo con apoyo real de suelo, sin utilizar el radio del cuerpo; así la fase visual de la zancada no permite atravesar la trampa. El último tramo se comprueba también en OnTriggerExit. La caja orientada de colocación cubre el modelo ampliado. Verificadas 36 carreras reales en los tres perfiles y 107 comprobaciones específicas; detalles en Docs/TrapRefinement.md. No cambian recargas, límite, controles ni liberación.

## Sangre estilizada de impactos confirmados — 09/11/2026

CombatBloodEffect es presentación con Particle System nativo y material URP Particles/Unlit propio. Se invoca únicamente en hitApplied de LocalCombat, tras una captura aceptada en BearTrap y en el resultado válido del raycast de pistola al monstruo reconocido por LocalCombat. No escucha aturdimientos genéricos, no resuelve daño ni añade protección a Dodge. Las cantidades son 16 gotas por golpe, 9 por trampa y 5 más pequeñas por disparo; permanecen fuera de la lógica de heridas y habilidades.

Las gotas tienen gravedad, alfa decreciente y un plano cosmético de colisión situado sobre el suelo encontrado por raycast. El efecto no crea Collider/Rigidbody ni altera Renderer Features. Comparte material/textura de Resources, limita la presentación a ocho ráfagas visibles y destruye cada objeto con sus auxiliares a los 1,6 segundos de tiempo no escalado. También pertenece al padre de la ronda para su limpieza al destruirla. Los detalles, recursos, pruebas y límites visuales están en Docs/CombatBlood.md.

Revisión visual posterior: 48 gotas para machete y 32 para trampa, con mayor tamaño, dispersión y estiramiento según velocidad; Police conserva cinco pequeñas. CombatBloodTrail lee el movimiento durante 2,5 s tras el machete o hasta ocho segundos desde la trampa para cubrir su liberación normal. Genera como máximo seis manchas por emisor, con separación mínima de 45 cm. CombatBloodGroundMark usa una malla compartida de dos triángulos y un material URP/Unlit con máscara RGBA propia, validando centro/contorno/coplanaridad y obstáculos antes de crearla. No añade colliders ni estado de sangrado al gameplay.

Cada marca mantiene su lectura cuatro segundos y se desvanece durante tres más; a los siete segundos se destruye. Límites globales: ocho emisores y 24 marcas. MaterialPropertyBlock varía solo color/alfa, sin instanciar materiales. El padre de la ronda limpia también las marcas y los cambios discontinuos de posición cortan el rastro. Ver Docs/CombatBlood.md para pruebas, recursos y límites de colocación sobre superficies irregulares.


## Sangre irregular en combate real — 09/11/2026

CombatBloodEffect reutiliza las tres entradas de impactos confirmados existentes, con una ráfaga principal de tres imágenes BloodBurst y 48 gotas BloodBranches en el machete. La trampa añade dos salpicaduras menores a sus 32 gotas; Police conserva cinco gotas. CombatBloodGroundMark alterna los tres PNG aprobados sobre planos receptores validados de suelo/pared; el rastro se mantiene como único emisor del suelo. Se mantienen los límites de ocho ráfagas, 24 marcas y su limpieza temporal/por ronda.

Para respetar la prohibición de modificar el Render Pipeline, la mansión utiliza materiales URP transparentes sobre parches planos validados; no se habilita DecalRendererFeature ni se cambia QualitySettings en producción. Los proyectores nativos aprobados permanecen en la escena de demostración aislada. No se modifican reglas, temporizadores de combate ni escenas guardadas. Detalle, archivos, limitaciones y evidencias: Docs/CombatBloodIntegration.md.


## Apoyo de trampas y escala del monstruo — 10/11/2026

SurvivorRestraint guarda y restaura Rigidbody.constraints, inmovilizando el cuerpo dinámico durante el atrapamiento para impedir arrastres por colisión. TrapCharacterPresentation obtiene apoyos del suelo, calcula alcance real de piernas y nivela pies; conserva la mezcla procedural y no añade clips. La regla de cinco segundos, captura, cámara y habilidades no cambian.

Monster.prefab aumenta uniformemente un 5 % (aprox. 2,14 m), mantiene radio 0,5 m y fondo de cápsula, adapta altura/pivote de cámara y conserva Avatar, controlador y velocidades. MansionWalkability admite opcionalmente dimensiones de otra cápsula para la auditoría; sus llamadas anteriores conservan los valores existentes. Verificados 23 sectores por grafo y ocho recorridos físicos por escaleras en la mansión.

TryWall de sangre alcanza 3,5 m, conservando validación de soporte y límites. Los ojos desalineados pertenecen ya al albedo/UV de los modelos originales; no existen huesos oculares. Su reparación artística permanece pendiente y no se modifican modelos ni materiales de supervivientes. Archivos, evidencias y limitaciones: Docs/CharacterPolish.md.


## Alineación facial no destructiva — 10/11/2026

Se corrige la posición del albedo ocular de los tres supervivientes con mallas de presentación copiadas, coordenadas UV3, atlas numérico de correspondencia y material URP Lit Forward+. SurvivorAnimationSet conserva los originales y expone referencias opcionales de presentación; SurvivorAnimationDriver las aplica al cambiar de visual/perfil. No se modifican geometría, skinning, Avatars, clips, escenas ni gameplay. La cámara no interviene en la corrección.

Verificados 44 invariantes y casos automatizados, incluida una ronda de MansionEscapeScene con los tres perfiles, 67 regresiones de poses/habilidades en GameplayTestScene y vistas frontales/oblicuas en Unity. Queda pendiente la aprobación humana desde las cámaras normales y el pulido de defectos originales del pelo/sombreado. Detalle, rutas y evidencias en Docs/SurvivorFaceRepair.md.


## Consumible médico y rechazo de trampas — 10/11/2026

Regla confirmada posterior al valor provisional del GDD: un recurso de curación por ronda, en cualquiera de los 52 soportes normales válidos, nunca en cajas. Healing se añade al enum existente y utiliza los mismos tres espacios, reemplazo y mundo persistente. Una definición Resources aporta modelo, huella, icono y sonido sin reserializar escenas. El plan añade un quinto objeto suelto único y conserva las dos recompensas de llaves.

MansionPuzzleWorld canaliza cinco segundos de clic continuo sobre el objeto seleccionado; cancela sin consumo al soltar, ser golpeado o perder las condiciones de uso. Al completar, LocalCombatState elimina la herida y resta un golpe diario si existe; nunca cambia capturas, protección o victoria ni concede más de dos impactos pendientes. MansionPuzzleState consume el recurso una sola vez. El Día 2 recupera movilidad normal al reanudarse; el Día 3 conserva la persistencia anterior. El anillo verde lee el plazo real, no un temporizador de UI.

MonsterAbilities comunica obstáculos, falta de apoyo, recarga y límite mediante el HUD, conserva recursos al rechazar y valida también el segmento al destino para impedir colocar a través de un obstáculo fino. No cambian los tiempos, límites ni reglas de liberación.

Verificados 632 casos en cuatro suites: curación/UI 320, acertijos 184, monstruo 80 e impacto/Death 48. Dos renders revisados y límites/textos comprobados en cuatro resoluciones; pendiente revisión humana y sonido. Detalles y archivos: Docs/HealingAndTrapFeedback.md.


## Ajustes de audio y presentación tras prueba local — 10/11/2026

La mezcla mantiene los 30 recursos existentes. GameSoundEntry añade startOffset y extractos de ambiente medidos desde el PCM local. Música de ceremonia desde 3 s (volumen 0,28); portal desde 1 s (0,48, hasta 3,2 s). No se modifican MP3 ni importadores en esta revisión. El portal emite una única vez al aceptar la apertura; no repite audio al llegar. Los dos ambientes alternan, sin música continua, con extractos de seis segundos y emisores despejados cercanos; primer intento a los 18–28 s y posteriores a los 35–55 s.

UIAudioFeedback se limita a pulsaciones en MainMenuScene y RoleAssignmentScene, sin hover/selección y con volumen 0,12. SwingCommitted conserva los tiempos existentes y avisa a CharacterAudio cuando comienza el movimiento frontal del machete; no se retrasa el registro del impacto. El inventario usa Danger para la selección. PistolShotVisual escucha Shot, representa LastShotEnd con una estela/destello efímeros reutilizables y no aplica impactos ni modifica recargas.

Verificados en Unity mediante la suite integrada de presentación (366 comprobaciones, incluida repetición de solicitudes de ataque), escenas reales de menú/ceremonia y salida estéreo nativa. Se conservan la versión guardada de la mansión y los MP3 por comprobación de hash. La escucha humana de mezcla y revisión estética de la estela quedan pendientes. Informe y rutas: Docs/PresentationAudioAndMenu.md.

Regresiones finales de este bloque: monstruo 80, habilidades 47, acertijos/serie 184 y curación/trampas 321, además de las 366 de presentación. Todos los informes finales sin fallos. La auditoría de curación utiliza ahora la misma semilla canónica que los spawns diarios y comprueba por separado la llegada aleatoria; no cambia la navegación de producción.


## Continuidad de preparación y ojo de Duelista — 10/11/2026

GameAudio conserva la misma fuente y reproducción de RoleMusic entre RoleAssignmentScene, MonsterBriefingScene y SurvivorSelectionScene, incluidas lectura, confirmaciones locales y cuenta atrás. FinishRoleCeremony solo reproduce la campana. StartRoleCeremony es idempotente mientras esa música siga activa. Al cargar MansionEscapeScene se detiene; cancelar al menú recupera MenuMusic. No cambia LocalStartFlow ni SeriesState.

La variante _FACE_DUELIST limpia el iris residual sobre el flequillo con albedo de pelo adyacente y corrige el ojo en la piel visible mediante la correspondencia del ojo despejado del mismo modelo. Se protegen profundidad y región del pelo; las variantes de YoungBoy y Police no cambian. Sin modificaciones de malla, skinning, UV0, materiales, albedos originales ni escenas. Herramienta de vistas/validación: Assets/Editor/DuelistEyeReview.cs. Evidencias: Logs/DuelistEye y Docs/SurvivorFaceRepair.md.


## Sangre sobre paredes: apoyo visible adaptable — 11/11/2026

CombatBloodGroundMark mantiene TryWall como única entrada del impacto confirmado. TryFindWall busca dentro del abanico frontal/lateral y gotas elevadas, respetando el primer sólido y el alcance de 3,5 m. BloodWallSurface lee y cachea mallas estáticas visibles, sin editar importadores ni crear colliders. La huella se reduce para tramos estrechos; 25 apoyos comprueban superficie, normal y profundidad. Los pequeños relieves utilizan una malla efímera de 25 vértices y las superficies planas el quad compartido. Se excluyen actores y otras manchas de la búsqueda.

Se conservan las variantes PNG, los materiales, el límite conjunto de 24 marcas y su caducidad de siete segundos. No se altera CombatBloodEffect, LocalCombat, las reglas de daño, los colliders de la mansión ni el pipeline. Verificados 127 casos de sangre, 14 de integración y 1220 posiciones comparativas (997 aceptadas antes, 1182 después). Detalle y límites: Docs/WallBloodCoverage.md.


## Photon Fusion Host Mode · bloque 1

Se añade una ruta Multijugador sin sustituir Jugar local. OnlineSessionController conserva un Runner por proceso y una autoridad de preparación en el Host; OnlinePreparationState conserva una única instancia de SeriesState. Los Clients reciben snapshots de lectura mediante Reliable Data del SDK instalado. Las identidades A/B son independientes de los roles. Las pantallas aprobadas reciben confirmaciones online sin cambiar sus recursos ni las reglas de la serie.

La confirmación de ambos participantes conduce a una cuenta regresiva y al límite Preparación completada. No se inicia la mansión online ni se sincronizan personajes en este bloque. Abandonar durante la preparación cierra la sesión sin adjudicar victorias; reconexión y migración de Host quedan pendientes. Detalle, límites y pruebas: Docs/Networking/FusionBlock1.md.

## Photon Fusion Host Mode · bloque 2 (12/11/2026)

La preparación ahora carga MansionEscapeScene mediante el SceneManager de Fusion y espera la confirmación de ambos peers antes de crear dos NetworkObjects. Los actores locales de plantilla y el coordinador de rondas local quedan dormidos en esta ruta; Jugar local conserva sus prefabs y su flujo. La misma Authority.Series del Host inicia la ronda, sin otro sorteo ni modificación de SeriesState.

OnlinePlayerInput transmite INetworkInput desde OnInput; OnlineActor valida y entrega la intención al motor/combatiente original del Host. La base de cámara y el apuntado proceden de cada propietario. Solo el Host simula los Rigidbody. OnlinePhysicsTransform captura la pose física con NetworkTRSP e interpola los proxies, evitando que el render de NetworkTransform 2.0.13 restaure poses antiguas sobre PhysX. El actor propio del Client también usa buffers remotos, manteniendo InputAuthority y excluyéndose de simulación predictiva. Los cambios de estado del Animator usan segundos fijos y fase/duración de clip del Host, evitando transiciones muy lentas desde Idle largo.

MonsterAttack, LocalCombat, SurvivorAbilities, SurvivorDodgeMotion, MonsterAbilities y SurvivorRestraint conservan sus reglas. Se replican heridas, captura, postura, habilidades, enfriamientos, trampas y presentación confirmada. Las trampas se crean/destruyen con Runner; solo el Host evalúa su contacto, y la raíz capturada se presenta sin interpolar desde la carrera anterior. La elección inicial reutiliza los puntos de personajes existentes; PlacePrepared consume inmediatamente la validación de Prepare para evitar otra exploración completa de conectividad. Los respawns locales ordinarios siguen revalidándose con Place.

OnlineDiagnostics separa RTT, variación de RTT, eco de entrada, tiempo de frame, tráfico y memoria. Las condiciones adversas se aplican a una copia de configuración en memoria y solo con argumentos explícitos de Development Build. En el DLL 2.0.13, Create divide DelayMin/Max por dos por Runner: las pruebas bilaterales configuran ambos procesos; el RTT real se registra por separado. No se atribuyen las caídas de FPS al ping ni se presenta la pérdida configurada como pérdida medida.

Se comprobaron procesos independientes con los tres perfiles, Host en ambos roles, clips reales y huesos, combate contra pared, ausencia de sangre en fallos, impacto único, parry, evasión, pistola, portales, trampas, liberación y captura. También una ejecución Windows con renderizado y cámaras propias. Quedan pruebas humanas en dos ordenadores/redes y evaluación competitiva de la respuesta sin predicción. Informes, métricas, archivos y límites: Docs/Networking/FusionBlock2.md y Logs/OnlineBlock2.

El bloque se detiene en la captura mediante HoldAfterCapture: no implementa inventario, acertijos, curación por objeto, continuación de días, escape, resultados ni reinicio completo de serie online. Esas funciones corresponden a las fases 5/6. No se instala un addon de física ni se implementa migración de Host o reconexión.


## Continuidad online integral — 12/11/2026

Esta integración sustituye el límite histórico del bloque 2: la captura ya no retiene la partida indefinidamente y los acertijos dejan de permanecer desactivados online. Jugar abre el lobby Host/Client; Modo entrenamiento conserva la preparación y la partida offline, sin Runner.

OnlineRound es el adaptador autoritativo de la ronda y reutiliza MansionPuzzleWorld, LocalCombatState y la misma Authority.Series de OnlineSessionController. Las propiedades Networked y NetworkArray publican inventario, siete objetos únicos, mecanismos, plazos de días, resultados y confirmaciones. Los métodos ReadPresentation solo reconstruyen modelos de lectura del Client; no ejecutan reglas ni sorteos. LocalSeriesSession permanece desactivado como coordinador online y ofrece sus referencias al HUD existente, sin crear otra serie.

Las órdenes discretas se validan por emisor, rol, época, fase y límite de frecuencia. El Host reutiliza alcance, visibilidad, soporte, intercambio atómico y condiciones de escape originales. Apuntar con la pistola conserva la prioridad de interacción del modo local. Los rechazos de código tienen respuesta de presentación dirigida al propietario y los avisos de curación se replican desde el plazo original del Host.

RoundDaySpawns y la validación inicial de acertijos comparten el mapa físico de MansionWalkability ya calculado desde el origen canónico. Se conservan las comprobaciones de los 52 soportes, los 11 accesos y las llegadas; no se cambia la mansión. Esto evita construir otro grafo desde una altura derivada del personaje recién colocado y elimina un escaneo redundante. Cada nuevo día sigue revalidando su llegada y publica el teletransporte de ambos actores.

Los tres espacios, objetos soltados y mecanismos persisten entre los tres días. Las dos cajas consumen las llaves 1 y 2, la llave 3 se conserva y cada salida mantiene su propio código y desbloqueo; solamente la energía es compartida. Una victoria se registra una vez en SeriesState. Ambos participantes deben confirmar para pasar al resultado final o a la siguiente preparación. Se conservan el intercambio obligatorio, el sorteo decisivo y la instancia de la serie; la nueva ronda recrea únicamente su mundo y sus actores. El Client reintenta su aviso de llegada mientras espera los actores, sin duplicarlos si la carga adelanta a un snapshot de preparación.

Se reutilizan MansionRoundUI, InGameMenu y TrapEscapeHUD. La presentación distingue propietarios, no abre el teclado o el inventario sobre la pantalla del monstruo y no intercambia sus cámaras. El control flotante de abandonar sala se reserva para preparación/resultados; durante el juego se usa Escape. Los sonidos y efectos de combate siguen procediendo de acciones confirmadas y el movimiento continuo sigue usando Fusion Input, sin RPC por fotograma ni predicción añadida.

Detalle de archivos, pruebas y límites: [Networking/FusionFullGame.md](Networking/FusionFullGame.md). Las pruebas con ejecutables independientes no sustituyen una sesión humana en dos ordenadores. La respuesta autoritativa depende del RTT; no se garantiza ausencia de latencia, no se instala un addon de física y no se añade migración del Host ni reconexión.


## Ajuste de respuesta online y entrenamiento — 13/11/2026

Se mantiene movimiento autoritativo sin predicción ni cambios del Rigidbody. OnlineResponseSettings utiliza la copia de configuración de cada sesión para enviar inputs/snapshots a 64/s en lugar de 32/s con la selección actual, conservando la simulación a 64 ticks y la física a 50 Hz. No modifica el asset global ni cambia a LatestState: se conserva la redundancia de las pulsaciones. OnlinePlayerInput puede muestrear el dispositivo desde OnInput sin repetir la cámara o el atajo F1.

OnlineActor publica GetNextAnimatorStateInfo durante el blend confirmado del Host, evitando que el Client espere el fin de la transición y luego inicie otra. No anticipa daño, efectos ni defensas. En la comparación a RTT mediano aproximadamente 133 ms, el inicio visible del movimiento del Client pasó de 455,5 a 283,0 ms y el del golpe de 435,0 a 251,4 ms. Son medidas de inicio por corrida, no una garantía general. El envío mediano del Client aumentó de unos 4,7 a 9,3 KB/s. La interpolación remota permanece intacta y a RTT alto sigue existiendo demora.

F4 muestra diagnóstico local solamente en Editor/Development Build y está oculto por defecto. El botón de entrenamiento reutiliza arte votivo, sello, serif y colores de la biblioteca sin cambiar su callback ni los otros botones. Entrenamiento: 11 verificaciones; combate en ambas variantes y con los tres perfiles sin fallos; serie completa 150/jitter/pérdida y 340 controles locales de HUD/días/inventario aprobados. Detalle, límites y archivos: Docs/Networking/OnlineResponse.md; evidencias locales: Logs/OnlineResponse.

## Defensa durante el clip y pose propia del Client — 13/11/2026

Por autorización posterior del usuario, el parry y la evasión protegen durante toda su presentación especial, calculada con el clip existente. SurvivorAbilityState separa DefenseUntil de ActiveUntil: el desplazamiento físico de Dodge sigue durando 0,4 s, con su barrido de cápsula y velocidad originales. SurvivorAbilities utiliza ese mismo intervalo para presentación y defensa. Interrumpir la acción cancela ambos plazos; la recarga no se reinicia. El parry solo bloquea ataques bloqueables, continúa protegiendo tras su primer éxito y no repite el aturdimiento en ese uso. Dodge rechaza el impacto de LocalCombat durante su clip; no se cambia la captura de trampas. Recargas de parry/evasión: 22/24 s. Esta autorización sustituye la ventana inicial de parry de 0,25 s del GDD para el prototipo, sin reescribir el GDD.

OnlinePhysicsTransform conserva la interpolación nativa de oponentes. Solo el proxy propio del Client sigue la última pose confirmada, con suavizado exponencial de 50/s e instantaneidad ante cambios de TeleportKey. No calcula movimiento a partir del input, no extrapola y no modifica el Rigidbody autoritativo del Host. Reduce espera de presentación, no RTT ni el tiempo de recepción de Q. Con jitter/pérdida la respuesta puede seguir siendo alta; no constituye predicción/reconciliación ni compensación retrospectiva de golpes.

Pruebas y métricas de esta revisión, incluidos los ajustes de fixtures: sección final de Docs/Networking/OnlineResponse.md y Logs/OnlineDefenseResponse.

## Segundo mapa: estructura independiente del cementerio — 13/11/2026

Se creó Assets/Scenes/CemeteryScene.unity como mapa estructural independiente, sin modificar MansionScene, MansionEscapeScene, sus mecanismos o el flujo de Fusion. El recinto principal mide 80 × 70 m y tiene dos puertas opuestas con antecámaras, trece sectores, dos terrazas a +3,6 m enlazadas por un puente y una cripta a −4 m con dos accesos. Seis escaleras utilizan rampas de colisión continuas para los motores Rigidbody actuales. Cuatro pasos bajos tienen rodeos accesibles al monstruo; pantallas funerarias interrumpen las avenidas rectas. La escala se comparó con los soportes de los tres niveles de la casa, no solo con su huella.

CemeteryStructure es autoría pasiva: bounds, sectores, recorridos, comienzos y once reservas para los mismos mecanismos. No crea otra lógica de acertijos o serie. Las reservas aún no son mecanismos activos; deben reutilizarse MansionPuzzleState/MansionPuzzleWorld al integrar el mapa, conservando las dos cajas y la energía compartida, pero códigos y desbloqueos independientes. No hay spawns de objetos configurados, selector de mapa, días ni carga online del cementerio en este bloque.

Se reutilizaron prefabs del Cemetery Kit V1.25 y el modelo de puerta de la mansión. Los originales no se convierten ni se guardan: se asignan copias URP a las instancias. Hay seis prefabs propios con mallas combinadas por material, además de la capilla y rampas nuevas. El recorrido independiente utiliza SurvivorInput, LocalPlayerMovement, LocalCrouch, SurvivorPresentation, SurvivorAnimationDriver y FollowCamera, sin combate, sesión o habilidades de demostración duplicadas.

Las herramientas de Assets/Editor/Cemetery* inspeccionan, construyen únicamente si no existe la escena y validan con MansionWalkability y los motores existentes. La primera autoría requirió despejar dos accesos de cripta y conservar la conversión de ejes original de los prefabs importados. El informe de pruebas y el alcance visual están en Docs/Maps/CemeteryStructure.md y Logs/Cemetery. Esto no se presenta como un segundo mapa online ya terminado.

## Balance de inicio y horizonte del cementerio — 14/11/2026

Por autorización nueva, MonsterMotor multiplica sus bases por 0,9 una sola vez: 3,6/5,4 m/s nominales con las bases actuales. LocalCombat mantiene una marca de inicio de día, se rearma durante la transición real y aplica diez segundos a SurvivorAbilities y MonsterAbilities cuando el día recupera control y su aparición es válida. La marca no se rearma por menús o aturdimientos. La autoridad local/Host es la única que lo ejecuta; OnlineActor replica los tiempos restantes existentes. No hay otro contador de días ni temporizador de UI.

BeginDayCooldown conserva munición, progreso e inventario, cancela acciones activas y sustituye la recarga pendiente por diez segundos. Tras usar una habilidad se mantienen sus recargas normales. La espera inicial de Pistola también bloquea desenfundar; no cambia su apuntado normal durante la recarga de un disparo. Ataque básico, curación con objeto y movimiento no se bloquean por esta espera. Esta decisión sustituye la conservación anterior de cooldowns entre días.

El cementerio manual ampliado se conserva y recibe un grupo decorativo exterior sin colisiones, cielo nocturno, niebla y ajuste de límites de muestreo. Se verificaron 1.109 transforms originales sin cambios, 249 condiciones de estructura, 350 controles locales de ronda y 55 de habilidades, más combate y serie completa con dos procesos Photon. Detalles, fallos de fixtures corregidos, archivos y limitaciones: Docs/Gameplay/DayStartBalance.md.

## Dos mapas jugables y elección del Host — 14/11/2026

CemeteryScene incorpora una plantilla de ronda que reutiliza LocalSeriesSession, MansionPuzzleWorld, RoundDaySpawns, MansionRoundUI y OnlineWorld. La geometría ampliada del usuario permanece fuera de esa plantilla. Veintiséis soportes físicos en trece sectores, once mecanismos, seis anclas superiores y cuatro destinos de portal pasan las validaciones actuales con MansionWalkability y las cápsulas reales. El recorrido independiente previo queda conservado e inactivo. Las dos puertas consultan la misma energía y cadena global, con código, tablas y desbloqueo individuales.

GameMaps describe elección, escena y nombres contextuales. OnlineSessionController resuelve la elección del Host antes de conectar, la replica en el snapshot fiable y carga la escena correspondiente mediante Fusion. La opción Aleatorio se resuelve una sola vez y se conserva mientras siga abierta la sala; los sorteos de roles permanecen exclusivamente en SeriesState. Unirse como Client no permite sobrescribir el mapa. El protocolo/token distingue esta build de las anteriores. CemeteryScene se añade al final de EditorBuildSettings; las escenas aprobadas y sus índices previos se conservan. Entrenamiento continúa usando Mansión como valor predeterminado.

Se verificaron 1.489 controles de autoría, 350 de ciclo local por mapa, 45 de preparación, 114 de layout/capturas y seis suites de dos ejecutables Photon con 100 ms simulados. Incluyen serie, las dos salidas, tres perfiles y habilidades, roles invertidos, reinicios y ausencia de actores/Runner duplicados. Se conserva la simulación y configuración de red actual, sin RPC por frame adicionales. Build final sin errores ni advertencias. No se afirma rendimiento gráfico medido ni pruebas humanas en dos PC: quedan pendientes. Arquitectura, ubicaciones, archivos, fallos corregidos y resultados precisos: Docs/Maps/CemeteryGameplay.md y Logs/TwoMaps.

## Revisión posterior de preparación y mecanismos — 14/11/2026

Crear sala abre un subestado local de OnlineLobbyView; aún no hay Runner. La tarjeta seleccionada llama al coordinador de Host, conservando el resolvedor y la autoridad existentes. Cancelar devuelve foco a Crear. MonsterMotor vuelve al multiplicador 1, con bases 4/6; no cambia la física ni la velocidad del superviviente. MansionPuzzleWorld comprueba intención de movimiento y velocidad horizontal real al comenzar/continuar curación. La cancelación no consume el objeto y el Host replica el mismo estado; no se añaden temporizadores UI.

LocalOptionsControls añade el selector de modo para menú y Escape. LocalGamePreferences guarda el ajuste local y tamaño anterior y usa FullScreenWindow/Windowed; no modifica el Editor ni se sincroniza por red. Los teclados NavKeypad se utilizan como modelos URP, con su lógica importada desactivada. PuzzleKeypadPresentation lee energía/código de MansionPuzzleState. Las referencias antiguas compartidas de aproximación de la mansión se conservan; cada teclado obtiene su propia aproximación.

Los mecanismos del cementerio se colocan respecto a los bounds visibles de las hojas, no sus pivotes. La puerta sur tenía un hijo desplazado hasta Z≈−71,82. Exit assembly mantiene juntos puerta, barrera, candado, teclado y marcadores. El generador se conserva y reorienta junto a una pared, con socket en su panel frontal. La revisión incluye alcance, rayos de interacción, colliders reales y capturas de modelos. Token online IRTB-MAPS-5 para evitar mezclar builds con posiciones diferentes. Detalles y evidencia: Docs/Gameplay/MechanismRevision.md.

La revisión final aprobó tres suites de serie con dos procesos Photon creando salas desde la UI y una de combate con las bases 4/6 m/s. La interrupción de curación se comprobó con el superviviente tanto en Host como en Client. Se conservan los 78 puntos de objetos y 22 mecanismos entre los dos mapas. Pantalla completa/ventana se probaron en el ejecutable gráfico y sus preferencias de fixture se restauraron. Build final sin errores ni advertencias; evidencia exacta en Docs/Gameplay/MechanismRevision.md.

## Ajustes de presentación de salas y ganador de serie — 14/11/2026

OnlineLobbyView usa un panel compacto para formulario/espera y reserva el alto anterior exclusivamente para elegir mapa. Los TMP_InputField se habilitan después de asignar texto y viewport, permitiendo que TMP cree correctamente el caret; no cambia el flujo de conexión. MansionRoundUI centra la acción de resultado y coloca Ver otro jugador debajo en entrenamiento. Presenta el ganador con su nombre de identidad desde SeriesState.Winner y las fuentes de nombres existentes, sin nuevas reglas ni votos.

Verificación: 197 controles de formulario/selector y presentación de ganadores de dos/tres rondas; 390 del ciclo de entrenamiento, con resultados revisados a cuatro resoluciones. Build de Windows sin errores/advertencias. La serie decisiva online aprobó 399/370 condiciones Host/Client, incluidas identidad del ganador, botones centrados, doble confirmación y nueva serie. Dos ejecutables Photon con 100 ms simulados; no se afirma partida humana en dos PC. Evidencia, archivos y limitaciones: Docs/Gameplay/UIPolish.md.

Se verificó también el cierre en dos rondas mediante MansionTwoRound: 280/268 PASS Host/Client incluyendo cierre, nombres correctos en ambos resultados finales y anuncio eliminado al reiniciar. Las dos suites online finales no reportaron fallos.
