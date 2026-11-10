# Sangre estilizada de combate · 09/11/2026

## Integración

No hay otra autoridad de daño. Los tres puntos existentes emiten un efecto de presentación **después de confirmar** su resultado:

- `LocalCombat.TryAttack`: únicamente dentro de `hitApplied`, después de registrar la herida y emitir HitReceived. El origen visual se aproxima al contacto sobre el cuerpo entre su centro de masa y la superficie del collider dirigida al atacante. No se añade una hitbox, no se espera a otra animación y no se retrasa la captura.
- `BearTrap.TryCatch`: después de que SurvivorRestraint acepte la captura, una sola ráfaga a la altura de la placa/pies. Permanecer atrapado o liberarse no repite esa ráfaga ni añade heridas; el goteo cosmético puede continuar brevemente al volver a caminar.
- `SurvivorAbilities.Fire`: solo si los raycasts existentes identifican al mismo monstruo que conoce LocalCombat. Emite sobre el punto/normal real del raycast, manteniendo intacto el aturdimiento y la recarga.

Un fallo, protección, parry, monstruo aturdido, disparo obstruido o identidad distinta no alcanza esas ramas. YoungBoy evita el efecto cuando su desplazamiento físico evita el impacto: no se añadió invulnerabilidad a Dodge.

## Presentación y URP

`CombatBloodEffect` carga un único prefab de Resources con Particle System nativo. Su material utiliza `Universal Render Pipeline/Particles/Unlit`, disponible en URP 17.5.0 del proyecto, con transparencia alfa y sombras desactivadas. Reutiliza un material y una textura propios de 64×64 RGBA. No se importaron recursos externos ni se modificaron Renderer Features, pipelines, paquetes o materiales existentes.

Valores iniciales exclusivamente visuales:

| Evento | Gotas | Tamaño aproximado | Vida de partícula |
|---|---:|---:|---:|
| Golpe válido al superviviente | 48 | 3,5–10 cm | 0,55–1,35 s |
| Captura por trampa | 32 | 3,5–8,5 cm | 0,55–1,35 s |
| Disparo al monstruo | 5 | 1,8–3,5 cm | 0,45–1,15 s |

Son gotas rojo oscuro/burdeos, estiradas en la dirección de su velocidad, con mayor dispersión para machete/trampa, gravedad y desvanecimiento alfa. Un raycast descendente busca suelo real, excluyendo al propio personaje y cuerpos dinámicos. Si encuentra una superficie suficientemente horizontal a menos de tres metros, crea un plano de colisión **del Particle System**, sin Collider ni Rigidbody. Las gotas pierden velocidad/vida al tocarlo. Es una aproximación local del suelo, no una nueva superficie física del juego.

## Manchas y rastro temporal

La revisión solicitada tras la prueba humana añade `CombatBloodTrail` y `CombatBloodGroundMark`. El machete deja una salpicadura inicial mayor; la trampa deja una acumulación junto al pie. Al desplazarse, el superviviente puede dejar hasta cinco marcas pequeñas adicionales, separadas al menos 45 cm y con intervalo mínimo de 0,22 s. No hay otro estado de heridas ni daño por sangrado: estos componentes solo leen la posición física.

El goteo visual dura hasta 2,5 s después del machete. En la trampa dispone de hasta ocho segundos desde la activación para cubrir la liberación normal de cinco segundos y permitir unas gotas posteriores; no se prolonga indefinidamente si el jugador no se libera. Un nuevo impacto renueva el emisor del mismo personaje en lugar de apilarlo. Las discontinuidades de posición cancelan el rastro para no dibujar a través de teletransportes o cambios de planta.

Cada marca es una malla compartida de dos triángulos con un material URP/Unlit y máscara RGBA propia de 128×128. Se mantiene cuatro segundos y se desvanece durante otros tres; **cada marca desaparece a los siete segundos de su aparición**, por lo que la última puede permanecer unos segundos después de acabar el goteo. No usa DecalProjector ni requiere cambios del Renderer.

