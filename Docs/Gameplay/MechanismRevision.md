# Correcciones de preparación, curación y mecanismos — 14/11/2026

## Cambios implementados

- El formulario online muestra Crear sala / Unirse. Crear sala abre una segunda vista con Mansión, Cementerio y Aleatorio. Todavía no existe Runner ni sala. Elegir una tarjeta crea la sala; cancelar o Escape vuelve al formulario y restaura el foco de teclado. El Client sigue uniéndose por código.
- MonsterMotor vuelve a sus bases originales: 4 m/s al caminar y 6 m/s al correr con los prefabs actuales. Se elimina el factor 0,9; no se multiplican sucesivamente valores ni se modifica la velocidad del superviviente.
- La curación exige estar quieto. Intención de movimiento o velocidad horizontal real superior a 0,15 m/s cancela el progreso sin consumir el objeto. Soltar el botón, recibir daño o entrar en estados incompatibles conserva el comportamiento anterior. La decisión online corresponde al Host, usando las entradas Fusion existentes.
- Opciones del menú principal y de Escape comparten el control Ventana / Pantalla completa. Pantalla completa es borderless (`FullScreenWindow`). Se guardan preferencias locales y el tamaño de ventana anterior. No se pausa la partida ni se replica este ajuste. El Editor guarda la preferencia, pero no cambia su propia ventana.

## Causa espacial de los errores

La puerta sur del cementerio tenía el pivote en Z=−35, pero su geometría visible y collider estaban alrededor de Z=−71,82 por la ampliación manual del modelo hijo. Los acertijos se habían colocado respecto al pivote, no respecto a la hoja real. Se conservaron las puertas y se alinearon sus tablas, candados, teclados, interacciones y umbrales con los bounds reales.

Los conjuntos del cementerio se agrupan como `Exit assembly 0/1 - move this whole group`. Para reubicar una salida en el futuro, mover el conjunto completo. La plantilla de ronda debe permanecer inactiva al guardar. Los soportes de objetos y la distribución de decoración no se reorganizan.

El generador tenía su punto de interacción al otro lado del aparato, varios metros separado de su panel. Se conserva el modelo y tamaño y se sitúa contra la superficie de piedra validada `Stone balustrade collision`: bounds del conjunto aproximadamente centro (30,47; 1,14; −1,16), socket (29,57; 1,23; −1,16), aproximación (28,32; 0; −1,16). La inserción utiliza ahora el frente real del panel. No se cambia el generador de la mansión.

## Prefab de teclado

Se instancia `Assets/Puzzles/Keypad/Prefabs/Keypad.prefab` en las cuatro salidas. Ya dispone de materiales URP. `KeypadStandard.prefab` utiliza Standard y no se convierte ni se modifica.

Las instancias conservan malla/materiales originales. Se desactivan sus componentes de lógica NavKeypad y sus colliders de botones: la introducción de código continúa mediante MansionPuzzleWorld y el HUD existentes, con autoridad del Host. PuzzleKeypadPresentation muestra energía/código aceptado consultando ese mismo estado. Cada salida mantiene su progreso individual; ambas comparten energía y la misma nota.

El frente original del prefab mira a −Z. Se comprobó mediante capturas y se corrigió su orientación, además de separarlo de las superficies visibles para evitar recortes por columnas. Los modelos se apoyan en postes pequeños. Las presentaciones primitivas anteriores se conservan inactivas; no se borran los prefabs ni se alteran modelos originales.

El token online pasa a `IRTB-MAPS-5`: usar la carpeta completa de la build nueva en ambos equipos para no mezclar escenas con mecanismos colocados de forma diferente.

## Verificación

