# Pulido de combate, objetos y cámara · 09/11/2026

Trabajo sobre la escena actual, conservando la limpieza de `Docs/UI/Previews` realizada por el usuario. Las exportaciones de imágenes de las suites se hacen optativas mediante `GameplayVerificationMedia`; las comprobaciones de render y texto permanecen activas aunque no se guarden PNG.

## Cambios implementados

- Bloqueo del monstruo al 28 % del golpe, antes del contacto al 35 %. Se conserva el final de recuperación: un segundo desde la mitad del clip. El brazo puede elevarse durante el desplazamiento; el barrido hacia delante se realiza detenido.
- Clic derecho mantenido: inspección al hombro para los tres supervivientes, brazo de 2,4 m, desplazamiento lateral de 0,45 m y FOV 58. No activa habilidades. El apuntado del Policía con Q tiene prioridad (2,1 m / 0,5 m / FOV 55): soltar el clic derecho no cancela Q y cancelar Q mientras se mantiene el clic derecho vuelve a inspección. Se usa el mismo barrido de obstáculos y se conserva la cámara normal al soltar.
- Información del objeto seleccionado en blanco, inmediatamente sobre el inventario inferior derecho. La nota muestra el código real y el uso; las otras cinco clases muestran su función. Las indicaciones de recoger, interactuar y liberarse permanecen en el centro.
- Copia independiente del material de la nota, teñida de rojo apagado. No se cambia el material compartido de los documentos decorativos.
- Las dos cajas conservan sus raíces y dimensiones, con carcasa hueca y colliders por pared, repisa interna y puerta con bisagra lateral animada durante 0,7 s. El tirador y remaches acompañan a la puerta. La llave se revela al terminar. La caja del estudio abre hacia la derecha para conservar su aproximación existente. No se mueve ningún otro mueble.
- Se completan los bucles de Pistol Idle y Pistol Run mediante ModelImporter. Mismos clips completos, rigs y Avatars; no se inventa disparo/recarga. Root Motion permanece desactivado.

## Diagnóstico y validación

La carcasa anterior era un volumen sólido y la puerta giraba por su centro. La línea de recogida terminaba en el pivote bajo de la llave sobre la carcasa; a corta distancia el propio mueble podía interponerse. Ahora la llave se apoya dentro, su punto de interacción coincide con el centro visible y se comprueba visión desde dos alturas reales de la cápsula (también agachado), manteniendo distancia de 2,2 m y oclusión por muebles/paredes.

La vinculación de puerta, tirador y remaches se hace en Awake de la instancia jugable: no se necesita desempaquetar ni modificar el prefab HomeSafe original. Las seis piezas de cada puerta comparten bisagra. La prueba exige que el panel esté realmente vinculado, que gire progresivamente, que no lance al jugador y que una pared externa siga impidiendo recoger la recompensa.

El configurador registró 52/52 soportes con conectividad y 11/11 accesos, más igualdad de transformaciones de todos los objetos no relacionados y de las raíces de las dos cajas. Solo MansionEscapeScene recibe cambios geométricos; no hay redistribución de muebles. El alineador anterior de recompensas reconoce la nueva repisa para no volver a colocarlas sobre el techo de la caja.

Revisión visual realizada: dos renders aislados de la caja cerrada/abierta en Logs/GameplayPolishViews. Se ven carcasa hueca, puerta lateral y llave sobre la repisa. No son una partida manual ni una inspección completa de iluminación de la mansión. No se generaron nuevas imágenes en Docs/UI/Previews.

Pruebas ejecutadas el 09/11/2026, en Unity 6000.5.6f1 con Play Mode automatizado e Input System virtual. Resultados finales:

| Suite | Aprobadas | Fallos |
|---|---:|---:|
| GameplayPolishChecks | 65 | 0 |
| SurvivorAbilityChecks | 46 | 0 |
| MonsterChecks | 80 | 0 |
| SurvivorHitChecks | 48 | 0 |
| SurvivorFinalPoseChecks | 67 | 0 |
| LocalSeriesChecks | 80 | 0 |
| MansionRoundChecks | 340 | 0 |
| MansionEscapeChecks | 184 | 0 |

