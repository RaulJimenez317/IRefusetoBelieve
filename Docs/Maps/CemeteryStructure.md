# Cementerio del Umbral — estructura del segundo mapa

13/11/2026. Alcance autorizado: crear primero la estructura completa de un mapa independiente. No se conecta aún al menú, a Fusion ni a una ronda de acertijos.

## Escala y referencia

Se inspeccionó MansionEscapeScene en una escena de previsualización sin guardar cambios en ella. Su envolvente visible activa es aproximadamente 94,5 × 98,9 m, incluyendo jardín y anexos. El muestreo de las uniones de soportes horizontales a intervalos de 1 m dio 3.460 celdas en planta baja, 2.128 arriba y 785 en sótano: 6.373 en total. Es una aproximación de superficie bruta, no superficie navegable ni área interior exacta. La mansión conserva 52 puntos de objetos y 11 mecanismos.

El recinto principal nuevo ocupa 80 × 70 m, con pequeñas antecámaras detrás de las dos salidas que llevan su extensión norte-sur a 82 m. Dos terrazas de 24 × 12 m y un puente de 24 × 4 m están a +3,6 m. Una cripta de 60 × 14 m está a −4 m. El conjunto tiene del orden de 7.000 m² de soportes horizontales brutos, sin descontar ocupación ni sumar de nuevo las rampas. Se compara con las superficies de los distintos pisos de la casa, no solamente con su huella.

La escena utiliza tres cotas comunicadas por seis escaleras: cuatro subidas a terrazas y dos descensos independientes a la cripta. Los escalones visibles utilizan colisión de rampa continua, sin cambiar los motores Rigidbody ni las velocidades.

## Sectores

| Sector | Cota del suelo | Función estructural |
|---|---:|---|
| Atrio de la puerta sur | 0 | Primera salida y acceso a las dos avenidas |
| Jardín funerario occidental | 0 | Sepulturas, giros y referencias de exploración |
| Archivo del cuidador | 0 | Capilla del kit y espacio previsto para progresión |
| Patio del memorial | 0 | Hito central de tres hojas y bucle de persecución |
| Paseo de mausoleos oeste | 0 | Obstáculos legibles y conexión lateral |
| Patios funerarios este | 0 | Ruta alternativa y taller cubierto |
| Capilla procesional | 0 | Edificio nuevo, nave, bancos, altar y entradas laterales |
| Claustro superior oeste | +3,6 | Columbarios y dos escaleras independientes |
| Claustro superior este | +3,6 | Conectado al oeste por el puente norte |
| Osario occidental | −4 | Acceso oeste a la cripta |
| Cripta central | −4 | Bucle subterráneo y paso bajo |
| Osario oriental | −4 | Acceso este y reserva de la segunda caja |
| Acceso al postigo norte | 0 | Segunda salida, en el extremo opuesto |

Las dos avenidas de planta baja comunican las salidas sin depender del puente o de la cripta. Cuatro pantallas funerarias interrumpen la visión longitudinal y forman rodeos. Las terrazas tienen pilares, barandillas y conexión transversal; los huecos de los descensos están abiertos realmente en el suelo, con protecciones laterales. Cada puerta tiene suelo y una antecámara cerrada al otro lado, sin desembocar en vacío.

Hay cuatro pasos de drenaje bajos: oeste y este, atrio central y cripta. Su hueco mide aproximadamente 2,4 m de ancho y 1,3 m de alto. Se comprueban con la cápsula agachada real de 1,1 m. La cápsula de pie de 2 m y la del monstruo de aproximadamente 2,194 m no caben. Existen recorridos alternativos de pie; no se convierten en zonas desconectadas exclusivas del superviviente. El equilibrio competitivo necesita todavía partidas humanas.

## Modelos y materiales

Recursos originales reutilizados de Assets/Cemetery Kit V1.25: lápidas, cuatro mausoleos Small Tomb, Chapel 1, bancos y segmentos de verja. Se conservan sus rotaciones originales de conversión de ejes y sus proporciones; las instancias se escalan uniformemente y se apoyan según sus bounds. No se guardan cambios sobre los prefabs o materiales del kit.

