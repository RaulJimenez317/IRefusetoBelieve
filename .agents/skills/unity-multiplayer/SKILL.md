---
name: unity-multiplayer
description: Diseña, implementa y diagnostica sistemas multijugador en Unity. Úsala para evaluar Photon Fusion 2, sincronizar jugadores, gestionar autoridad de red, implementar acciones de combate y probar partidas con varios clientes.
---

# Unity Multiplayer

## Objetivo

Ayudar a desarrollar el multijugador de I Refuse to Believe de forma segura, verificable y coherente con el GDD.

## Contexto obligatorio

Antes de trabajar:
1. Lee `AGENTS.md`.
2. Consulta `Docs/GDD.md` y `Docs/ROADMAP.md`.
3. Inspecciona la implementación existente antes de proponer una arquitectura.
4. Confirma las versiones de Unity y de los paquetes de red instalados.
5. Revisa el estado de Git antes de realizar cambios importantes.

La versión del proyecto es Unity `6000.5.6f1`. No la cambies sin autorización.

Photon Fusion 2 es una opción candidata, no una dependencia confirmada. No lo instales ni modifiques paquetes sin autorización expresa.

## Reglas de arquitectura

- Distingue entre estado de la partida actual y resultado de la serie competitiva.
- Define quién tiene autoridad sobre los ataques, impactos, habilidades, capturas, objetos y condiciones de victoria.
- Evita que dos clientes resuelvan de forma independiente una misma acción importante.
- Separa, cuando sea razonable, las reglas del juego de los detalles específicos de la biblioteca de red.
- No supongas que una variable está sincronizada solo porque funciona en una partida local.
- Considera la latencia y los posibles conflictos entre movimientos, ataques, habilidades e interacciones.
- Respeta las reglas y capacidades descritas en el GDD. No inventes mecánicas nuevas.

## Verificación técnica

Antes de implementar una función de red:
1. Comprueba la documentación correspondiente a la versión real del SDK instalado.
2. Verifica los nombres y el uso de las API; no inventes métodos, atributos ni componentes.
3. Explica brevemente el enfoque y los archivos que se modificarían.
4. Implementa únicamente la tarea autorizada.
5. Ejecuta las comprobaciones disponibles y revisa el diff de Git.

## Pruebas multijugador

Cuando sea pertinente, comprueba:
- Que dos clientes puedan conectarse a la misma partida.
- Que ambos vean correctamente a los dos jugadores.
- Que las acciones importantes se reflejen de forma coherente en ambos clientes.
- Que los ataques, heridas, capturas y victorias no se dupliquen.
- Que las desconexiones y los errores no dejen el estado de la partida inconsistente.

No afirmes que el multijugador funciona si no se ha verificado con las pruebas correspondientes.

## Seguridad de cambios

- No instales paquetes ni plugins sin autorización.
- No cambies archivos de configuración o dependencias sin explicar su impacto.
- No elimines ni sobrescribas trabajo existente.
- No ejecutes comandos destructivos de Git sin autorización.
- Si falta una decisión de diseño, pregunta antes de asumirla.

## Informe final

Indica:
- Qué se inspeccionó.
- Qué archivos se modificaron.
- Qué comprobaciones se ejecutaron.
- Qué problemas o riesgos se encontraron.
- Qué quedó pendiente.

No avances a otra etapa sin autorización del usuario.