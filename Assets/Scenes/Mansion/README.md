# MansionScene — prototipo local ampliado

Distribución provisional, no diseño definitivo del GDD. Núcleo de casa aproximadamente 43 × 43 m, jardín lateral 28 × 46 m y conjunto principal aproximadamente 72 × 46 m; altura interior 3,6 m. Los añadidos manuales fuera de ese núcleo se conservan. No incorpora combate, red, IA, acertijos ni escape funcional.

| Fila | Oeste | Centro | Este |
|---|---|---|---|
| Norte | Capilla, 12 × 12 m | Vestíbulo trasero, 10 × 10 m | Invernadero, 10 × 10 m |
| Central | Biblioteca, 12 × 12 m | Vestíbulo central, 16 × 16 m | Comedor, 12 × 12 m |
| Sur | Estudio, 10 × 10 m | Cocina, 10 × 10 m | Salón, 10 × 10 m |

Se conectan todos los vecinos horizontales y verticales: nueve nodos, doce conexiones y cuatro ciclos independientes. Pasillos de 3,8 m de ancho y 4–6 m de largo. Vanos interiores nominales de 2,88 m, con algo menos de espacio visual por las molduras. La puerta exterior del vestíbulo trasero permanece cerrada. No hay sótano; no se localizaron escaleras adecuadas entre los prefabs inspeccionados.

El vestíbulo ampliado tiene estanterías que dividen la visión sin cerrar sus ejes principales. El jardín comunica con el comedor mediante un acceso ancho y con salón e invernadero mediante retornos bajos. Un tercer paso bajo une biblioteca y capilla. Los pasos miden 1,8 m de ancho y 1,3 m de altura libre. La fuente central, los setos y la senda lateral ofrecen recorridos alternativos y cortes de visión. No se garantiza que el rival desconozca la posición ni se define todavía qué monstruos podrán utilizar cada paso; el GDD exige evitar refugios completamente seguros.

## Recursos y presentación

- Dark Fantasy Kit: suelos, paredes, marcos, ventanas, techo, puerta, escritorio, sillas, estanterías, armario, cofres y alfombras.
- Free Medieval Room: mesa, pilares y libros.
- Keys & Locks: llave y candado visuales, sin interacción.
- Texturas existentes Planks025C y PavingStones111: suelo y variante de pared de piedra. Son materiales provisionales, no una paleta final.
- Bancos de cultivo del invernadero, árboles, setos y fuente del jardín: primitivas provisionales. No se incorporaron personajes definitivos.
- El techo está agrupado en `Ceilings - toggle for inspection`; se puede ocultar con la visibilidad de Scene para inspeccionar el interior sin guardar cambios.
- Se conservaron todos los materiales originales. Las nuevas copias URP se limitan a pilares, escritorio, armario, alfombra y dos materiales del libro; StoneWall es una variante de la copia URP existente de piedra.
- La carpeta llamada `Assets/Poly Haven` contiene un paquete que su propio `License.txt` identifica como Avramania Interiors & Furniture, CC0. El jardín reutiliza `mdvl_interiors_pottedplant_01.fbx` con su textura `mdvl_palette.png`, mediante un material URP nuevo. Los originales no se modificaron.

## Cámara y controles

WASD: movimiento. Mantener botón derecho del ratón y moverlo: giro. También se admite el stick derecho mediante Player/Look. Distancia nominal 3,5 m, FOV 65°, inclinación inicial 15°, límites -15° a 55°. Radio de consulta física 0,3 m. Aproximación inmediata ante obstáculos y recuperación suavizada. El modo anterior de FollowCamera sigue siendo el predeterminado para las escenas existentes.

Mantener C: agacharse. Se reutiliza Player/Crouch; altura de cápsula 1,1 m y velocidad 60 % son parámetros provisionales. Soltar C recupera la postura de pie cuando hay espacio; bajo techo permanece agachado. La reducción de velocidad se multiplica por la de heridas, sin sobrescribirla. La cámara sigue un pivote más bajo; a menos de 0,8 m deja de renderizar la cápsula que taparía la vista y la recupera al alejarse. Es una respuesta visual local, no una regla de invisibilidad o sigilo. El encuadre definitivo requiere prueba manual.

## Verificación ejecutada en Unity 6000.5.6f1