Se reutiliza dfk_door_01, el modelo utilizado por la mansión, en ambas salidas. Todavía son puertas físicas de estructura, sin interacciones o victoria asociadas.

Se crearon seis prefabs propios en Assets/Environments/Cemetery/Prefabs:

- Ogival processional arch: arco de dos curvas circulares, pilares y capiteles.
- Columbarium of sealed niches: nichos sellados, placas, repisas y cornisa.
- Three leaf memorial: estela ceremonial y símbolo ficticio de tres hojas.
- Drainage crouch culvert: dintel y paredes con el hueco bajo real.
- Undertaker covered bench: banco de trabajo con postes y cubierta.
- Votive lantern: cuerpo de hierro, barrotes y luz cálida discreta.

También se crearon la nave y cubierta de la capilla, las seis rampas y sus mallas, terrazas, puente, pilares, cerramiento, sepulturas y pantallas de visión. Los prefabs nuevos combinan sus piezas por material; las colisiones son explícitas. Se utilizan texturas existentes de roca, pavimento y césped. Los materiales antiguos del kit tienen copias URP dentro de la carpeta del cementerio; no se convierten los originales. La escena tiene una sola luz con sombras y doce luces locales sin sombras. Estos límites no sustituyen un perfil de GPU en build.

## Preparación del gameplay sin duplicarlo

CemeteryStructure contiene solamente datos de autoría y Gizmos: sectores, recorridos, dos posiciones iniciales, puertas y once reservas. No tiene Update de partida, inventario, daño, autoridad de red, sorteo o lógica de victoria.

Las reservas mantienen la estructura del prototipo: dos cajas fuertes, un generador compartido y, para cada salida, teclado, tablas, cerradura de Llave 3 y umbral de escape. Son posiciones de preparación, no once mecanismos funcionales. Los umbrales se validan con las puertas abiertas temporalmente en la prueba y se restauran; no se elimina su colisión para ocultar accesos inválidos.

La futura integración debe reutilizar la cadena Llave 1 → caja 1 → Llave 2 → caja 2 → Llave 3, consumo de las dos primeras llaves y conservación de la tercera. Energía compartida; código aceptado y desbloqueo independientes para cada salida. Inventario de tres espacios y progreso entre días seguirán perteneciendo a los sistemas actuales. No se modificaron esas reglas ni su código en este bloque.

Pendiente: soportes de objetos y aproximaciones, mecanismos reales, portales y spawns por día específicos del cementerio, asociación al mapa elegido y carga coordinada de Fusion. No se reutilizan automáticamente los 52 puntos de objetos como spawns de personajes. No se ha añadido la escena a Build Settings ni sustituido MansionEscapeScene.

## Revisión y pruebas

Logs/Cemetery/Inspection.txt conserva la inspección de la casa, las dimensiones de cápsulas y los prefabs disponibles. Logs/Cemetery/StructureChecks.txt registra los controles finales de conectividad mediante MansionWalkability, soporte de accesos, cápsulas, referencias, materiales, luces y proporciones de lápidas. La primera disposición interfería con los descensos y anulaba la conversión de ejes de algunos prefabs; se corrigieron solamente instancias del mapa nuevo, sin debilitar validadores. Tras corregir los ejes, también se ajustaron dos marcadores de aproximación al espacio libre entre mausoleos.

Logs/Cemetery/TraversalChecks.txt corresponde a recorridos automatizados en Play Mode con los motores existentes y sus cápsulas. El superviviente utiliza su modelo Humanoid real; el monstruo de prueba utiliza su motor y volumen físico originales, sin combate o habilidades. Los actores se colocan al inicio de cada recorrido: estas pruebas no equivalen a una partida humana de extremo a extremo ni a una prueba online.

Se conservan solo cinco vistas en Logs/Cemetery/Views: Overview, South approach, Chapel and cloisters, Raised cloister y Crypt. Las vistas a baja altura son cámaras de inspección, no capturas de una partida humana. La decoración, el cielo y el acabado artístico final quedan para el siguiente bloque; este es un primer mapa estructural.

