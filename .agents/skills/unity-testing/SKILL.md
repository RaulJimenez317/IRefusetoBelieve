---
name: unity-testing
description: Diseña y ejecuta pruebas para el gameplay de I Refuse to Believe en Unity, desde validaciones de código hasta pruebas manuales y multijugador.
---

# Unity Testing

## Objetivo

Comprobar de forma verificable que la implementación de I Refuse to Believe cumple los comportamientos definidos para la etapa actual.

## Contexto obligatorio

Antes de diseñar pruebas:

1. Consulta `AGENTS.md`, `Docs/GDD.md` y `Docs/ROADMAP.md` para identificar los comportamientos esperados de la tarea autorizada. Consulta `Docs/TECHNICAL_DESIGN.md` para límites de arquitectura y autoridad de red.
2. Inspecciona las pruebas, herramientas y paquetes de testing disponibles antes de crear pruebas o infraestructura. El proyecto usa Unity `6000.5.6f1`; respeta Unity y los paquetes instalados.
3. Ajusta la verificación a lo que ya está implementado. Si una mecánica aún no existe, no presentes pruebas de esa mecánica como ejecutables o aprobadas.

## Diseño y tipos de prueba

- Distingue entre pruebas unitarias para reglas aisladas, pruebas de integración para componentes que colaboran y pruebas manuales de gameplay dentro de Unity. Usa cada tipo cuando corresponda.
- Define casos concretos con precondiciones, pasos y resultados esperados vinculados al GDD y a los criterios de aceptación de la etapa.
- Para combate, comprueba progresivamente heridas, capturas, habilidades y condiciones de victoria según las reglas definidas. No añadas reglas ni valores que el GDD no establezca.
- Para estado de juego, comprueba la persistencia prevista entre días y el reinicio entre partidas. Verifica por separado el estado de partida y los resultados que persisten durante la serie.
- Para funciones multijugador, coordina con `.agents/skills/unity-multiplayer/SKILL.md` y comprueba sincronización y autoridad con dos clientes cuando sea posible. Una prueba con un solo cliente no valida el multijugador.

## Comprobaciones y límites

- Cuando las herramientas disponibles lo permitan, comprueba errores de compilación, referencias faltantes y problemas evidentes en escenas, prefabs y recursos.
- No modifiques código de producción, escenas, configuraciones o paquetes únicamente para hacer pasar una prueba sin autorización.
- No instales paquetes ni agregues dependencias de testing sin explicar la necesidad y obtener autorización.
- Informa con precisión qué pruebas se ejecutaron, cuáles pasaron o fallaron y cuáles no pudieron ejecutarse, indicando el motivo. Nunca inventes resultados ni afirmes que una mecánica funciona solo porque el código compila.
- Al finalizar, revisa el diff de Git y recomienda el siguiente paso sin avanzar a otra etapa del roadmap.

## Informe final

Resume los archivos modificados, las comprobaciones realizadas, sus resultados, las pruebas pendientes y el siguiente paso recomendado. Separa claramente lo verificado mediante herramientas de lo que aún requiere ejecutar o probar dentro de Unity.
