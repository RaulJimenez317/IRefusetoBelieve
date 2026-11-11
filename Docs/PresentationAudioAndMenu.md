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

GameAudioLibrary mantiene un mapa explícito de los 30 archivos existentes. GameAudio usa hasta 16 voces reutilizables, música de menú/ceremonia y señales de día/resultado. No hay música continua durante Playing. Los ambientes se reproducen como fragmentos ocasionales (40–75 s entre intentos; hasta 6 s); la vocalización del monstruo usa 35–65 s y su posición real. Los intervalos son presentación configurable, no reglas de combate.

CharacterAudio usa desplazamiento horizontal real, velocidad y suelo. Caminar y correr usan el mismo archivo: 16 segmentos de pasos del superviviente y 10 del monstruo, detectados del PCM original. La carrera aumenta cadencia y volumen (2,8×); los radios iniciales son 12 m andando y 20 m corriendo. Sin pasos detenido, en el aire o atrapado.

Los efectos del mundo son mono 3D, con posición del emisor, caída por distancia y atenuación/filtrado tras geometría. El oyente sigue la cabeza del personaje observado y gira con la cámara, evitando escuchar desde detrás de una pared por el desplazamiento de tercera persona. Se mantiene un solo AudioListener activo. No se instala HRTF ni se afirma validación con dos clientes.

Los MP3 originales no cambian. Se ajustan sus importadores: mono para emisores espaciales, estéreo para presentación, Vorbis y streaming de recursos largos, sin normalización automática. Ganancia y mezcla en Assets/Resources/GameAudio.asset. Curación conserva una única fuente 3D interrumpible.

## Mapa de recursos

MenuMusic -> Assets/Music/MenuMusic.mp3 spatial=False gain=0,7083361 volume=0,18 slices=0
RoleMusic -> Assets/Music/MusicaDuranteSorteoCambioDeRol.mp3 spatial=False gain=0,4129104 volume=0,18 slices=0
RoleBell -> Assets/Music/CampanaCuandoSeTerminaElSorteoOCambioRol.mp3 spatial=False gain=0,7500229 volume=0,45 slices=0
Day -> Assets/Music/CambioDia.mp3 spatial=False gain=0,999614 volume=0,45 slices=0
Finish -> Assets/Music/FinDePartida.mp3 spatial=False gain=0,4608025 volume=0,45 slices=0
UI -> Assets/Music/SelectbuttonUI.mp3 spatial=False gain=1,571657 volume=0,24 slices=0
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
Portal -> Assets/Music/MonstruoTelepor.mp3 spatial=True gain=2,102669 volume=0,45 slices=0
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
Ambient1 -> Assets/Music/SonidoOcasionalPartida.mp3 spatial=True gain=1,278201 volume=0,12 slices=0
Ambient2 -> Assets/Music/SonidoOcasionalPartida2.mp3 spatial=True gain=0,4988216 volume=0,12 slices=0
MonsterOccasional -> Assets/Music/MonstruoSonidoOcasional.mp3 spatial=True gain=1,227514 volume=0,16 slices=0
## Verificación

En curso. Los resultados finales se registran en Logs/PresentationUpgrade/Checks.txt y las suites de regresión relacionadas. No equivale a escucha humana con auriculares ni a una partida multijugador online.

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
