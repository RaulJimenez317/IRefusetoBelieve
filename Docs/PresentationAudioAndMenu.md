# Menú en partida, icono médico y audio — 10/11/2026

## Alcance

Se conservan las escenas, modelos y reglas existentes. Los cambios se conectan con eventos confirmados de combate, acertijos y serie; el audio no calcula impactos, heridas ni resultados.

## Controles

- Escape: abrir/cerrar el menú de la ronda. Continuar, Opciones y Salir con confirmación.
- F1: liberar/recapturar cursor para las pruebas locales.
- F2/F3: observar al jugador 1/2. Los atajos de pruebas no operan detrás del menú.
- El menú bloquea únicamente la entrada local. No modifica Time.timeScale: el mundo, las capturas y los temporizadores continúan. El personaje permanece vulnerable.
- Opciones comparte volumen y sensibilidad guardados con MainMenu. Salir abandona la sesión local sin registrar una victoria artificial.

## Ataque

MonsterAttack conserva contacto, bloqueo de movimiento y recuperación existentes. Una nueva solicitud se rechaza mientras haya contacto pendiente, presentación activa, recuperación o un estado Attack aún sin terminar. Se consulta el normalizedTime real del Animator; el tiempo nominal del clip ya no permite reiniciar una animación más lenta. La ruta de depuración también pasa por MonsterAttack.

## Recursos de interfaz

El icono médico utiliza la placa, marfil, hierro y oro de los iconos aprobados. SVG editable y PNG en Assets/Images/UI/Icons/IconoCuracion.
Continuar se deriva de Assets/Images/Continuar.jpg, conservado. Las dos copias RGBA de 880×540 comparten alineación. Opciones y Salir reutilizan sus sprites originales. No se cambian escenas guardadas.

Se probaron dos recortes asistidos por imagegen; introducían moteado y no se usan. El borrador conservado en Docs/PresentationUpgrade/Rejected es únicamente referencia. La exportación final usa el procesamiento local explícitamente autorizado: máscaras de letras y sangre, eliminación de componentes JPEG aislados y sombra suave, implementado en PresentationUpgradeSetup. No requiere dependencias.

## Audio nativo

GameAudioLibrary mantiene un mapa explícito de los 30 archivos existentes. GameAudio usa hasta 16 voces reutilizables, música de menú/ceremonia y señales de día/resultado. No hay música continua durante Playing. Los ambientes se reproducen como fragmentos ocasionales (35–55 s tras un evento; primer intento a los 18–28 s; hasta 6 s); la vocalización del monstruo usa 35–65 s y su posición real. Los intervalos son presentación configurable, no reglas de combate.

CharacterAudio usa desplazamiento horizontal real, velocidad y suelo. Caminar y correr usan el mismo archivo: 16 segmentos de pasos del superviviente y 10 del monstruo, detectados del PCM original. La carrera aumenta cadencia y volumen (2,8×); los radios iniciales son 12 m andando y 20 m corriendo. Sin pasos detenido, en el aire o atrapado.

Los efectos del mundo son mono 3D, con posición del emisor, caída por distancia y atenuación/filtrado tras geometría. El oyente sigue la cabeza del personaje observado y gira con la cámara, evitando escuchar desde detrás de una pared por el desplazamiento de tercera persona. Se mantiene un solo AudioListener activo. No se instala HRTF ni se afirma validación con dos clientes.

Los MP3 originales no cambian. Se ajustan sus importadores: mono para emisores espaciales, estéreo para presentación, Vorbis y streaming de recursos largos, sin normalización automática. Ganancia y mezcla en Assets/Resources/GameAudio.asset. Curación conserva una única fuente 3D interrumpible.

## Mapa de recursos

