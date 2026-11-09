# Trampa: contacto, liberación y presentación · 09/11/2026

La detección anterior usaba un trigger de 1 × 0,4 × 1 m: bastaba con que entrara la cápsula de radio 0,5 m del superviviente. Por eso podía atrapar a alguien que pasaba junto al modelo.

## Contacto físico

La revisión inicial redujo el trigger a 0,56 × 0,22 × 0,66 m y exigía pisar una placa de 0,19 × 0,32 m. Las pruebas humanas posteriores detectaron que esta zona era demasiado pequeña para algunas fases de carrera. La configuración vigente amplía uniformemente el modelo un **15 %**: el trigger de búsqueda mide **0,644 × 0,253 × 0,759 m** y la zona redondeada de contacto dentro de las mandíbulas mide **0,414 × 0,529 m**, con 4,5 cm de calzado. Su centro X es 0,20125 m; la cadena lateral queda fuera. Entrar con el cuerpo en el trigger sigue sin bastar para capturar.

Se usa el pie/dedo humanoide y la altura inferior del pie que proporciona su propio Avatar, corregida por la escala del modelo. La interpolación del Rigidbody se compensa. El barrido recorta primero el segmento a la altura válida y busca contacto con toda la región redondeada; ya no evalúa únicamente el punto más próximo al centro, que podía descartar pasos descendentes. Un salto de más de un metro se interpreta como teletransporte, sin barrer todo el recorrido. La altura tolerada sobre la placa sigue siendo 8 cm.

Cuando el Rigidbody tiene apoyo real de suelo mediante un raycast corto, se comprueba además la trayectoria del **centro del fondo de la cápsula**, con el mismo margen pequeño de calzado. Esto evita que una zancada con los pies separados o elevados pase por encima sin activar la trampa. No se utiliza el radio de 0,5 m de la cápsula. OnTriggerExit comprueba también el último tramo antes de descartar el historial. La comprobación de colocación utiliza una caja orientada que cubre el nuevo tamaño del modelo; no se cambiaron superficies ni mobiliario.

`OnTriggerStay` permite pisar la placa después de haber entrado parcialmente en el trigger. No se alteraron el collider del personaje, sus velocidades ni la circulación de la mansión.

## Círculo de liberación

`TrapEscapeHUD` crea una presentación uGUI + TMP únicamente cuando el superviviente controlado está atrapado. Muestra un anillo dorado que se llena, el porcentaje y la instrucción blanca. Lee `SurvivorRestraint.Progress / TrapEscapeState.Duration`; no mantiene otro temporizador ni captura clics de UI.

Se mantienen los cinco segundos continuos con clic izquierdo, el reinicio completo al soltar y la desaparición de la trampa usada. El HUD textual anterior se conserva en código y deja de dibujarse cuando el componente circular está disponible. MansionRoundUI cede ese mensaje al nuevo círculo, evitando duplicaciones. Atrapar al Policía cancela su apuntado mediante la interrupción existente, sin disparar ni reiniciar la recarga.

## Animaciones provisionales

No se encontraron clips específicos de colocar trampa, quedar atrapado ni liberarse. Se añade `TrapCharacterPresentation`: poses procedurales de flexión, reacción y alcance de brazos sobre el rig humanoide, aplicadas después del Animator. Restaura sus modificaciones cada fotograma, mantiene los pies con IK de dos huesos y no mueve el Rigidbody ni el objeto raíz. Hit, Death, habilidades y aturdimiento conservan prioridad. Los objetos sostenidos se ocultan mientras las manos están ocupadas y recuperan su presentación normal al terminar.

El monstruo baja una copia **solo visual** durante el tiempo real de colocación ya existente de 1,5 s. La copia no lleva collider ni lógica de captura y se retira al terminar o interrumpirse. La trampa real sigue creándose mediante MonsterAbilities y sus validaciones de suelo y obstáculos. Se conservan recarga de 18 s y límite de dos trampas.

`TrapVisualAnimator` cierra las mandíbulas en unos 0,15 s. Durante el último cuarto del esfuerzo de liberación vuelven a abrirse; soltar el clic las cierra de nuevo. El objeto se retira únicamente cuando la lógica existente confirma la liberación.

Las mandíbulas son subconjuntos de una copia del mesh importado: 50.004 triángulos conservados entre base y dos mitades, con UV, normales y el material URP existente. El OBJ, materiales y texturas originales permanecen intactos. La división es una aproximación mecánica, no un rig nuevo para el recurso.

## Verificación

