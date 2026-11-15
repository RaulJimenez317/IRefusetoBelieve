# I REFUSE TO BELIEVE
## Roadmap de desarrollo

**Versión:** 1.0  
**Documento de referencia:** `GDD.md`  
**Motor:** Unity `6000.5.6f1`  
**Plataforma objetivo:** PC Windows  
**Estado general:** Prototipo local e integración online Host Mode; validación humana en dos equipos pendiente

## Reglas de trabajo

- [ ] Leer `GDD.md` antes de implementar cualquier mecánica.
- [ ] Trabajar en una etapa a la vez.
- [ ] No marcar tareas como completadas sin verificar su resultado.
- [ ] No modificar decisiones del GDD sin explicar el motivo y solicitar aprobación.
- [ ] No instalar dependencias sin justificar su necesidad y verificar su compatibilidad.
- [ ] No sobrescribir trabajo existente ni ejecutar comandos destructivos de Git sin autorización.
- [ ] Registrar los cambios realizados, las pruebas ejecutadas y los problemas pendientes.
- [ ] Priorizar el prototipo funcional antes de crear todo el contenido del juego.

## Etapa 0 — Preparación del proyecto

- [x] Confirmar la estructura existente del proyecto Unity.
- [x] Confirmar la versión del editor y los paquetes instalados.
- [x] Verificar el estado de Git y conservar los cambios existentes.
- [x] Incorporar este GDD al proyecto.
- [x] Revisar y completar esta checklist.
- [x] Documentar la arquitectura técnica propuesta.
- [x] Documentar la dirección artística.
- [x] Preparar `AGENTS.md`.
- [x] Preparar las skills necesarias para las tareas del proyecto.
- [x] Verificar el SDK Photon Fusion 2.0.13 instalado y su funcionamiento con Unity 6000.5.6f1 mediante compilación y procesos independientes.
- [x] Revisar las dependencias necesarias y posponer las que no se requieran todavía.

**Criterio de aceptación:** la documentación está organizada, las decisiones pendientes están identificadas y no se han introducido cambios innecesarios en el proyecto.

## Etapa 1 — Prototipo local

- [ ] Preparar una escena de pruebas.
- [ ] Configurar el movimiento básico del personaje.
- [ ] Configurar la cámara.
- [ ] Configurar los controles.
- [ ] Crear un escenario temporal con suelo y obstáculos.
- [ ] Probar colisiones y movimiento.
- [ ] Verificar que el personaje puede desplazarse sin atravesar obstáculos.

**Criterio de aceptación:** el personaje puede moverse y mirar alrededor de forma consistente dentro de un escenario de pruebas.

## Etapa 2 — Conexión multijugador

- [x] Configurar la solución de red seleccionada.
- [x] Crear o unirse a una sala para dos jugadores.
- [x] Sincronizar el movimiento de ambos jugadores.
- [x] Asignar los roles de superviviente y monstruo.
- [x] Definir qué lógica controla la autoridad de red.
- [x] Probar la conexión desde dos clientes.
- [x] Registrar los errores de conexión y sincronización.

**Criterio de aceptación:** dos clientes pueden compartir una sesión y observar los movimientos y roles correctos.

## Etapa 3 — Combate y habilidades iniciales

- [ ] Implementar el ataque básico del Hereje.
- [ ] Implementar el primer impacto y la herida leve.
- [ ] Implementar el segundo impacto y la captura del día.
- [ ] Implementar la recuperación después de atacar.
- [ ] Implementar el parry de La Duelista.
- [ ] Implementar el aturdimiento tras un parry exitoso.
- [ ] Implementar los fallos y el enfriamiento del parry.
- [ ] Implementar la habilidad de portales del Hereje.
- [ ] Sincronizar impactos, habilidades, heridas y capturas.
- [ ] Probar ataques y defensas con dos clientes.

**Criterio de aceptación:** los impactos, el parry y la captura producen resultados coherentes para ambos jugadores.

### Avance local autorizado — monstruo único, 01/11/2026

Esta integración es local y no completa el criterio multijugador de la etapa. La petición actual sustituye para el prototipo los monstruos separados por uno con portales y trampas; el GDD permanece pendiente de una revisión documental de esa decisión.

- [x] Crear prefab físico, material URP y Animator del monstruo con los seis clips importados y comprobados en Play Mode.
- [x] Conectar el ataque animado al combate existente y comprobar herida, defensa y bloqueo de ataques repetidos.
- [x] Comprobar aturdimiento de 6 s por parry y disparo, sin reinicio por impactos repetidos, y recuperación del control.
- [x] Crear escena independiente MonsterTestScene y cuatro destinos con soporte y espacio físico comprobados, sin guardar cambios en MansionScene.
- [x] Comprobar teletransporte entre las cuatro zonas, recarga y rechazo de destinos ocupados.
- [x] Crear trampa provisional reutilizable, colocación física, recarga y límite de dos trampas activas.
- [x] Comprobar con los tres supervivientes el bloqueo por trampa, reinicio al soltar clic y liberación tras mantenerlo 5 s.
- [ ] Recorrer manualmente ambas plantas, escaleras, jardín y sótano con el monstruo, revisando cámara, geometría y puertas.
- [ ] Revisar visualmente el contacto del ataque, articulaciones, señales de portal y legibilidad de las trampas; ajustar valores provisionales si corresponde.
- [ ] Validar autoridad, habilidades y combate con dos clientes cuando se implemente la solución de red.

Evidencia automatizada local: `Logs/MonsterChecks.txt`, `Logs/MonsterPreparation.txt` y `Logs/MonsterPortalPlacement.txt`. Las pruebas usan objetos temporales y entrada virtual; no equivalen a un recorrido manual completo. Las tareas originales que requieren sincronización o dos clientes permanecen sin marcar.

### Corrección local — reacción Hit de supervivientes

- [x] Notificar solamente impactos válidos al sistema de presentación, sin retrasar heridas, protección ni capturas.
- [x] Añadir Hit y su prioridad en la capa compartida, con el clip propio de cada superviviente y los ocho estados generales conservados.
- [x] Comprobar reproducción real, movimiento de huesos, retorno a locomoción, captura y cambio de perfil: 36/36 comprobaciones de impacto, 67/67 de poses y 30/30 de habilidades.
- [ ] Revisar manualmente en MansionEscapeScene el contacto del golpe y las transiciones de Hit con marcha, carrera, agachado y Q de los tres supervivientes.

Informes: `Logs/SurvivorHitChecks.txt`, `Logs/SurvivorFinalPoseChecks.txt` y `Logs/SurvivorAbilityChecks.txt`. La primera regresión detectó una reacción heredada al cambiar de personaje; se corrigió y se repitió. No se cambiaron las reglas de daño ni se declara completada la validación multijugador.

## Etapa 4 — Días y flujo de partida

