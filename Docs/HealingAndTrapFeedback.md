# Curación única y avisos de trampas — 10/11/2026

## Reglas autorizadas

Hay un único botiquín por ronda. Es un objeto normal del mismo inventario de tres espacios; no una habilidad, inventario adicional o recompensa de caja fuerte. Se recoge con E y se selecciona con la rueda, como los objetos anteriores. Mantener clic izquierdo durante cinco segundos completa el tratamiento y consume el objeto. Se puede seguir moviendo al personaje: no se añade inmovilización ni invulnerabilidad.

La herida y los golpes diarios siguen perteneciendo a LocalCombatState:

| Situación | Resultado |
|---|---|
| Sin herida, cero golpes recibidos | Aviso «No necesitas curarte»; conserva el objeto. |
| Un golpe recibido | Elimina la herida, resta ese golpe y recupera la movilidad normal. |
| Herida persistente, cero golpes recibidos en el día | Recupera movilidad; los golpes siguen en cero. No concede un tercer golpe pendiente. |
| Captura, transición o resultado | No permite curarse ni revertir capturas. |

La curación no cambia las ventanas de protección, recargas ni resultados de serie. Soltar clic, recibir un impacto, cambiar el objeto seleccionado, perder el control local, entrar en una trampa o activar una habilidad incompatible cancela el progreso sin consumo. El siguiente intento empieza desde cero. Police conserva la prioridad de su apuntado/disparo; apuntar cancela la curación, no dispara por iniciar el tratamiento.

Al reanudar el Día 2 se limpia la herida y se conserva el límite de dos impactos. El Día 3 mantiene la persistencia anterior de heridas; por ello puede necesitar una curación únicamente para recuperar movilidad. No existe un Día 4.

El GDD aún menciona dos recursos médicos como valor provisional. La instrucción posterior del usuario confirma **uno por ronda**; este bloque aplica esa regla sin modificar el GDD ni las condiciones de victoria.

## Aparición y recursos

Se reutilizan el OBJ y el albedo de `Assets/Characters/CuracionItem`, sin modificar sus importadores. La copia visual mide aproximadamente 17,4 × 16 × 10,2 cm, con proporciones uniformes y sin collider adicional. El collider de recogida procede de la plantilla existente.

- `Assets/ModelsHome/Escape/Healing/MedicalSupply.prefab`.
- `Assets/ModelsHome/Escape/Healing/MedicalSupply.mat` (URP Lit).
- `Assets/ModelsHome/Escape/Healing/MedicalSupplyIcon.png` (Sprite RGBA).
- `Assets/Resources/HealingPickup.asset` (modelo, icono, huella de apoyo y sonido).
- Sonido existente: `Assets/Music/Curacion.mp3`, a volumen moderado durante el tratamiento; se detiene al cancelar/completar.

El icono es un render del propio modelo. Unity exportaba inicialmente una vista RGB sin alfa; se añadió un pase de cobertura geométrica para generar transparencia real y evitar un rectángulo negro.

El nuevo valor Healing se añade al final del enum, conservando los seis índices anteriores. Los cuatro objetos sueltos originales conservan sus máscaras y progresión. Healing comparte exclusivamente los puntos que admiten algún objeto suelto, mediante EffectiveAllowedItems; nunca se añade al contenido de las cajas. Además se comprueba el soporte bajo las esquinas y el espacio de la huella del botiquín.

En la escena actual hay **52 puntos elegibles**. El plan distribuye cinco objetos sueltos sobre cinco soportes distintos; las llaves 2 y 3 continúan dentro de sus dos cajas. Hay siete pickups únicos por ronda. El botiquín recogido, soltado o consumido conserva su estado durante los días. HealingUsed impide reintroducir un consumible gastado. Una ronda nueva destruye el mundo anterior y crea exactamente uno nuevo.

No se guardaron cambios en escenas, muebles, marcadores ni arquitectura. El recurso se carga desde Resources para integrar también las plantillas existentes sin reserializar la mansión. El tema de UI original conserva sus seis iconos; el icono médico proviene de la nueva definición.

## Presentación y trampas

MansionRoundUI muestra un anillo verde, porcentaje e instrucción mientras el estado de curación está activo. El relleno procede del mismo plazo de cinco segundos del mundo, sin temporizador visual paralelo. La explicación y los avisos de curación aparecen encima del inventario.

MonsterAbilities distingue obstáculo, falta de suelo, recarga y límite de trampas. El HUD uGUI muestra el rechazo durante 3,5 segundos, sin ocultar la escena. Un rechazo no consume recarga ni crea trampas. Se conserva la comprobación del espacio y apoyo, y se comprueba también el segmento desde el monstruo al destino para impedir colocar al otro lado de un obstáculo fino. Se vuelve a validar al terminar la colocación. No cambian tamaño, daño, liberación, límites ni tiempos de las trampas.