- `Tools/Trap Refinement/3 Run Play Mode Checks`: 66 comprobaciones aprobadas con física, Avatars, rigs, ratón virtual y render real en Unity. Incluye paso lateral, presión, rechazo aéreo, segmentos, los tres supervivientes, reinicio al soltar, recuperación, cierre/apertura, cancelación de apuntado, interrupción de colocación, suavidad de la postura al comenzar el esfuerzo y ausencia de heridas añadidas.
- Anillo renderizado y medido en 1280×720, 1920×1080, 2560×1440 y 3440×1440, sin textos fuera del viewport ni gráficos que consuman raycasts.
- Vistas limitadas en `Logs/TrapRefinement`: trampa abierta/cerrada, pose de liberación, colocación y círculo. Se inspeccionaron los renders; esto no es una partida humana completa.
- Regresiones ejecutadas: MonsterChecks 80, SurvivorAbilityChecks 46, SurvivorHitChecks 48, SurvivorFinalPoseChecks 67, MansionEscapeChecks 184 y MansionRoundChecks 340. Con las 66 específicas, son **831 comprobaciones aprobadas**, sin FAIL ni EXCEPTION en los siete informes finales. No hubo errores C# de compilación en el log del Editor.
- Un intento de ejecutar juntas las dos suites de la mansión mediante la cola del puente de Editor abrió ambas antes de entrar en Play Mode. Sus fixtures compartieron la misma sesión, invalidando esos resultados. Se conservaron los informes interferidos en Logs/TrapRefinement y se repitieron ambas suites individualmente hasta finalizar: 184/184 y 340/340. No se modificó gameplay para resolver la interferencia del lanzador. Para estas suites se debe esperar la salida efectiva de Play Mode antes de enviar el siguiente menú.
- MansionEscapeChecks emite intencionadamente un error al introducir un punto inválido para verificar el rechazo de inicialización. No corresponde a un fallo de la escena guardada.
- Revisión posterior de carrera/tamaño: **107/107** comprobaciones de TrapRefinementChecks, incluidas **36 carreras reales con Input System, Rigidbody y Animator** (tres personajes × cuatro direcciones × tres fases de entrada), tres pasos laterales seguros, barrido descendente y escala uniforme. Las 66/831 anteriores corresponden al bloque previo y no se presentan como repetidas en esta revisión.
- Las carreras cruzan ambos ejes del mecanismo, con la trampa alineada y girada 45°, variando su orientación independientemente de la dirección de entrada. Regresión posterior MonsterChecks: **80/80** (colocación, apoyo, límites, recarga, cámara, liberación de los tres perfiles y clips del monstruo). Total de esta revisión: **187 comprobaciones aprobadas**, sin FAIL ni EXCEPTION en sus dos informes finales. No se realizó una partida humana completa.

## Revisión humana pendiente

Probar F y la pisada en MansionEscapeScene con los tres perfiles, desde ambos lados y a diferentes velocidades; verificar contacto fino de zapatos, manos y rodillas, también agachado o junto a un desnivel. Aprobar encuadre y posición del círculo en el monitor real. Las poses son provisionales: para movimientos expresivos de manos/dedos y esfuerzo se necesitarán clips específicos; no se afirma que sean animaciones definitivas de calidad cinematográfica. No se añadieron sonidos, paquetes ni pruebas de red.

No se guardaron cambios en escenas ni se movieron muebles. Herramientas de autoría explícitas en TrapRefinementSetup y comprobaciones en TrapRefinementChecks. MansionEscapeChecks utiliza la captura directa de SurvivorRestraint para su prueba aislada de bloqueo de interacción; la detección física real se prueba por separado y no se omite en las pruebas de la trampa.

## Archivos

Nuevos, con sus `.meta` dentro de Assets:

- `Assets/Scripts/Prototype/TrapFootContact.cs`.
- `Assets/Scripts/Presentation/TrapEscapeHUD.cs`.
- `Assets/Scripts/Presentation/TrapVisualAnimator.cs`.
- `Assets/Scripts/Presentation/TrapCharacterPresentation.cs`.
- `Assets/Editor/TrapRefinementSetup.cs` y `TrapRefinementChecks.cs`.
- `Assets/ModelsHome/TrapPresentation/Trap base.asset`, `Front jaw.asset`, `Back jaw.asset` y metadatos de carpeta.
- `Docs/TrapRefinement.md`.

Modificados:

- `Assets/Scripts/Prototype/BearTrap.cs`, `SurvivorRestraint.cs`, `SurvivorAbilities.cs`, `MonsterAbilities.cs`, `MonsterMotor.cs`.
- `Assets/Scripts/Presentation/CharacterEquipment.cs` y `MansionRoundUI.cs`.
- `Assets/Prefabs/Characters/BearTrap.prefab` y `Assets/Prefabs/CombatEquipment/BearTrapVisual.prefab`.
- `Assets/Editor/MansionEscapeChecks.cs`.
- `Docs/TECHNICAL_DESIGN.md` y `Docs/ROADMAP.md`.

Informes de ejecución y vistas limitadas de evidencia se guardan en `Logs`, no en `Docs/UI/Previews`. Los tres recursos importados principales de personajes, la mansión, sus escenas, Controllers y FBX no se reescriben.

La revisión posterior de carrera/tamaño modifica únicamente BearTrap.cs, TrapFootContact.cs, MonsterAbilities.cs, los dos prefabs de trampa, TrapRefinementSetup.cs, TrapRefinementChecks.cs y los tres documentos de este bloque. Conserva el resto del trabajo pendiente en Git. No crea recursos adicionales.
