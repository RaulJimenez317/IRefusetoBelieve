# Propuesta aislada: sangre proyectada

## Alcance y estado

Se preparó una demostración de un impacto real del monstruo sobre La Duelista, sin sustituir globalmente los efectos de la mansión, trampas o disparos. La aprobación artística del usuario sigue pendiente. No se modificaron reglas, tiempos, heridas, capturas, habilidades, escenas anteriores ni paquetes.

## Renderizado

El proyecto usa Unity 6000.5.6f1 y URP 17.5.0. PC_RPAsset/PC_Renderer utiliza deferred y no tenía DecalRendererFeature. La versión instalada ya incluye Decal Projector y el shader/material nativo de decals.

La demostración guarda copias independientes en Assets/Art/BloodImpactDemo/Rendering: BloodPreviewPipeline.asset y BloodPreviewRenderer.asset. Solo esta copia habilita DBuffer y conserva las características existentes del renderer. Durante Play, BloodImpactDemo cambia temporalmente QualitySettings.renderPipeline; al desactivarse restaura su valor anterior. GraphicsSettings, QualitySettings y PC_Renderer originales no se editan. La primera activación puede compilar shaders.

## Recursos creados

Assets/Art/BloodImpactDemo/Textures:

| PNG | Tamaño original | Aspecto |
| --- | --- | --- |
| BloodSlash.png | 1254 × 1254 | Salpicadura alargada, más húmeda y marcada |
| BloodBurst.png | 1536 × 1024 | Impacto disperso con ramificaciones y gotas |
| BloodBranches.png | 1254 × 1254 | Trazo fino y ramificado; variante inicial |

Los tres archivos contienen RGBA de ocho bits, transparencia real en las esquinas y bordes irregulares. Se conservaron las imágenes generadas sin retoque destructivo. Importación Default para material 3D, Alpha From Input/Alpha Is Transparency, Clamp, Bilinear, mipmaps, máximo 1024 y sin compresión. No son sprites de UI.

Tres materiales ProjectedBlood*.mat copian el material Decal nativo existente, asignan Base_Map y desactivan la mezcla de normales. La textura modula la superficie real; no se coloca un círculo o una esfera encima del suelo.

Generación: herramienta integrada image_gen, modo generate, transparent_background=true; no CLI, descargas de assets ni dependencias. Especificaciones del conjunto de prompts: PNG individual RGBA con fondo realmente transparente; salpicadura estilizada de sangre burdeos/rojo oscuro; silueta irregular, ramificaciones y gotas satélite; sin texto, marco, fondo de cuadros ni disco circular. Variantes solicitadas: corte direccional alargado, dispersión asimétrica y ramificaciones planas finas. Los resultados finales permanecen dentro del proyecto.

## Conexión con el combate existente

CombatBloodEffect dispone de un delegado opcional de presentación. En ausencia de la demostración es null y mantiene su comportamiento anterior. BloodImpactDemo registra un manejador temporal que consume exclusivamente el impacto confirmado de su víctima de prueba. MonsterAttack y LocalCombat siguen decidiendo el impacto y registrando la herida. El manejador se restaura al desactivar la demostración.

Dos rayos encuentran suelo y pared reales. BloodImpactDecal orienta proyectores según sus normales, con volumen poco profundo, variación de escala/rotación y distancia máxima de 25 m. Se mantienen cuatro gotas secundarias de 9–15 mm durante aproximadamente medio segundo. Las manchas permanecen cuatro segundos y se desvanecen hasta desaparecer a los siete. Cada repetición limpia solo los efectos de demostración y crea una víctima fresca para comparar el mismo golpe, sin cambiar las reglas del combate.

## Cómo revisar

1. Abrir Assets/Scenes/BloodImpactDemoScene.unity y entrar en Play.
2. Espacio o botón Impacto: ejecuta un ataque con el sistema existente.
3. F o botón Fallo: atacante fuera de alcance; no debe producir sangre.
4. Teclas 1–3 o botones de variante: elegir textura y repetir el impacto.
5. Observar suelo, pared, contornos, transparencia, escala y desaparición.
6. Salir de Play restaura la configuración original. Esta escena no se añadió a Build Settings.

## Validación de la propuesta

Tools/Blood Impact Proposal/2 Run Preview Checks ejecutó 34 comprobaciones automatizadas de Play Mode aprobadas: impacto diferido real, herida única, fallo sin sangre, tres botones de variante, dos proyectores por impacto, ausencia de círculos/rastro anteriores en la víctima de prueba, cuatro gotas diminutas, desvanecimiento, destrucción y restauración del pipeline/manejador sin errores de ejecución.

La comparación GPU de frames con proyectores apagados/encendidos detectó 15293, 17887 y 3774 píxeles burdeos modificados respectivamente. Las capturas 1920 × 1080 de Logs/BloodImpactDemo/Variant-1.png, Variant-2.png y Variant-3.png fueron inspeccionadas visualmente. Son renders de Play Mode automatizado, no una partida manual completa. La primera ejecución de la herramienta falló porque la mancha caducó durante la preparación del render; se corrigió el arnés congelando exclusivamente su actualizador visual durante la comparación y se repitió la suite completa. La prueba de caducidad se ejecuta por separado sin congelación.

## Pendiente

Aprobar textura, tamaño y contraste antes de extender a MansionEscapeScene, trampas, disparo del Policía o rastro al caminar. Validar superficies curvas, escaleras, materiales receptores y coste GPU en la mansión; una proyección correcta sobre piedra plana no demuestra compatibilidad con todos sus shaders. No se ejecutó build Windows ni multijugador.

## Regresión del efecto anterior

Se repitió CombatBloodChecks sin el manejador de demostración. No completó la suite: el primer intento falló al esperar velocidad descendente de partículas; el segundo superó ese punto y falló al exigir exactamente 32 partículas de trampa todavía vivas tras una espera. Sus informes se conservaron en Logs/BloodImpactDemo/Legacy-regression-attempt1.txt y Legacy-regression-attempt2.txt. Son comprobaciones temporales del efecto anterior, no de los nuevos proyectores; no se confirmó todavía su causa ni se modificó el comportamiento anterior para hacerlas pasar. No se presenta esa suite como aprobada en esta revisión.

## Archivos de esta propuesta

Nuevos: Assets/Scenes/BloodImpactDemoScene.unity; Assets/Scripts/Presentation/BloodImpactDemo.cs; BloodImpactDecal.cs; Assets/Editor/BloodImpactDemoSetup.cs; BloodImpactDemoChecks.cs; las tres texturas, tres materiales y dos assets de renderizado enumerados arriba; sus .meta y este documento.

Ajustado: Assets/Scripts/Presentation/CombatBloodEffect.cs, únicamente el manejador opcional de presentación y su limpieza estática. El resto de los cambios previos de combate, recursos VFX y documentación se conserva. No se alteraron las escenas existentes ni Assets/Settings o ProjectSettings; no se realizaron commits. El estado de Git ya tenía cambios pendientes al comenzar.

SurvivorHitChecks se ejecutó después de la propuesta: 48 comprobaciones aprobadas para Duelista, YoungBoy y Police, incluyendo Hit/Death, captura, protección, parry y regreso a locomoción. No equivale a una partida manual en la mansión.

Actualización posterior: el usuario autorizó la integración real y una ráfaga de machete más visible. La escena de propuesta se conserva. La implementación y validación de producción se describen en Docs/CombatBloodIntegration.md; sus parches transparentes evitan cambiar el pipeline de la mansión.
