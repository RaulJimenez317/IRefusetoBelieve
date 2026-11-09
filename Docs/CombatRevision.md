# Revisión de combate y equipo · 08/11/2026

## Alcance aprobado

Se conservan heridas, capturas, protección entre impactos, victorias, progresión y velocidades normales. Los cambios de esta entrega fueron solicitados explícitamente por el usuario; el GDD no se reescribe para ocultar las diferencias del prototipo.

## Comportamiento

- **Monstruo:** MonsterAttack lee el tiempo normalizado real de Attack. El contacto ocurre al 35 % del clip actual de 2,4 s (aproximadamente 0,84 s, más la entrada al estado), en vez de aplicar daño a los 0,3 s. Muestras de pose al 20/35/50/60 % y la posición de la mano muestran el barrido frontal en torno al 35 %. Es un umbral configurable para este clip; no un detector de colisión del filo. El alcance y la oclusión siguen perteneciendo a LocalCombat.
- Desde el 50 % se bloquea el desplazamiento horizontal durante un segundo. El bloqueo no altera CanAct ni se confunde con aturdimiento. No se acepta otro ataque durante el clip/recuperación. Un aturdimiento cancela el golpe pendiente.
- **Duelista:** inmóvil durante Parry completo (1,33 s). La defensa sigue durando 0,25 s y la recarga 22 s: la duración de presentación no concede protección adicional. Un impacto válido interrumpe la habilidad.
- **El Joven:** el impulso físico sigue durando 0,4 s, con el mismo barrido de cápsula y recarga 24 s. La capa visual conserva Dodge durante su clip completo de 1,63 s, también con Shift. No se alarga la protección.
- **Policía:** Q muestra/guarda el arma y activa/desactiva el apuntado. Clic izquierdo dispara solamente mientras apunta; ese clic no activa mecanismos. No existe clip de disparo o recarga: se conservan Pistol Idle/Run. Munición ilimitada y 90 s de recarga por disparo, acertado o fallido. Desenfundar/cancelar no gasta recarga. La cámara usa un brazo de 2,1 m, desplazamiento lateral 0,5 m y FOV 55, con barrido de colisión desde el pivote y restitución del FOV anterior. No se cambia Apply Root Motion.
- Se conservan la identidad del objetivo y las comprobaciones de pared; además se revisa el segmento pecho–boca del arma para impedir disparar con el cañón atravesando una pared.
- **Trampas:** tras completar la liberación existente de cinco segundos, el objeto se desactiva y destruye. La operación es idempotente y conserva la recuperación de controles.

## Recursos importados

CharacterEquipment se añade a los actores existentes al inicializar SurvivorAbilities o MonsterMotor, sin guardar cambios en las escenas. Lee un único catálogo Resources/CombatEquipment y vuelve a enlazar el equipo cuando cambia el rig o el personaje. Las armas se vinculan a RightHand, compensando su escala heredada. No añaden colliders ni causan daño por su geometría.

Nuevos prefabs visuales y cinco materiales URP propios en `Assets/Prefabs/CombatEquipment/`, con referencias a los modelos originales de KitchenRustyKnife, Pistol, MonsterWeapon, Portal y TrapBear. La daga corresponde a la Duelista; el revólver solo se muestra durante el apuntado. El portal sustituye visualmente la señal primitiva durante la canalización y conserva destinos/validación. La trampa conserva su trigger original: el OBJ es una sola malla estática, sin animación independiente de mandíbulas. Los materiales originales y los importadores permanecen intactos. Se usan las texturas de color originales, metalicidad y suavidad moderadas; no se interpreta incorrectamente roughness como smoothness ni se alteran los mapas normales originales.

Las herramientas optativas están en Tools > Combat Revision. Create Equipment Visuals prepara recursos propios y Calibrate Hand Grips utiliza poses reales para el agarre. Audit Imported Equipment registra bounds, duración y vistas. No debe ejecutarse una herramienta de autoría durante Play Mode.

## Validación

El cierre de validación y los ajustes posteriores aprobados del 09/11/2026 se documentan en `Docs/GameplayPolish.md`. Las ocho suites finales suman 910 comprobaciones aprobadas, sin fallos. El bloqueo empieza ahora al 28 % y las poses sostenidas de pistola tienen bucle; se conserva el contacto al 35 %. Una captura de un fixture o evaluación de esqueleto no constituye una partida humana completa.

## Revisión humana pendiente

- Sensación del contacto a diferentes distancias/ángulos y ritmo del segundo de recuperación.
- Apuntado de hombro en pasillos, esquinas, agachado y desniveles; encuadre durante Pistol Run.
- Ajuste fino de manos/dedos sobre las empuñaduras. Se han conservado los rigs y clips originales: no se inventan nuevos agarres animados.
- Apariencia de portal y trampa bajo la iluminación real de cada zona de la mansión.
