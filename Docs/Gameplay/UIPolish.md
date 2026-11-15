# Ajustes de sala y resultados — 14/11/2026

## Cambios de presentación

- `OnlineLobbyView`: formulario y espera de sala con panel de 1020×560 unidades; la selección de mapa conserva 1020×700. Se elimina el espacio reservado para mapas en el formulario inicial. Crear sigue abriendo las tarjetas antes de conectar.
- Los TMP_InputField se construyen inactivos y se habilitan después de asignar su componente de texto. TMP crea el objeto Caret en OnEnable; antes se habilitaban sin esa referencia. Cursor marfil de 2 px, selección burdeos y entrada de una línea.
- `MansionRoundUI`: CONTINUAR / NUEVA SERIE centrado. Entrenamiento conserva Ver otro jugador, debajo del botón principal. Se conserva cada imagen de victoria/derrota y sus callbacks.
- Al existir SeriesState.Winner se muestra GANADOR DE LA SERIE con el nombre de esa identidad, tanto en el resultado concluyente como en el final de serie. El nombre procede del snapshot online o de LocalStartFlow; la prueba aislada usa Jugador 1/2.
- No se cambian sorteos, intercambio de roles, victorias, votos ni condiciones de finalización. No hay cambios de escenas, prefabs, sprites ni mecánicas.

## Verificación ejecutada

- Formulario: 197 comprobaciones aprobadas. Incluyen clics repetidos en los tres campos, foco, malla real del caret, entrada de caracteres y layout/capturas de formulario y selector a 1280×720, 1920×1080, 2560×1440 y 3440×1440.
- Entrenamiento: 390 comprobaciones aprobadas del ciclo de días, inventario, acertijos y resultados. Las cuatro combinaciones de victoria/derrota comprueban texto sin desbordamiento y botones centrados a las cuatro resoluciones. El resultado concluyente comprueba el nombre del ganador.
- Prueba de presentación con SeriesState real: ganadores A/B, ambos roles iniciales, finales de dos y tres rondas, FinalResult y reinicio. Incluida en las 197 comprobaciones.
- Durante la validación se corrigió una caja de texto de resultado final demasiado baja. La prueba de recogida de objeto soltado también necesitó una aproximación lateral segura: sólo se modificó el posicionamiento del personaje de prueba, conservando la comprobación real de alcance.

## Evidencia

- `Logs/TwoMaps/LobbyLayouts.txt`.
- `Logs/MansionRoundChecks.txt`.
- `Logs/UIPolish/LobbyForm-*.png`, `MapChoice-*.png` y `Training-{SurvivorVictory,MonsterVictory}.png`.
- Capturas revisadas del formulario compacto y resultado final de entrenamiento. Son renders automatizados de los Canvas reales; no se presentan como partidas humanas.

## Pendiente

Revisión humana de escritura/navegación y resultados en dos PC físicos con los nombres elegidos por los jugadores. Las pruebas automatizadas no sustituyen esa revisión.

## Archivos de esta revisión

Producción: `Assets/Scripts/Networking/OnlineLobbyView.cs` y `Assets/Scripts/Presentation/MansionRoundUI.cs`.

Pruebas: `Assets/Editor/OnlineMapLobbyChecks.cs`, `Assets/Editor/MansionRoundChecks.cs`, `Assets/Scripts/Networking/OnlineFullGameProbe.cs` (sólo Development) y `Tools/Test-TwoMapOnline.ps1` (nuevo caso MansionTwoRound).

Documentación: este informe, `Docs/TECHNICAL_DESIGN.md` y `Docs/ROADMAP.md`. No se cambia el GDD.

## Evidencia online: serie decisiva

Build de Windows nueva: `Logs/OnlineBlock2/Build.txt`, Succeeded con 0 errores y 0 advertencias (14/11/2026 21:44).

`Tools/Test-TwoMapOnline.ps1 -Case CemeterySeries`: aprobada con dos ejecutables Photon independientes y 100 ms simulados; Host 399 PASS y Client 370 PASS incluyendo cierre (los TOTAL antes del cierre son 398/369). Incluye creación de sala desde la UI, preparación, ambos roles, acertijos, salidas independientes, tres rondas, anuncio con nombres reales del snapshot en ambos peers, doble confirmación, FinalResult, nueva serie y Runner único. Evidencia: `Logs/TwoMaps/CemeterySeries-20261114-214426/`.

## Evidencia online: dos victorias consecutivas

`Tools/Test-TwoMapOnline.ps1 -Case MansionTwoRound`: aprobada con dos ejecutables independientes y 100 ms simulados; Host 280 PASS y Client 268 PASS incluyendo cierre (TOTAL antes del cierre: 279/267). RoundResult concluyente y FinalResult muestran el nombre correcto en ambos peers; nueva serie elimina el anuncio anterior. Evidencia: `Logs/TwoMaps/MansionTwoRound-20261114-214700/`.

Ambas corridas finales online terminaron sin FAIL. No se realizaron pruebas humanas con dos ordenadores físicos. Las capturas gráficas revisadas corresponden al Editor; los dos ejecutables online se ejecutaron en modo headless.
