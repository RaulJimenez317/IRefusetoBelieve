# Cobertura de sangre sobre paredes — 11/11/2026

## Diagnóstico

TryWall buscaba con un único rayo en la dirección principal. Exigía además una huella completa de 1,2 m, con cuatro esquinas sobre un mismo plano de colisión. Esto descartaba tramos estrechos y relieves, y no contemplaba paredes laterales ni las gotas elevadas de impactos bajos/agachados. Un collider de volumen tampoco demuestra que exista superficie visible en todo su interior.

Auditoría inicial en una ronda temporal de MansionEscapeScene: 1220 posiciones de prueba (dos lados de 610 colliders planos altos, incluidos elementos de mobiliario), 997 aceptadas por la lógica anterior. De los 223 rechazos, 210 fallaban por esquinas sin apoyo, 12 por diferencia de plano y uno por diferencia de normal. Son muestras geométricas, no 1220 paredes distintas ni un recorrido manual completo.

## Corrección integrada

- Se conserva la llamada única desde el impacto confirmado de CombatBloodEffect. No cambian LocalCombat, daño, defensas, heridas, capturas, habilidades ni tiempos.
- TryFindWall explora un abanico frontal/lateral y, cuando no encuentra apoyo, la componente elevada de gotas secundarias. Nunca hace una búsqueda circular hacia atrás. El alcance total sigue siendo 3,5 m.
- Se respeta el primer sólido de cada rayo. No se saltan actores, obstáculos o puertas cerradas para buscar una pared posterior.
- Se prueban tamaños descendentes desde la medida solicitada, con un mínimo de 0,24 m. No se fuerza una marca grande sobre un tramo que no la admite.
- BloodWallSurface lee geometría estática visible (sin escribir mallas ni importadores). Resuelve la cara real del modelo en vez de asumir que coincide con la caja de colisión. Cachea datos de las mallas compartidas y limita el caché de asociaciones a 256 colliders. Excluye actores y otras manchas como receptores.
- Se comprueban 25 apoyos, normales y una profundidad limitada para la huella. En pequeñas irregularidades se crea un parche temporal de 25 vértices; las superficies planas siguen compartiendo el quad existente. No se proyecta en huecos sin geometría.
- Se mantienen los PNG y materiales aprobados, el límite conjunto de 24 marcas, cuatro segundos de permanencia y desvanecimiento hasta los siete. Las mallas temporales se destruyen junto con sus marcas y no añaden colliders.

No se activa DecalRendererFeature ni se cambia el Render Pipeline. No se modifican paredes, colliders, muebles, modelos, escenas guardadas, texturas, materiales, paquetes ni reglas del juego. Los receptores requieren una malla CPU legible; las mallas examinadas en la mansión cumplen esa condición. Un recurso nuevo no legible se rechaza sin alterar su importador automáticamente.

## Archivos de este bloque

Modificados:

- Assets/Scripts/Presentation/CombatBloodGroundMark.cs.
- Assets/Editor/CombatBloodChecks.cs.
- Docs/CombatBloodIntegration.md, Docs/TECHNICAL_DESIGN.md y Docs/ROADMAP.md.

Nuevos, con sus meta:

- Assets/Scripts/Presentation/BloodWallSurface.cs.
- Assets/Editor/MansionWallBloodChecks.cs.
- Este informe.

Las modificaciones de audio, interfaz, rostro y la escena que ya estaban pendientes al comenzar se conservan.

## Evidencias

- Logs/WallBlood/Before.txt y After.txt: mismos puntos y escena guardada, sin reorganizar la casa.
- Logs/WallBlood/Mansion-wall.png: render de una marca sobre una superficie real de la mansión; cámara temporal, no una partida humana.
- Logs/CombatBloodChecks.txt: impactos válidos, fallos, defensas, gravedad, variantes, límites, limpieza y casos nuevos de paredes estrechas, laterales, bajas, huecos, proxy desplazado y relieve.
- Logs/MansionBloodChecks.txt: ataque animado real, herida/ráfaga únicas, material y limpieza en la escena de juego.

Resultados finales:

- 127 comprobaciones de CombatBloodChecks y 14 de MansionBloodChecks: sin FAIL/EXCEPTION ni errores de ejecución. Incluyen el golpe bajo/agachado, alcance, límites y destrucción de la malla temporal.
- Auditoría final: 1182 búsquedas aceptadas frente a 997, sobre las mismas 1220 muestras. Recupera 217 rechazos anteriores; 32 aceptaciones antiguas se descartan al exigir apoyo visible real. Quedan 38 escenarios sin huella válida; no se fuerzan marcas sobre ellos. Las muestras incluyen mobiliario y ambos lados de colliders, no son un recuento de paredes únicas.
- Se inspeccionó el render de una mancha sobre la pared real de la mansión.
- Hashes de escenas, ajustes de render, materiales y prefabs VFX protegidos: sin cambios. git diff --check sin incidencias. No se hicieron commits ni se generó una build Windows.

 Queda la revisión humana de la distribución visual desde las cámaras normales, especialmente cerca de ventanas, escaleras y encuentros entre paredes. No se afirma proyección sobre cualquier superficie arbitrariamente curva ni perfil de rendimiento de una build Windows.
