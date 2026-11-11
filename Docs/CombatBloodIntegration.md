# Sangre irregular integrada en el combate

## Cambio visual

El prefab compartido Resources/VFX/CombatBlood, utilizado por el combate real y MansionEscapeScene, incorpora tres salpicaduras principales con BloodBurst.png y 48 gotas pequeñas con BloodBranches.png. Las principales miden 0,85–1,13 m y duran 0,35–0,50 s; las gotas varían tamaño, velocidad y dirección. Frente a las cuatro gotas diminutas de la demostración, el impacto tiene una silueta irregular visible en el torso. La dirección de salida continúa alejándose del atacante desde el contacto ya calculado por LocalCombat. No se utiliza la máscara circular anterior para el efecto integrado.

La trampa conserva 32 gotas y añade dos salpicaduras irregulares menores. El disparo al monstruo conserva cinco gotas pequeñas; no se añade una ráfaga de machete al Policía. Los materiales de las tres variantes del suelo/pared reutilizan los PNG aprobados sin regenerarlos ni modificar sus importadores.

## Autoridad y prevención de duplicados

Se conservan los únicos puntos de emisión: hitApplied de LocalCombat, captura aceptada por BearTrap e impacto de pistola contra la identidad correcta en SurvivorAbilities. No se añade otro evento de daño, polling de heridas o evento de animación que duplique sangre. La misma llamada crea la ráfaga y renueva el rastro del mismo personaje. El suelo lo crea exclusivamente ese rastro; la búsqueda de pared no crea una segunda marca de suelo.

No se cambian reglas, protecciones, alcance, contacto de ataque, recargas, heridas ni capturas. El delegado de la demostración sigue siendo opcional y no se registra en MansionEscapeScene.

## Render Pipeline conservado

PC_Renderer no habilita DecalRendererFeature. Para cumplir la restricción de no modificar el Render Pipeline, CombatBloodGroundMark reutiliza su mesh transparente con las texturas aprobadas. El parche se ajusta a la superficie real. Desde la revisión del 11/11/2026, para paredes se comprueban 25 apoyos sobre geometría visible, se adapta el tamaño y se admite un pequeño relieve mediante una malla temporal de 25 vértices. Para el suelo se conservan las comprobaciones de soporte, obstáculos y bordes. No se ignoran obstáculos o puertas cerradas y se rechazan las huellas sin apoyo.

BloodImpactDemoScene y sus proyectores nativos permanecen intactos. No se activa su pipeline temporal en la mansión. La implementación real utiliza parches planos transparentes; no se presenta como Decal Projector nativo ni promete adaptación a superficies curvas. No se alteran Assets/Settings, ProjectSettings o escenas guardadas.

## Limpieza y coste

Se mantienen ocho ráfagas como máximo y 1,6 s de vida del objeto padre con sus partículas e hijos. Cada ráfaga de machete contiene dos Particle Systems, 48 gotas y tres salpicaduras principales, sin colliders ni Rigidbody. AlwaysSimulate evita detener la evolución cosmética al quedar fuera de cámara. Las marcas comparten materiales y mesh, tienen un límite conjunto de 24 para suelo y pared, permanecen cuatro segundos y se desvanecen hasta los siete. El rastro conserva sus límites y cancelación por teletransporte. Todos los objetos se vinculan al padre de ronda para su limpieza.

## Herramientas y archivos

Ajustados:

- Assets/Scripts/Presentation/CombatBloodEffect.cs.
- Assets/Scripts/Presentation/CombatBloodGroundMark.cs.
- Assets/Scripts/Presentation/CombatBloodTrail.cs.
- Assets/Resources/VFX/CombatBlood.prefab.
- Assets/Editor/CombatBloodSetup.cs: menú explícito 4 Integrate Approved Textures, ejecutado desde Unity.
- Assets/Editor/CombatBloodChecks.cs: amplía la suite existente y añade el menú 5 Run Mansion Integration Checks.

Nuevos materiales, con .meta generados por Unity:

- Assets/Resources/VFX/BloodBurstParticles.mat.
- Assets/Resources/VFX/BloodBranchesParticles.mat.
- Assets/Resources/VFX/BloodSurfaces/Slash.mat.
- Assets/Resources/VFX/BloodSurfaces/Burst.mat.
- Assets/Resources/VFX/BloodSurfaces/Branches.mat.

