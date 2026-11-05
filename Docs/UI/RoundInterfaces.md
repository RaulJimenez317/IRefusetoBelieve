# Interfaces y ciclo local de partida — 04/11/2026

## Alcance implementado

- Inventario único de tres posiciones en MansionPuzzleState, sin un HashSet paralelo. Las llaves 1 y 2 se consumen en sus respectivas cajas; la Llave 3 se conserva y sirve para ambas puertas.
- SharedRequirements consulta las dos cajas abiertas, Llave 3, nota y energía. Cada ruta sigue exigiendo su código aceptado y sus tablas retiradas. No se agregó una tercera caja.
- Al intentar recoger un cuarto objeto se suspende la entrada del superviviente, se solicita elegir un espacio y confirmar. Cancelar no cambia ningún objeto. Si no existe apoyo plano o espacio libre, se cancela el intercambio completo.
- Se reutiliza el recogible original del objeto reemplazado: mismo XZ del Rigidbody al confirmar, altura calculada con bounds del modelo y suelo real. No se clona ni se devuelve al pedestal. La recogida posterior utiliza el mismo objeto registrado.
- Los objetos permanecen en el mismo mundo durante los tres días. La ronda siguiente destruye ese mundo y vuelve a generar los objetos y acertijos como antes.
- Día 1 se presenta al iniciar cada ronda. Día 2 y Día 3 se presentan tras las capturas correspondientes. LocalCombatState mantiene el contador y un único plazo de un segundo; la UI calcula la opacidad con el tiempo restante real. No hay un contador de días ni un temporizador de reanudación en la presentación.
- Durante la ceremonia se bloquean movimiento, ataques, habilidades e interacciones mediante el estado de combate existente. La tercera captura conserva la victoria del monstruo y no genera Día 4.
- Diez anclas independientes para supervivientes, dos por dormitorio de invitados, salón privado, estudio privado, archivo y almacén superiores. Se selecciona otra ancla cuando hay alternativas válidas. Se revalidan suelo, cápsula y conectividad en cada traslado. El monstruo regresa a su origen validado. La operación restaura la posición anterior si la llegada conjunta no es segura.
- HUD uGUI/TMP por rol: día, heridas/capturas, inventario, progreso, acciones contextuales, habilidades, munición, recargas reales, trampas y aturdimiento. El teclado numérico y el reemplazo utilizan modales uGUI.
- Resultados según el rol del jugador observado y el resultado real. «Ver otro jugador» permite revisar la otra perspectiva local. Continuar y Nueva serie solicitan las transiciones existentes, sin registrar victorias desde la UI.

## Recursos gráficos

Originales intactos en Assets/Images/Letras: Dia1.jpg, Dia2.jpg, Dia3.jpg, FallasteMonstruo.jpg, SupervivienteMuerto.jpg, MoristeSuperviviente.jpg y EscapasteSuperviviente.jpg.

Copias PNG RGBA en Assets/Images/Processed/Round con los mismos nombres base. Se utilizó la herramienta integrada imagegen para retirar el damero y recortar. Prompt común: extraer el texto existente, retirar el patrón incluso en los huecos, conservar palabras, colores, bordes y sangre, no añadir fondo y entregar PNG alfa con margen seguro. La copia de escape se repitió para evitar halos de color, pidiendo únicamente las dos líneas de letras sin glows adicionales. Las copias no sustituyen los JPG y requieren aprobación artística humana de los bordes y detalles extraídos.

Las siete copias se verifican por píxeles transparentes y casi opacos y por importación Sprite/alpha. Día 1 alcanza alfa 254, no 255; esto es transparencia válida. Se conservó ese canal sin normalizarlo para satisfacer una prueba.

Se reutilizan Cinzel, EB Garamond, PanelRelicario, PanelHabilidad, MarcoOjivalPartida, BotonVotivo, SelloTresHojas, SeparadorTraceria y los iconos existentes de objetos y habilidades. El tema está en Assets/Images/UI/RoundUITheme.asset.

## Archivos nuevos

- Assets/Scripts/Prototype/RoundDaySpawns.cs y .meta.
- Assets/Scripts/Presentation/MansionRoundUI.cs y .meta.
- Assets/Scripts/Presentation/RoundUITheme.cs y .meta.
- Assets/Editor/MansionRoundSetup.cs y .meta.
- Assets/Editor/MansionRoundChecks.cs y .meta.
- Assets/Images/UI/RoundUITheme.asset y .meta.
- Assets/Images/Processed/Round/: siete PNG, sus .meta y metadatos de carpeta.
- Este informe y capturas Round-* de Docs/UI/Previews.

## Archivos existentes modificados

- Assets/Scripts/Core/Exploration/MansionPuzzleState.cs.
- Assets/Scripts/Prototype/MansionPuzzleWorld.cs, LocalCombatState.cs, LocalCombat.cs y LocalSeriesSession.cs.
- Assets/Scripts/Prototype/MonsterAbilities.cs: únicamente fracciones de recarga de lectura para UI.
- Assets/Scripts/Presentation/MansionPuzzleHUD.cs, SurvivorAbilityHUD.cs, MonsterHUD.cs y SeriesHUD.cs: respaldo IMGUI preservado, ocultado cuando la nueva UI lo sustituye. Los comandos de depuración no se ejecutan desde los modales.
- Assets/Scripts/Prototype/SurvivorRestraint.cs: su indicación se presenta en el HUD nuevo cuando este está activo; se conserva el respaldo anterior.
- Assets/Editor/MansionEscapeChecks.cs: pruebas adaptadas al consumo de llaves y a instalar el fusible antes de añadir la nota a una bolsa llena.
- Assets/Scenes/MansionEscapeScene.unity: componente de UI y grupo de anclas. Comparación con Git: 3.648 Transforms originales sin cambio de posición, rotación o escala; once Transforms nuevos (grupo y diez anclas). No se movieron muebles ni mecanismos.
- Docs/TECHNICAL_DESIGN.md y Docs/ROADMAP.md: documentación de lo implementado y separación de revisión humana pendiente.

