# AGENTS.md — I Refuse to Believe

## 1. Contexto del proyecto

I Refuse to Believe es un juego de terror psicológico asimétrico multijugador 1 contra 1, desarrollado en Unity con C# para PC Windows.

El documento principal de diseño es `Docs/GDD.md`. La planificación del trabajo está en `Docs/ROADMAP.md`.

Antes de implementar una mecánica, consulta ambos documentos y revisa el estado actual del proyecto.

## 2. Reglas de diseño

- El GDD es la referencia principal para las mecánicas y reglas del juego.
- No cambies reglas, personajes, habilidades o condiciones de victoria sin explicar la contradicción y solicitar aprobación.
- Si falta una decisión importante, identifica la duda en lugar de inventar una regla definitiva.
- Distingue las decisiones confirmadas de los valores provisionales del prototipo.
- Conserva el progreso de la mansión entre días de una misma partida.
- Reinicia el estado de juego entre partidas, conservando únicamente los resultados necesarios para la serie.
- Respeta las condiciones de victoria y el intercambio de roles descritos en el GDD.

## 3. Forma de trabajar

- Trabaja en una tarea concreta a la vez.
- Antes de modificar archivos, inspecciona la estructura y los componentes existentes.
- Reutiliza código y recursos cuando sea apropiado.
- Evita reescrituras completas si basta con un cambio pequeño.
- No implementes etapas futuras sin autorización.
- No marques tareas como completadas hasta verificar sus criterios de aceptación.
- Explica brevemente qué vas a cambiar antes de realizar modificaciones importantes.

## 4. Unity y dependencias

- La versión instalada del editor es `6000.5.6f1`.
- Comprueba las versiones y la compatibilidad de los paquetes antes de introducir dependencias.
- No cambies la versión de Unity ni los paquetes instalados sin autorización.
- No instales plugins, paquetes o herramientas por conveniencia si no son necesarios para la tarea actual.
- Evita modificar archivos de configuración del proyecto sin explicar el impacto.
- No supongas que una API existe: verifica su disponibilidad en la versión instalada.

## 5. Multijugador

- Mantén una autoridad de red coherente para ataques, impactos, habilidades, capturas y condiciones de victoria.
- Evita que ambos clientes resuelvan independientemente un mismo evento importante.
- Distingue el estado de la partida del resultado de la serie competitiva.
- Diseña los sistemas para reducir el acoplamiento con la solución de red.
- No afirmes que el multijugador funciona sin pruebas con dos clientes cuando estas sean aplicables.
- Documenta limitaciones de seguridad, reconexión y alojamiento que todavía no estén resueltas.

## 6. Código

- Usa nombres de clases, variables y métodos en inglés.
- Escribe la documentación y las explicaciones para el usuario en español.
- Prefiere componentes pequeños y con responsabilidades claras.
- Evita dependencias innecesarias entre gameplay, interfaz y networking.
- No agregues sistemas complejos si una solución sencilla satisface los requisitos actuales.
- Mantén las convenciones de código existentes en el repositorio.

## 7. Git y protección del trabajo

- Revisa el estado de Git antes de realizar cambios relevantes.
- No sobrescribas trabajo existente del usuario.
- No ejecutes comandos destructivos, como `reset --hard`, limpieza forzada o eliminación masiva de archivos, sin autorización explícita.
- No reviertas cambios ajenos a la tarea actual.
- Al terminar, resume los archivos modificados y señala cualquier cambio que requiera revisión.

## 8. Pruebas y verificación

- Ejecuta las pruebas pertinentes cuando sea posible.
- Distingue entre pruebas ejecutadas, pruebas no ejecutadas y resultados esperados.
- No afirmes que una compilación, prueba o escena funciona si no se ha comprobado.
- Si una prueba falla, explica el error y su posible causa.
- Mantén actualizada la checklist de `Docs/ROADMAP.md` únicamente cuando exista evidencia suficiente.

## 9. Comunicación al terminar una tarea

Informa siempre de:

1. Qué se hizo.
2. Qué archivos se crearon o modificaron.
3. Qué pruebas se ejecutaron y cuáles no.
4. Qué problemas o decisiones pendientes existen.
5. Cuál es el siguiente paso recomendado.

No continúes automáticamente con la siguiente etapa si requiere una nueva decisión del usuario.