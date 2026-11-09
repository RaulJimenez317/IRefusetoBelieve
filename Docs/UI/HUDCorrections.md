# Corrección de HUD, transiciones y escape — 08/11/2026

## Alcance

Se conserva la escena y la distribución manual. No se modifican FBX, paquetes, prefabs, recursos nuevos del usuario, habilidades, daño, progresión de acertijos o SeriesState.

- Tres espacios compactos abajo a la derecha, anclados al borde real del Canvas, incluyendo ultrawide.
- Habilidades circulares abajo a la izquierda en ambos roles, con iconos aprobados y barrido radial de recarga leído del estado real. Sin temporizadores visuales independientes.
- Lista breve de objetivos/estado de cada salida en la esquina superior izquierda. Sin contadores de golpes ni capturas. El estado de herida se expresa únicamente como HERIDO.
- Indicaciones de proximidad blancas con sombra discreta; se conservan E, clic y las reglas de alcance existentes.
- LocalCombatState mantiene el plazo único: pausa de captura de 1,2 s y tarjeta de 3 s. La presentación lee ese plazo; no incrementa días ni reanuda por su cuenta. Día 1 muestra su tarjeta durante 3 s; tercera captura sigue siendo derrota, sin Día 4.

## Causa del escape al vacío

La salida anterior requería otro clic sobre un MansionPuzzleTarget de tipo Exit. Abrir una puerta y caminar a través no registraba victoria. Auditoría física real del mapa: salida principal Point=(0,1,20.9), approach=(0,0,19.1); sótano Point=(0,-4.6,52.9), approach=(0,-5.6,51.1). Hay suelo en el marcador y no hay soporte 0,25 m más adelante en ambas rutas.

MansionPuzzleWorld detecta el segmento recorrido por el Rigidbody al cruzar hacia fuera el umbral, 0,15 m antes del marcador ya existente. Comprueba anchura, altura, recorrido corto, ausencia de obstáculo en el segmento y que esa puerta esté abierta. Un teletransporte no cuenta como cruce. Registra el mismo State.Escape y LocalCombatState.FinishEscape existentes, y detiene la velocidad. LocalSeriesSession registra el único resultado como antes. Se conserva el clic de escape como compatibilidad con herramientas anteriores.

No se añade un piso invisible ni se reconstruye el exterior: el cruce se resuelve sobre el suelo existente antes de llegar a su borde. Las dos puertas y sus códigos siguen siendo independientes.

## Archivos

Producción: Assets/Scripts/Presentation/MansionRoundUI.cs, Assets/Scripts/Prototype/LocalCombatState.cs, Assets/Scripts/Prototype/MansionPuzzleWorld.cs.
Pruebas: Assets/Editor/MansionRoundChecks.cs, MansionEscapeChecks.cs, LocalSeriesChecks.cs, SurvivorAbilityChecks.cs; nueva MansionExitWalkChecks.cs.
Las esperas de las regresiones se adaptan a la presentación más larga; no se reducen comprobaciones. La suite de UI incorpora comprobaciones de límites de pantalla además de desbordamiento interno.

## Revisión humana pendiente

Completar una serie desde MainMenuScene con teclado/ratón, probar las dos rutas sin pulsar un segundo clic, juzgar la duración de pausa/tarjeta y la lectura del nuevo HUD en el monitor del usuario. Las pruebas con entrada virtual no equivalen a una partida humana ni a dos clientes en red.

## Verificación del 08/11/2026

- MansionRoundChecks: 258 PASS, 0 FAIL. Reglas de pausa/tarjeta, inventario, persistencia, mecanismos y resultados. Capturas regeneradas a 1280×720, 1920×1080, 2560×1440 y 3440×1440; textos dentro de sus paneles y de los límites de pantalla.
- MansionEscapeChecks: 184 PASS, 0 FAIL. Incluye los 52 puntos y 11 mecanismos, ambas rutas independientes, cadena de objetos y reinicio.
- MansionExitWalkChecks: 48 PASS, 0 FAIL. Seis casos (tres perfiles × dos salidas), usando entrada virtual W, el motor real y el Rigidbody para cruzar cada umbral. La preparación del caso concede el progreso mediante la API de acertijos y abre la puerta mediante interacción real; no es un recorrido humano completo resolviendo todo a pie. Se prueba también que una puerta cerrada no conceda victoria y que el personaje permanezca sobre el suelo al terminar.
- SurvivorAbilityChecks: 30 PASS, 0 FAIL. Habilidades y preservación de estados durante el nuevo plazo diario.

Las primeras versiones de la nueva prueba de caminar tenían errores al contar resultados acumulados y preparar una serie después de su final. Se corrigió exclusivamente el fixture para usar las fases reales, sin cambiar SeriesState. Los informes previos se conservaron en Logs/MansionExitWalkChecks-fixture-*.txt. Una primera ejecución de UI interrumpida por recarga de scripts se descartó y se repitió completa; no se contabiliza como prueba superada.

Capturas: Docs/UI/Previews/Round-SurvivorHUD-{resolución}.png y Round-MonsterHUD-{resolución}.png; también se regeneraron tarjetas, modales y resultados de la suite. Se revisaron visualmente las capturas de ambos roles a 1920×1080. Se conservan las cuatro escenas de preparación y todas las escenas de mansión sin cambios serializados.
- LocalSeriesChecks: 80 PASS, 0 FAIL. Captura, intercambio de roles, decisiva, victoria y reinicio; esperas adaptadas al nuevo plazo.

Total de las cinco suites repetidas: 600 PASS, 0 FAIL. No se repitió LocalStartFlowChecks ni se generó un ejecutable Windows en este bloque. El flujo de escenas no se modificó. La prueba negativa de distribución inválida de MansionEscapeChecks conserva su diagnóstico esperado.

Compilación final del Editor completada después de retirar el ejecutor temporal. git diff --check sin errores de espacios. No se modificaron escenas, paquetes ni los recursos nuevos del usuario. Sin commits. Quedan pendientes la aprobación visual humana y un build Windows.