SeriesState, LocalStartFlow, los cuatro menús aprobados, sus escenas, FBX, rigs, controladores Animator, prefabs de personajes, movimiento, cámara, paquetes y Build Settings no se modifican en este bloque.

## Herramientas y pruebas

- Tools > Local Match > 6 Configure Mansion Round UI and Daily Anchors: configuración aditiva, sin reconstruir la casa. Requiere escenas guardadas y salir de Play Mode. En una escena ya configurada no sustituye las anclas existentes.
- Tools > Local Match > 7 Run Mansion Days Inventory and UI Checks: pruebas nuevas de reglas, física, modales, días, persistencia y resultados.
- Tools > Mansion Escape > 2 Run Puzzle And Round Checks: regresión de acertijos y salidas.
- Tools > Local Match > 5 Run Connected UI Flow Checks: regresión de las escenas de inicio y la serie.

La suite nueva reposiciona actores mediante API para alcanzar mecanismos; no representa un recorrido humano de navegación. Las capturas comparables congelan el tiempo y muestrean el plazo de ceremonia a mitad del fundido como fixture visual. Las pruebas de plazo se realizan por separado contra LocalCombatState; ese ajuste de fixture no existe en el juego.

Las capturas Round-{pantalla}-{resolución}.png usan 1280x720, 1920x1080, 2560x1440 y 3440x1440. Pantallas: Day1, Day2, Day3, SurvivorHUD, MonsterHUD, Replace, Keypad, SurvivorVictory, MonsterDefeat, MonsterVictory y SurvivorDefeat. Se comprueba el escalador y el desbordamiento de los textos activos. La cámara de captura sitúa la UI junto al near clip para representar su composición Overlay sin que la geometría tape los títulos.

## Prueba manual pendiente

1. Abrir MainMenuScene y completar el flujo local aprobado. Revisar Día 1 y el encuadre de la aparición superior.
2. Controlar al superviviente correspondiente. Esc libera el cursor para Alternar jugador; WASD, Shift, C, E, clic, rueda y Q se conservan.
3. Recoger tres objetos; intentar un cuarto, elegir espacio y confirmar. Revisar el objeto soltado a los pies, recuperarlo y repetir donde no exista suelo plano seguro.
4. Recibir dos golpes válidos para cada captura. Revisar Día 2 y Día 3, ubicación de ambos personajes y conservación del inventario y objetos soltados. La herida mantiene la velocidad del prototipo.
5. Resolver las dos cajas, retirar tablas, instalar fusible, leer nota y probar cada salida en rondas separadas. Introducir un código no debe aceptar el de la otra ruta.
6. Probar Parry, Evasión y Pistola con sus personajes; portal y trampa como monstruo. Revisar munición, barras, mensajes y liberación manteniendo clic cinco segundos.
7. Revisar los cuatro resultados, ambas perspectivas locales, Continuar, intercambio de roles, decisiva y Nueva serie.

Pendiente: aprobación artística y de tiempos, recorrido humano completo, legibilidad con el monitor real, comodidad de cámara en todas las anclas y navegación real de teclado/ratón. No hay Photon ni validación de red.

## Resultados ejecutados en Unity 6000.5.6f1

- MansionRoundChecks: 206 PASS, 0 FAIL. Incluye plazos, tres espacios, intercambio/recuperación/rechazo seguro, persistencia diaria, las dos rutas, cuatro mensajes y 44 capturas con controles de texto/escalado.
- MansionEscapeChecks: 184 PASS, 0 FAIL. Incluye soporte, espacio y conectividad de los 52 puntos existentes, 11 mecanismos, ambos desbloqueos y reinicio. La distribución inválida de prueba emite deliberadamente un diagnóstico; no es una validación desactivada.
- LocalStartFlowChecks: 96 PASS, 0 FAIL. Flujo real de escenas, tres perfiles, confirmaciones, intercambio, decisiva y nueva serie.
- LocalSeriesChecks: 80 PASS, 0 FAIL. Reglas y adaptadores locales de serie.
- SurvivorAbilityChecks: 30 PASS, 0 FAIL. Regresión de habilidades y estados incompatibles.

Las capturas del flujo Flow-* se actualizaron al ejecutar su regresión. Ninguna captura equivale a una partida humana completa. No se generó un build Windows. Durante las capturas grandes apareció una advertencia D3D12 de tamaño de búfer de carga; no se cambió la configuración gráfica para ocultarla.
- MonsterChecks: 67 PASS, 0 FAIL, repetidas en esta entrega: movimiento, animaciones, ataques, aturdimientos, portales, trampas y compatibilidad con los tres supervivientes.

Estado final: las seis suites suman 663 comprobaciones PASS y cero FAIL. Código compilado y ejecutado por el Editor; no equivale a generar un ejecutable Windows. Git comenzó limpio y termina con los cambios de esta entrega sin commit.

Compilación final después de retirar el ejecutor temporal: Unity informó «Tundra build success», regeneró Assembly-CSharp-Editor.dll y recargó ensamblados. El ejecutor y su .meta se eliminaron; las herramientas permanentes siguen disponibles en Tools. git diff --check no detecta errores de espacios (solo avisos de normalización LF/CRLF de Git).