- [ ] Crear el contador de capturas.
- [ ] Terminar el día después de una captura.
- [ ] Permitir continuar después de la primera y segunda captura.
- [ ] Declarar la victoria del monstruo tras tres capturas.
- [ ] Definir el estado del superviviente al comenzar un nuevo día.
- [ ] Conservar el progreso que deba persistir entre días.
- [ ] Reiniciar correctamente el estado de una nueva partida.
- [ ] Registrar el ganador de cada partida.
- [ ] Intercambiar los roles en la segunda partida.
- [ ] Iniciar una tercera partida si cada jugador gana una de las dos primeras.
- [ ] Asignar aleatoriamente los roles de la partida decisiva.
- [ ] Mostrar el resultado de la serie.

**Criterio de aceptación:** se respetan las condiciones de victoria y el progreso de una partida no contamina la siguiente.

### Flujo local de serie por rondas — 01/11/2026

La interfaz llama «partida» a la serie y «ronda» a cada partida del GDD. Esta comprobación usa un único proceso y alterna el control de Jugador 1/Jugador 2; no completa la conexión ni las pruebas con dos clientes.

- [x] Implementar reglas de serie separadas de combate, movimiento e interfaz, con estados explícitos y rechazo de resultados duplicados o de otra ronda.
- [x] Probar asignación inicial aleatoria, intercambio obligatorio y nueva asignación aleatoria en la decisiva.
- [x] Registrar victorias por identidad de jugador, finalizar con dos victorias consecutivas o con la victoria en la tercera decisiva.
- [x] Conectar el resultado a las tres capturas y al recorrido real de llave, puerta y salida existente, sin inventar derrota por tiempo.
- [x] Crear una escena independiente de pruebas y comprobar reinicio de ronda/serie conservando únicamente el marcador entre rondas.
- [x] Comprobar compatibilidad de los tres supervivientes y el monstruo con la instancia de ronda.
- [ ] Completar una partida manual con cada superviviente, revisar HUD, cambio de control y perfiles de prueba durante varias rondas.
- [x] Integrar localmente el flujo con los puzles y las dos salidas funcionales de MansionEscapeScene, comprobados automáticamente; recorrido humano pendiente.
- [ ] Sincronizar roles, resultados y reinicios y comprobarlos con dos clientes.

Evidencia local: `Logs/LocalSeriesChecks.txt`. La preparación de ronda reutiliza componentes y posiciones iniciales fijas; no implementa la generación aleatoria de objetos de la Etapa 5 ni certifica el flujo competitivo en red.

### Ajuste de tamaño del monstruo

- [x] Medir los cuatro modelos en una pose de referencia y ajustar el monstruo a 1,2 veces la altura visual media de los supervivientes.
- [x] Conservar escala uniforme, Avatar, animaciones, alcance y velocidades; ajustar cápsula y pivote manteniendo el apoyo inferior.
- [ ] Revisar manualmente pies, encuadre, escaleras y pasos de la mansión con el nuevo tamaño.

Evidencia: `Logs/CharacterHeightInspection.txt`, `Logs/MonsterHeightAdjustment.txt` y regresiones de `Logs/MonsterChecks.txt`. Las escenas originales y los recursos de los supervivientes se conservan.

## Etapa 5 — Exploración e interacción

- [ ] Crear una sección jugable de la mansión.
- [ ] Implementar la interacción con objetos.
- [ ] Crear un inventario básico.
- [ ] Implementar la generación aleatoria de objetos al iniciar cada partida.
- [ ] Validar las ubicaciones posibles de los objetos esenciales.
- [ ] Implementar puertas y mecanismos.
- [ ] Crear un primer acertijo.
- [ ] Conservar los acertijos resueltos y los accesos desbloqueados durante los días.
- [ ] Implementar una llave y una salida funcional.
- [ ] Permitir escapar cuando se cumplan los requisitos.
- [ ] Probar que la captura no elimina el progreso persistente.

**Criterio de aceptación:** el superviviente puede explorar, conseguir los objetos necesarios, progresar y escapar.

### Avance local — acertijos y dos salidas, 02/11/2026

Escena independiente `MansionEscapeScene`: conserva las escenas anteriores y utiliza la misma autoridad de rondas. Las casillas generales de la etapa permanecen pendientes de su revisión jugable completa; este registro distingue las comprobaciones locales concretas del criterio final.

- [x] Implementar reglas separadas de interfaz y controles para tres llaves, dos cajas fuertes, requisitos globales compartidos y progreso independiente de cada salida.
- [x] Integrar inventario básico, recogida con E, uso con clic izquierdo, selección con rueda y consulta de la nota.
- [x] Integrar fusible, generador, código coherente con la nota y cerradura final en ambas puertas.
- [x] Utilizar el martillo existente para retirar las tablas físicas originales de cada salida, sin funciones alternativas.
- [x] Crear una copia de la mansión con 46 soportes visibles, dos por cada una de 23 zonas, incluido patio y tres sectores del sótano.
- [x] Comprobar distintas distribuciones por ronda, progreso conservado tras captura y reinicio de objetos/mecanismos entre rondas.
- [x] Registrar escapes por las dos rutas en el combate y marcador existentes, con Duelista, YoungBoy y Police.
- [x] Comprobar captura durante el panel de código, bloqueo por trampas/rol, barridos de tamaño físico y rechazo de una ronda con distribución inválida.
- [x] Comprobar 100 planes aleatorios, restricciones por tipo, repetición de la única distribución válida y rechazo de asignaciones imposibles.
- [x] Comprobar en ambos sentidos que cada teclado acepta el código por separado, ambas puertas pueden abrirse y sus estados se reinician en la ronda siguiente; el único generador alimenta ambos.
- [ ] Completar un recorrido humano de búsqueda y escape por cada salida, revisar cámara, modelos y legibilidad de la interfaz en varias resoluciones.
- [ ] Evaluar equilibrio de ubicaciones y duración de búsqueda con dos jugadores; sincronizar distribución e interacciones cuando se implemente la red.

Evidencia local: `Logs/MansionEscapeAuthoring.txt`, `Logs/MansionEscapePointValidation.txt`, `Logs/MansionEscapeChecks.txt`: **169/169 comprobaciones** tras independizar los teclados; las **80/80** de regresión del flujo anterior corresponden al bloque previo. Las comprobaciones de integración recolocan al actor y utilizan física real, API y entrada virtual; no equivalen a una partida manual completa ni a una prueba con dos clientes. El rechazo deliberado de un punto inválido genera un diagnóstico esperado. El usuario confirmó manualmente el recorrido principal antes de esta corrección; quedan por repetir manualmente ambos teclados y rutas corregidos. No se declara terminada la Etapa 5.

## Etapa 6 — Recursos y sistemas adicionales

- [ ] Implementar las heridas persistentes.
- [ ] Definir el límite de penalización por heridas.
- [ ] Implementar un recurso médico de prueba.
- [ ] Consumir correctamente los objetos utilizados.
- [ ] Evitar que los consumibles reaparezcan al comenzar un nuevo día.
- [ ] Añadir sonidos básicos de pasos, puertas e interacciones.
- [ ] Añadir señales reconocibles para las habilidades.
- [ ] Probar las interacciones entre recursos y progreso.