MenuMusic -> Assets/Music/MenuMusic.mp3 spatial=False gain=0,7083361 volume=0,18 slices=0
RoleMusic -> Assets/Music/MusicaDuranteSorteoCambioDeRol.mp3 spatial=False gain=0,4129104 volume=0,28 slices=0
RoleBell -> Assets/Music/CampanaCuandoSeTerminaElSorteoOCambioRol.mp3 spatial=False gain=0,7500229 volume=0,45 slices=0
Day -> Assets/Music/CambioDia.mp3 spatial=False gain=0,999614 volume=0,45 slices=0
Finish -> Assets/Music/FinDePartida.mp3 spatial=False gain=0,4608025 volume=0,45 slices=0
UI -> Assets/Music/SelectbuttonUI.mp3 spatial=False gain=1,571657 volume=0,12 slices=0
SurvivorSteps -> Assets/Music/PasosSurvivor.mp3 spatial=True gain=2,171792 volume=0,11 slices=16
MonsterSteps -> Assets/Music/PasosMonster.mp3 spatial=True gain=0,6382203 volume=0,11 slices=10
MonsterAttack -> Assets/Music/MonsterAttack.mp3 spatial=True gain=0,9158189 volume=0,45 slices=0
MacheteHit -> Assets/Music/MonsterHitSurvivor.mp3 spatial=True gain=0,6728711 volume=0,45 slices=0
DuelistHurt -> Assets/Music/DuelistRecibeDaño.mp3 spatial=True gain=0,2857414 volume=0,45 slices=0
YoungHurt -> Assets/Music/JovenRecibeDaño.mp3 spatial=True gain=1,117792 volume=0,45 slices=0
PoliceHurt -> Assets/Music/PoliciaRecibeDaño.mp3 spatial=True gain=0,5269695 volume=0,45 slices=0
Stunned -> Assets/Music/MonstruoAturdido.mp3 spatial=True gain=0,3968025 volume=0,45 slices=0
Parry -> Assets/Music/Parry.mp3 spatial=True gain=0,7784945 volume=0,45 slices=0
Pistol -> Assets/Music/DisparoPistola.mp3 spatial=True gain=0,2743202 volume=0,5 slices=0
Portal -> Assets/Music/MonstruoTelepor.mp3 spatial=True gain=2,102669 volume=0,48 slices=0
TrapPlace -> Assets/Music/Colocar_DesarmarTrampa.mp3 spatial=True gain=0,9086741 volume=0,45 slices=0
TrapCatch -> Assets/Music/CaerEnTrampa.mp3 spatial=True gain=0,4074382 volume=0,45 slices=0
SafeDoor -> Assets/Music/AbrirCajaFuerte_PuertaFinal.mp3 spatial=True gain=1,318101 volume=0,45 slices=0
Door -> Assets/Music/PuertaAbierta.mp3 spatial=True gain=0,2506083 volume=0,45 slices=0
DoorLocked -> Assets/Music/IntentoAbrirPuertaSinDesbloquearla.mp3 spatial=True gain=0,6715112 volume=0,45 slices=0
Boards -> Assets/Music/RomperTablaMadera.mp3 spatial=True gain=0,3830164 volume=0,45 slices=0
Keypad -> Assets/Music/Keypadbutton.mp3 spatial=True gain=2,5 volume=0,45 slices=0
CodeAccepted -> Assets/Music/CodigoCorrecto.mp3 spatial=True gain=0,5654086 volume=0,45 slices=0
CodeDenied -> Assets/Music/CodigoIncorrecto.mp3 spatial=True gain=2,5 volume=0,45 slices=0
Healing -> Assets/Music/Curacion.mp3 spatial=True gain=1,443729 volume=0,35 slices=0
Ambient1 -> Assets/Music/SonidoOcasionalPartida.mp3 spatial=True gain=1,278201 volume=0,2 slices=0
Ambient2 -> Assets/Music/SonidoOcasionalPartida2.mp3 spatial=True gain=0,4988216 volume=0,2 slices=0
MonsterOccasional -> Assets/Music/MonstruoSonidoOcasional.mp3 spatial=True gain=1,227514 volume=0,16 slices=0
## Verificación

Las últimas cinco suites terminaron sin fallos. Los resultados finales se registran en Logs/PresentationUpgrade/Checks.txt y las suites de regresión relacionadas. No equivale a escucha humana con auriculares ni a una partida multijugador online.

## Archivos de este bloque

Nuevos (más sus .meta):

- `Assets/Editor/GameAudioSetup.cs`
- `Assets/Editor/PresentationUpgradeSetup.cs`
- `Assets/Editor/PresentationUpgradeChecks.cs`
- `Assets/Scripts/Presentation/InGameMenu.cs`
- `Assets/Scripts/Presentation/PauseMenuTheme.cs`
- `Assets/Scripts/Presentation/LocalOptionsControls.cs`
- `Assets/Scripts/Presentation/Audio/CharacterAudio.cs`
- `Assets/Scripts/Presentation/Audio/GameAudio.cs`
- `Assets/Scripts/Presentation/Audio/GameAudioLibrary.cs`
- `Assets/Scripts/Presentation/Audio/SpatialGameSound.cs`
- `Assets/Scripts/Presentation/Audio/UIAudioFeedback.cs`
- `Assets/Resources/GameAudio.asset`
- `Assets/Resources/PauseMenu.asset`
- `Assets/Images/UI/Pause/Continuar_Normal.png` y `Continuar_Hover.png`
- `Assets/Images/UI/Icons/IconoCuracion.svg` y `.png`

Archivos existentes modificados en este bloque (pueden contener también cambios anteriores):