Resultado final ejecutado: 249 comprobaciones de estructura aprobadas, cero fallos. El muestreo final encuentra 5.656 posiciones de suelo conectadas a resolución de 1 m tanto con la cápsula de pie del superviviente como con la del monstruo; no se interpreta ese número como metros cuadrados exactos. Recorrido Play Mode: 155 comprobaciones aprobadas, incluyendo las once rutas de pie con ambos motores, los cuatro pasos agachados con el superviviente y su bloqueo para el monstruo, sin excepciones en la corrida final. La primera prueba física terminó al crear un monstruo mínimo sin Animator porque su adaptador automático de audio requería un personaje completo; se conserva InitialTraversalFixture.txt y se desactivaron solo los adaptadores visuales/sonoros del fixture antes de repetir. El audio y los prefabs del monstruo real no se modificaron.

Estado final de la escena: 715 renderers, 503 colliders, 16 materiales usados incluyendo el personaje de recorrido, doce luces puntuales sin sombras y una direccional con sombras. Se crearon 18 mallas y 14 materiales de entorno, reutilizando las texturas existentes. Los scripts compilaron y el recorrido final se ejecutó sin excepciones. No se generó una build que incluya el cementerio ni se probaron dos clientes online: su integración no pertenece a este bloque.

Archivos nuevos de código: Assets/Scripts/Prototype/CemeteryStructure.cs; Assets/Editor/CemeteryStructureAudit.cs, CemeteryStructureBuilder.cs, CemeteryStructureChecks.cs y CemeteryTraversalChecks.cs, con sus .meta. Escena nueva: Assets/Scenes/CemeteryScene.unity y .meta. Recursos nuevos: Assets/Environments/Cemetery/Materials, Meshes y Prefabs y sus metadatos. Documentación nueva: este archivo. Documentación existente actualizada: Docs/TECHNICAL_DESIGN.md y Docs/ROADMAP.md. Los recursos importados Cemetery Kit V1.25 y _TerrainAutoUpgrade ya estaban pendientes en Git al comenzar; no se presentan como recursos creados por esta tarea. No se realizaron commits.

## Cómo recorrerlo y mantenerlo

1. Abrir Assets/Scenes/CemeteryScene.unity y pulsar Play.
2. WASD para moverse, Shift para correr, C para agacharse, ratón para la cámara y F1 para liberar/capturar el cursor.
3. Salir de Play Mode con el botón del Editor. No hay una serie ni un menú de victoria en este recorrido.
4. Seleccionar el objeto Cemetery of the Threshold - structure v1 para ver sectores, recorridos y reservas mediante Gizmos.
5. Tools/Cemetery/3 valida la escena actual; Tools/Cemetery/6 ejecuta el recorrido Rigidbody automático. La generación inicial se bloquea si la escena ya existe, protegiendo futuras ediciones manuales. Las correcciones numeradas de la primera autoría son específicas de este bloque; no deben utilizarse para reorganizar cambios manuales futuros.

Conservar dos accesos de pie a cada nivel, las dos rutas de salida y los rodeos de los pasos bajos al añadir decoración. Repetir la validación después de mover geometría. La autorización siguiente debe centrarse en revisar la distribución y después conectar los sistemas existentes, no reconstruirlos.

## Ampliación manual y ambientación — 14/11/2026

El usuario amplió la escena y confirmó su guardado. Se conserva esa distribución: la envolvente visible ahora es aproximadamente 81,1 × 119,2 m. Se agregó únicamente un grupo exterior decorativo con suelo de fondo, árboles de malla compartida, relieves distantes y detalles votivos, sin colliders o luces adicionales. Cielo, niebla y alcance de cámara evitan el fondo vacío desde las terrazas; navigationBounds incluye la ampliación. Se verificó que los 1.109 transforms originales mantuvieron posición, rotación y escala, y se repitieron las 249 comprobaciones con los 526 colliders del mapa ampliado.

Detalle del pase visual y del balance global de velocidad/cooldowns: Docs/Gameplay/DayStartBalance.md. No se reconstruyó la escena ni se conectó aún al flujo de partidas.