**Criterio de aceptación:** las heridas y los recursos respetan las reglas de persistencia del GDD.

## Etapa 7 — Interfaz y atmósfera

- [ ] Diseñar un menú inicial.
- [ ] Diseñar la interfaz de conexión o sala.
- [ ] Mostrar la habilidad activa y su enfriamiento.
- [ ] Mostrar el inventario y las heridas.
- [ ] Mostrar el día y el contador de capturas.
- [ ] Mostrar las interacciones disponibles.
- [ ] Mostrar el resultado de cada partida.
- [ ] Mostrar el marcador de la serie.
- [ ] Incorporar iluminación y materiales de estilo gótico.
- [ ] Añadir sonido ambiental y efectos de tensión.
- [ ] Verificar la legibilidad de la interfaz en diferentes resoluciones.

**Criterio de aceptación:** el jugador entiende el estado de la partida sin que la interfaz perjudique la atmósfera.

## Etapa 8 — Pruebas y estabilización

- [ ] Probar el flujo completo con dos clientes.
- [ ] Probar las condiciones de victoria del monstruo y del superviviente.
- [ ] Probar el intercambio de roles.
- [ ] Probar la partida decisiva.
- [ ] Probar el reinicio entre partidas.
- [ ] Probar la persistencia entre días.
- [ ] Probar ubicaciones aleatorias de objetos.
- [ ] Probar desconexiones y documentar el comportamiento actual.
- [ ] Revisar errores de consola.
- [ ] Medir el rendimiento del prototipo.
- [ ] Registrar defectos y repetir las pruebas después de corregirlos.

**Criterio de aceptación:** el prototipo completa el ciclo de juego previsto y los errores conocidos están documentados.

## Registro de progreso

### Renovación local · flujo de serie, 02/11/2026

- [x] Auditar las ocho escenas del proyecto y revisar vistas representativas de la mansión. El informe del Editor registra referencias serializadas, scripts, materiales, luces y colliders.
- [x] Conservar el volumen físico de la pared espejada al corregir la escala del collider en las tres escenas de mansión. Los puntos de contacto muestreados coinciden antes y después.
- [x] Volver a ejecutar las regresiones de serie, monstruo, impactos, poses y habilidades. Los informes distinguen el uso de entrada virtual y API del recorrido manual.
- [x] Integrar la selección de Duelista, YoungBoy y Police en la preparación de la serie local. La suite de mansión verifica los tres perfiles, el bloqueo del cambio durante la ronda, los dos escapes y el reinicio.
- [ ] Completar una serie de principio a fin con el menú local en una prueba humana. Revisar HUD, sonido posicional, captura y ambas salidas.
- [x] Incorporar una primera pasada de orientación y lectura visual en la mansión integrada. Las vistas comparables documentan iluminación, placas, contraste de objetos y las dos salidas. La auditoría y las 180 comprobaciones de integración pasaron.
- [ ] Completar un recorrido visual a pie, ajustar los rótulos que se lean peor en ángulo y medir el coste de las luces y renderizadores añadidos.
- [x] Curar el mobiliario y los accesorios de 21 estancias y sectores de la mansión integrada. Se comprobaron los soportes y accesos y pasaron las 180 pruebas de integración.
- [ ] Preparar y verificar una compilación de Windows que arranque en la mansión. El perfil actual arranca en SampleScene.
- [ ] Completar el audio de pasos, ataques, respiración, portales, trampas y ambiente cuando existan recursos adecuados.

Unity 6000.5.6f1 ejecutó 180 comprobaciones de mansión, selección y liberación del cursor, 80 de reglas y ciclo de serie, 67 de monstruo, 36 de impactos, 67 de poses y 30 de habilidades. Los informes se guardan en `Logs`. La prueba negativa de distribución inválida emite un diagnóstico esperado y confirma el rechazo de la ronda.

Para cada sesión de trabajo, registrar:

- **Etapa actual:**
- **Tareas completadas:**
- **Archivos modificados:**
- **Pruebas ejecutadas:**
- **Resultado de las pruebas:**
- **Problemas pendientes:**
- **Siguiente tarea:**

## Reglas para marcar tareas

Una tarea solo se marcará como completada cuando se haya revisado el resultado y se hayan ejecutado las pruebas aplicables. Si no se pudo verificar, debe permanecer pendiente o identificarse como bloqueada.

### Integración del inicio local · 04/11/2026

- [x] Conectar menú, ceremonia, introducción del monstruo y selección del superviviente con una preparación secuencial local y transición de cambio de jugador.
- [x] Conservar la misma instancia de SeriesState, nombres, perfil confirmado y confirmaciones durante las transiciones; impedir el inicio sin ambas confirmaciones y una selección explícita.
- [x] Verificar mediante Play Mode automatizado la entrada a la mansión con los tres perfiles, el intercambio de segunda ronda, la decisiva y el reinicio de serie. 96 comprobaciones del flujo, 80 de serie y 180 de mansión aprobadas.
- [x] Generar capturas de las pantallas del flujo a 1280×720, 1920×1080, 2560×1440 y 3440×1440; comprobar sus escaladores y revisar capturas de presentación.
- [ ] Revisión humana del recorrido completo con ratón y teclado desde MainMenuScene; aprobar tiempos, legibilidad y entrega de controles.

No se valida conexión de red, control simultáneo ni una partida humana completa. Las pruebas de flujo simulan los resultados de ronda mediante la API de SeriesState; las regresiones separadas ejercitan interacciones y reglas existentes. Ver `Docs/UI/FlujoInicioLocal.md`.

### Días, inventario y HUD de ronda · 04/11/2026

- [x] Inventario autoritativo de tres espacios y reemplazo explícito con colocación física segura, recuperación y persistencia entre días, comprobados automáticamente.
- [x] Consumo de llaves 1 y 2 en las dos cajas existentes; llave 3 conservada para desbloqueos independientes. Cadena completa y ambas salidas verificadas en Play Mode automatizado.
- [x] Ceremonias Día 1/2/3 coordinadas con el plazo de LocalCombatState, sin Día 4; diez anclas superiores dedicadas y retorno del monstruo, comprobados mediante física y conectividad.
- [x] HUDs uGUI/TMP, reemplazo, teclado y cuatro resultados según rol; 44 capturas a cuatro resoluciones y comprobación automática de escalado y desbordamiento de texto.
- [x] Regresiones ejecutadas: 206 comprobaciones nuevas, 184 de acertijos, 96 de flujo local y 80 de series, sin fallos.
- [ ] Recorrer una serie completa con teclado/ratón, revisar encuadres en las diez anclas, probar todos los personajes y aprobar legibilidad/tiempos y las siete imágenes procesadas.
- [ ] Validar un ejecutable Windows y, en la etapa futura, red con dos clientes. Esta entrega valida el Editor, no una compilación distribuible ni Photon.

