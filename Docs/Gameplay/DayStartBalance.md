# Ambientación del cementerio y balance inicial — 14/11/2026

## Cambios autorizados

Se conservó la ampliación manual guardada de CemeteryScene. La inspección encontró una envolvente de aproximadamente 81,1 × 119,2 m, centro (0, −18,42) en XZ. El usuario confirmó el guardado antes de modificar la escena. Las pruebas sobre esa versión ya aprobaban las 249 condiciones de estructura.

Se agregó un grupo independiente, `06 Cemetery atmosphere - additive perimeter scenery`, con terreno visual exterior y un fondo continuo por debajo del nivel más bajo. La extensión exterior llega 220 m más allá de los límites originales para que la niebla oculte su borde. Hay 36 árboles secos con ramas conectadas y ahusadas que comparten una única malla, doce relieves distantes y doce pequeños conjuntos votivos junto a sepulturas. Son decorativos: cero colliders nuevos, ninguna luz añadida y ningún cambio de posición, rotación o escala en los 1.109 transforms que existían antes de la intervención. Se actualizó únicamente el volumen de muestreo de navegación a los límites de la ampliación, sin debilitar MansionWalkability.

Se añadió un material de cielo nocturno procedural, niebla suave y fondo de cielo en la cámara del cementerio. La cámara tiene distancia suficiente para representar el paisaje exterior. No se reconstruyó el mapa, no se reorganizaron muebles y no se alteraron las demás escenas. La captura exterior desde la terraza se inspeccionó visualmente; no se presenta como una partida humana ni como una inspección manual exhaustiva desde todos los ángulos.

## Velocidad del monstruo

MonsterMotor aplica un multiplicador global de 0,9 a sus velocidades base serializadas. Con las bases actuales de 4 y 6 m/s, las velocidades nominales quedan en **3,6 m/s al caminar y 5,4 m/s al correr**. Se aplica una sola vez en el motor compartido, por lo que no se multiplican por separado prefabs y escenas. También alcanza a la simulación autoritativa online. Se conservaron velocidades del superviviente, físicas, rotación, distancias de ataque y tiempos de animaciones, recuperación y habilidades.

La velocidad física medida después de contactos puede ser menor por fricción/obstáculos: no equivale exactamente a la orden del motor. La primera aserción online esperaba 1,62 m/s exactos al introducir un 30 % de carrera; el diagnóstico de la repetición mostró aproximadamente 1,50 m/s después del contacto con el suelo, con base de motor 5,4 m/s. Se corrigió la prueba para distinguir base nominal y desplazamiento físico confirmado. No se cambió la fricción para hacerla pasar.

## Espera de habilidades al comenzar cada día/ronda

La autorización nueva establece diez segundos al recuperar el control después de la tarjeta del día. Esto se aplica a Parry, Evasión, Pistola, Portal y Trampa. No incluye el ataque básico ni las interacciones con objetos, y no congela el movimiento durante esos diez segundos.

LocalCombat observa la transición real de su LocalCombatState y, una sola vez al quedar el día activo y su aparición validada, llama a BeginDayCooldown en los adaptadores de ambos personajes. La misma ruta se utiliza en local y en el Host. El Client recibe las cuentas restantes ya sincronizadas por OnlineActor; no ejecuta otro reinicio, RPC o temporizador de interfaz.

La espera sustituye el tiempo pendiente anterior por diez segundos al comenzar un día; no se suma ni se toma el máximo. Por ejemplo, una Pistola con parte de sus 90 segundos pendientes pasa a diez al comenzar el día siguiente. Después de utilizar una habilidad se conserva su recarga normal: Parry 22, Evasión 24, Pistola 90, Portal 22 y Trampa 18 segundos. La Pistola también bloquea desenfundar durante la espera inicial, sin cambiar su comportamiento normal de apuntar/guardar durante la recarga posterior a un disparo.

El reinicio cancela acciones activas, sin restaurar munición, borrar trampas existentes, cambiar su límite, curar heridas, mover inventario o reiniciar acertijos. LocalCombatState sigue contando los días y SeriesState conserva las reglas de la serie. No hay Día 4. Esta autorización sustituye la regla anterior de conservar íntegramente la recarga pendiente entre días; el GDD no se reescribió para ocultar el cambio.

