# I REFUSE TO BELIEVE
## Game Design Document (GDD)
**Versión 1.2 — Diseño actualizado**

**Estado del proyecto:** En desarrollo conceptual  
**Título:** I Refuse to Believe *(provisional)*  
**Género:** Terror psicológico asimétrico multijugador 1 contra 1  
**Estilo:** Horror gótico estilizado en 3D  
**Modo principal:** Serie competitiva de dos partidas con roles invertidos y una tercera partida decisiva en caso de empate  
**Plataforma objetivo:** PC con Windows  
**Motor:** Unity `6000.5.6f1` con C#  
**Jugadores:** 2 por enfrentamiento

---

## 1. Concepto general

I Refuse to Believe es un videojuego de terror psicológico asimétrico en el que dos jugadores se enfrentan dentro de una mansión gótica abandonada.

Uno juega como superviviente y debe explorar, encontrar objetos, resolver acertijos y escapar. El otro controla a un monstruo con habilidades sobrenaturales cuyo objetivo es capturar al superviviente.

La experiencia combina persecuciones, exploración libre, tensión psicológica y toma de decisiones. El superviviente no dispone de armas convencionales para derrotar al monstruo, por lo que debe aprovechar el entorno, esconderse, engañarlo y utilizar sus habilidades defensivas.

El enfrentamiento competitivo se compone de dos partidas con los roles intercambiados. Si cada jugador gana una, se juega una tercera partida decisiva con los roles asignados aleatoriamente.

## 2. Identidad y título

El título provisional, **I Refuse to Believe**, significa «Me niego a creer».

Representa la resistencia de una persona a aceptar una realidad aterradora. Puede referirse a los sucesos sobrenaturales de la mansión, a las criaturas que la habitan o a la dificultad de distinguir entre lo real y lo ilusorio.

El título busca transmitir misterio y terror psicológico sin explicar directamente la historia.

La identidad visual utilizará espacios oscuros, arquitectura gótica, símbolos ficticios, iluminación tenue y criaturas inquietantes. La intención no es depender únicamente de sustos repentinos, sino generar miedo mediante la incertidumbre y la sensación de estar siendo observado.

## 3. Género y referencias

El juego pertenece al género de terror asimétrico multijugador 1 contra 1.

Sus principales pilares son:

- La tensión de ser perseguido por un enemigo controlado por otra persona.
- La exploración libre de una mansión con objetos y acertijos.
- La gestión de recursos limitados.
- Las habilidades particulares de supervivientes y monstruos.
- La competencia entre jugadores mediante partidas con roles intercambiados.

Las referencias generales son los juegos de persecución asimétrica y los títulos de exploración y escape como Granny y Hello Neighbor. Estas referencias sirven como inspiración de diseño, no como elementos que deban copiarse directamente.

## 4. Historia y ambientación

La historia transcurre en una antigua mansión relacionada con una sociedad secreta ficticia conocida como **Los Hijos del Trono Blanco**.

Sus integrantes intentaron establecer contacto con una entidad desconocida mediante rituales ocultos. El experimento terminó en una catástrofe: varios miembros fueron transformados en criaturas humanoides y la mansión quedó abandonada.

Los acontecimientos se descubrirán mediante notas, habitaciones, símbolos, documentos, objetos y sucesos ambientales.

No se utilizarán largas escenas cinematográficas como principal medio para explicar la historia. La exploración permitirá que los jugadores descubran fragmentos del pasado a su propio ritmo.

## 5. Objetivos de diseño

Los objetivos principales son:

1. Crear tensión constante sin obligar al jugador a seguir un cronómetro.
2. Permitir que el superviviente explore libremente y decida cuándo intentar escapar.
3. Ofrecer habilidades diferentes y reconocibles para cada personaje.
4. Hacer que el monstruo sea peligroso sin que el superviviente carezca de opciones defensivas.
5. Evitar que una sola partida determine injustamente el resultado de todo el enfrentamiento.
6. Recompensar el conocimiento del mapa, la estrategia y la capacidad de adaptación.
7. Mantener una experiencia equilibrada cuando los jugadores intercambian roles.

## 6. Estructura competitiva del enfrentamiento

Cada enfrentamiento entre dos jugadores se denomina **serie** y puede contener dos o tres partidas.

