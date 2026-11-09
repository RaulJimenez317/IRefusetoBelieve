# Selector de portal y muerte durante captura — 08/11/2026

## Cambios

- El selector conserva su diseño y sus cuatro destinos, ahora anclado abajo a la derecha. Su borde inferior queda alineado con la banda del inventario del superviviente; las habilidades siguen a la izquierda. No se cambia la selección con 1–4 ni la activación con Q.
- Se encontraron los tres clips Death ya asignados en SurvivorAnimationSet, pero el controlador compartido no tenía un estado que los utilizara. La captura seguía reproduciendo Hit.
- SurvivorDeathSetup añade únicamente el parámetro Captured, el estado Death y sus condiciones en la capa Abilities. Las transiciones anteriores requieren no estar capturado; cada Override Controller añade su propio Death. Locomoción, WalkNew, habilidades, Hit, rigs e importadores permanecen conservados.
- SurvivorAbilityPresentation prioriza Death cuando el segundo impacto produce captura. El primer impacto sigue usando Hit y la reducción de velocidad se registra inmediatamente como antes.
- La duración se coordina con el mismo plazo de LocalCombatState: max(1,2 s, longitud de Death + 0,12 s). Duelista: 2,00 s de clip y pausa 2,12 s; YoungBoy: 3,03 s y pausa aproximada 3,15 s; Police: 3,90 s y pausa 4,02 s. Después se muestran los 3 s de tarjeta existentes. No hay otro contador de días ni temporizador de reanudación en la UI.
- Durante la tarjeta se mantiene la pose final de Death; al comenzar el siguiente día se libera la capa para volver a locomoción herida. Apply Root Motion sigue apagado y el Rigidbody conserva la autoridad física.
- En la tercera captura la victoria sigue registrándose inmediatamente mediante la serie. Solo la presentación del resultado espera a que termine Death. No se crea un Día 4 ni se alteran victorias, impactos o capturas.

## Archivos de este bloque

- Assets/Scripts/Presentation/MansionRoundUI.cs.
- Assets/Scripts/Presentation/SurvivorAbilityPresentation.cs.
- Assets/Scripts/Prototype/LocalCombatState.cs y LocalCombat.cs.
- Assets/Editor/SurvivorDeathSetup.cs y .meta (nuevo configurador incremental).
- Assets/Characters/Survivors/Shared/Animation/SurvivorLocomotion.controller.
- Los tres Animator Override Controllers existentes, únicamente para añadir Death.
- Assets/Editor/SurvivorHitChecks.cs y MansionRoundChecks.cs: comprobación de clip, esqueleto, coordinación con tarjeta y anclaje del selector.
- Assets/Editor/SurvivorAbilityChecks.cs, MansionEscapeChecks.cs y LocalSeriesChecks.cs: esperas basadas en el plazo real, adaptadas a la duración de cada Death.

La escena MansionEscapeScene y LiberationSans SDF - Fallback ya tenían cambios al comenzar; no se guardaron ni revirtieron esas modificaciones. Los clips FBX y sus metas no se modifican.

## Verificación y revisión humana

Las pruebas de captura muestrean el estado y clip reales del Animator, el movimiento final de huesos y el tiempo normalizado. No basta con comprobar el parámetro Captured. La revisión de calidad de la caída/contacto con el suelo en una partida humana sigue pendiente.

La duración de presentación la decide LocalCombat a partir del clip activo al registrar el golpe. SurvivorAbilityPresentation solamente representa Captured; no incrementa días ni prolonga el reloj por su cuenta. Esto mantiene la decisión temporal en la autoridad de combate.

## Validación realizada

- SurvivorHitChecks: **45 PASS, 0 FAIL**. Primer impacto Hit, clip Death propio y capa efectiva en los tres personajes, esqueleto final animado, ciclo completo antes de tarjeta, cuerpo físico inmóvil, controles bloqueados y regreso a locomoción herida y habilidades.
- MansionRoundChecks: **306 PASS, 0 FAIL**. Incluye el anclaje inferior derecho, pausa antes de tarjeta, presentación final diferida y el ciclo existente de UI/inventario/acertijos. Se generaron capturas en cuatro resoluciones. La vista de Death del fixture quedó orientada hacia un mueble al reposicionar actores por API; no se utiliza esa captura para aprobar el encuadre de la caída.
- SurvivorAbilityChecks: **30 PASS, 0 FAIL**.
- MansionEscapeChecks: **184 PASS, 0 FAIL**, con las dos rutas, puntos, mecanismos, persistencia y reinicio. Conserva el diagnóstico esperado de la prueba negativa de distribución inválida.
- Comparación con Git: **13 asignaciones previas conservadas en cada Override Controller y una nueva para Death**. Informe Logs/DeathOverridePreservation.txt.
- Captura de la nueva posición revisada: Docs/UI/Previews/CapturePortal-BottomRight-1920x1080.png. Las pruebas de texto/escalado se repiten a 1280×720, 1920×1080, 2560×1440 y 3440×1440.

Pendiente de revisión humana: caída y contacto con suelo desde una cámara de juego normal, especialmente cerca de muebles/paredes y al estar agachado; tiempos de lectura y sensación del retorno. No se hizo una partida humana completa ni un build Windows. No se modificaron los FBX, rigs, controles o reglas de la serie.
- LocalSeriesChecks: **80 PASS, 0 FAIL**. Total de las cinco suites repetidas: **645 PASS, 0 FAIL**. Sin pruebas manuales completas ni networking.

Compilación final del Editor comprobada tras retirar el ejecutor temporal. Se conservaron los cambios previos y no hubo instalaciones ni commits. El diff del controlador compartido es aditivo; las advertencias de espacios de git diff --check restantes pertenecen a los cambios preexistentes de MansionEscapeScene, que no se editaron para esta tarea.