Detalle y evidencias: Docs/UI/RoundInterfaces.md. Los HUD anteriores se conservan como respaldo. No se movió ninguno de los 3.648 Transforms originales de la mansión.
- Regresiones adicionales repetidas: 30/30 de habilidades de supervivientes y 67/67 de monstruo, sin fallos. Total de las seis suites de esta entrega: 663 comprobaciones aprobadas.

### HUD, duración de día y escape físico · 08/11/2026

- [x] Tres espacios abajo a la derecha; habilidades circulares abajo a la izquierda para ambos roles, objetivos arriba y mensajes de recogida blancos. Capturas y comprobaciones de límites de pantalla en cuatro resoluciones.
- [x] Pausa de captura de 1,2 s y tarjetas de 3 s bajo un único plazo de LocalCombatState, sin Día 4 ni cambios en las reglas de daño.
- [x] Escapar caminando por cualquiera de los dos umbrales, sin clic adicional y sobre el suelo existente: 48 comprobaciones con los tres perfiles y ambas salidas.
- [x] Regresiones repetidas: interfaz/días/inventario 258, acertijos 184 y habilidades 30, sin fallos.
- [ ] Aprobación humana de composición, tamaño de iconos y duración de pausa/tarjetas; partida completa con teclado/ratón desde el menú y revisión en el monitor del usuario.

Detalle: Docs/UI/HUDCorrections.md. No se alteró ninguna escena ni distribución de muebles. Los recursos nuevos de armas, portales, trampas y música del usuario se conservaron sin modificaciones.
- [x] Regresión de series repetida: 80/80; las cinco suites de este bloque suman 600 comprobaciones aprobadas sin fallos.

### Placas de HUD y destinos de portal · 08/11/2026

- [x] Dar identidad propia a objetivos, marcador y día con recursos aprobados; mantener inventario y habilidades periféricos y paleta coherente.
- [x] Mostrar cuatro destinos de portal con siluetas, teclas y selección destacada; durante la apertura representar la llegada comprometida, sin cambiar la mecánica.
- [x] Repetir pruebas: HUD/ronda 291/291 y monstruo 67/67; generar 52 capturas finales en cuatro resoluciones y comprobar texto y escalado.
- [ ] Revisión artística y de legibilidad en juego por el usuario, en su monitor y durante una partida humana completa.

Detalle, capturas y archivos: Docs/UI/HUDArtPolish.md. No se modificaron escenas ni menús aprobados.

### Death durante captura y selector derecho · 08/11/2026

- [x] Reubicar el selector de portal abajo a la derecha conservando diseño, teclas y datos; comprobar anclaje y límites en cuatro resoluciones.
- [x] Conectar Death propio de los tres supervivientes mediante un estado compartido con prioridad; conservar las trece asignaciones previas de cada override, WalkNew incluido.
- [x] Coordinar la pausa con la duración real del clip bajo el reloj de combate, mantener la tarjeta tres segundos y diferir la presentación final sin retrasar el registro de victoria.
- [x] Repetir verificaciones: impactos/Death 45, interfaz/ronda 306, habilidades 30 y acertijos 184, sin fallos.
- [ ] Revisión humana de caída/contacto, encuadre junto a obstáculos, captura estando agachado y ritmo de los cambios de día.

Detalle y archivos: Docs/UI/CaptureDeath.md. Se conservan las modificaciones manuales previas de escena y recursos.
- [x] Regresión de series repetida: 80/80. Las cinco suites de este bloque suman 645 comprobaciones aprobadas sin fallos.

### Apoyo de Death y antecámaras · 08/11/2026

- [x] Corregir Root Transform Y de los tres Death con una prueba controlada de Duelista y mediciones antes/después; mantener Root Motion apagado y conservar Avatars/rigs.
- [x] Verificar caída y cadera cerca del suelo con clips y esqueleto reales de los tres personajes; capturar sus poses finales desde una cámara de prueba.
- [x] Añadir las dos pequeñas antecámaras con suelo continuo, techo, paredes y luz tenue; conservar todos los Transforms originales y las reglas de escape.
- [x] Vincular los herrajes existentes a la apertura de su puerta para evitar piezas flotantes; comprobar cierre visual del fondo y ambas rutas.
- [ ] Revisión humana de Death en escaleras/desniveles, contacto fino de manos/ropa, y aprobación de la iluminación de las dos salas en el monitor del usuario.

Evidencias y archivos: Docs/UI/ExitAntechambersAndDeath.md. No se generan builds Windows ni pruebas de red en este bloque.
- [x] Regresiones finales repetidas con la escena terminada: Death/impactos 48, interfaz/ronda 340, escape caminando 48 y acertijos 184; total 720 aprobadas sin fallos.


### Pulido de combate, recogida y cámara · 09/11/2026

- [x] Adelantar la inmovilización del monstruo al barrido frontal sin alterar contacto, daño ni recuperación; verificar movimiento/impacto con Animator y física reales.
- [x] Integrar clic derecho de inspección en los tres supervivientes y probar su convivencia con Q del Policía, devolución de FOV y obstrucciones.
- [x] Colocar descripción/código en blanco sobre el inventario y distinguir la nota con rojo apagado; comprobar texto y límites en cuatro resoluciones.
- [x] Añadir bisagras reales, apertura progresiva e interior con repisa a las dos cajas; verificar recogida con una E desde varias posiciones y agachado, con oclusión externa activa.
- [x] Cerrar los bucles sostenidos de Pistol Idle/Run y comprobar más de dos ciclos; conservar rigs/Avatars y Root Motion desactivado.
- [x] Repetir ocho suites: GameplayPolishChecks 65, SurvivorAbilityChecks 46, MonsterChecks 80, SurvivorHitChecks 48, SurvivorFinalPoseChecks 67, LocalSeriesChecks 80, MansionRoundChecks 340, MansionEscapeChecks 184; total 910 aprobadas, sin fallos.
- [x] Mantener 52/52 ubicaciones y 11/11 accesos, ambas rutas de escape y reinicio de objetos/serie; no regenerar la carpeta Previews.
- [ ] Prueba humana del ritmo de ataque, apertura junto al jugador, lectura de nota y cámara de hombro en pasillos/desniveles/agachado; aprobación visual en el monitor del usuario.

Detalle: Docs/GameplayPolish.md. No se instalaron paquetes, no se modificó el GDD y no se implementó red ni se realizaron commits.

### Contacto y presentación de la trampa · 09/11/2026