- `Assets/Scripts/Prototype/MonsterAttack.cs`
- `Assets/Scripts/Prototype/LocalMonsterInput.cs`
- `Assets/Scripts/Prototype/SurvivorInput.cs`
- `Assets/Scripts/Prototype/MonsterInput.cs`
- `Assets/Scripts/Prototype/LocalMonsterStatus.cs`
- `Assets/Scripts/Prototype/SurvivorAbilities.cs`
- `Assets/Scripts/Prototype/MonsterMotor.cs`
- `Assets/Scripts/Prototype/MonsterAbilities.cs`
- `Assets/Scripts/Prototype/BearTrap.cs`
- `Assets/Scripts/Prototype/SurvivorRestraint.cs`
- `Assets/Scripts/Prototype/MansionPuzzleWorld.cs`
- `Assets/Scripts/Prototype/LocalExploration.cs`
- `Assets/Scripts/Prototype/LocalSeriesSession.cs`
- `Assets/Scripts/Presentation/MansionRoundUI.cs`
- `Assets/Scripts/Presentation/SeriesHUD.cs`
- `Assets/Scripts/Presentation/MainMenu.cs`
- `Assets/Scripts/Presentation/MansionKeypadAudio.cs`
- `Assets/Scripts/Presentation/RoleAssignmentView.cs`
- `Assets/Editor/MansionEscapeChecks.cs`
- `Assets/Editor/HealingPickupSetup.cs`
- `Assets/Resources/HealingPickup.asset`
- Los 30 importadores `.mp3.meta` de `Assets/Music`, enumerados en el mapa.
- `Docs/TECHNICAL_DESIGN.md`, `Docs/ROADMAP.md` y este informe.

Se preservan las correcciones faciales y el consumible médico del bloque anterior. Git ya contenía cambios; no se revierten ni se incluyen en una afirmación de árbol limpio.

## Ajustes tras escucha del usuario — 10/11/2026

- UIAudioFeedback actúa solo en MainMenuScene y RoleAssignmentScene, únicamente en onClick. Hover y selección de teclado no reproducen sonido. Volumen de UI de 0,24 a 0,12, sin tocar el volumen global. Los sonidos físicos del teclado numérico y mecanismos se conservan.
- Se midió el PCM local de los originales sin modificar los MP3 ni sus importadores. La música de roles tiene una entrada casi inaudible de aproximadamente dos segundos, frente a 2,7 s del sorteo. Ahora empieza en el segundo 3, con volumen 0,28 y el mismo archivo; la campana sigue correspondiendo al final real.
- El portal tiene alrededor de un segundo inicial de nivel muy bajo. Su reproducción empieza en 1 s y dura como máximo 3,2 s. Se emite al aceptar la apertura y en la posición física de llegada, con el mismo audio 3D; no cambia el tiempo de lanzamiento ni la recarga.
- Ambos ambientes de partida alternan, con extractos de seis segundos medidos por RMS. Se evita elegir por azar partes silenciosas. Los emisores se buscan a 2–9 m, sin paredes en la línea directa; si no hay un marcador cercano apropiado se utiliza una ubicación cosmética despejada de la misma zona a 2,5–4 m del oyente. Esto no crea spawns de gameplay ni modifica MansionWalkability. Si no hay espacio despejado, se reintenta en 3–6 s. La ronda no tiene música continua.
- SwingCommitted se notifica una vez al alcanzar la fase frontal real del ataque (0,28 normalizado, igual al bloqueo existente de movimiento). CharacterAudio reproduce allí el movimiento del machete; SwingStarted sigue identificando la solicitud. Contacto, daño y sonido del impacto válido no cambian.
- El marco y el texto del objeto seleccionado usan Danger (rojo) en lugar de Gold.
- PistolShotVisual escucha Shot y utiliza LastShotEnd, ya resuelto por el combate. Reutiliza dos LineRenderer sin colliders: estela corta y destello, entre 0,035–0,18 s y hasta 0,04 s, respectivamente. No resuelve otra bala, impacto, herida o aturdimiento. Si la pistola sobresale de una pared se omite el efecto para no dibujar a través de ella.

La auditoría de envolventes está en Logs/PresentationUpgrade/PlaybackEnvelopes.txt. Tools/Presentation Upgrade/3 inspecciona; /6 aplica exclusivamente esta mezcla medida mediante APIs de Unity Editor. No es necesario ejecutar el constructor inicial /2, que protege la biblioteca existente.

El test antiguo de teclado comprobaba un AudioSource local que ya es únicamente fallback. Se ajusta para observar la voz posicional real compartida, sin alterar la respuesta del mecanismo.

Archivos nuevos de esta revisión: Assets/Scripts/Presentation/PistolShotVisual.cs y su meta. Archivos ajustados: GameAudioSetup, PresentationUpgradeChecks, MansionEscapeChecks, GameAudio.asset, GameAudio, GameAudioLibrary, UIAudioFeedback, CharacterAudio, MansionRoundUI, MonsterAbilities, MonsterAttack, SurvivorAbilities y documentación. La escena MansionEscapeScene ya contenía cambios manuales y se preserva.

