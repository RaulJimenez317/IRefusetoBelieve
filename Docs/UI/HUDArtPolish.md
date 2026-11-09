# Pulido artístico del HUD y destinos del portal — 08/11/2026

## Alcance

Se conserva el HUD funcional y el trabajo anterior. No se rediseñan los menús aprobados ni se modifican escenas, prefabs, acertijos, combate, movimiento, capturas o reglas de la serie.

MansionRoundUI utiliza los paneles, sellos, separadores, iconos y tipografías aprobados. Paleta del HUD: hierro/carbón ligeramente frío, borgoña, oro envejecido moderado y marfil. El verde espectral se reserva para el portal y tareas resueltas; no sustituye la paleta del resto del juego.

- Los objetivos tienen una placa ceremonial propia, encabezado por rol y estados diferenciados por símbolo además de color.
- El marcador tiene nombres separados, valores de victorias reales y número de ronda desde SeriesState. No calcula ni suma puntos por su cuenta.
- El día se integra en una pequeña placa central. Inventario en la esquina inferior derecha; habilidades circulares a la izquierda.
- El portal tiene una tarjeta pequeña sobre las habilidades: Piso I, Piso II, Jardín y Sótano, con teclas 1–4 y cuatro siluetas originales vectoriales. El seleccionado se distingue por fondo, línea y color. No hay minimapa ni revelación del rival.
- Mientras el portal se abre, se muestra la llegada realmente comprometida; cambiar 1–4 durante la apertura no cambia ese indicador. Al terminar, vuelve a señalar la selección actual.

## Archivos de este bloque

- Assets/Scripts/Presentation/MansionRoundUI.cs: composición y lectura del HUD.
- Assets/Scripts/Presentation/PortalZoneGlyph.cs y .meta: geometría vectorial original de las cuatro zonas; sin texturas externas ni dependencias.
- Assets/Scripts/Prototype/MonsterAbilities.cs: únicamente propiedades de lectura IsPortalCasting y PendingPortalZone. No se cambian los destinos, validadores ni tiempos de la habilidad.
- Assets/Editor/MansionRoundChecks.cs: cobertura de selección, destino comprometido, marcador y capturas de portal.
- Docs/UI/Previews: capturas de la suite. HUDArtBefore-Survivor.png y HUDArtBefore-Monster.png conservan el estado visual previo de este bloque a 1920×1080.

Las pruebas del bloque anterior siguen siendo evidencia de aquella versión; los resultados repetidos de este bloque se registrarán debajo. No se considera una partida humana completa a la automatización por API, entrada virtual o RenderTexture.

## Validación realizada

- MansionRoundChecks: **291 PASS, 0 FAIL**, en Play Mode. Incluye selección numérica de las cuatro zonas mediante Input System, destino realmente fijado durante el lanzamiento, retorno a la selección y recarga real, geometría de las cuatro siluetas y marcador tomado de SeriesState; también conserva inventario, días, acertijos y resultados de la suite.
- MonsterChecks: **67 PASS, 0 FAIL**, repetida en este bloque. Movimiento, animaciones, ataques, aturdimientos, portales y trampas.
- **52 capturas finales** en cuatro resoluciones: 1280×720, 1920×1080, 2560×1440 y 3440×1440. Se comprueba desbordamiento de texto, límites de pantalla y escalador. La cámara del render usa el fixture de tiempo congelado documentado en RoundInterfaces.md; no es una partida humana.
- Capturas finales: Docs/UI/Previews/HUDArtFinal-{pantalla}-{resolución}.png. Incluyen SurvivorHUD, MonsterHUD, PortalCast y PortalDestination. Revisadas visualmente las vistas de ambos roles y el portal a 1920×1080.
- HUDArt-* son iteraciones intermedias y no representan el resultado final. HUDArtBefore-* conserva la comparación anterior.
- Si una captura final ya existe, las siguientes ejecuciones añaden un sufijo UTC para no sobrescribir archivos que un visor mantenga abiertos. Los PNG existentes permanecen intactos.

Durante el proceso se corrigieron la altura del texto del marcador, el solapamiento de encabezados con ornamentos, símbolos no incluidos en la fuente y la falta de CanvasRenderer explícito de las nuevas siluetas. La comprobación de geometría utiliza CanvasRenderer.GetMesh() de la versión instalada. Una ejecución de captura se interrumpió por un archivo de vista previa bloqueado y se repitió con nombres independientes. Los informes anteriores de fallo se conservaron en Logs/MansionRoundChecks-score-height.txt y MansionRoundChecks-preview-file-lock.txt; no se cuentan como pruebas superadas.

## Revisión manual pendiente

Abrir el flujo local o MansionEscapeScene; comparar la lectura de objetivos, nombres y puntos; alternar al monstruo y usar 1–4 para elegir y Q para abrir un portal. Durante la apertura, probar otra tecla de destino y revisar que el indicador continúe mostrando la llegada ya comprometida hasta terminar. Juzgar en el monitor real el tamaño de paneles y contraste sobre habitaciones claras/oscuras. No se hizo una partida humana completa ni se generó un build Windows o una prueba de red.

Compilación final del Editor verificada: Tundra build success después de retirar el ejecutor temporal y añadir nombres de captura no destructivos. git diff --check sin errores. Se conservaron todos los cambios previos y recursos originales; no hubo commits ni instalaciones.