La repetición final del 28 de octubre de 2026 suma 44 casos aprobados: 29 de movimiento/límites, 13 de jardín/postura y 2 de cámara. `Inspection.txt` conserva el informe histórico de construcción base; `GardenInspection.txt` describe la extensión actual.

- Compilación de scripts completada en Unity.
- Validación estática: nueve suelos, doce barridos de cápsula sin bloqueo, cero referencias ausentes o shaders no soportados detectados.
- La versión anterior detectaba 24 contactos en el collider de Doorframe. La escena ampliada conserva los modelos, pero usa colisiones de jambas/dintel para dejar libre el paso.
- `PlayModeChecks.txt`: 29 comprobaciones aprobadas, ninguna fallida. Se recorrieron las doce conexiones en ambos sentidos mediante un teclado virtual del Input System y el LocalPlayerMovement/Rigidbody reales. Se verificaron tres límites exteriores, la puerta cerrada y el acercamiento de cámara. Posición final sobre el suelo Y=1 en cada caso.
- `CameraChecks.txt`: dos comprobaciones aprobadas, con giro mediante stick virtual en el centro y junto a la pared sur; cero solapamientos en la esfera de cámara comprobada. Esto no cubre todos los posibles encuadres o esquinas.
- `GardenPlayModeChecks.txt`: 13 comprobaciones aprobadas después de despejar el cofre. Incluyen acceso amplio y tres pasos bajos en ambos sentidos, bloqueo de pie, liberación de C bajo techo, recuperación de postura al salir, cierre oriental del jardín y colisión con la fuente. Se usó entrada virtual, no teclado y ratón manuales.
- Inspección visual de Game en ejecución: personaje visible, entorno y materiales renderizados. No equivale a un recorrido manual completo.

Los comandos están en `Tools > I Refuse to Believe`. Build Mansion Scene ahora rechaza sobrescribir una escena existente. Extend Mansion With Garden trabaja sobre la escena abierta, conserva una copia completa —incluidos cambios sin guardar— en `Library/MansionSceneBackups` y rechaza duplicar el jardín. Las paredes sustituidas se conservan como instancias inactivas. Las pruebas requieren Play Mode en MansionScene y no deben ejecutarse simultáneamente ni con entradas físicas del usuario.

## Pendiente manual

1. Recorrer las nueve estancias con WASD y girar con botón derecho; valorar comodidad y sensibilidad.
2. Probar entradas diagonales, esquinas, contacto con cada tipo de mueble y cámara al retroceder contra paredes.
3. Revisar de cerca molduras y umbrales decorativos, escala de texturas, iluminación y rendimiento. Los colliders de muebles son cajas simplificadas.
4. Recorrer los retornos bajos con C, comprobar esquinas y encuadre en cada sentido. Valorar persecuciones con ambos jugadores cuando exista multijugador.
5. Repetir el movimiento en GameplayTestScene y MansionPrototypeScene: sus escenas se conservaron; el multiplicador nuevo de postura vale 1 por defecto y solo se cambia donde existe LocalCrouch. No se repitió ese recorrido manual en esta entrega.

En la primera prueba del jardín falló biblioteca → capilla. El registro identificó el collider del cofre junto a la salida; se desplazó ese cofre 2 m hacia el interior para despejarla. Los resultados de la repetición se registran en `GardenPlayModeChecks.txt`. En esa entrega se conservaron activos los 14 objetos manuales Plane/Cube. En la ampliación del segundo piso descrita a continuación se conservaron como referencia inactiva, sin eliminarlos.

La comprobación antigua del límite sur asumía una pared frente a la cocina. Los añadidos manuales ya incluyen un acceso y escalones en ese punto; se conserva ese acceso y la comprobación de cierre se hace ahora en la pared sur del estudio. El jardín no añade una condición de victoria. Los registros históricos mantienen los fallos anteriores; no se limpió la consola.

No se marcaron tareas del roadmap. La habitación de referencia, SampleScene y GameplayTestScene se conservan.

## Segundo piso jugable — distribución provisional

La ampliación conserva la planta baja y el jardín; añade un cuerpo superior de aproximadamente 42 × 42 m a Y=5,6 m, por encima de las vigas existentes. Las seis habitaciones miden 12 × 12 m, con mobiliario junto a los bordes para dejar espacio central. No son nuevas reglas ni objetivos de partida.

| Fila | Oeste | Centro | Este |
|---|---|---|---|
| Norte | Estudio privado | Archivo | Almacén |
| Sur | Dormitorio de invitados | Distribuidor superior | Salón privado |