### Primera partida

El juego asigna aleatoriamente los roles. Un jugador comienza como superviviente y el otro como monstruo.

La partida continúa hasta que uno de los dos cumple su condición de victoria.

### Segunda partida

Los roles se intercambian obligatoriamente. El jugador que fue superviviente pasa a ser monstruo y viceversa.

La segunda partida comienza con la mansión reiniciada, nuevos lugares para los objetos y el progreso de juego de la primera partida eliminado. El resultado de la primera partida sí se conserva.

### Determinación del ganador

- Si un jugador gana las dos primeras partidas, gana la serie inmediatamente.
- Si cada jugador gana una partida, la serie queda empatada y se juega una tercera partida decisiva.
- En la partida decisiva, los roles se asignan aleatoriamente desde cero.
- El ganador de la partida decisiva gana la serie.

No se suman capturas de una partida a otra para decidir al ganador. Cada partida tiene su propio estado de juego, mientras que los resultados de las partidas se conservan durante la serie.

### Ejemplo

| Partida | Jugador A | Jugador B |
|---|---|---|
| Primera | Superviviente | Monstruo |
| Segunda | Monstruo | Superviviente |
| Resultado | Gana la primera | Gana la segunda |

Como cada jugador ganó una partida, se inicia una tercera. El resultado de esa partida determina al ganador definitivo.

## 7. Condiciones de victoria dentro de una partida

### Victoria del monstruo

El monstruo gana una partida cuando consigue capturar al superviviente tres veces.

Cada captura termina el día actual y permite continuar la misma partida. La tercera captura termina la partida con la victoria del monstruo.

### Victoria del superviviente

El superviviente gana cuando logra completar los requisitos de escape y abandona la mansión.

Puede intentar escapar en cuanto haya reunido los recursos y completado los mecanismos necesarios. No necesita esperar a un día específico.

### Empate técnico y desconexiones

Una desconexión o un error técnico no se considerará automáticamente una victoria ni un empate normal. Las reglas de reconexión, cancelación o repetición se definirán durante la implementación del multijugador.

## 8. Estructura de los días

Los días representan las oportunidades de supervivencia dentro de una misma partida.

No existe un límite temporal fijo para cada día. La exploración continúa hasta que el monstruo captura al superviviente.

Después de una captura:

1. Termina el día actual.
2. Se muestra una transición breve.
3. Se actualiza el contador de capturas del monstruo.
4. Se conserva el progreso persistente de la mansión.
5. Comienza un nuevo día.

Si el monstruo consigue tres capturas, gana la partida. Si no, el superviviente continúa explorando e intentando escapar.

Los días no son niveles independientes ni misiones obligatorias. Son parte de la estructura narrativa y competitiva de una misma partida.

## 9. Persistencia y reinicio

Es necesario distinguir entre la persistencia durante los días y el reinicio entre partidas.

### Durante una misma partida

Se conservan:

- Los acertijos resueltos.
- Las puertas y accesos desbloqueados.
- Los mecanismos activados.
- Los objetos importantes obtenidos.
- Los consumibles utilizados y los recursos restantes.
- Los avances necesarios para escapar.

Los objetos que se consumen no reaparecen automáticamente al comenzar un nuevo día.

El objetivo es que el superviviente pueda avanzar gradualmente, aunque sea capturado.

### Entre partidas de una misma serie

Se reinicia:

- El estado de las puertas y mecanismos según la configuración inicial.
- Los acertijos.
- El inventario y los objetos consumibles.
- Las ubicaciones de los objetos.
- El contador de capturas de la partida.
- Las heridas y estados temporales.

Se conserva únicamente el resultado competitivo de las partidas anteriores, necesario para determinar si la serie continúa o si existe un ganador.

## 10. Personajes supervivientes

Los supervivientes son personajes con habilidades particulares que permiten afrontar el peligro de diferentes maneras.

Cada personaje tendrá una habilidad activa principal, un diseño visual reconocible y una breve historia propia.

### 10.1 La Duelista

**Rol:** Superviviente defensiva especializada en precisión y contraataque.

**Habilidad activa: Parry.**

La Duelista puede bloquear un ataque cuerpo a cuerpo del monstruo si activa su habilidad en el momento exacto.

