# Alineación de ojos de los supervivientes — 10/11/2026

## Diagnóstico y corrección

Los ojos ya aparecen elevados en el albedo/UV de los modelos originales de Tripo. La comparación indexada con Idle conserva exactamente UV0 (Duelista 32303 vértices, YoungBoy 33775 y Police 33786); no existen huesos oculares que se puedan bajar. No era un error del Animator.

Se incorporan copias independientes de las mallas riggeadas. Conservan vértices, topología, normales, tangentes, UV0, pesos y bindposes; solamente añaden coordenadas del modelo original en UV3. Un atlas numérico RGBAFloat de 768×768 relaciona la superficie frontal con los UV originales. El shader URP Lit corrige localmente la lectura del albedo de los ojos y limpia la posición anterior con piel del mismo modelo. No genera arte alternativo ni modifica las texturas originales.

El descenso medido en coordenadas normalizadas del modelo es 0,0206 para Duelista, 0,0244 para YoungBoy y 0,017 para Police. Las máscaras protegen el resto del cuerpo y el pelo que cubre la cara. Se reduce la suavidad especular local para evitar que los iris aparezcan blancos bajo la iluminación. La corrección sigue el skinning existente, sin mover huesos ni resolver movimiento.

El renderizador instalado utiliza URP Forward+ (RenderingMode 2), no Deferred. El shader incluye la variante de iluminación por clúster y reutiliza los pases Lit de sombras/profundidad. No se modifica el pipeline. El atlas es información numérica, no una imagen de color: filtro Point, sin mips y espacio lineal; el albedo conserva su importador original.

## Integración

- `Assets/Characters/Survivors/Shared/FaceRepair/SurvivorFaceLit.shader`.
- En cada subcarpeta `Duelista`, `YoungBoy` y `police` de FaceRepair: `FaceGeometry.asset`, `SurfaceUVLookup.asset`, `FaceMaterial.mat`, con sus metadatos.
- Los tres AnimationSet mantienen `model` y `bodyMaterial` originales, y añaden `faceMesh` y `faceMaterial` opcionales.
- Los prefabs `Survivor.prefab`, `YoungBoySurvivor.prefab` y `PoliceSurvivor.prefab` serializan esas referencias en el renderer.
- `SurvivorAnimationDriver` aplica la presentación una vez por cambio de Animator/perfil. Así también se corrigen instancias existentes de escenas sin guardarlas de nuevo.
- `SurvivorCharacterSetup` reutiliza la misma operación al cambiar de personaje en herramientas de prueba.

No se modifican escenas, FBX, Avatars, clips, controladores, colliders, cámaras, física, combate, habilidades ni paquetes. Las pruebas intermedias no seleccionadas se retiraron exclusivamente de la carpeta nueva de trabajo.

## Evidencias

`Logs/FaceRepair/Checks.txt`: 44 comprobaciones aprobadas, sin fallos. Incluye invariantes de los tres recursos y prefabs, compilación del shader y una ronda real automatizada de MansionEscapeScene. Cambia los tres perfiles, comprueba referencias, avance del Animator, Root Motion desactivado, cápsula/Rigidbody intactos y coincidencia exacta de los vértices BakeMesh frente al modelo original bajo la misma pose.

Regresión adicional: `Logs/SurvivorFinalPoseChecks.txt`, **67/67 aprobadas** en GameplayTestScene con entrada virtual. Incluye locomoción normal/herida/agachada, habilidades y retorno a locomoción, poses reales y clips Hit/Death. Total final: **111 comprobaciones aprobadas**. El primer intento inició sin foco de Unity y dejó 14 fallos de entrada de Duelista; se conserva en `Logs/FaceRepair/FinalPose-unfocused-attempt.txt`. La repetición con Unity activa aprobó los 67 casos sin cambiar las reglas ni el arnés.

Vistas de Unity, con igual encuadre frontal e Idle:

| Perfil | Antes | Después | Vista oblicua |
|---|---|---|---|
| Duelista | [Original](../Logs/FaceRepair/Duelista-before.png) | [Corregido](../Logs/FaceRepair/Duelista-trial.png) | [25 grados](../Logs/FaceRepair/Duelista-trial-quarter.png) |
| YoungBoy | [Original](../Logs/FaceRepair/YoungBoy-before.png) | [Corregido](../Logs/FaceRepair/YoungBoy-trial.png) | [25 grados](../Logs/FaceRepair/YoungBoy-trial-quarter.png) |
| Police | [Original](../Logs/FaceRepair/police-before.png) | [Corregido](../Logs/FaceRepair/police-trial.png) | [25 grados](../Logs/FaceRepair/police-trial-quarter.png) |