Antes de crearla se comprueba soporte central, ocho muestras del contorno, coplanaridad y espacio libre sobre el suelo. Se rechazan huecos, escalones discontinuos y huellas que atraviesen paredes/mobiliario estático. Si la salpicadura grande no cabe se intenta una menor; no se mueve ningún objeto para hacerla caber. La mancha no tiene Collider ni Rigidbody y sigue el padre de la ronda para su limpieza.

## Límites y limpieza

- Máximo de ocho ráfagas visibles simultáneas; se retira inmediatamente la más antigua cuando se supera el límite.
- Máximo de 64 partículas por sistema; esta versión emite como máximo 48.
- Destrucción del objeto completo, incluido su plano auxiliar, a los **1,6 segundos**. Se usa tiempo visual no escalado para no acumular efectos al pausar.
- Las ráfagas pertenecen al mismo padre que el personaje, por lo que también se limpian al destruir la ronda.
- Ningún efecto crea colliders, rigidbodies, luces o eventos de daño. Utiliza un System.Random propio para la variación cosmética.
- Máximo de ocho emisores de goteo y 24 manchas visibles en total. Cada emisor tiene hasta seis marcas; las más antiguas se retiran al alcanzar el límite global. Las manchas comparten malla/material y usan MaterialPropertyBlock para desvanecerse, sin duplicar materiales.

## Comprobaciones ejecutadas

`Tools/Combat Blood/2 Run Confirmed Impact Checks` ejecuta Play Mode automatizado sobre fixtures temporales de MonsterTestScene. Informe: `Logs/CombatBloodChecks.txt`.

La primera integración aprobó 51 comprobaciones: tres perfiles, heridas válidas y protegidas, fallos, un solo efecto por trampa, liberación sin nuevas heridas, parry, evasión física fuera de alcance, pistola válida/obstruida/otra identidad, conservación de recarga, instante del ataque animado y una sola emisión por golpe, caída de partículas, plano visual de suelo, vida limitada y estrés de veinte solicitudes con límite de ocho. Esta cifra corresponde a esa versión inicial; la revisión ampliada incluye las pruebas de manchas/rastro descritas al finalizar este bloque.

Una primera comprobación de fallo se ejecutó antes de que el Transform interpolado del monstruo alcanzara la posición de prueba del Rigidbody. Se corrigió únicamente la espera del fixture, conservando el cálculo de alcance del combate. También se sustituyó una API obsoleta del helper por FindAnyObjectByType para Unity 6000.5.6f1. No se modificó gameplay para resolver esos problemas de pruebas.

Se revisó el render de `Logs/CombatBlood/Hit.png`, generado desde una cámara temporal en Unity. No equivale a una partida manual, una prueba de red ni un perfil de rendimiento completo en la mansión.

Regresiones repetidas después de integrar el efecto: **MonsterChecks 80/80**, **SurvivorAbilityChecks 46/46** y **SurvivorHitChecks 48/48**. Con las 51 específicas son **225 comprobaciones aprobadas**, sin FAIL ni EXCEPTION en los cuatro informes finales. El Editor compiló y ejecutó Play Mode con los nuevos componentes. El PNG se verificó además como 64×64, ocho bits y tipo de color RGBA real. No se ejecutó build Windows ni prueba multijugador.

### Revisión de intensidad y suelo

La prueba ampliada aprobó **102 comprobaciones** con las cantidades nuevas, las marcas y el rastro: soporte, rechazo de paredes/huecos, separación al caminar, desvanecimiento real del componente, vida máxima, cancelación ante teletransporte, 30 solicitudes con límite de 24, destrucción con el padre de ronda y goteo después de la liberación normal de la trampa. Un observador de errores de Unity comprobó cero errores/excepciones durante la ejecución final.

Regresiones repetidas con esta revisión: **MonsterChecks 80**, **SurvivorAbilityChecks 46** y **SurvivorHitChecks 48**. Total: **276 comprobaciones aprobadas**, sin FAIL ni EXCEPTION en los cuatro informes finales. Son pruebas automatizadas de Play Mode y revisión de renders; la aprobación humana en MansionEscapeScene y el perfil de rendimiento en el equipo objetivo siguen pendientes.