Cuando el parry tiene éxito, el monstruo queda aturdido brevemente, dando al superviviente una oportunidad para escapar.

Parámetros iniciales de diseño:

- Ventana de ejecución: aproximadamente 0,25 segundos.
- Enfriamiento tras un parry exitoso: 22 segundos.
- Un parry fallido deja al personaje expuesto durante una breve recuperación.
- No todos los ataques especiales del monstruo pueden bloquearse.

El parry no causa daño letal ni permite derrotar al monstruo. Su propósito es crear una oportunidad de escape.

La Duelista debe ser una opción de alto riesgo y alta recompensa: un jugador habilidoso puede ganar distancia, pero equivocarse en el momento de bloquear puede resultar peligroso.

### 10.2 El Superviviente

**Rol:** Movilidad y evasión.

**Habilidad activa: Evasión.**

Realiza una esquiva direccional rápida que ayuda a evitar un ataque o salir de una situación comprometida.

Parámetros iniciales:

- Duración aproximada: 0,4 segundos.
- Enfriamiento: 24 segundos.
- No permite atravesar paredes ni obstáculos sólidos.

### 10.3 La Mecánica

**Rol:** Engaño y distracción.

**Habilidad activa: Señuelo.**

Genera un sonido remoto para atraer la atención del monstruo hacia otra zona.

Parámetros iniciales:

- Duración del señuelo: 5 segundos.
- Enfriamiento: 25 segundos.

### 10.4 El Acólito

**Rol:** Percepción sobrenatural.

**Habilidad activa: Revelación.**

Permite detectar rastros sobrenaturales recientes durante un periodo corto.

Parámetros iniciales:

- Duración: 3 segundos.
- Enfriamiento: 28 segundos.

No revela permanentemente la posición exacta del monstruo.

### 10.5 El Exmilitar

**Rol:** Preparación defensiva.

**Habilidad activa: Contramedida.**

Coloca una trampa defensiva que puede aturdir brevemente al monstruo si este la activa.

Parámetros iniciales:

- Aturdimiento: 1,25 segundos.
- Enfriamiento tras activarse: 35 segundos.
- El monstruo puede descubrirla, evitarla o destruirla.

## 11. Monstruos

Cada monstruo tiene una habilidad sobrenatural que modifica su estilo de persecución. Las habilidades deben tener señales visuales o sonoras para que el superviviente pueda reaccionar.

### 11.1 El Hereje

**Habilidad: Portales.**

Puede desplazarse entre puntos de portal establecidos dentro de la mansión.

- Máximo de dos portales activos.
- Activación aproximada: 1 segundo.
- Enfriamiento tras teletransportarse: 22 segundos.
- Los portales producen señales reconocibles.
- No puede atacar durante el proceso de teletransportación.

### 11.2 La Penitente

**Habilidad: Frenesí.**

Obtiene un aumento temporal de velocidad.

- Aumento inicial: 25 %.
- Duración: 4 segundos.
- Enfriamiento: 24 segundos.
- Después del efecto tiene una breve recuperación.
- La activación produce una señal visible o audible.

### 11.3 El Carcelero

**Habilidad: Trampas.**

Coloca trampas para limitar rutas o sorprender al superviviente.

- Máximo de dos trampas activas.
- Tiempo de colocación: 1,5 segundos.
- Enfriamiento por colocación: 18 segundos.
- Las trampas pueden descubrirse, desarmarse o evitarse.

### 11.4 El Confesor

**Habilidad: Invisibilidad.**

Se vuelve casi invisible durante un periodo breve.

- Duración: 5 segundos.
- Enfriamiento: 25 segundos.
- No puede atacar mientras está invisible.
- Atacar cancela la habilidad.
- El movimiento mantiene señales sutiles para evitar que la habilidad sea injusta.

### 11.5 La Corista

**Habilidad: Engaño.**

Produce sonidos falsos y una ilusión para confundir al superviviente.

- Duración: 4 segundos.
- Enfriamiento: 20 segundos.
- Las ilusiones no causan daño ni bloquean físicamente los caminos.
- No generan rastros físicos reales.

## 12. Sistema de combate, heridas y capturas

El combate se centra en ataques del monstruo y respuestas defensivas del superviviente.

