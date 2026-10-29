# Diseño técnico inicial — I Refuse to Believe

## Estado y alcance

- Editor: Unity `6000.5.6f1`.
- Plataforma objetivo: PC con Windows.
- Lenguaje: C#.
- Este documento describe una arquitectura inicial alineada con `Docs/GDD.md` y `Docs/ROADMAP.md`.
- La solución de red no está seleccionada. Photon Fusion 2 sigue siendo candidato sujeto a evaluación.
- La estructura propuesta es incremental; no requiere renombrar ni eliminar recursos existentes.

## Estructura de carpetas propuesta

La siguiente estructura es una guía para incorporar carpetas conforme las necesiten las etapas del roadmap. No implica crearlas todas ahora ni mover los recursos existentes.

```text
Assets/
├── Scenes/
│   ├── SampleScene.unity              # Se conserva
│   └── Prototype/                     # Escenas de pruebas futuras
├── Settings/                           # Configuración URP existente
├── TutorialInfo/                       # Recursos del tutorial, se conservan
├── InputSystem_Actions.inputactions    # Acciones existentes; evaluar antes de reutilizar
├── Scripts/
│   ├── Core/                           # Ciclo de partida y estado común
│   ├── Gameplay/
│   │   ├── Match/                      # Partida, días y resultado de partida
│   │   ├── Series/                     # Marcador de serie y transición entre partidas
│   │   ├── Characters/                 # Roles y componentes comunes de personajes
│   │   ├── Combat/                     # Ataques, impactos, heridas y capturas
│   │   ├── Abilities/                  # Habilidades descritas en el GDD
│   │   ├── Mansion/                    # Estado de habitaciones, puertas y mecanismos
│   │   ├── Items/                      # Inventario, objetos y ubicaciones por partida
│   │   └── Escape/                     # Requisitos y finalización del escape
│   ├── Input/                          # Adaptación de acciones de entrada
│   ├── Presentation/                   # UI, audio, animación y efectos
│   └── Networking/                     # Adaptadores de transporte/red futuros
├── Prefabs/
│   ├── Characters/
│   ├── Interactables/
│   └── UI/
├── Art/
│   ├── Materials/
│   ├── Models/
│   └── Textures/
├── Audio/
├── UI/
└── Tests/
    ├── EditMode/
    └── PlayMode/
```

Unity crea archivos `.meta` para las carpetas y recursos; deben conservarse bajo control de versiones. Los recursos actuales no se moverían como parte de esta propuesta.

## Sistemas y responsabilidades

- **Ciclo de serie:** conserva los resultados de cada partida, realiza el intercambio obligatorio de roles para la segunda y solicita asignación aleatoria para la decisiva cuando corresponda.
- **Estado de partida:** mantiene el rol de cada jugador, el contador de capturas, el día actual y la condición de fin de la partida. Se reinicia al comenzar cada partida.
- **Estado persistente de mansión:** conserva entre días de una misma partida los acertijos, accesos, mecanismos, objetos importantes y recursos restantes indicados por el GDD.
- **Generación de partida:** selecciona ubicaciones válidas de objetos al iniciar cada partida y evita ubicaciones imposibles según las reglas de progresión.
- **Personajes y habilidades:** contiene reglas de activación y efectos para los personajes del alcance actual del prototipo, sin incorporar personajes o habilidades nuevas.
- **Combate:** resuelve ataques, impactos, heridas, capturas y protecciones temporales según el GDD. El impacto que captura termina el día; la tercera captura termina la partida.
- **Interacción y exploración:** conecta entrada del jugador con puertas, mecanismos, objetos, escondites y acertijos definidos en el diseño.
- **Escape:** verifica los requisitos de salida establecidos por el GDD y termina la partida cuando se cumplen.
- **Presentación:** muestra estado, inventario, heridas, día, capturas y marcador de serie, además de audio, animaciones e iluminación.
- **Red:** más adelante transportará acciones y estado entre clientes; no debería contener reglas exclusivas del juego.

## Separación de reglas y red

Las reglas del juego deberían expresarse mediante componentes y servicios de gameplay que operen sobre estado explícito de partida y serie. La entrada de jugador solicitaría acciones; la capa de gameplay validaría y aplicaría sus efectos. La interfaz leería el estado y presentaría resultados.

Una interfaz de red futura podría exponer operaciones como iniciar o unirse a una sesión, enviar una acción solicitada y distribuir cambios de estado autorizados. El gameplay no debería depender directamente de clases específicas de Photon u otra biblioteca.

La arquitectura deberá asignar una autoridad única para resolver ataques, impactos, habilidades, consumo o recogida de objetos, capturas y condiciones de victoria. El resultado de la serie se mantendrá separado del estado de cada partida. La implementación concreta de autoridad, predicción, sincronización y alojamiento depende de la solución de red elegida y queda pendiente.

## Decisiones técnicas pendientes

- Solución de red y modelo de alojamiento; Photon Fusion 2 es solo una opción a evaluar.
- Autoridad de red para movimiento, combate, objetos, acertijos y victorias.
- Reglas de reconexión, cancelación o repetición ante desconexiones y errores.
- Persistencia técnica del estado dentro de una partida y entre sesiones, si aplica.
- Formato de datos para personajes, habilidades, objetos y ubicaciones configurables.
- Resolución de las ambigüedades documentadas en el GDD antes de implementar esas reglas.
- Necesidad de reorganizar recursos iniciales o sustituir la escena de muestra, que no forma parte de esta propuesta.

## Implementación y pruebas por etapas

1. **Preparación y prototipo local:** inspeccionar y reutilizar la escena de pruebas cuando convenga; preparar movimiento, cámara, controles y escenario temporal. Verificar colisiones y movimiento local.
2. **Combate inicial:** implementar la pareja inicial del alcance del GDD, el ataque, el parry, los impactos, heridas, capturas y habilidad del monstruo. Probar sus reglas localmente antes de conectarlas a red.
3. **Días y serie:** probar persistencia entre días, reinicio entre partidas, intercambio de roles y partida decisiva, manteniendo separado el marcador de serie.
4. **Exploración y escape:** añadir interacción, objetos aleatorios válidos, progresión de acertijos, persistencia de mansión y salida; comprobar que una captura no borre el progreso previsto.
5. **Evaluación e integración de red:** comparar opciones compatibles con Unity `6000.5.6f1`, seleccionar una solo tras aprobación, implementar sesiones para dos clientes y verificar movimiento, estado compartido, autoridad y eventos no duplicados.
6. **Estabilización:** ejecutar el ciclo completo con dos clientes, probar desconexiones y registrar errores y limitaciones observadas.

Las pruebas locales pueden validar reglas y persistencia sin demostrar que el multijugador funciona. La aceptación de red requiere pruebas con dos clientes, tal como establece el roadmap.