Se detectó y corrigió una inicialización nativa de MaterialPropertyBlock en un campo del MonoBehaviour: se trasladó a Awake y se repitió la suite completa. El intento anterior fallido no se considera una validación aprobada. Las vistas revisadas son Hit.png, Machete-trail.png y Trap-pool.png dentro de Logs/CombatBlood; Docs/UI/Previews permanece sin nuevos archivos.

## Archivos

Nuevos, con sus metadatos de Unity cuando corresponde:

- `Assets/Scripts/Presentation/CombatBloodEffect.cs`.
- `Assets/Scripts/Presentation/CombatBloodGroundMark.cs` y `CombatBloodTrail.cs`.
- `Assets/Editor/CombatBloodSetup.cs` y `CombatBloodChecks.cs`.
- `Assets/Resources/VFX/CombatBlood.prefab`.
- `Assets/Resources/VFX/CombatBloodURP.mat`.
- `Assets/Resources/VFX/BloodDrop.png` y metadatos de carpeta.
- `Assets/Resources/VFX/BloodGroundMask.png`, `BloodGroundURP.mat` y `BloodGroundQuad.asset`.
- `Docs/CombatBlood.md`.

Modificados: `Assets/Scripts/Prototype/LocalCombat.cs`, `BearTrap.cs`, `SurvivorAbilities.cs`, `Docs/TECHNICAL_DESIGN.md` y `Docs/ROADMAP.md`.

Las escenas, FBX, rigs, Controllers, reglas de combate y controles permanecen sin modificaciones. `CombatBloodSetup` es una herramienta explícita para preparar recursos ausentes; no se ejecuta al abrir una escena ni reconstruye contenido existente.

La revisión de intensidad reutiliza los tres puntos de impacto ya integrados; no vuelve a modificar esos métodos de combate. Ajusta CombatBloodEffect, el prefab propio CombatBlood, CombatBloodSetup y CombatBloodChecks; añade CombatBloodTrail, CombatBloodGroundMark y los tres recursos BloodGround. El menú explícito de autoría es Tools/Combat Blood/3 Prepare Stronger Spray And Ground Marks.

## Revisión humana pendiente

En MansionEscapeScene: aprobar cantidad, contraste y tamaño desde las cámaras normales de ambos roles; probar paredes cercanas, esquinas y escaleras. El plano de partículas aproxima el suelo encontrado y no reproduce cada peldaño o discontinuidad. Revisar los tres supervivientes y el disparo del Policía. No se añaden heridas por trampa ni se alteran los tiempos para mejorar la apariencia.

Pasos: iniciar la ronda, realizar un golpe válido y repetir durante protección; bloquear con Parry o alejarse con Dodge; disparar con Police al monstruo y luego contra un obstáculo; colocar F con el monstruo y pisar la trampa. Debe crearse una ráfaga solo en el golpe confirmado, el disparo al monstruo y la captura inicial. Caminar después del machete o de liberarse normalmente de la trampa permite ver el rastro. A los dos segundos ya no queda la ráfaga suspendida; las marcas de suelo se desvanecen y desaparecen a los siete segundos de su propia creación. La liberación conserva los cinco segundos continuos de clic izquierdo.


## Integración posterior: PNG irregulares aprobados

Se sustituyó la apariencia circular del recurso compartido por BloodBranches para gotas y BloodBurst para tres salpicaduras grandes de machete. Se conservan las entradas confirmadas existentes, las cinco gotas del disparo y el rastro limitado. Las marcas de suelo y pared alternan las tres texturas aprobadas sin modificar los PNG ni activar un renderer diferente. La demostración nativa permanece aislada; el combate real utiliza superficies transparentes planas validadas para respetar la restricción de no cambiar el Render Pipeline. Esta revisión sustituye la descripción visual de las máscaras anteriores; sus recursos originales se conservan.

Detalles, archivos, mediciones y limitaciones de esta integración: Docs/CombatBloodIntegration.md. Suite específica ampliada: 114 aprobadas; integración real en MansionEscapeScene: 14 aprobadas. Las dos comprobaciones temporales antiguas se adaptaron para distinguir emisión de partículas vivas y observar la gravedad a un avance de simulación controlado; no se modificaron tiempos de combate ni vida útil para aprobarlas.