Total: 910 aprobadas, cero fallos. Informes en `Logs/<nombre de suite>.txt`.

La suite de acertijos incluye un punto inválido deliberado y produce un diagnóstico esperado para demostrar que no puede iniciarse una ronda insegura. No se desactivó ninguna validación. Las comprobaciones de física/entrada no equivalen a una partida humana completa.


## Pruebas manuales pendientes

1. Sensación del bloqueo adelantado del monstruo, conservando contacto al 35 % y recuperación anterior.
2. Abrir ambas cajas desde varios ángulos y recoger la llave cuando aparezca E; revisar la apertura cerca del cuerpo (la física puede apartar ligeramente al jugador: se midieron 0,20 m en la caja de biblioteca, sin elevación ni atrapamiento).
3. Leer el código y cambiar de objeto con la rueda: información blanca encima del inventario; instrucciones E/clic en el centro.
4. Mantener/soltar clic derecho con los tres personajes, cerca de esquinas y agachado. Con Policía, alternar Q mientras se mantiene clic derecho y soltarlo mientras Q sigue activo; no debe disparar ni gastar recarga por inspeccionar/cancelar.
5. Aprobación visual de color de la nota y legibilidad bajo la iluminación real de las habitaciones.

No se realizó una partida humana completa ni una build Windows. No hay networking ni paquetes nuevos. Las exportaciones masivas quedan desactivadas por defecto; se conservan los borrados de Previews realizados por el usuario. Las dos imágenes de inspección aislada de las cajas están en Logs/GameplayPolishViews, no en Previews.

TextMeshPro añadió automáticamente el glifo ∞ al fallback de Liberation Sans al representar munición ilimitada. No se reemplazaron las tipografías. También se corrigió la descripción del Policía en su pantalla de selección para no anunciar munición limitada; no se cambió su composición ni flujo.

## Archivos de esta entrega

- `Assets/Characters/Survivors/police/Animations/Pistol Idle.fbx.meta`
- `Assets/Characters/Survivors/police/Animations/Pistol Run.fbx.meta`
- `Assets/Editor/CombatRevisionBridge.cs`
- `Assets/Editor/CombatRevisionSetup.cs`
- `Assets/Editor/GameplayPolishChecks.cs`
- `Assets/Editor/GameplayPolishChecks.cs.meta`
- `Assets/Editor/GameplayPolishSetup.cs`
- `Assets/Editor/GameplayPolishSetup.cs.meta`
- `Assets/Editor/GameplayVerificationMedia.cs`
- `Assets/Editor/GameplayVerificationMedia.cs.meta`
- `Assets/Editor/MansionEscapeChecks.cs`
- `Assets/Editor/MansionEscapeSetup.cs`
- `Assets/Editor/MansionRoundChecks.cs`
- `Assets/Editor/MonsterChecks.cs`
- `Assets/Editor/SurvivorAbilityChecks.cs`
- `Assets/Editor/SurvivorHitChecks.cs`
- `Assets/ModelsHome/Escape/Code note - muted crimson.mat`
- `Assets/ModelsHome/Escape/Code note - muted crimson.mat.meta`
- `Assets/ModelsHome/Escape/Hollow safe housing.asset`
- `Assets/ModelsHome/Escape/Hollow safe housing.asset.meta`
- `Assets/Prefabs/Characters/Monster.prefab`
- `Assets/Scenes/MansionEscapeScene.unity`
- `Assets/Scripts/Presentation/MansionRoundUI.cs`
- `Assets/Scripts/Presentation/MansionSafePresentation.cs`
- `Assets/Scripts/Presentation/MansionSafePresentation.cs.meta`
- `Assets/Scripts/Presentation/SurvivorSelectionView.cs`
- `Assets/Scripts/Prototype/FollowCamera.cs`
- `Assets/Scripts/Prototype/MansionPuzzleWorld.cs`
- `Assets/Scripts/Prototype/MonsterAttack.cs`
- `Assets/Scripts/Prototype/SurvivorInput.cs`
- `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset`
- `Docs/GameplayPolish.md`
- `Docs/CombatRevision.md`
- `Docs/TECHNICAL_DESIGN.md`
- `Docs/ROADMAP.md`