Una galería de 4 m rodea un atrio de 10 × 10 m, con barandillas físicas. Cada habitación comunica con la galería y con una o dos habitaciones vecinas mediante enlaces de 3,4 m. Esto permite cortar líneas de visión, rodear el atrio o cambiar de estancia sin depender de una única puerta. La distancia y la ventaja real frente al monstruo necesitan pruebas de persecución; no se alteraron velocidades ni se garantizan refugios seguros.

Dos escaleras separadas conectan las plantas: la principal sale de la cocina al frente y la de servicio sale de la capilla por el oeste. Ambas tienen 3,4 m de ancho, 16 m de desarrollo y 5,6 m de desnivel, unos 19,3 grados. Los peldaños de madera son visuales y la colisión es una losa inclinada: no se añadieron lógica de escalones, salto ni cambios al controlador. Sus galerías de retorno tienen 3,2 m de ancho. Con las escaleras, el conjunto alcanza aproximadamente 63 × 62 m; el jardín se extiende hacia el este fuera de ese cuerpo.

Bajo el acceso frontal queda un circuito secundario: dos aberturas de 1,8 × 1,3 m en la cocina, recorribles con C, llevan a los laterales de la escalera y se conectan por detrás. Al salir del hueco se puede recuperar la postura de pie. No se definió exclusión del monstruo, sigilo automático ni una nueva salida de victoria.

Se reutilizan paredes, ventanas, suelos y muebles de Dark Fantasy Kit y pilares/mesa de Free Medieval Room. El dormitorio incorpora `dfk_bed_single_02.prefab`; su material Standard opaco usa una copia URP en esta carpeta. Los materiales originales se conservan. Barandillas y peldaños son geometría provisional de madera. Los techos superiores están agrupados e inactivos para inspección.

El boceto de 14 primitivas está bajo `Original upper floor sketch - retained inactive`. Hay copia completa anterior en `Library/MansionSceneBackups`. Se conservan inactivas las fachadas sustituidas y la pared de Kitchen centrada cerca de Z=-32,99 que bloqueaba el nuevo circuito inferior. Solo se abre el techo central necesario para el atrio. Las escenas anteriores, los scripts de movimiento y cámara, los documentos de diseño y la configuración se mantienen.

`UpperFloorInspection.txt` registra la validación estática: 14 barridos libres y 34/34 muestras de superficie de escaleras. `UpperFloorPlayChecks.txt` contiene la ejecución final: **60 aprobados y 0 fallidos**, con teclado virtual, controlador y Rigidbody reales. Cada segmento recoloca al jugador al inicio, por lo que no equivale a una persecución continua manual. La primera ejecución encontró cuatro bloqueos en los retornos inferiores y los identificó en esa pared de Kitchen. Se interrumpió una repetición al detectar barandillas demasiado largas; tras acortarlas se repitió el conjunto completo. Se conserva el registro histórico en Editor.log; no se limpió la consola.

Para revisar manualmente: desde el vestíbulo central, ir al sur a cocina, tomar la escalera central, girar en su rellano y volver por la galería lateral hacia el distribuidor superior. Recorrer ambas filas y el anillo del atrio; bajar por la escalera occidental del estudio privado a capilla. Probar también las dos entradas bajas de cocina y el circuito bajo la escalera. Revisar esquinas, pendientes diagonales, cámara junto a barandillas y comodidad de persecución. No se implementó multijugador ni se verificó el balance entre dos jugadores.

Después de la ampliación se repitieron las 29 comprobaciones de planta baja, 13 de jardín y 2 de giro/colisión de cámara: todas aprobadas. Junto con las 60 superiores suman **104 comprobaciones aprobadas** sobre la geometría final. Las dos pruebas de giro conservan sus posiciones originales en planta baja; no cubren la cámara en todas las esquinas superiores. No aparecieron errores C# ni nuevas aserciones `IsNormalized(dir, 0.0001f)` en el tramo del registro observado durante estas ejecuciones. Esto no demuestra la resolución definitiva del diagnóstico anterior. No se marcaron tareas del roadmap.

## Reparación de estructura y ampliación sin muebles — 29 de octubre de 2026