No existe un sistema de combate convencional en el que el superviviente deba derrotar al monstruo.

### Ataques y captura

El monstruo necesita dos impactos exitosos durante un mismo día para capturar al superviviente.

- **Primer impacto:** causa una herida leve y reduce la velocidad del superviviente.
- **Segundo impacto:** captura al superviviente y termina el día.

El segundo impacto desencadena la captura, no una tercera fase de daño antes de la captura.

La tercera captura acumulada dentro de la partida termina la partida a favor del monstruo.

### Heridas persistentes

Las heridas pueden persistir entre días de la misma partida. La gravedad de las heridas no puede aumentar indefinidamente: debe existir un límite máximo de penalización.

La velocidad exacta asociada a cada estado se ajustará mediante pruebas. Como punto de partida, puede evaluarse una velocidad del 80 % para una herida leve y del 60 % para un estado grave, siempre que el sistema permita que el superviviente conserve oportunidades reales de escapar.

La captura termina el día y puede dejar al superviviente con el estado de heridas definido por el sistema de combate. El estado no debe provocar una penalización ilimitada entre días.

### Protección temporal

Después de recibir un impacto, el superviviente puede disponer de una breve ventana de invulnerabilidad de aproximadamente 1 a 1,5 segundos para evitar impactos consecutivos imposibles de esquivar.

El monstruo también tendrá un breve tiempo de recuperación después de atacar.

Los valores anteriores son parámetros iniciales de prototipo, no cifras definitivas.

## 13. Curación y recursos médicos

Los objetos de curación serán escasos.

Como punto de partida, se probarán dos recursos médicos disponibles por partida, ubicados aleatoriamente en lugares válidos de la mansión.

La curación:

- Requiere una interacción que toma tiempo.
- Reduce un nivel de herida según el tipo de recurso.
- No elimina capturas ya realizadas.
- No reaparece automáticamente al comenzar un nuevo día.
- Puede obligar al superviviente a decidir entre curarse o avanzar hacia la salida.

Los recursos médicos deben ser lo bastante valiosos como para influir en las decisiones, sin permitir que el superviviente ignore continuamente el peligro.

## 14. Exploración libre

El superviviente puede explorar las habitaciones en el orden que prefiera.

No existe una lista obligatoria de objetivos que deba completarse en cada día. El jugador decide qué zonas investigar, qué objetos buscar y cuándo asumir el riesgo de avanzar hacia la salida.

Las acciones disponibles incluyen:

- Caminar y correr.
- Agacharse.
- Esconderse.
- Recoger y utilizar objetos.
- Abrir y cerrar puertas.
- Resolver acertijos.
- Usar pasajes estrechos.
- Crear distracciones.
- Activar habilidades defensivas.
- Intentar escapar.

El monstruo puede utilizar el sonido y el conocimiento del mapa para localizar al superviviente, pero no debe conocer su ubicación exacta permanentemente.

## 15. Mapa de la mansión

La mansión será compacta, interconectada y diseñada para generar persecuciones interesantes.

Las áreas previstas incluyen:

- Vestíbulo principal.
- Capilla abandonada.
- Biblioteca.
- Cocina.
- Salón central.
- Sótano.
- Invernadero.
- Pasajes secretos.

Cada zona tendrá una identidad visual y una utilidad potencial para la exploración.

El mapa debe incluir rutas alternativas, bucles y conexiones entre habitaciones. Los pasajes estrechos pueden ayudar al superviviente, pero no deben convertirse en lugares completamente seguros.

La primera versión jugable utilizará solo una parte de la mansión.

## 16. Objetos y generación aleatoria

Los objetos importantes tendrán diferentes ubicaciones posibles.

Al comenzar cada partida, el sistema seleccionará ubicaciones válidas para llaves, herramientas, componentes, pistas y recursos médicos.

La aleatoriedad se aplica **por partida, no por día**.

Una vez que se generan las ubicaciones, los objetos permanecen en ellas durante los días de esa partida hasta que sean recogidos o consumidos.

El sistema debe impedir ubicaciones imposibles, como una llave dentro de una zona que solo puede abrirse utilizando esa misma llave.

Los objetos esenciales para completar la salida siempre deben poder obtenerse bajo las reglas previstas.

