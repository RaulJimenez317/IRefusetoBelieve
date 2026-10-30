# Revisión de colocación

Se conservaron copias de la escena abierta en Library/MansionSceneBackups antes de editar.

- Vidrios: 43 paneles arqueados nuevos ajustados a los límites del submesh con material de ventana. Los cubos anteriores quedan inactivos. El material de vidrio existente se conserva.
- Cortinas: instancias anteriores inactivas; nuevas instancias colocadas y escaladas según cada marco real. Se omiten zonas sin una habitación cercana fiable y el invernadero.
- Se conservaron inactivos 83 adornos mal ubicados o repetitivos. Se redujeron relojes, retratos en cocina/almacenes/invernadero, muebles cubiertos y sillones fuera de contexto.
- Armarios y escritorios se orientaron hacia el centro de sus habitaciones. Los objetos sobre escritorios se ajustaron con ellos.
- Capilla: cuatro bancos, mesa ceremonial, trono blanco vacío y velas. El mobiliario anterior y sus accesorios quedan inactivos. Ambientación de culto ficticio; sin cambios de reglas ni historia definitiva.
- Sótano: la primera prueba dio 11/15; los cuatro fallos identificaron muebles de la decoración anterior en los desvíos. Se recolocaron los conjuntos y sus accesorios, manteniendo las rutas norte y sur libres.

Unity compiló la herramienta. Validación estática: 0 referencias ausentes/no compatibles; 9/9 apoyos y 12/12 pasos principales libres. La prueba completa de sótano, acceso desde capilla e invernadero, puerta cerrada y atrio terminó 15/15, 0 fallos tras la corrección, con teclado virtual y física real. No se hizo una persecución manual ni se repitieron todas las suites del proyecto.

Se revisaron capturas de interiores: mejoró el encaje del vidrio y las cortinas. Falta revisión humana de todos los marcos, acabados y ángulos de cámara. El bloqueo superior anterior y la advertencia de BoxCollider con escala negativa siguen pendientes; no se ocultaron. No se cambió el roadmap, el movimiento ni otras escenas.