- [x] Sustituir la captura por proximidad de cápsula por contacto de suelas con la placa central; verificar paso lateral y presión en los tres perfiles, conservando la física del personaje.
- [x] Mostrar progreso circular uGUI del mismo estado de liberación de cinco segundos, reinicio al soltar y recuperación; comprobar límites y texto en cuatro resoluciones.
- [x] Animar cierre/apertura de las mandíbulas en copias propias del mesh, conservando el modelo importado y sus materiales; revisar renders abierto/cerrado.
- [x] Añadir presentación procedural provisional de colocación, reacción y esfuerzo sobre los rigs; verificar continuidad, pies, cancelación por aturdimiento y retorno a locomoción, sin Root Motion ni clips nuevos.
- [x] Ejecutar siete suites: trampa 66, monstruo 80, habilidades 46, impacto/Death 48, poses 67, acertijos 184 y HUD/ronda 340; 831 aprobadas en los informes finales. Repetir individualmente las dos suites de mansión tras detectar interferencia del lanzador.
- [ ] Prueba humana de pisada/contacto fino, postura y manos con los tres personajes, captura agachado o en desniveles y encuadre del círculo durante persecuciones.
- [ ] Evaluar clips específicos de colocación, atrapamiento y liberación para reemplazar las poses provisionales; no se encontraron estos clips ni se generaron animaciones definitivas.

Detalle: Docs/TrapRefinement.md. Sin cambios guardados en escenas, muebles, reglas de combate, paquetes o controles. No se llenó Docs/UI/Previews ni se realizaron commits.

#### Revisión de pisadas al correr y tamaño

- [x] Ampliar uniformemente la trampa un 15 %, con trigger, región interior y comprobación de colocación acordes al modelo.
- [x] Comprobar el barrido completo a altura válida y el apoyo estrecho del centro inferior de la cápsula; mantener seguros los pasos laterales y excluir teletransportes.
- [x] Ejecutar 36 carreras de los tres perfiles desde cuatro direcciones, variando fase y giro de la trampa independientemente; 107 comprobaciones específicas y 80 de regresión del monstruo aprobadas, sin fallos.
- [ ] Confirmar manualmente el nuevo tamaño y contacto durante persecuciones en MansionEscapeScene, especialmente junto a desniveles. No se acredita una partida humana mediante estas pruebas automatizadas.

### Sangre estilizada de combate · 09/11/2026

- [x] Añadir partículas URP únicamente a golpes confirmados, captura aceptada por trampa e impacto de pistola sobre el monstruo real; conservar daño, defensas, recargas y capturas.
- [x] Crear recurso propio con alfa, tonos burdeos, gravedad, plano cosmético de suelo, desvanecimiento, máximo de ocho ráfagas y eliminación a los 1,6 s.
- [x] Ejecutar 51 comprobaciones específicas, incluidas ausencia en fallos/defensas, sincronización del ataque animado, menor cantidad para Police y limpieza bajo estrés; revisar un render generado en Unity.
- [x] Repetir regresiones de monstruo 80, habilidades 46 e impactos/Death 48; total 225 comprobaciones aprobadas sin fallos en los informes finales.
- [ ] Aprobar visualmente el efecto desde las cámaras normales de MansionEscapeScene y revisar escaleras/esquinas; perfilar el coste en la mansión sobre el equipo objetivo. No se realizó una partida manual completa.

Detalle: Docs/CombatBlood.md. No se modificaron escenas, prefabs existentes, FBX, paquetes, configuración general ni reglas de combate. Sin commits.

#### Mayor presencia de sangre y rastro temporal

- [x] Aumentar a 48 gotas visibles para machete y 32 para trampa, con estiramiento según velocidad, manteniendo las cinco pequeñas del disparo al monstruo.
- [x] Añadir salpicadura inicial y gotas separadas sobre suelo validado; rechazar huecos, obstáculos y discontinuidades de altura sin agregar colliders ni cambiar el combate.
- [x] Mantener cada mancha cuatro segundos y desvanecerla durante tres; limitar a 24 marcas y ocho emisores, con hasta seis marcas por impacto y limpieza con la ronda.
- [x] Comprobar que la trampa deja una acumulación sin repetir marcas estando inmóvil y permite un rastro breve después de la liberación normal.
- [x] Ejecutar 102 comprobaciones específicas y repetir monstruo 80, habilidades 46 e impactos/Death 48: 276 aprobadas. Revisar renders de salpicadura, rastro y acumulación de la trampa.
- [ ] Aprobar cantidad, tamaños y contraste desde las cámaras normales de MansionEscapeScene; revisar suelos irregulares y rendimiento en la mansión. No se realizó una partida humana completa.

Se corrigió MaterialPropertyBlock para inicializarlo en Awake y se repitió la prueba completa con vigilancia de errores. Detalle y recursos: Docs/CombatBlood.md. Se conservan los cambios anteriores; no se modifican escenas ni se instalan paquetes.


#### Integración de sangre irregular — 09/11/2026

- [x] Integrar las texturas aprobadas en el prefab compartido usado por MansionEscapeScene, con tres salpicaduras principales grandes y gotas irregulares; conservar las entradas de impacto confirmado sin otro sistema de combate.
- [x] Reutilizar los PNG de suelo/pared y el rastro, validar superficies, mantener límites y caducidad sin alterar el Render Pipeline.
- [x] Ejecutar CombatBloodChecks ampliado: 114 aprobadas, incluidas defensas, fallos, identidad de disparo, trampas, superficies y limpieza; corregir las mediciones temporales del arnés anterior.
- [x] Ejecutar MansionBloodChecks: 14 aprobadas, con inicio real de ronda, golpe animado, efecto único, fallo sin sangre, suelo receptor y caducidad; revisar la captura del impacto en la mansión.
- [ ] Aprobación humana de intensidad desde las cámaras normales de ambos roles, esquinas, desniveles y perfil de rendimiento en el equipo objetivo.

Detalle y limitaciones: Docs/CombatBloodIntegration.md. Las evidencias son automatizadas de Play Mode y renders, no una partida humana completa. Se conserva el trabajo previo y no se guardan cambios en escenas.

- [x] Repetir regresiones de monstruo 80, habilidades 46 e impactos/Death 48; con las dos suites de sangre, 302 comprobaciones aprobadas sin fallos finales.


### Apoyos, inmovilización y tamaño — 10/11/2026

- [x] Extender manchas de pared a 3,5 m conservando seguridad y caducidad; 116 comprobaciones de sangre aprobadas.
- [x] Corregir apoyo tras captura corriendo mediante suelo y alcance real de las piernas; bloquear empujes durante la trampa y restaurar restricciones al liberar. Suite de trampa: 218 aprobadas con tres perfiles y 36 carreras.
- [x] Ampliar monstruo un 5 %, conservar proporciones, radio, velocidades y ataque, adaptar cápsula/cámara; verificar 23 sectores y 17 comprobaciones de Play Mode en MansionEscapeScene con ocho recorridos físicos de escaleras y cuatro destinos.
- [x] Auditar ojos de los tres perfiles frente a Tripo y comprobar UV idénticas y ausencia de huesos oculares; conservar originales y comparativas.
- [x] Corregir la alineación ocular en copias de presentación de los tres perfiles, conservando FBX/albedo originales: 44 comprobaciones aprobadas en Editor/Play Mode, 67 regresiones de animación aprobadas y revisión de renders frontales/oblicuos. Ver Docs/SurvivorFaceRepair.md.
- [ ] Aprobar visualmente la corrección ocular desde las cámaras normales y distintas luces; permanecen defectos originales de pelo y sombreado.
- [ ] Revisión humana de apoyo fino, desniveles y nueva escala desde las cámaras normales.