- 233 controles Edit Mode en `Logs/MechanismRevision/Validation.txt`: los 52/26 puntos conservan soporte, volumen y conectividad; 11 mecanismos por mapa, alcance real, visibilidad de teclados/generador, prefab URP, scripts importados sin autoridad, colliders de puertas y proximidad física de tablas/candados a sus hojas.
- Capturas revisadas de ambas puertas del cementerio, generador y teclado de la mansión: `Logs/MechanismRevision/Views/`.
- 333 controles de curación/colocación en Play Mode, con los tres perfiles, movimiento y carrera manteniendo clic: `Logs/Healing/Checks.txt`. Una expectativa antigua de la prueba del Policía asumía que la habilidad podía usarse durante la recarga inicial; el fixture ahora espera al estado real de disponibilidad.
- 350 controles del ciclo completo local por cada mapa: `Logs/MansionRoundChecks.txt`, `Logs/TwoMaps/CemeteryLocalChecks.txt`.
- 70 controles de UI a cuatro render targets, incluida 3440×1440: `Logs/TwoMaps/LobbyLayouts.txt`. Incluyen ocultación inicial del selector, apertura sin Runner, cancelación sin sesión y foco de teclado restaurado.
- Build Windows: `Logs/OnlineBlock2/Build.txt`, cero errores y cero advertencias.
- Modo de pantalla comprobado en un ejecutable gráfico: `Logs/MechanismRevision/DisplayModes.txt`, cuatro controles aprobados, FullScreenWindow 1920×1080 y Windowed 1280×720; las preferencias previas del fixture se restauran.

Pruebas finales con dos ejecutables independientes, transporte Photon real y 100 ms simulados (conteos de líneas PASS, incluidos cierres):

| Caso / carpeta en Logs/TwoMaps | Host | Client | Fallos |
|---|---:|---:|---:|
| CemeterySeries-20261114-204756 | 389 | 360 | 0 |
| MansionSeries-20261114-205009 | 387 | 362 | 0 |
| RandomSeries-20261114-205219 | 389 | 360 | 0 |
| CemeteryParry-20261114-205430 | 107 | 88 | 0 |

Las tres suites de serie crean la sala mediante los botones reales: formulario → Crear sala (sin Runner) → tarjeta → conexión. Incluyen tres supervivientes, intercambio de roles, decisiva, ambas salidas, curación interrumpida al caminar/correr, final y nueva serie. La suite de combate comprueba además las velocidades restauradas, animaciones, ataque, defensa y habilidades del monstruo.

En una primera ejecución, el test enviaba movimiento inmediatamente después de observar la curación en el Host; el Client podía no recibir ese estado transitorio antes de cancelarse. Se añadió una barrera de fixture para que ambos observasen el inicio antes de mover; no se cambió el juego para ocultar ese resultado. Corridas fallidas y logs anteriores se conservan como diagnóstico.

Build final: `Logs/OnlineBlock2/Build.txt` del 14/11/2026 a las 20:47 (hora local), sin errores ni advertencias. `Logs/OnlineBlock2/Player/` contiene la carpeta que debe copiarse completa a los dos equipos. El código de producción no cambió tras ese empaquetado.

Las pruebas automatizadas usan entradas sintéticas y posicionamiento de fixtures; no equivalen a una partida humana ni a mediciones gráficas competitivas en dos ordenadores. Pendiente revisión humana de las nuevas ubicaciones, alcance cómodo, circulación junto al generador y ajuste de pantalla en cada monitor.

## Archivos

Nuevos: `Assets/Editor/MechanismRevisionSetup.cs`, `Assets/Scripts/Presentation/PuzzleKeypadPresentation.cs`, sus metadatos y este documento.

Modificados: `Assets/Scenes/MansionEscapeScene.unity`, `Assets/Scenes/CemeteryScene.unity`; `MonsterMotor.cs`, `MansionPuzzleWorld.cs`; `LocalGamePreferences.cs`, `LocalOptionsControls.cs`; `OnlineLobbyView.cs`, `OnlineSessionController.cs`, `OnlineFullGameProbe.cs`, `OnlineBlockTwoProbe.cs`, `OnlineMapLobbyProbe.cs`; herramientas `CemeteryGameSetup.cs`, `HealingChecks.cs`, `MansionRoundChecks.cs`, `OnlineMapLobbyChecks.cs`; ROADMAP y TECHNICAL_DESIGN.

Sin paquetes nuevos, cambios de rama ni commits. Se mantienen inventario, acertijos, condiciones de victoria, intercambio de roles, daño y tiempos de habilidades.