No se crean nuevas texturas ni dependencias. Se conservan los recursos anteriores para no eliminar referencias o herramientas de autoría existentes.

## Diagnóstico de las pruebas antiguas

Las dos aserciones temporales mezclaban hechos distintos: una espera de Time.time en el arnés de Editor con el avance de la simulación nativa de partículas, y la cantidad emitida con las partículas todavía vivas después de una espera. Una lectura posterior de particleCount no demuestra cuántas se emitieron; depende de su vida y del frame en que se observe.

La prueba de gravedad ahora avanza explícitamente el Particle System real 0,25 s y comprueba velocidad descendente. La cantidad de la trampa se verifica mediante EmittedDrops, registrado en la misma emisión, mientras otras comprobaciones conservan la validación de partículas reales, textura, tamaño, gravedad y caducidad. Los diagnósticos registran tiempo de simulación y partículas vivas. No se aumentó la duración del efecto ni se desactivaron las comprobaciones para conseguir una aprobación.

Al adaptar el arnés se detectó un margen de limpieza insuficiente: al sustituir la espera de 0,25 s por simulación explícita ya no habían transcurrido 1,6 s reales antes de comprobar destrucción. Se ajustó únicamente la espera de la prueba a 1,75 s. Esto no cambia los tiempos del juego.

## Revisión humana pendiente

Aprobar intensidad y orientación desde las cámaras normales de ambos roles y probar paredes cercanas, escaleras, esquinas y superficies pequeñas. La cámara temporal usada para las capturas no modifica la cámara guardada de la escena. Medir coste GPU sobre el equipo objetivo; no se acredita un perfil de rendimiento, build Windows o partida multijugador mediante estas suites locales.

## Evidencias de integración

- CombatBloodChecks: 114 comprobaciones aprobadas en el informe final. Incluye tres supervivientes, ausencia en fallo/Parry/Dodge, pistola válida y bloqueada, captura por trampa, texturas reales, gravedad, límite de ráfagas y marcas, rastro, pared válida/rechazada y limpieza.
- MansionBloodChecks: 14 comprobaciones aprobadas en la escena real. Inicia la serie, asigna roles, valida ubicaciones/mecanismos al preparar la ronda, espera Día 1 y ejecuta MonsterAttack/LocalCombat contra el actor de esa ronda. Confirma herida y efecto únicos, ausencia durante windup/fallo, materiales aprobados sobre suelo real, pipeline idéntico y caducidad completa sin errores. El acercamiento y la cámara de fotografía se ajustan solo en memoria de Play Mode; no se guardan escenas.
- Capturas inspeccionadas: Logs/CombatBlood/Hit.png y Logs/CombatBlood/Mansion-hit.png. La primera captura de mansión estaba ocluida; se corrigió únicamente la búsqueda de cámara de la herramienta y se repitió la prueba, obteniendo una vista visible del impacto.

Son pruebas automatizadas en Play Mode y revisión visual de renders, no una partida manual completa con teclado y ratón. Se corrigió un error de compilación de la herramienta (RaycastHit.rigidbody) antes de ejecutar las suites finales; no se modificó código de gameplay para resolverlo.

Regresiones finales repetidas: MonsterChecks 80, SurvivorAbilityChecks 46 y SurvivorHitChecks 48, sin FAIL ni EXCEPTION. Con 114 de sangre y 14 de integración en la mansión suman **302 comprobaciones aprobadas**. Unity compiló y ejecutó las cinco suites; no se ejecutó build Windows. Los PNG aprobados conservaron sus hashes. Git ya estaba modificado al comenzar y se conservaron esos cambios; no se hicieron commits.


## Cobertura ampliada de paredes — 11/11/2026

La búsqueda de rayo único y huella fija impedía muchas marcas. Se conserva el alcance de 3,5 m y la única llamada posterior al impacto válido; TryFindWall contempla salpicadura frontal/lateral y elevada secundaria, talla descendente y lectura de superficie visible mediante BloodWallSurface. Los parches planos siguen compartiendo quad; los que siguen un pequeño relieve destruyen su malla privada al caducar. No cambian texturas, cantidades de partículas, daño, tiempos o Render Pipeline.

Auditoría comparativa de 1220 escenarios en MansionEscapeScene: 997 aceptados antes y 1182 ahora. Regresiones finales: 127 de sangre y 14 de integración, sin fallos. Archivos, límites, hashes y revisión humana pendiente: Docs/WallBloodCoverage.md.