Detalle: Docs/CharacterPolish.md. No se guardan escenas, no se instalan paquetes ni se hacen commits.

- [x] Repetir regresiones finales: monstruo 80, Hit/Death 48 y habilidades 46. Total del bloque: 525 comprobaciones aprobadas en seis suites, además de 23 sectores auditados; los ojos seguían pendientes al cerrar ese bloque, antes del ajuste posterior.


### Curación única y feedback de trampas — 10/11/2026

- [x] Incorporar el modelo médico existente y su icono Sprite con alfa real, sin modificar los recursos originales ni las escenas.
- [x] Generar un botiquín por ronda entre los 52 soportes normales, mantenerlo entre días y consumirlo una sola vez en el inventario de tres espacios.
- [x] Canalizar cinco segundos de clic continuo con anillo verde; comprobar aviso sano, cancelación, recuperación de movilidad y de un golpe cuando corresponda, sin borrar capturas ni superar dos impactos pendientes.
- [x] Restaurar movilidad al comenzar el Día 2; conservar el caso de herida persistente al Día 3.
- [x] Mostrar el motivo del rechazo de trampa sin gastar recarga, conservando validación física y bloqueando colocaciones al otro lado de obstáculos finos.
- [x] Ejecutar 632 comprobaciones finales sin fallos en cuatro suites; comprobar 52 puntos, 11 accesos, 200 distribuciones y HUD en cuatro resoluciones. Revisar dos capturas a 1920×1080.
- [ ] Aprobación humana de ritmo de curación, volumen, visibilidad del botiquín y avisos durante persecuciones reales.

Evidencias y límites: Docs/HealingAndTrapFeedback.md. No se afirma una partida humana completa ni una validación de networking.


### Correcciones de audio e inventario tras prueba local — 10/11/2026

- [x] Limitar el clic de interfaz a pulsaciones en menú principal y ceremonia, bajando su volumen y manteniendo hover/selección silenciosos.
- [x] Comprobar música durante sorteo e intercambio reales, campana al final y fragmento audible del portal 3D por uso.
- [x] Alternar los dos ambientes ocasionales mediante extractos medidos y emisores cercanos despejados, sin música continua de ronda.
- [x] Sincronizar el movimiento sonoro del machete con su fase frontal, conservando impacto, daño y recuperación.
- [x] Mostrar selección roja del inventario y una estela/destello breves del disparo ya resuelto, con limpieza y sin bala física adicional.
- [x] Ejecutar la suite integrada de presentación: 366 comprobaciones, con paneo estéreo nativo y ambas salidas independientes.
- [ ] Aprobación humana del volumen competitivo con auriculares y del aspecto/visibilidad del disparo durante persecuciones.

Detalle y regresiones: Docs/PresentationAudioAndMenu.md. No se declara validación con dos clientes ni una partida humana completa.

- [x] Completar las regresiones finales de monstruo (80), habilidades (47), acertijos/serie (184) y curación/trampas (321), conservando 52 soportes, 11 accesos y los hashes de la mansión guardada y MP3.


### Continuidad de preparación y ojo residual de Duelista — 10/11/2026

- [x] Conservar RoleMusic durante ceremonia, lectura y confirmaciones en MonsterBriefingScene y SurvivorSelectionScene, sin reiniciar la fuente; detenerla al cargar la mansión y recuperar MenuMusic al cancelar.
- [x] Reproducir el sonido del portal una única vez al aceptar su apertura, con destino y recarga sin cambios.
- [x] Corregir el iris residual del flequillo y el ojo parcialmente cubierto de Duelista, conservando geometría, rig, texturas originales y las otras variantes faciales.
- [x] Ejecutar 391 comprobaciones integradas de presentación, 44 de integración facial y siete comparativas; inspeccionar vistas frontal y ±35 grados en Unity.
- [ ] Revisión humana del flequillo en cámara de hombro y escucha del fondo durante la preparación local completa.

Evidencias: Logs/PresentationUpgrade/Checks.txt, Logs/FaceRepair/Checks.txt, Logs/DuelistEye/Checks.txt y BeforeAfter.png. Sin cambios de escenas, reglas de serie, paquetes ni commits.


### Cobertura de sangre en paredes — 11/11/2026

- [x] Auditar 1220 escenarios de recepción en la mansión sin editar su distribución.
- [x] Adaptar búsqueda y tamaño a paredes laterales, tramos estrechos e impactos bajos; mantener un máximo de una marca por solicitud y alcance de 3,5 m.
- [x] Resolver superficie visible y pequeños relieves, con apoyo de 25 muestras y limpieza de la malla temporal; conservar recursos y pipeline.
- [x] Ejecutar 127 comprobaciones de sangre y 14 de integración sin fallos, e inspeccionar un render sobre pared real. Validar hashes de escenas y recursos protegidos.
- [ ] Revisión humana durante persecuciones junto a paredes, ventanas, escaleras y marcos; perfil de coste en build Windows si corresponde.

Evidencia: Docs/WallBloodCoverage.md y Logs/WallBlood. Los 38 escenarios sin huella válida se rechazan, no se ocultan con una marca flotante.


### Photon Fusion Host Mode · bloque 1 (salas y preparación) — 11/11/2026

- [x] Añadir Multijugador conservando Jugar local, con salas Host/Client de dos plazas, código y región explícita.
- [x] Verificar con procesos independientes conexión, identidades A/B, roles del Host en ambos sentidos, confirmaciones, bloqueo por falta de disponibilidad y cuenta regresiva.
- [x] Conservar una única instancia autoritativa de SeriesState en el Host; comprobar reglas de intercambio y decisiva mediante pruebas puras, sin activar gameplay de red.
- [x] Comprobar sala inexistente, sala llena, cancelación, desconexión del Host, limpieza y creación de otra sala sin Runner duplicado.
- [x] Repetir el flujo local hasta MansionEscapeScene y su inicialización con 52 soportes; conservar identidad de SeriesState y ausencia de Runner local.
- [ ] Aprobar visualmente la nueva entrada y lobby desde el monitor del usuario; probar teclado y nombres en dos equipos físicos y redes diferentes.
- [x] Conectar la preparación a la mansión mediante carga coordinada de Fusion; continuación técnica en el Bloque 2.

Detalle y límites: Docs/Networking/FusionBlock1.md. Evidencias: Logs/OnlineBlock1; los resultados de red provienen de ejecutables independientes conectados a Photon, con botones/API automatizados, no de una partida humana ni de una simulación de dos jugadores dentro del mismo Runner.

### Photon Fusion Host Mode · bloque 2 (fases 3 y 4) — 12/11/2026