## 17. Acertijos y escape

El sistema de acertijos se basa en encontrar pistas y objetos, activar mecanismos y desbloquear nuevas zonas.

Un ejemplo de cadena de progresión es:

1. Encontrar una pista o llave.
2. Acceder a una zona cerrada.
3. Obtener un componente.
4. Restaurar la electricidad.
5. Activar el mecanismo de salida.
6. Escapar de la mansión.

El ejemplo no es una secuencia obligatoria para todas las partidas. La versión final puede permitir diferentes rutas o soluciones.

El superviviente puede avanzar durante varios días y escapar en cuanto cumpla los requisitos. Ser capturado no debe borrar el progreso de los acertijos.

## 18. Sonido y detección

El sonido es una herramienta de información y engaño.

El monstruo puede detectar sonidos provocados por:

- Correr.
- Abrir puertas.
- Interactuar con mecanismos.
- Manipular ciertos objetos.
- Activar habilidades.

Los sonidos pueden señalar una zona aproximada sin revelar siempre la ubicación exacta.

El superviviente debe poder utilizar sonidos y distracciones para engañar al monstruo.

Las habilidades de los monstruos tendrán señales auditivas o visuales que permitan aprender a reconocerlas con la experiencia.

## 19. Interfaz de usuario

La interfaz debe ser minimalista y no romper la atmósfera de terror.

Elementos previstos:

- Indicador de la habilidad activa y su enfriamiento.
- Inventario de objetos.
- Indicadores de heridas.
- Contador de capturas de la partida.
- Indicador del día actual.
- Avisos contextuales para interacciones.
- Objetivo general de escape.
- Pantalla de resultado de cada partida.
- Marcador de la serie competitiva.

La interfaz de la serie mostrará los resultados de las partidas anteriores y señalará si se necesita una partida decisiva.

No se revelará información innecesaria sobre la posición del rival.

## 20. Dirección artística

El juego utilizará un estilo de terror gótico estilizado en 3D.

Elementos visuales:

- Arquitectura antigua.
- Madera envejecida.
- Velas y luces tenues.
- Vidrieras deterioradas.
- Pasillos deformados.
- Símbolos ficticios de Los Hijos del Trono Blanco.
- Siluetas sobrenaturales.
- Contrastes marcados entre luz y oscuridad.

Los personajes y las criaturas deben ser reconocibles incluso en condiciones de baja iluminación.

La prioridad será construir una identidad propia, evitando depender de iconografía religiosa real o de diseños copiados de otras obras.

## 21. Diseño de sonido y música

El sonido será una parte esencial de la tensión.

Se incluirán:

- Pasos sobre distintos materiales.
- Puertas que crujen.
- Mecanismos y cerraduras.
- Susurros y sonidos ambientales.
- Señales de habilidades sobrenaturales.
- Sonidos asociados a las heridas y capturas.
- Música dinámica durante las persecuciones.

El ambiente puede cambiar gradualmente a medida que pasan los días, con variaciones de iluminación, sonidos y manifestaciones sobrenaturales.

Estos cambios no deben impedir la exploración ni reiniciar el progreso.

## 22. Multijugador y sincronización

El juego está diseñado para dos jugadores conectados en tiempo real.

La implementación deberá sincronizar:

- Posiciones y movimientos.
- Animaciones.
- Ataques e impactos.
- Heridas y capturas.
- Habilidades y enfriamientos.
- Inventario.
- Ubicaciones aleatorias de objetos.
- Estado de acertijos y puertas.
- Día actual.
- Finalización de cada partida.
- Resultados de la serie.
- Asignación e intercambio de roles.

La lógica de las condiciones de victoria deberá estar controlada por una autoridad consistente para evitar que cada cliente calcule resultados diferentes.

La tecnología de red y la arquitectura definitiva se elegirán antes de implementar el multijugador completo.

## 23. Equilibrio competitivo

El intercambio de roles es la principal medida estructural para reducir las ventajas derivadas de la asignación inicial.

El diseño también deberá considerar:

- Velocidad de cada personaje.
- Tiempo de recuperación de los ataques.
- Alcance y señales de las habilidades.
- Frecuencia de los recursos médicos.
- Duración de los acertijos.
- Distancias entre objetos y mecanismos.
- Rutas disponibles para escapar.
- Ventajas y desventajas de cada habitación.

