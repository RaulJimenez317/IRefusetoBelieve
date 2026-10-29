---
name: unity-project-maintenance
description: Revisa y mantiene proyectos Unity de forma segura. Úsala para inspeccionar la estructura del proyecto, revisar errores de configuración, comprobar dependencias, proteger cambios de Git y diagnosticar problemas de compilación sin modificar archivos innecesariamente.
---

# Unity Project Maintenance

## Objetivo

Mantener estable el proyecto Unity de I Refuse to Believe y detectar problemas antes de introducir cambios.

## Contexto obligatorio

Antes de trabajar:

1. Lee `AGENTS.md`.
2. Lee `Docs/GDD.md` y `Docs/ROADMAP.md` cuando estén disponibles y sean relevantes para la tarea.
3. Confirma la versión del editor configurada en el proyecto.
4. Inspecciona la estructura existente antes de crear, mover o eliminar archivos.
5. Revisa el estado de Git antes de cambios importantes.

La versión de Unity utilizada por el proyecto es `6000.5.6f1`. No la cambies sin autorización.

## Reglas de seguridad

- No elimines archivos ni carpetas del proyecto sin autorización.
- No sobrescribas cambios del usuario.
- No ejecutes comandos destructivos de Git sin autorización explícita.
- No cambies `Packages/manifest.json`, `Packages/packages-lock.json` ni archivos de `ProjectSettings` sin explicar antes el impacto.
- No instales paquetes o plugins por iniciativa propia.
- No actualices Unity ni sus dependencias sin verificar compatibilidad y obtener aprobación.
- No supongas que un error tiene una causa única: recopila evidencia antes de corregirlo.

## Procedimiento

1. Identifica el problema o la tarea concreta.
2. Inspecciona los archivos y configuraciones relacionados.
3. Explica brevemente el diagnóstico y el cambio mínimo propuesto.
4. Realiza únicamente los cambios necesarios para la tarea autorizada.
5. Ejecuta las comprobaciones pertinentes cuando sea posible.
6. Revisa el diff de Git para detectar cambios inesperados.
7. Resume los resultados.

## Comprobaciones

Cuando sean relevantes:

- Revisa errores de compilación de C#.
- Comprueba referencias rotas a escenas, prefabs o recursos.
- Revisa dependencias y versiones instaladas.
- Comprueba que los archivos de configuración no hayan sufrido modificaciones accidentales.
- Ejecuta pruebas disponibles si la tarea las requiere.

No afirmes que el proyecto compila o que una prueba pasó si no lo verificaste.

## Informe final

Al terminar, indica:

- Qué se inspeccionó.
- Qué archivos se modificaron.
- Qué comprobaciones se ejecutaron.
- Qué errores se encontraron.
- Qué quedó pendiente.

No avances a otra etapa del desarrollo sin autorización del usuario.