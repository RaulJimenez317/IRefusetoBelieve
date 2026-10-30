# Mobiliario propio provisional

Prefabs construidos con primitivas de Unity: armario de archivo, escritorio, banco, caja fuerte, generador visual, cama y documentos. Material de madera reutilizado desde MansionPrototype; sin modelos de Maps.

Puntos vacíos identifican ubicaciones candidatas de llaves, martillo y pistas: no son ubicaciones aleatorias definitivas ni implementan recogida. Ambas puertas requieren llave final, tablas, energía y código según autorización del usuario. No hay interacción de puzzles nueva.

La decoración se amplió con veinte prefabs propios en `Decoration`: cuadros con siluetas, emblemas ficticios del Trono Blanco, cortinas, alfombras, utensilios, vajilla, libros, velas, jarrones, macetas, armarios y asientos. Su acabado es provisional y estilizado. Los documentos no contienen códigos ni historia definitiva.

`Retained` conserva copias de los recursos importados utilizados y sus dependencias. La herramienta cambió las referencias de MansionScene hacia estas copias. El análisis de dependencias de esa escena encontró cero referencias a Maps (exceptuando Glass) y Vegetation. Otras escenas y herramientas todavía pueden depender de las carpetas originales: este resultado no autoriza a afirmar que se puedan borrar en todo el proyecto. No se eliminaron originales. Consultar `RetainedResources.txt` para el inventario.

Patio: cuatro robles copiados, seis arbustos, zonas de hojas con ScatteredLeaves008 y dos macetas. Se conservan los árboles simplificados anteriores, caminos y fuente. Se añadieron tres candelabros copiados de Abandoned Asylum con material compatible existente y motivos ficticios de culto en quince estancias.

La primera repetición de las pruebas del jardín detectó una caja decorativa bloqueando el paso bajo del invernadero (10/13). Se movieron la caja y sus tarros dos metros al norte. Los resultados finales y límites de las pruebas se registran en `Decoration/ContinuationReview.txt`. La pared que bloquea un acceso superior y la advertencia de BoxCollider con escala negativa quedan pendientes de diagnóstico separado. No se marcaron tareas del roadmap.