Se conserva la mansión anterior y se completa de forma incremental mediante `MansionStructureBuilder.cs`. Antes de intervenir se guardó otra copia íntegra de la escena abierta en `Library/MansionSceneBackups`. No se reconstruyó el mapa desde cero ni se eliminaron los añadidos previos.

La inspección de bordes detectó 41 muestras expuestas en los laterales de cocina, paredes laterales de sus pasillos y cuatro separaciones entre habitaciones de la planta superior. No eran 41 agujeros independientes. Se añadieron cerramientos físicos y visibles. La repetición, incluyendo los laterales de ambas rampas, registró 0 muestras expuestas. Es una auditoría muestreada con cápsula de radio 0,5 m y altura 2 m, no una garantía sobre todas las esquinas, posturas y entradas posibles.

Se incorporan cuatro estancias **vacías y provisionales**, sin asignarles acertijos ni objetivos:

| Espacio | Dimensiones | Conexiones |
|---|---|---|
| Galería lateral oeste superior | 12 × 10 m | Galerías norte, sur y lateral del atrio |
| Galería lateral este superior | 12 × 10 m | Galerías norte, sur y lateral del atrio |
| Antesala frontal inferior | 12 × 15 m | Estudio y recorrido inferior de la escalera principal |
| Cámara frontal superior | 12 × 15 m | Dormitorio de invitados y galería de retorno de la escalera principal |

Los vanos nuevos tienen 3,2 m de ancho nominal y 3 m de altura; enlaces de 3,2 m. El puente superior cruza sobre el tramo inferior de la escalera y tiene colisión propia. Se completan las fachadas de los dos recintos de escaleras y la franja de pared entre plantas, manteniendo los huecos necesarios para subir y bajar. Las habitaciones laterales sustituyen seis grupos de barandillas exteriores por paredes con puertas; esas barandillas quedan inactivas. Las del atrio se conservan.

Las nuevas conexiones permiten rodear el atrio por habitaciones, entrar al ala frontal desde el estudio y volver a cocina, o pasar del dormitorio al retorno superior por el puente. No se añadieron atajos exclusivos de un rol, salto, daño por caída ni reglas nuevas de escape. El balance de persecución sigue pendiente.

Recursos nuevos realmente reutilizados: `Assets/Maps/Dnk_Dev/HospitalHorrorPack/Prefab/P_Floor_01.prefab` y `P_Wall_01.prefab`. Se emplean como módulos geométricos con los materiales de la mansión y una nueva variante `StructureAgedPlaster.mat`, que referencia `Concrete035_2K-JPG_Color.jpg`. No se importó el hospital completo ni el asilo. La variante de material usa rugosidad visual provisional mediante smoothness constante; no se convirtieron ni sobrescribieron los originales o las texturas. Los normal maps y mapas empaquetados de ese material no forman parte de esta intervención.

No se agregaron muebles, puzzles, personajes ni vegetación. Tampoco se cambió LocalPlayerMovement, LocalCrouch o FollowCamera. Los techos superiores siguen como en la construcción anterior, abiertos durante esta fase; no es un acabado artístico final del edificio.

`StructureInspection.txt` registra referencias, suelos y bordes. Las comprobaciones del límite sur y giro junto a pared se trasladan al salón: la pared sur del estudio ahora es una conexión autorizada y ya no debe bloquear el paso. Las pruebas superiores incorporan los nuevos pasos y límites; no se mantienen expectativas de barandilla cerrada donde ahora hay puertas.

Recorrido manual recomendado: vestíbulo → estudio → antesala inferior → paso lateral → cocina → escalera principal → puente superior → cámara frontal → dormitorio → galerías laterales → escalera de servicio → capilla. Repetir al revés y con entradas diagonales; revisar encuadre de cámara y geometría de marcos. No se marcan tareas del roadmap ni se afirma validación multijugador.

La primera ejecución ampliada (`UpperFloorPlayChecks.txt`) obtuvo **90/94 aprobados**. Sus cuatro fallos identificaron dos interferencias: las paredes del enlace inferior llegaban al eje del retorno bajo y una pared antigua desplazada de `Passage -8, -16` atravesaba la nueva antesala (centro aproximado -11,23; 1,80; -24,21). Se acortó el enlace hasta el límite del recinto, se conservó esa pared inactiva y se desactivó una base duplicada que solapaba el suelo ya existente. Tras el ajuste se repitieron **8 casos dirigidos, 8 aprobados y 0 fallidos**, incluidos los cuatro fallos anteriores, el acceso del estudio y la escalera principal en ambos sentidos. El resultado está en `StructureJunctionPlayChecks.txt`. No se repitió completa la suite de 94 después del ajuste y se conserva su informe inicial con los fallos para trazabilidad.