## Código modificado

- `Assets/Scripts/Prototype/LocalCombatState.cs`: curación y recuperación al Día 2.
- `Assets/Scripts/Core/Exploration/MansionPuzzleState.cs`: séptimo tipo de objeto y consumo único dentro del mismo inventario.
- `Assets/Scripts/Prototype/MansionSpawnPoint.cs`: máscara efectiva de soportes médicos.
- `Assets/Scripts/Prototype/MansionPuzzleWorld.cs`: quinto objeto suelto, validación, canalización, sonido y consumo.
- `Assets/Scripts/Presentation/MansionRoundUI.cs`: icono, anillo verde y avisos del monstruo.
- `Assets/Scripts/Prototype/MonsterAbilities.cs`: motivo del rechazo y comprobación física entre origen/destino.
- `Assets/Editor/MansionEscapeChecks.cs`: exige cinco objetos sueltos únicos, uno médico.
- `Assets/Editor/MansionRoundChecks.cs`: exige siete pickups al reiniciar.
- `Assets/Editor/SurvivorHitChecks.cs`: expectativa aprobada de movilidad normal al Día 2.

Nuevos scripts: `Assets/Scripts/Prototype/HealingPickupDefinition.cs`, `Assets/Editor/HealingPickupSetup.cs` y `Assets/Editor/HealingChecks.cs`. Los recursos nuevos incluyen sus `.meta`. Se conservó todo el trabajo anterior de la corrección facial y las demás mecánicas.

## Verificación y límites

Las suites utilizan Unity Play Mode con ratón/teclado virtuales, APIs de autoridad y reposicionamiento de actores. No representan una partida humana completa ni una validación de red. La prueba de serie usa resultados de fixture para recorrer tres rondas; la cadena real de acertijos y ambas rutas se comprueban por separado mediante MansionEscapeChecks.

Evidencias: `Logs/Healing/Checks.txt`, `Logs/SurvivorHitChecks.txt`, `Logs/MonsterChecks.txt`, `Logs/MansionEscapeChecks.txt`. Capturas de referencia: `Logs/Healing/GreenHealingWheel.png` y `Logs/Healing/TrapBlockedNotice.png`. La segunda utiliza un suelo de prueba aislado para provocar un obstáculo controlado.

La suite de acertijos contiene una prueba negativa que invalida temporalmente un punto y espera que se rechace la inicialización; su mensaje rojo es deliberado y no se guarda en la escena. La primera ejecución también detectó la aserción antigua de cuatro objetos sueltos: se actualizó para exigir cinco con un solo recurso médico, sin debilitar la validación.

Revisión humana pendiente: sensación de cinco segundos, volumen del sonido, visibilidad del botiquín en mesas oscuras, cámara durante el tratamiento y comprobación desde los controles normales. No se han creado animaciones nuevas de curación ni implementado multijugador.

Para probar: abrir MansionEscapeScene o entrar desde el menú local, elegir un superviviente, encontrar el botiquín con E, seleccionarlo y mantener clic. Probar estando sano, tras un golpe y al llegar al Día 3 herido; soltar antes de cinco segundos debe conservarlo. Como monstruo, pulsar F frente a un mueble/pared debe mostrar el motivo y conservar la recarga.

### Resultados finales ejecutados

| Suite | Aprobadas | Fallos finales |
|---|---:|---:|
| HealingChecks | 320 | 0 |
| MansionEscapeChecks | 184 | 0 |
| MonsterChecks | 80 | 0 |
| SurvivorHitChecks | 48 | 0 |
| **Total de las ejecuciones finales** | **632** | **0** |

HealingChecks incluye 200 planes aleatorios (el botiquín participó en los 52 soportes), los 52 puntos y 11 accesos reales, los tres perfiles, interrupciones, consumo, reemplazo, persistencia entre días, reinicio de serie, bloqueo por obstáculo fino y colocación válida. También comprobó desbordamiento de texto y límites del HUD a 1280×720, 1920×1080, 2560×1440 y 3440×1440; solo guardó las dos vistas a 1920×1080. Las vistas fueron inspeccionadas, sin afirmar una partida manual completa.

No se repitió la suite extensa MansionRoundChecks que genera muchas capturas; su expectativa de siete pickups se actualizó y los casos relevantes de inventario/días/UI se cubrieron en HealingChecks. Compilación en Unity sin errores C# durante las verificaciones. No se instalaron paquetes, no se guardaron escenas y no se hicieron commits.