El objetivo no es que todos los personajes sean iguales, sino que cada uno tenga fortalezas y debilidades reconocibles.

Los valores numéricos del combate y las habilidades deberán validarse mediante pruebas reales.

## 24. Flujo de una serie competitiva

El flujo general será:

1. Crear o iniciar una sala para dos jugadores.
2. Asignar aleatoriamente los roles iniciales.
3. Generar la mansión y colocar los objetos.
4. Jugar hasta que el superviviente escape o el monstruo logre tres capturas.
5. Registrar al ganador de la partida.
6. Si alguien ganó las dos primeras partidas, declarar el ganador de la serie.
7. Si es la primera partida, intercambiar los roles e iniciar la segunda.
8. Si cada jugador ganó una de las dos primeras partidas, asignar roles aleatoriamente e iniciar la tercera.
9. Registrar el resultado final y mostrar la pantalla de victoria.

Cada partida tendrá su propia generación de objetos y su propio progreso. La serie conserva el marcador competitivo.

## 25. Alcance del primer prototipo

La primera versión jugable debe ser pequeña para validar las mecánicas fundamentales.

Contenido inicial:

- Una sección reducida de la mansión.
- Un superviviente: La Duelista.
- Un monstruo: El Hereje.
- Movimiento, persecución y ataques.
- Sistema de dos impactos por día.
- Captura tras el segundo impacto del día.
- Victoria del monstruo tras tres capturas.
- Habilidad de parry.
- Portales del Hereje.
- Una llave y un acertijo.
- Una salida funcional.
- Persistencia de progreso entre días.
- Generación aleatoria de objetos al iniciar cada partida.
- Un recurso médico.
- Reinicio entre partidas.
- Intercambio de roles.
- Registro de victorias y partida decisiva.
- Una prueba multijugador funcional.

No es necesario incluir los cinco supervivientes, los cinco monstruos y toda la mansión en la primera versión.

## 26. Pruebas y métricas

Se recomienda realizar entre 20 y 30 partidas de prueba iniciales y aumentar la cantidad conforme se estabilice el juego.

Se registrarán:

- Personaje utilizado.
- Duración de cada partida.
- Número de días.
- Capturas realizadas.
- Impactos acertados.
- Parrys exitosos y fallidos.
- Uso de habilidades.
- Recursos médicos consumidos.
- Acertijos completados.
- Condición de victoria.
- Resultado de cada serie.
- Frecuencia de partidas decisivas.

Estas métricas permitirán identificar personajes demasiado fuertes, habilidades poco útiles, acertijos demasiado largos y rutas de escape excesivamente fáciles o difíciles.

## 27. Decisiones pendientes

Antes de ampliar el desarrollo, se deben definir:

- Título definitivo y disponibilidad del nombre.
- Solución de red y alojamiento de partidas.
- Duración de la transición entre días.
- Reglas exactas de reconexión.
- Punto de aparición del superviviente después de una captura.
- Cantidad y efecto final de los recursos médicos.
- Efectos definitivos de las heridas persistentes.
- Requisitos finales de escape.
- Tamaño definitivo de la mansión.
- Valores finales de las habilidades.
- Política de repetición ante desconexiones.

---

## Resumen de la versión 1.2

I Refuse to Believe es un juego de terror asimétrico 1 contra 1 basado en exploración libre, persecuciones, acertijos y habilidades sobrenaturales.

El superviviente progresa durante los días de una partida, incluso si es capturado, mientras que el monstruo intenta conseguir tres capturas antes de que el superviviente escape.

El enfrentamiento competitivo se resuelve mediante dos partidas con roles intercambiados. Si cada jugador gana una, una tercera partida con roles asignados aleatoriamente determina al ganador definitivo.

La Duelista sustituye a La Investigadora como superviviente especializada en el parry, una mecánica defensiva de precisión que recompensa la habilidad y la lectura de los ataques del monstruo.

**Principios fundamentales del diseño:** exploración libre, progreso persistente durante cada partida, recursos escasos, roles diferenciados y una competición que da a ambos jugadores la oportunidad de demostrar su habilidad.