## Pruebas y evidencias

- CemeteryStructureChecks: **249 aprobadas** antes y después, con los 526 colliders originales del mapa ampliado. Los elementos añadidos tienen cero colliders. Logs/CemeteryPolish/Applied.txt verifica preservación de transforms y cantidades.
- MansionRoundChecks: **350 aprobadas**, incluyendo las velocidades nominales, espera de Día 1 tras la tarjeta, bloqueos de ambos personajes y reinicio en días siguientes, inventario, acertijos y resultados.
- SurvivorAbilityChecks: **55 aprobadas**. Incluyen límite exacto de diez segundos, no restauración de munición, recargas normales posteriores y bloqueo de la Pistola en el nuevo día. Una primera expectativa se evaluaba después de que el fixture reiniciara explícitamente la configuración del personaje; se movió la observación antes de ese reinicio. Se conserva InitialAbilityFixture.txt.
- Dos ejecutables Photon, Combat100R2: **104/88 comprobaciones antes del cierre** Host/Client y cierres aprobados. Host superviviente, Client monstruo; ambos observan la espera inicial, desplazamiento físico, animaciones, impacto único, parry, portal, trampas y captura. La primera corrida Combat100 se detuvo por la aserción de velocidad exacta descrita arriba y no se declara aprobada.
- Dos ejecutables Photon, Series100: **368/341 comprobaciones antes del cierre**, más un cierre aprobado por proceso. Cuatro rondas cargadas, los tres supervivientes, días, ambas salidas, inventario persistente, intercambio de roles, decisiva y nueva serie. Se verifica el cooldown de ambos roles en cada nueva ronda y en los días siguientes. Sin Runner duplicado.
- Build Windows Development final: **Succeeded, 0 errores, 0 advertencias**. Las pruebas online utilizan intenciones automatizadas y fixtures de posición, no una sesión humana en dos ordenadores. No se midió una mejora de latencia/GPU en este bloque.

Evidencias de gameplay en Logs/DayStartBalance, y capturas limitadas en Logs/CemeteryPolish: BeforeOverview, BeforeTerrace, AfterOverview y AfterHorizon. La última muestra el paisaje exterior desde una terraza; no tiene una toma anterior idéntica. Las vistas generales originales y las seis vistas actuales permanecen en Logs/Cemetery/Views. No se generó una colección masiva de previews.

## Archivos

Gameplay: Assets/Scripts/Prototype/MonsterMotor.cs, LocalCombat.cs, MonsterAbilities.cs, SurvivorAbilities.cs y SurvivorAbilityState.cs.

Pruebas: Assets/Editor/MansionRoundChecks.cs y SurvivorAbilityChecks.cs; Assets/Scripts/Networking/OnlineBlockTwoProbe.cs y OnlineFullGameProbe.cs.

Arte/autoría: nuevo Assets/Editor/CemeteryAtmospherePass.cs y .meta; actualización del helper Assets/Editor/CemeteryStructureChecks.cs y de Assets/Scenes/CemeteryScene.unity; nueva malla Assets/Environments/Cemetery/Meshes/Cypress silhouette.asset y nuevo material Assets/Environments/Cemetery/Materials/Cemetery night sky.mat, con sus metadatos. Se conservan todos los recursos importados y los nuevos recursos pendientes del bloque anterior.

Documentación: este informe, Docs/Maps/CemeteryStructure.md, Docs/TECHNICAL_DESIGN.md y Docs/ROADMAP.md. BuildPipeline añadió temporalmente preloadedAssets; al finalizar volvió a estar vacío y no quedan diferencias en ProjectSettings. No se realizó un restablecimiento general de archivos del usuario. Sin paquetes nuevos, commits ni cambios de rama.

## Comprobación humana pendiente

Copiar **toda** la carpeta Logs/OnlineBlock2/Player a ambos equipos. Probar ambos roles, caminar/correr y que Q/F no activen habilidades durante diez segundos después de cada tarjeta; luego comprobar recargas normales. Revisar que una nueva ronda vuelva a imponer diez segundos y que no se alteren objetos o resultados. El cementerio continúa como escena de recorrido independiente, sin integración al selector/partidas online todavía. Abrir CemeteryScene y revisar el horizonte desde ambas terrazas y la ampliación manual.