Son renders inspeccionados de los modelos animados en Unity, no una partida manual completa. El informe numérico de correspondencia está en `Logs/FaceRepair/Landmarks.txt`. El archivo de referencias seleccionado por perfil permanece en la misma carpeta de Logs.

## Herramientas y límites

`Tools/Face Repair/9 Run Integrated Face Checks` repite las verificaciones. Los menús de previsualización leen las referencias JSON de la sesión; no son necesarios para ejecutar el juego. La autoría permanece en `Assets/Editor/SurvivorFaceRepair.cs`; las pruebas están en `SurvivorFaceRepairChecks.cs`.

No se ha reconstruido la anatomía ni el pelo de Tripo. Permanecen irregularidades de geometría, sombreado, costuras del albedo y asimetrías originales, especialmente en el pelo de Police y YoungBoy. Tampoco se añaden movimiento ocular, parpadeo o expresiones faciales. La revisión humana en las cámaras normales y con distintas luces sigue pendiente; no se mide aquí el rendimiento de una build Windows.

Para revisar: abrir MansionEscapeScene, preparar una ronda local con cada superviviente y observar la cara al girar la cámara y acercarla al hombro. Comprobar reposo, carrera, agachado, Hit, Death y la habilidad propia. El resto de la cara y el vestuario deben mantener su apariencia original.

## Archivos de código y referencias modificados

- `Assets/Scripts/Presentation/SurvivorAnimationSet.cs`.
- `Assets/Scripts/Presentation/SurvivorAnimationDriver.cs`.
- `Assets/Editor/SurvivorCharacterSetup.cs`.
- `Assets/Characters/Survivors/Duelista/Animations/DuelistaAnimationSet.asset`.
- `Assets/Characters/Survivors/YoungBoy/Animations/YoungBoyAnimationSet.asset`.
- `Assets/Characters/Survivors/police/Animations/policeAnimationSet.asset`.
- `Assets/Prefabs/Characters/Survivor.prefab`.
- `Assets/Prefabs/Characters/YoungBoySurvivor.prefab`.
- `Assets/Prefabs/Characters/PoliceSurvivor.prefab`.
- `Docs/TECHNICAL_DESIGN.md` y `Docs/ROADMAP.md`.

Nuevos: este informe, los dos scripts Editor indicados, el shader, los tres recursos por perfil y sus `.meta`. Los renders e informes auxiliares permanecen en `Logs/FaceRepair`; no se añaden escenas de demostración.

Git conserva los cambios de esta tarea sin commits. Se detectó también el nuevo audio `Assets/Music/Curacion.mp3` y su meta, ajenos al ajuste ocular; no se modificaron. El caché autogenerado de la fuente de TMP se devolvió a su contenido inicial para evitar cambios no relacionados.


## Remate del ojo de Duelista bajo el flequillo — 10/11/2026

La revisión del usuario detectó un iris residual pintado sobre un mechón. La exclusión anterior `p.x > .006 && p.y > .886` protegía también esa zona. Se sustituyó por una protección basada en profundidad para separar pelo frontal de piel visible. La pequeña región medida del mechón se limpia remuestreando pelo original adyacente; la piel visible usa la correspondencia del ojo despejado del propio modelo y se limpia la posición elevada anterior. No se modifica el ojo ya alineado ni las variantes de los otros supervivientes.

Solo cambia la rama `_FACE_DUELIST` de SurvivorFaceLit.shader. No se regeneran FaceGeometry, SurfaceUVLookup, FaceMaterial, FBX, Avatars ni texturas originales. No se crean ojos alternativos mediante imágenes generadas.

Vistas nativas de Unity en idéntico Idle, iluminación, foco y escala: `Logs/DuelistEye/Before-0.png`, `After-0.png`, pares de -35 y 35 grados y comparación `BeforeAfter.png`. Se inspeccionaron las tres vistas. La prueba comparativa tiene siete comprobaciones: encuadre equivalente, cambio de 4568 píxeles en el área del ojo/pelo, imágenes correspondientes y shader sin errores. La zona del ojo previamente corregido mantiene una diferencia máxima de un nivel por canal (1/255), dentro de la cuantización de GPU. La integración facial existente pasó sus 44 comprobaciones con los tres perfiles en MansionEscapeScene.

La herramienta `Assets/Editor/DuelistEyeReview.cs` permite capturar vistas y repetir la comparación desde Tools/Face Repair/12, 13 y 14. La revisión humana del flequillo en la cámara de hombro y durante animaciones sigue siendo el siguiente paso; no se afirman parpadeo ni cambios anatómicos.
