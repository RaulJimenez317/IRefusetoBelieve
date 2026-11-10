# Apoyos de trampa, escala del monstruo y auditoría facial — 10/11/2026

## Cambios de presentación y física

**Sangre:** CombatBloodGroundMark.TryWall amplía únicamente su raycast de 2,5 a 3,5 m. Conserva dirección, receptor real, validación de esquinas, variantes, límites y caducidad. No añade otro emisor ni cambia daño o habilidades.

**Trampa:** el motor anulaba la velocidad voluntaria, pero otro Rigidbody todavía podía desplazar al personaje durante la resolución de colisiones. SurvivorRestraint ahora guarda las restricciones originales, elimina el impulso de entrada y aplica FreezeAll mientras está atrapado. Conserva Rigidbody dinámico y colliders; no cambia masa, materiales físicos ni interacciones con el escenario. Al liberarse, desactivarse o ser capturado por combate restaura exactamente las restricciones originales y despierta el cuerpo, sin devolver la velocidad de carrera anterior. La cámara y la regla de cinco segundos continuos siguen usando sus sistemas existentes.

TrapCharacterPresentation guardaba posiciones de tobillo de una zancada en vuelo. Ahora busca apoyo real bajo ambos pies, calcula la altura con la calibración del Avatar, asienta los pies en una postura alcanzable de 28 cm respecto al cuerpo y nivela su dirección hacia los dedos. Conserva la mezcla, el esfuerzo y la restauración de huesos entre frames. No congela el Animator ni añade un clip inventado. El primer ensayo detectó un tobillo del Policía aún demasiado alto; se corrigieron el alcance de la postura y la inclinación del pie antes de repetir las 36 carreras.

## Escala del monstruo

El modelo pasa de aproximadamente 2,04 m a 2,14 m (+5 %, uniforme). La cápsula pasa de 2,092377 a 2,194495 m y conserva radio 0,5 m y su borde inferior. Se eleva el pivote de cámara unos 10,2 cm. No cambian escala raíz, Avatar, controlador, Root Motion, velocidades, tiempos ni alcance de ataque.

CharacterPolishSetup valida la altura antes de guardar únicamente Monster.prefab. La altura objetivo es absoluta para que repetir la herramienta no acumule aumentos. MansionWalkability acepta opcionalmente una cápsula para comprobar esta altura sin cambiar el comportamiento de sus llamadas existentes. El muestreo conserva el margen inferior de 12 cm que ya tenía la validación sobre uniones de rampas/escalones; extiende la cápsula hacia arriba según su altura. Un primer muestreo sin ese margen también rechazaba la cápsula anterior en el sótano: esos ensayos no demuestran un bloqueo físico causado por la escala. Los informes de ensayo se conservan para distinguirlos de la validación final.

La validación final de grafo alcanza los 23 sectores usando 3.640 o más nodos de cápsula de pie (véase el número exacto en MonsterScale.txt). Es conectividad física muestreada, no una partida humana por cada rincón. Los conductos bajos del superviviente no pasan a ser rutas del monstruo.

## Ojos: diagnóstico confirmado, corrección artística pendiente

Los tres Idle y los modelos originales de Tripo ya muestran ojos pintados por encima de las cavidades faciales. No tienen LeftEye/RightEye humanoides ni huesos de ojos. Son mallas únicas con una textura corporal completa; los materiales tienen offset (0,0) y escala UV (1,1).

La comparación de UV indexadas coincide exactamente: Duelista 32.303/32.303, YoungBoy 33.775/33.775, Police 33.786/33.786. El defecto está presente antes del rig y no lo introduce la locomoción o la trampa. No se modificaron FBX, UV, Avatars, texturas o materiales corporales ni se desplazó toda la textura, lo que también movería boca, ropa y otros detalles.

La reparación pendiente requiere retocar la proyección de los ojos sobre las islas UV faciales en copias del albedo, comprobando una cara en 3D antes de extenderla. El atlas está fragmentado; un traslado global de imagen o de huesos no es una corrección segura. Las vistas de frente originales, bind e Idle permiten localizar el problema para ese trabajo artístico. No se declara resuelto.

## Archivos

Modificados:

- Assets/Scripts/Presentation/CombatBloodGroundMark.cs.
- Assets/Scripts/Prototype/SurvivorRestraint.cs.
- Assets/Scripts/Presentation/TrapCharacterPresentation.cs.
- Assets/Scripts/Prototype/MansionWalkability.cs (configuración opcional; llamadas anteriores conservadas).
- Assets/Prefabs/Characters/Monster.prefab.
- Assets/Editor/CombatBloodChecks.cs.
- Assets/Editor/TrapRefinementChecks.cs.
- Docs/TECHNICAL_DESIGN.md y Docs/ROADMAP.md.

Nuevos: Assets/Editor/CharacterPolishSetup.cs, CharacterPolishChecks.cs, sus .meta y este documento. Vistas e informes dentro de Logs/CharacterPolish y Logs/TrapRefinement; no se llena la carpeta Previews.

No se guardaron cambios en escenas ni paquetes. CuracionItem es contenido previo del usuario y no forma parte de este bloque. No se realizaron commits.

## Validación

Los resultados finales de las suites se registran abajo al completar su ejecución. Las capturas son renders de herramientas/Play Mode automatizado; no equivalen a una prueba humana con teclado y ratón. Quedan pendientes la aprobación visual en el monitor del usuario, contactos finos en desniveles y la reparación artística de los ojos. No se realizó build Windows ni multijugador.


Resultados verificados:

- TrapRefinementChecks: 218 aprobadas. Incluye 36 entradas corriendo (tres perfiles, cuatro direcciones y tres fases), ambas suelas sobre el plano, 36 restauraciones de restricciones y empujes físicos/impulsos en los tres perfiles. Error máximo medido de las suelas calibradas en esas carreras: 0,0000372 m; no sustituye la revisión del contacto fino del mesh del zapato.
- CombatBloodChecks: 116 aprobadas, incluidas pared a 3,3 m aceptada, pared fuera de 3,5 m rechazada, fallos/defensas sin sangre, variantes y limpieza.
- CharacterPolishChecks: 17 aprobadas en MansionEscapeScene. Ronda real preparada; escala heredada del prefab; Avatar válido sin Root Motion; escaleras principal, de servicio y los dos accesos al sótano recorridos por MonsterMotor/Rigidbody con entrada virtual en ambos sentidos; cuatro destinos válidos y cero errores de ejecución.
- Validación previa a guardar: 23/23 sectores conectados con la nueva cápsula y el margen de tránsito existente; sin cambiar muebles o arquitectura.

Capturas revisadas: Logs/TrapRefinement/police-running-catch-grounded.png y las vistas faciales de Logs/CharacterPolish. Se corrigió un primer encuadre que recortaba los pies y se repitió la suite. La segunda revisión visual detectó aún elevación del Policía con la tolerancia inicial de 7 cm; se añadió la bajada de cadera según alcance real y se repitió con 2,5 cm de tolerancia. Solo los resultados finales se consideran aprobados.

Regresiones finales repetidas: MonsterChecks 80/80, SurvivorHitChecks 48/48 y SurvivorAbilityChecks 46/46. Con las otras tres suites suman **525 comprobaciones automatizadas aprobadas** sin FAIL ni EXCEPTION en los informes finales, más los 23 sectores de la auditoría de conectividad. Unity compiló y ejecutó Play Mode. Se conservan las capturas faciales y los ensayos fallidos previos para no confundir implementación con verificación. No se acredita una partida manual completa.