Regresiones ejecutadas después del ajuste: **29/29 de planta baja, 13/13 de jardín/postura y 2/2 de cámara**, sin fallos. Las pruebas usan entrada virtual y física real; cada recorrido recoloca al jugador al inicio. Se observó el renderizado de Game durante las ejecuciones, pero no se realizó una persecución manual continua ni una prueba con dos clientes. Los casos de cámara cubren el vestíbulo y una pared del salón; quedan por revisar los giros en los nuevos recintos, las esquinas y aproximaciones diagonales. No se registraron nuevos errores C# ni aserciones `IsNormalized(dir, 0.0001f)` en el tramo observado de estas pruebas.

La revisión por hashes de los archivos anteriores no detectó cambios en las escenas de referencia, código de gameplay/cámara, documentos de diseño, paquetes, configuración ni recursos importados. Se conserva también la corrección previa de ReadmeEditor. `git diff --check` de código y README no encontró errores de espacios; la escena YAML serializada por Unity contiene espacios finales en campos `value:` vacíos y no se hizo una limpieza masiva ajena al cambio estructural.

## Envolvente y vidrio — 29 de octubre de 2026

`MansionEnvelopeBuilder.cs` completa los techos de las habitaciones superiores, salas laterales, galerías, atrio, ala frontal, puentes y recintos de escaleras. Activa los techos opcionales anteriores y conserva el vacío del atrio a la altura del primer piso. Los techos nuevos están agrupados bajo `Finished envelope` y se pueden ocultar mediante la visibilidad de Scene durante la edición. Se añaden bandas de revestimiento entre plantas para reducir los huecos visuales de la fachada. No se añadieron muebles ni sistemas de gameplay.

Se mantienen los materiales existentes de madera Planks025C, piedra PavingStones111 y el revestimiento Concrete035. Las texturas originales no se sobrescriben; no se añaden telas ni asfalto al interior por coherencia visual.

Se inspeccionó el asset `Assets/Maps/Glass/Glass`: su shader `Anexas/URP/Glass` declara URP y requiere textura opaca para refracción. Se usa una copia del material de ejemplo, `MansionWindowGlass.mat`; la captura de color opaco se activa solo en Main Camera de MansionScene, sin cambiar el URP Asset global. Se añaden 41 paños centrales de 0,85 × 1,10 m con colliders desactivados, conservando los marcos y colisiones de pared existentes. Los paños son una integración provisional del vidrio, no ventanas destructibles ni nuevos pasos. Revisar manualmente el ajuste a los distintos modelos y el coste de transparencias; no se ha aprobado su calidad visual definitiva.

`EnvelopeInspection.txt` recoge cero referencias ausentes/shaders no soportados y cero muestras de borde expuestas al construir. La revisión de medidas corrigió la primera estimación: el renderer de cada ventana abarca toda la pared, por lo que los paños se redujeron para no recubrir los marcos. No se afirma que exista una revisión visual exhaustiva de las 41 ventanas.

En este cierre sí se repitió la suite completa con los techos y vidrio activos: **94/94 aprobados, 0 fallidos**, mediante entrada virtual, controlador y Rigidbody reales. `UpperFloorPlayChecks.txt` contiene ahora ese resultado más reciente; los fallos de la intervención anterior permanecen en Editor.log. Se observó el interior en Game, sin realizar una inspección manual exhaustiva ni una prueba entre dos jugadores. Las regresiones de jardín y los dos casos de giro de cámara descritos arriba son históricos y no se repitieron en esta intervención. Se conserva una copia anterior de la escena en Library/MansionSceneBackups. No se modificaron documentos de diseño, configuraciones globales, paquetes, movimiento, otras escenas ni materiales originales.

## Atrio y sótano de dos accesos

`MansionBasementBuilder.cs` añade un friso entre Y=3,6 y 5,6 alrededor del atrio, por debajo de los barandales. No elimina ni tapa los barandales a su altura y mantiene libre el recorrido inferior.

