# Icono del juego y revisión de escenas editadas — 14/11/2026

## Alcance

Se conserva la imagen original `Assets/Images/Icon.jpg` (1024×1024) y se asigna directamente mediante PlayerSettings.SetIcons al icono predeterminado y a los ocho tamaños de Standalone (1024, 512, 256, 128, 64, 48, 32 y 16). Unity genera los tamaños del ejecutable; no se modifica el JPG ni se añaden paquetes.

Al comenzar había cambios del usuario en MansionEscapeScene (un desplazamiento Z de un elemento del prefab Keypad, descrito como padlock anterior) y CemeteryScene (dos instancias de Votive lantern). Estos cambios se conservan. Las dos farolas desplazadas y las instancias de Keypad inspeccionadas no tienen colliders sólidos. No se mueve, elimina ni guarda ningún objeto durante la auditoría.

## Auditoría física ejecutada en Unity

La herramienta explícita `Tools/Quality/Apply Game Icon And Audit Edited Maps` registra `Logs/IconSceneAudit/Report.txt`.

- 12.542 comprobaciones aprobadas, sin FAIL, incluidas revisión de scripts faltantes e importación/asignación del icono.
- Mansión: 52/52 soportes y volúmenes de objetos válidos; 52/52 aproximaciones conectadas; 11/11 mecanismos accesibles.
- Cementerio: 26/26 soportes y volúmenes válidos; 26/26 aproximaciones conectadas; 11/11 mecanismos accesibles.
- Alcance y rayos reales de interacción de generadores y teclados comprobados con el superviviente colocado en sus aproximaciones.
- La cápsula real del monstruo alcanza las 78 zonas de objetos. Se comprueban 16 anclas diarias de superviviente y 8 llegadas de portal entre los mapas.
- No se detectan scripts faltantes en los objetos inspeccionados de ambas escenas.
- La herramienta verifica que los bytes de ambas escenas permanezcan idénticos antes/después. Los hashes de las escenas y JPG también se registran en `Logs/IconSceneAudit/OriginalHashes.json`.

Estas son comprobaciones físicas y de componentes, no una revisión artística humana ni una partida entre dos ordenadores. No se cambian autoridad online, mecánicas, velocidades, lógica de acertijos ni serie.

## Archivos

Creado `Assets/Editor/GameIconSceneAudit.cs` y su meta; modificación intencionada de `ProjectSettings/ProjectSettings.asset` sólo para los iconos; este informe. Los cambios de escenas y la imagen/meta ya existían al comenzar y pertenecen al usuario.

## Recorridos ejecutados en Play Mode

- `Tools/Local Match/7 Run Mansion Days Inventory and UI Checks`: 390 PASS, 0 FAIL (14/11/2026 22:14). Evidencia: `Logs/MansionRoundChecks.txt`.
- `Tools/Cemetery/17 Run Complete Local Game Checks`: 390 PASS, 0 FAIL (22:15). Evidencia: `Logs/TwoMaps/CemeteryLocalChecks.txt`.

Las suites ejercitan inicio de ronda, días, inventario de tres espacios, intercambio y persistencia de objetos, cadena de cajas/llaves, fusible, generador, nota, códigos independientes, ambas salidas, resultados y presentación responsive. Son pruebas automatizadas dentro de Unity; no se presenta como una partida humana ni como una nueva validación online con dos equipos.

## Build e icono del ejecutable

Build de Windows generada el 14/11/2026 a las 22:17: `Logs/OnlineBlock2/Build.txt` indica Succeeded, 0 errores, 0 advertencias. Ejecutable: `Logs/OnlineBlock2/Player/IRTBOnline.exe`.

Se extrajo el icono asociado al ejecutable mediante la API de Windows/System.Drawing (32×32) y se revisó visualmente: corresponde al JPG nuevo. Evidencia: `Logs/IconSceneAudit/ExecutableIcon.png`. Los iconos de builds distribuidas anteriormente no cambian automáticamente; se debe utilizar/distribuir la build nueva completa.

## Pendiente y límites

No se repitió una partida online en dos PC ni se hizo un recorrido artístico humano de las farolas. La validación de esta revisión es automatizada en Unity, de conectividad/física y de build. No se detectaron problemas que requirieran mover, corregir o guardar tus escenas. Verifica visualmente su iluminación en tu recorrido habitual. No se hicieron commits ni cambios de paquetes.