- [x] Crear dos actores de red con InputAuthority individual y física exclusiva del Host, incluyendo Host superviviente y Host monstruo.
- [x] Conservar motores Rigidbody, Avatars, WalkNew, controladores y Root Motion desactivado; usar entrada Fusion continua sin RPC de movimiento.
- [x] Corregir convivencia entre interpolación y física, buffers del propietario sin predicción y duración de transiciones desde Idle largo.
- [x] Verificar clips y huesos de caminar, carrera, agachado, heridas y regreso tras habilidades; comprobar entrada real a Death en ambos procesos.
- [x] Validar alcance/obstáculo, impacto único, sangre solo confirmada, parry, evasión, pistola, aturdimiento y recargas originales en ejecutables independientes.
- [x] Replicar portales y trampas, anclaje, liberación mantenida y despawn; limpiar entrada/modal al abandonar.
- [x] Ejecutar perfiles de red bilaterales de 50/100/150 ms, con jitter/pérdida configurados, registrando RTT y frames por separado.
- [x] Inspeccionar las dos ventanas Windows y capturas de cámaras propias; conservar escenas y prefabs locales.
- [ ] Validación humana completa con ratón/teclado y audio espacial en dos ordenadores y redes diferentes.
- [ ] Perfil GPU en un equipo por jugador; no extrapolar los FPS de dos ventanas en el mismo portátil ni el headless al rendimiento final.
- [ ] Decidir tras esas pruebas si la respuesta competitiva necesita predicción/reconciliación y compensación de latencia; no se han añadido automáticamente.
- [ ] Fases 5/6: inventario, acertijos, días, escape y serie completa online. No iniciadas; la captura es el límite explícito de este bloque.

Evidencias y limitaciones: Docs/Networking/FusionBlock2.md. Las comprobaciones de red usan ejecutables reales conectados a Photon y dispositivos/intenciones automatizados. No equivalen a una partida humana completa ni a pruebas en dos equipos físicos.


### Continuidad online integral — 12/11/2026

- [x] Convertir Jugar en entrada a crear/unirse y conservar Modo entrenamiento, sin alterar recursos del menú.
- [x] Integrar inventario de tres espacios, reemplazo seguro, objetos físicos persistentes, las dos cajas, curación, generador, nota y códigos mediante autoridad del Host.
- [x] Conservar los 52 soportes, los 11 mecanismos y el progreso independiente de las dos salidas, compartiendo solamente su energía.
- [x] Reutilizar los días y los spawns dedicados; conservar inventario y mundo entre días, sin Día 4.
- [x] Conectar escape/captura, resultados por propietario, confirmaciones de ambos participantes, intercambio, decisiva y nueva serie a la misma instancia de SeriesState.
- [x] Reutilizar los HUD completos y el menú sin pausa; evitar modales del superviviente en el monstruo y controles de preparación sobre el marcador.
- [x] Comprobar series completas con procesos Photon independientes, Host en ambos roles y perfiles adversos; conservar pruebas de regresión local y del acceso de entrenamiento.
- [ ] Jugar una serie humana completa en dos ordenadores físicos y redes diferentes; aprobar respuesta, navegación real, sonidos y legibilidad.
- [ ] Decidir con esa prueba si la respuesta sin predicción resulta suficiente para persecuciones competitivas a RTT alto.
- [ ] Reconexión y migración de Host (no implementadas; la desconexión cierra la sesión sin inventar victorias).

Evidencias, métricas y límites: Docs/Networking/FusionFullGame.md y Logs/OnlineFullGame. Las pruebas automáticas usan fixtures que reposicionan actores; no se presentan como un recorrido humano de la mansión ni como una garantía de ausencia de lag.


### Respuesta online y botón de entrenamiento — 13/11/2026

- [x] Registrar la prueba humana del usuario con dos ordenadores en la misma conexión: vista correcta del Client, demora perceptible al correr/golpear. No equivale a validar redes distintas ni esta nueva revisión.
- [x] Medir antes/después con la misma build y perfil 100; publicar también RTT, frames y coste de envío.
- [x] Enviar la transición de Animator ya iniciada por el Host, muestrear entrada desde OnInput y utilizar la frecuencia completa de envío sin modificar la física ni reglas.
- [x] Conservar autoridad del Host y verificar combate de los tres supervivientes, roles, trampas y serie completa con perfil adverso.
- [x] Mejorar Modo entrenamiento con recursos aprobados y comprobar su navegación y flujo offline (11 controles), sin Runner.
- [x] Repetir 340 comprobaciones locales de días, inventario y HUD sin fallos.
- [ ] Repetir la prueba humana en dos equipos con la nueva build y registrar F4; evaluar la respuesta con sus RTT/FPS reales.
- [ ] Bloque específico de predicción/reconciliación si sigue siendo insuficiente: no implementado ni sustituido por desplazamientos visuales sin validar.

Informe: Docs/Networking/OnlineResponse.md. Vista del menú: Logs/OnlineResponse/Training/training-menu.png. No se modificaron escenas, prefabs, FBX ni paquetes.

### Defensa completa y ajuste de presentación propia — 13/11/2026

- [x] Aplicar la autorización de protección durante el clip completo de Parry y Dodge, sin extender el impulso físico de evasión ni cambiar recargas.
- [x] Mantener un solo aturdimiento por parry y cancelar la protección al terminar/interrumpir la presentación.
- [x] Comprobar defensa tardía con combate real del Host y dos procesos Photon; daño y sangre no se generan por el contacto defendido.
- [x] Reducir el retraso de presentación del proxy propio, conservando interpolación de oponentes y saltos de teletransporte sin suavizar.
- [x] Comparar ambas presentaciones a perfil 100: inicio visible de movimiento 306,0 → 260,9 ms en una corrida por variante; sin afirmar mejora del RTT ni respuesta inmediata.
- [ ] Repetir prueba humana en dos equipos: parry/evasión al principio y final del clip, correr/parar, colisiones y cámara. La prueba automatizada adversa no equivale a sensación de fluidez aprobada.
- [ ] Evaluar predicción/reconciliación como bloque independiente si la respuesta autoritativa sigue siendo insuficiente; no implementada en esta revisión.

Evidencias y limitaciones: Docs/Networking/OnlineResponse.md, Logs/OnlineDefenseResponse. Se conservan los cambios previos del menú y del transporte.

### Segundo mapa — estructura del cementerio — 13/11/2026