La prueba integrada de esta revisión pasó 366 comprobaciones, incluidas escenas reales de menú y ceremonia, paneo estéreo de salida nativa, ambos ambientes, portal en salida/llegada, ataque animado lento y spam, color del inventario, estela/limpieza y dos rutas de escape. No equivale a escucha humana con auriculares ni a una prueba de red. Las regresiones complementarias terminaron sin fallos; detalle a continuación.

### Resultado final de esta revisión

| Suite ejecutada en Unity | Comprobaciones PASS | Informe |
| --- | ---: | --- |
| Integración de presentación, audio, menú y disparo | 366 | Logs/PresentationUpgrade/Checks.txt |
| Monstruo, movimiento, ataque, portales y trampas | 80 | Logs/MonsterChecks.txt |
| Habilidades de supervivientes y controles | 47 | Logs/SurvivorAbilityChecks.txt |
| Acertijos, dos salidas independientes y serie | 184 | Logs/MansionEscapeChecks.txt |
| Curación, inventario, persistencia, aparición y trampas | 321 | Logs/Healing/Checks.txt |

998 comprobaciones en total, incluidas repeticiones de spam del ataque; no son 998 partidas manuales. Cero FAIL/EXCEPTION en estos cinco informes finales. Las pruebas de presentación y curación registraron cero errores de ejecución. Compilación de scripts comprobada en Unity 6000.5.6f1; no se generó un ejecutable Windows.

Durante las primeras ejecuciones se corrigieron expectativas de pruebas: navegación Tab tras usar WASD (W también navega la UI), voz del teclado ahora reproducida por el canal compartido y MP3 en lugar del WAV de fallback. Una ejecución de curación devolvió cero accesos al reconstruir el grafo desde una llegada aleatoria; la repetición con diagnóstico obtuvo 52/52 y 11/11. La auditoría se alinea ahora con la referencia canónica utilizada por RoundDaySpawns.ValidPoints y comprueba además la llegada física aleatoria real. No se modifica MansionWalkability, RoundDaySpawns, muebles ni posiciones. Este ajuste afecta únicamente a Assets/Editor/HealingChecks.cs y añade una comprobación (321 en lugar de 320).

Los hashes de los MP3 y del MansionEscapeScene guardado coinciden con el estado registrado antes de las pruebas. La escena y el fallback de TMP ya figuraban modificados al comenzar; no se revierten esos cambios ajenos. Sin commits, cambios de rama, paquetes ni modificaciones de reglas.

Pendiente humano: escuchar ambos ambientes en una ronda suficientemente larga (primer intento alrededor de 18–28 s, siguientes 35–55 s), ajustar gusto de volumen con auriculares, evaluar sonido de fase frontal/portal y revisar la estela breve en cámara al hombro. Las comprobaciones automáticas de paneo nativo no sustituyen una evaluación competitiva con dos jugadores/clientes.


## Continuidad de música y portal único — 10/11/2026

Petición posterior del usuario: la música de RoleMusic continúa después de la campana, durante MonsterBriefingScene y SurvivorSelectionScene, lectura, botones de listo y espera local. No se reinicia entre estas escenas; GameAudio.SceneLoaded conserva la fuente mientras sea preparación y StartRoleCeremony evita reinicios duplicados. Al entrar en la mansión se detiene; cancelar al menú cambia a MenuMusic. No se modifica LocalStartFlow ni la asignación de roles.

El portal reproduce una vez su sonido al aceptar la apertura, conservando su ubicación y extracto medido. Se retira únicamente la segunda reproducción de llegada, sin cambiar validación de destino, lanzamiento o recarga.

Las pruebas de presentación se adaptan a estas reglas. El clic virtual del test de menú se posiciona explícitamente fuera de sus botones antes de comprobar el bloqueo de gameplay, para que una liberación de ratón no pulse Continuar por accidente.

Archivos de esta petición: GameAudio.cs, MonsterAbilities.cs, SurvivorFaceLit.shader, PresentationUpgradeChecks.cs; nuevo DuelistEyeReview.cs/meta y actualización de documentación. Las modificaciones anteriores y las escenas del usuario se conservan.

Resultado de la última petición: 391 PASS en la suite de presentación, sin FAIL/EXCEPTION ni errores de ejecución. Incluye las escenas reales de lectura y las dos confirmaciones, avance del mismo AudioSource sin reinicio, corte al entrar en MansionEscapeScene y portal válido con una sola reproducción. Además: 44 PASS de integración facial y siete de comparación de Duelista. Se inspeccionaron las tres vistas nativas; los hashes protegidos de escenas, mallas, atlas y materiales no cambiaron. No se generó una build Windows ni se realizó una partida humana completa.