El sótano vacío mide aproximadamente 44 × 16 m, a Y=-5,6. Tiene dos conexiones independientes con la casa: capilla e invernadero, mediante escaleras de 3,4 m de ancho con descenso de 5,6 m en 16 m. Se reutiliza la colisión suave con peldaños visuales. Paredes y techo inclinados delimitan los accesos. Una división central deja rutas por ambos extremos; no se agregan muebles ni reglas exclusivas de un rol.

La segunda puerta exterior está al norte del sótano, centrada en X=0, Z=53. Es física y permanece cerrada. No hay interacción, condición de victoria ni ruta exterior de escape implementada detrás de ella; sus requisitos se deben diseñar antes de convertirla en una salida funcional. La puerta exterior anterior se conserva.

La primera ejecución obtuvo 13/15: la mesa existente de capilla bloqueaba el nuevo acceso. Se desplazó 2,5 m al oeste y 2,4 m al sur, conservando el objeto. Los fallos permanecen en Editor.log. Las pruebas específicas se registran en `BasementPlayChecks.txt`; usan entrada virtual y Rigidbody real, no una persecución manual. Se conservó una copia completa anterior de la escena en Library/MansionSceneBackups. No se cambiaron documentos de diseño, paquetes, configuración global ni scripts de movimiento/cámara.

La repetición completa terminó **15/15 aprobados, 0 fallidos**: ambos accesos en los dos sentidos, dos desvíos y sus enlaces laterales, bloqueo de la puerta nueva y tránsito del vestíbulo bajo el friso. No se repitieron las suites generales de las plantas anteriores en esta intervención. Quedan pendientes una revisión visual manual del friso y de la cámara en las escaleras, así como persecuciones con dos jugadores cuando exista multijugador. No se marcó el roadmap.

Después de la ejecución apareció una advertencia de Unity `The referenced script (Unknown) on this Behaviour is missing!` durante una recarga. El mensaje no identifica el objeto y su origen queda sin determinar; no se eliminaron componentes para ocultarlo. La validación estática al construir había registrado cero referencias ausentes en la escena. Revisar esta advertencia por separado.

## Cierre de la unión superior del vestíbulo

`MansionAtriumSeamBuilder.cs` completa el cierre exterior entre Y=3,6 y 5,6 y añade el remate inferior de la galería. Se revisó visualmente desde la cámara de Scene colocada por el usuario. El centro del atrio y los barandales superiores se conservan. Antes de aplicar el cambio se guardó una copia de la escena abierta, incluidos los ajustes sin guardar del usuario, en Library/MansionSceneBackups. La comparación por identificadores serializados confirma que no se eliminaron ni cambiaron objetos o componentes previos; solo se añadió el grupo nuevo y su entrada en SceneRoots.

Validación estática: 0 referencias ausentes/no compatibles, 9/9 apoyos y 12/12 pasos libres. Se repitió la suite de sótano y atrio en Play Mode: **15/15 aprobados**, con entrada virtual y física real; incluye el tránsito bajo el friso en ambos sentidos. No es una prueba manual con teclado y ratón ni una revisión visual desde todos los ángulos. No se repitieron las suites generales. La advertencia anterior de script desconocido sigue pendiente de diagnóstico independiente.

## Recursos adicionales propuestos, sin descargar

Verificados en las fichas oficiales de Poly Haven el 27 de octubre de 2026. Todos indican CC0; la [licencia oficial](https://polyhaven.com/license) permite uso y modificación, incluido uso comercial. La integración y compatibilidad de materiales con URP todavía no se han probado.

| Modelo | Licencia | Uso recomendado |
|---|---|---|
| [Gothic Cabinet 01](https://polyhaven.com/a/GothicCabinet_01) | CC0 | Armario tallado para biblioteca y vestíbulo trasero. |
| [Gothic Commode 01](https://polyhaven.com/a/GothicCommode_01) | CC0 | Cómoda para variar el almacenamiento y apoyar futuros objetos. |
| [Sofa 01](https://polyhaven.com/a/Sofa_01) | CC0 | Sofá victoriano para diferenciar el salón. |
| [Arm Chair 01](https://polyhaven.com/a/ArmChair_01) | CC0 | Sillones clásicos para el estudio y salón. |
| [Lantern Chandelier 01](https://polyhaven.com/a/lantern_chandelier_01) | CC0 | Luminaria ornamental para vestíbulos y pasillos. |

Son propuestas sujetas a autorización de importación y evaluación visual. No se añadieron descargas ni paquetes.
