---
name: unity-gameplay
description: Implementa y mantiene mecánicas de gameplay de I Refuse to Believe en Unity con C#, siguiendo el GDD, el roadmap y el diseño técnico del proyecto.
---

# Unity Gameplay

## Objetivo

Implementar las mecánicas autorizadas de I Refuse to Believe de forma incremental, sencilla y coherente con el diseño del proyecto.

## Contexto obligatorio

Antes de implementar una mecánica:

1. Lee `AGENTS.md`, `Docs/GDD.md` y `Docs/ROADMAP.md`; consulta también `Docs/TECHNICAL_DESIGN.md` cuando la tarea afecte arquitectura o multijugador.
2. Revisa la etapa actual del roadmap y limita el trabajo a la tarea autorizada, sin adelantar etapas.
3. Inspecciona los componentes, scripts, escenas y recursos relacionados antes de crear o modificar archivos.
4. Confirma que el proyecto usa Unity `6000.5.6f1` y revisa los paquetes instalados. Respeta esas versiones.

## Reglas de gameplay

- Usa el GDD como referencia para las reglas, estadísticas, habilidades, personajes y comportamientos. No inventes elementos que no estén definidos.
- Distingue los valores provisionales del prototipo de las decisiones confirmadas. Si falta una decisión importante o hay una ambigüedad, pregunta antes de implementarla.
- Mantén el código incremental, sencillo y modular, con nombres de clases, variables y métodos en inglés y las explicaciones en español.
- Separa, cuando corresponda, reglas de gameplay, presentación visual, entrada del jugador y lógica de red.
- Conserva el estado de la mansión entre días de una misma partida y reinícialo entre partidas según el GDD, manteniendo separados el estado de partida y los resultados de la serie.
- Para mecánicas multijugador, respeta la autoridad y los límites definidos en `Docs/TECHNICAL_DESIGN.md` y coordina el trabajo con `.agents/skills/unity-multiplayer/SKILL.md`. No acoples las reglas a una biblioteca de red sin necesidad.

## Seguridad de cambios

- No instales paquetes, agregues dependencias innecesarias, cambies configuraciones globales ni modifiques el GDD sin autorización expresa.
- No sobrescribas ni elimines trabajo existente. Reutiliza componentes y recursos cuando sea apropiado.
- Explica brevemente el cambio propuesto antes de modificaciones importantes y realiza solo lo necesario para la tarea autorizada.

## Verificación

- Ejecuta las comprobaciones disponibles que correspondan y revisa el diff de Git.
- Distingue claramente lo que se comprobó de lo que queda por probar dentro de Unity, incluidas las pruebas con dos clientes cuando sean aplicables.
- No afirmes que una mecánica funciona solo porque se escribió el código; confirma el comportamiento con una prueba pertinente.

## Informe final

Al terminar, indica los archivos modificados, las comprobaciones realizadas, los problemas o decisiones pendientes y el siguiente paso recomendado. No avances a otra etapa sin autorización.