- [x] Inspeccionar la escala de la mansión completa y los recursos del Cemetery Kit V1.25 sin modificar los originales.
- [x] Crear CemeteryScene independiente: trece sectores, dos salidas opuestas, terrazas, puente, seis escaleras y cripta de doble acceso.
- [x] Crear seis prefabs propios y arquitectura adicional; conservar originales y usar copias URP de los materiales antiguos.
- [x] Incorporar cuatro pasos agachados y rutas de pie alternativas, con volúmenes de los dos personajes comprobados mediante MansionWalkability.
- [x] Validar 249 condiciones de estructura/referencias/conectividad y generar cinco vistas, incluidas cámaras a baja altura.
- [x] Ejecutar 155 comprobaciones en Play Mode con los motores Rigidbody existentes: ambas cápsulas recorren las once rutas de pie, el superviviente atraviesa los cuatro pasos bajos y el monstruo queda bloqueado por sus techos. Corrida final sin excepciones; no es una partida online o humana.
- [ ] Aprobar la distribución mediante un recorrido humano y persecuciones con ambos roles; no equivale al recorrido automático.
- [ ] Acabado artístico del cementerio: vegetación, variación de superficies, narrativa ambiental y perfil gráfico en build.
- [x] Distribución de objetos, once mecanismos reales y pruebas completas de ambas salidas con la cadena existente; integración y evidencias del 14/11/2026 en Docs/Maps/CemeteryGameplay.md.
- [x] Spawns diarios y destinos de portal específicos; selección de mapa por el Host y carga Fusion, sin duplicar SeriesState. Entrenamiento mantiene Mansión; CemeteryScene también se verifica localmente.

El alcance inicial fue estructura y recorrido independiente. La integración posterior en partidas está documentada en Docs/Maps/CemeteryGameplay.md; la evidencia estructural original sigue en Docs/Maps/CemeteryStructure.md y Logs/Cemetery.

### Ambientación y balance de comienzo — 14/11/2026

- [x] Conservar la ampliación manual guardada del cementerio, verificando 1.109 transforms originales sin cambios y 249 condiciones de estructura.
- [x] Añadir paisaje exterior, cielo y niebla para ocultar el vacío desde terrazas, sin colliders o luces adicionales.
- [x] Reducir 10 % la velocidad nominal del monstruo en el motor compartido: 3,6/5,4 m/s con las bases actuales.
- [x] Imponer diez segundos a las cinco habilidades especiales tras cada tarjeta de día/ronda, con autoridad local/Host y HUD alimentado por los estados existentes.
- [x] Verificar 350 controles locales de ronda y 55 de habilidades, combate y serie completa con dos ejecutables Photon; mantener recargas normales después de utilizar habilidades.
- [ ] Validación humana de balance y horizonte en el mapa ampliado; repetir en dos equipos con la carpeta completa de la nueva build.

La integración posterior del cementerio en partidas se registra en el bloque siguiente. Evidencias de balance/horizonte: Docs/Gameplay/DayStartBalance.md, Logs/DayStartBalance y Logs/CemeteryPolish.

### Integración jugable del cementerio y selector de mapas — 14/11/2026

- [x] Conservar la geometría y poses originales; desactivar el recorrido de prueba y usar exclusivamente los actores de la ronda.
- [x] Añadir 26 soportes válidos en 13 sectores, once mecanismos, seis apariciones diarias y cuatro destinos de portal, reutilizando inventario, acertijos, combate y HUD.
- [x] Host elige Mansión/Cementerio/Aleatorio con fotografías reales y «?»; sincronizar la resolución y conservarla mientras la sala esté abierta.
- [x] Conservar SeriesState y los sorteos/intercambios existentes; añadir CemeteryScene al final de Build Settings sin cambiar los índices previos.
- [x] Aprobar 1.489 validaciones físicas/referencias/generación, 350 controles locales por mapa, 45 de preparación y las seis suites online de dos procesos de Docs/Maps/CemeteryGameplay.md.
- [x] Verificar el selector mediante 114 controles y capturas a cuatro resoluciones reales, incluida ultrawide, y generar build sin errores/advertencias.
- [ ] Recorrido humano de escape y persecuciones en el cementerio con dos ordenadores físicos; perfil gráfico, balance, escondites y legibilidad durante juego real.
- [ ] Selector de mapas para entrenamiento, si se solicita; el botón actual conserva la mansión predeterminada.

Detalle completo, fallos corregidos, archivos y evidencia: Docs/Maps/CemeteryGameplay.md, Logs/TwoMaps. Las pruebas online usan procesos independientes y transporte Photon con latencia simulada; no se presentan como pruebas humanas ni de dos redes físicas.

### Revisión de controles, creación de sala y mecanismos — 14/11/2026

- [x] Abrir elección de mapa después de Crear sala; sin Runner hasta elegir, con cancelación y foco de teclado.
- [x] Restaurar velocidad original del monstruo 4/6 m/s y cancelar curación al caminar/correr sin consumir el objeto.
- [x] Usar el prefab Keypad URP en las cuatro salidas conservando la autoridad y códigos independientes existentes.
- [x] Alinear tablas/candados/umbrales con las hojas reales del cementerio y agrupar sus conjuntos; colocar el generador junto a pared y usar su panel frontal.
- [x] Añadir Ventana / Pantalla completa a las opciones compartidas y comprobar ambos modos en un ejecutable gráfico.
- [x] Verificar 233 condiciones de mecanismos, 333 de curación, 350 de ciclo local por mapa y 70 de selector en cuatro resoluciones.
- [x] Ejecutar las tres series online (Mansión, Cementerio y Aleatorio) mediante la creación de sala real de UI, más combate con velocidades originales, con dos ejecutables y 100 ms simulados; todas las corridas finales sin fallos.
- [ ] Revisión humana final en dos PC de visibilidad de teclados, generador, circulación y opciones; las pruebas sintéticas no sustituyen esa partida.

Resultados online y archivos de la revisión: Docs/Gameplay/MechanismRevision.md, Logs/MechanismRevision y las corridas recientes de Logs/TwoMaps. Esta petición posterior sustituye la reducción del 10 % registrada en el bloque de balance anterior; no modifica los cooldowns de inicio.

### Ajustes de sala y resultados — 14/11/2026

- [x] Compactar el formulario y la espera de sala conservando el selector de mapas separado.
- [x] Corregir la creación del caret de TMP y comprobar foco/escritura mediante clics repetidos en los tres campos.
- [x] Centrar CONTINUAR / NUEVA SERIE y mantener Ver otro jugador debajo en entrenamiento.
- [x] Anunciar el ganador por nombre de identidad según SeriesState, verificando finales de dos y tres rondas y reinicio en las pruebas de presentación.
- [x] Verificar 197 condiciones de formulario/selector y 390 de ciclo local con resultados a cuatro resoluciones; build sin errores ni advertencias.
- [x] Repetir la serie decisiva con dos ejecutables Photon: 399/370 controles Host/Client aprobados, incluido anuncio final y reinicio.
- [x] Repetir la serie de dos victorias consecutivas en Mansión con dos ejecutables: 280/268 PASS Host/Client, nombres correctos y anuncio eliminado al reiniciar.
- [ ] Revisión humana de foco de escritura y resultados con nombres personalizados en dos PC físicos.

Detalle y evidencia: Docs/Gameplay/UIPolish.md. No se cambian reglas de serie, escenas, prefabs ni recursos visuales.
