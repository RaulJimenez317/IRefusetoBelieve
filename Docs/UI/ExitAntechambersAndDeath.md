# Apoyo de Death y antecámaras de salida — 08/11/2026

## Diagnóstico y corrección de Death

Los tres importadores Death utilizaban lockRootHeightY=false (Root Transform Position Y extraída). Con Apply Root Motion desactivado, la raíz física no recibía esa caída y la cadera conservaba una altura próxima a la de pie. Se probó primero Duelista, conservando el Avatar, rig, fotogramas, offsets y demás ajustes. Con Bake Into Pose Y activado, su cadera al final del clip pasó de 1,157 m a 0,356 m en la misma instancia de diagnóstico. Se extendió el ajuste a YoungBoy y Police.

Auditorías antes/después en Logs/DeathGrounding-before.txt, DeathGrounding-duelist-test.txt y DeathGrounding-after.txt. Cadera final de YoungBoy: 0,985 → 0,373 m; Police: 1,144 → 0,400 m. Estas medidas usan la misma posición de raíz de prueba, no una estimación visual. Root Motion permanece apagado. No se mueve el Rigidbody, no se añade ragdoll y no se modifica la geometría o el esqueleto.

Solo se cambian las configuraciones de importación de los tres Death.fbx mediante ModelImporter de Unity. Los FBX fuente, Avatars, locomoción, golpes, habilidades y otros importadores permanecen conservados.

## Antecámaras

Dos pequeñas estancias exteriores bajo la plantilla de ronda de MansionEscapeScene, alineadas con los ejes ya existentes de las dos salidas. Suelo continuo, paredes laterales, pared del fondo y techo, más una luz cálida tenue por estancia sin sombras adicionales. Anchura libre 4 m, fondo 5 m y altura libre 3,2 m.

Se reutilizan las texturas de StoneWall y Threshold_PavingStones111 mediante dos copias de material oscurecidas en Assets/Scenes/Mansion/ExitAntechambers. Los materiales originales no se sobrescriben. Las salas están abiertas hacia la puerta existente y cerradas al fondo: no agregan una mecánica ni alteran el umbral de victoria.

Logs/ExitAntechamberAuthoring.txt registra las posiciones derivadas de cada puerta y la conservación de 10.454 Transforms originales. No se mueve mobiliario ni mecanismos. Las nuevas superficies tienen colliders estructurales; se conservan los colliders originales.

## Archivos de este bloque

- Assets/Characters/Survivors/{Duelista,YoungBoy,police}/Animations/Death.fbx.meta.
- Assets/Editor/DeathGroundingSetup.cs y .meta: auditoría y ajuste de la importación vertical.
- Assets/Editor/MansionExitAntechamberSetup.cs y .meta: autoría aditiva de las dos salas.
- Assets/Scenes/MansionEscapeScene.unity: únicamente la incorporación de las salas y luces.
- Assets/Scenes/Mansion/ExitAntechambers: dos copias de materiales con sus metas.
- Assets/Editor/SurvivorHitChecks.cs: contacto real de cadera con suelo y capturas laterales de la pose final.
- Assets/Editor/MansionRoundChecks.cs: suelo continuo, cierre visual de ambas rutas y capturas desde altura de jugador.

Las capturas se realizan con cámaras temporales de prueba, restauradas después. No sustituyen una partida manual completa. No se instalan paquetes ni se realizan commits.

Al abrirse la puerta, sus cerraduras visibles se desactivan junto con la hoja: dos prefabs originales prf_lock_01 en la principal y uno en la salida del sótano. Se identificaron por prefab y proximidad exacta al mecanismo existente; no se movieron ni se eliminaron. Logs/ExitDoorHardware.txt registra las asociaciones. Esta corrección evita que el nuevo fondo revele esos herrajes suspendidos.

## Resultados finales

- SurvivorHitChecks: **48 PASS, 0 FAIL**. Clip/esqueleto real, caída, cadera junto al suelo, cuerpo físico estable, retorno e impacto previo; capturas laterales de los tres perfiles revisadas visualmente.
- MansionRoundChecks: **340 PASS, 0 FAIL**. Incluye suelo a 0,5/2/4 m tras ambas puertas, pared al fondo en lugar de vacío, ocultación conjunta de hoja/herrajes, referencias y ciclo de UI/inventario/días/resultados; capturas en cuatro resoluciones.
- MansionExitWalkChecks: **48 PASS, 0 FAIL**, repetida después del ajuste de herrajes. Los tres perfiles cruzan ambas salidas mediante entrada virtual y Rigidbody, con victoria única y apoyo físico.
- MansionEscapeChecks: **184 PASS, 0 FAIL**, repetida con el estado final de la escena. Incluye los puntos y mecanismos anteriores, progresión y reinicio. El diagnóstico de su caso negativo es deliberado.

Total: **720 comprobaciones aprobadas**, cero fallos. No son partidas manuales completas.

Referencias de captura revisadas:
- Docs/UI/Previews/ExitAntechamber-Principal-Final.png.
- Docs/UI/Previews/ExitAntechamber-Basement-Final.png.
- Docs/UI/Previews/GroundedDeath-Duelista-20261109-005251322.png.
- Docs/UI/Previews/GroundedDeath-YoungBoy-20261109-005303313.png.
- Docs/UI/Previews/GroundedDeath-police-20261109-005315989.png.

Los sufijos de las capturas utilizan UTC; la fecha de esta sesión es 08/11/2026 en America/La_Paz. Auditoría de conservación de tipo humanoide, Avatar y mapeo: Logs/DeathGroundingPreservation.txt.

Pendiente: probar en el monitor del usuario y juzgar contacto fino de manos/ropa, en particular sobre escaleras o desniveles. Se verificaron poses y superficies de prueba; no se añadió un sistema de ragdoll o adaptación del cuerpo a escalones.

Compilación final del Editor verificada después de retirar el ejecutor temporal. Ningún ID serializado original de MansionEscapeScene desapareció; se añadieron 65 IDs para las nuevas salas y luces. No se cambiaron paquetes ni ajustes globales y no hubo commits. Los avisos restantes de espacios en el diff de escena proceden de líneas preexistentes reserializadas por Unity; no se normalizó la escena completa para ocultarlos.
