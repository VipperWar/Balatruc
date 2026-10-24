# Arquitectura de Balatruc

Guía para trabajar en el proyecto sin tener que preguntar dónde va cada cosa. El diseño del juego (reglas, run, progresión) está en el [GDD de jugabilidad](https://claude.ai/code/artifact/13ed42cf-41eb-48c7-90b1-c14f4ba60ff9).

- **Motor:** Unity 6000.3.24f1, URP con Universal Renderer (3D).
- **Input:** Input System (paquete nuevo).
- **Assets de terceros:** CraftCards (cartas sobre Canvas).

## Estado actual

Casi todo el código son **esqueletos**: clases con su `/// <summary>` y un `// TODO: implementar`. Indican qué hace falta y dónde va, no qué hace ya el juego.

| Funciona | Esqueleto |
|---|---|
| `Map/ChibiController` (moverse, correr con Shift, Animator `Speed`) | `Core/` salvo el mapa (reglas del Truc, IA, eventos) |
| `MainMenu/*` (menú en una habitación 3D) | `Data/` salvo `MapGenerationConfig` y `RoomCatalog` |
| **Mapa:** generación (`Core/Map/`), montaje, puertas y cámara (`Map/`), con greybox | `Combat/`, `Presentation/`, `DesignSystem/` |
| `Core/Common/SeededRng`, `Run/SeedService`, `Run/Bootstrapper` (menú → run → mapa) | `Run/RunManager` y `RunState`: solo la parte del mapa; `SaveSystem` vacío |
| Bajar de piso (`Map/FloorExit`) e interacción con E (`Map/Interactable`, `PlayerInteractor`) | Comportamiento de duelo, cofre, tienda y evento |
| Escenas creadas y orden de build | Tests: los 4 de cartas en `Inconclusive`; `MapGeneratorTests` pasan |

## Capas de código

El código se divide en tres capas. **Las dependencias solo van hacia abajo**: Game → Data → Core.

| Capa | Carpeta | Assembly | Qué contiene | Puede usar |
|---|---|---|---|---|
| **Core** | `Code/Core/` | `Balatruc.Core` | Reglas del Truc en C# puro: cartas, bazas, envit, truc, IA del NPC, eventos, generación del mapa, RNG con semilla | Nada. Ni siquiera `UnityEngine`. |
| **Data** | `Code/Data/` | `Balatruc.Data` | ScriptableObjects de definición (cartas, objetos, NPCs, encuentros, botín) | Core, Unity |
| **Game** | `Code/Run`, `Map`, `Combat`, `Presentation`, `DesignSystem`, `MainMenu` | `Balatruc.Game` | MonoBehaviours: run, mapa, combate, vista, menú | Core, Data, CraftCards, UI, TMP, Input System |

Además:

- `Code/Editor/` → `Balatruc.Editor`: herramientas de editor (ventana de cartas, validador de contenido). Solo existe en el editor.
- `Code/Tests/EditMode/` → `Balatruc.Tests.EditMode`: tests de Core con NUnit.

**¿Por qué Core no puede usar Unity?** Para probar las reglas del Truc con tests de Edit Mode, que tardan milisegundos y no necesitan escena. El asmdef tiene activado `noEngineReferences`, así que un `using UnityEngine` en Core **no compila**: la regla la hace cumplir Unity, no la buena voluntad.

**Data no referencia CraftCards.** Lo visual de las cartas vive en `Presentation/Cards/`, que es la **única carpeta que conoce CraftCards**. Si mañana cambiamos de framework de cartas, solo se toca esa carpeta.

### Namespaces

El namespace sigue a la carpeta: `Balatruc.Core.Truc`, `Balatruc.Data`, `Balatruc.Combat`, `Balatruc.Presentation.Hud`, etc. Las herramientas de editor usan `Balatruc.EditorTools`, no `Balatruc.Editor`, para no chocar con la clase `UnityEditor.Editor`.

## Cómo fluye un combate

La lógica decide al instante; la pantalla lo cuenta despacio.

1. El jugador pulsa una carta o un botón → `CombatController` crea una `PlayerAction`.
2. `TrucHand` (Core) valida la acción, cambia su estado y apunta lo ocurrido en el `GameEventLog`.
3. `AnimationQueue` reproduce esos eventos uno a uno: carta a la mesa, baza ganada, pedres al marcador.
4. Si le toca al NPC, `NpcTurnRunner` pide la decisión a `INpcBrain` con una pausa de "pensamiento" y vuelve al paso 2.

Así las reglas se prueban sin animaciones, y las animaciones se pueden retocar sin romper las reglas.

## Aleatoriedad

Todo lo aleatorio sale de **una semilla por run**. `SeedService` crea un `SeededRng` (Core, envoltorio de `System.Random`) para cada sistema: mapa, botín y barajado.

- **Nunca uses `UnityEngine.Random` en la lógica del juego.** Rompe la reproducibilidad.
- Misma semilla = misma run. Sirve para reproducir bugs y para guardar y continuar partidas.

## Escenas

Todas están en `Assets/_Balatruc/Scenes/`.

| Escena | Build | Contenido | Cómo se carga |
|---|---|---|---|
| `Boot` | 0 | `Bootstrapper`, `RunManager`, `EventSystem`, paneles comunes | La primera. **No se descarga nunca.** |
| `MainMenu` | 1 | Habitación 3D interactiva | Aditiva sobre Boot |
| `Map` | 2 | `MapBuilder`, salas, chibi | Aditiva; sustituye a MainMenu |
| `Combat` | 3 | Mesa de Truc en Canvas, con su cámara | **Aditiva encima de Map** |
| `_Sandbox/Sandbox_Map` | — | Map con su propio EventSystem | Se abre sola, para pruebas |
| `_Sandbox/Sandbox_Combat` | — | Combat con EventSystem y AudioListener | Se abre sola, para pruebas |

Reglas:

- **Solo hay un `EventSystem`, el de Boot.** Map y Combat no llevan el suyo porque se cargan a la vez. Las escenas de sandbox sí lo llevan.
- **Combat no tiene AudioListener**, porque ya lo tiene la cámara de Map.
- **Cofres, mazo, compendio, opciones y fin de run son paneles de UI (prefabs), no escenas.**

### El mapa procedural

La escena `Map` está casi vacía. El mapa se crea en dos pasos:

1. **Datos (Core):** al empezar la run y en cada piso, `RunManager` llama a `MapGenerator` con el rng del mapa (`SeedService.Create(RngSystem.Map, piso)`). Devuelve un `FloorMap` (lista de `RoomNode`: tipo, celda, conexiones, visitada/resuelta) que se guarda en `RunState`.
2. **Escena (Game):** al cargar Map, `MapBuilder` lee `RunState` e instancia en cada celda una forma de sala de `RoomCatalog` y, dentro, el contenido de su tipo.

Continuar una partida solo repite el paso 2.

**Arranque de una run.** Boot carga MainMenu. Al elegir el portátil, `MainMenuController.StartGame` llama a `Bootstrapper.StartRun()`: `RunManager` genera el piso 0, se descarga MainMenu y se carga Map en aditivo. **Bajar de piso:** la sala Exit tiene un `FloorExit`; al pulsar E pide confirmación si quedan salas sin visitar (las secretas sin descubrir no cuentan), `RunManager.GoToNextFloor()` genera el siguiente y `MapBuilder` lo reconstruye con un fundido. En la sala Boss, el duelo contra el jefe está pendiente.

**Interacción.** Todo lo que se usa con E hereda de `Interactable` (trigger = radio de interacción). `PlayerInteractor`, en el jugador, muestra el aviso y bloquea el movimiento mientras hay un `ConfirmDialog` abierto. Los avisos y diálogos se crean por código (`Presentation/Hud/`) hasta que haya diseño de UI.

**Cómo es un piso.** De 6 a 8 salas: una ruta recta con callejones sin salida (tienda y tesoro van al fondo de un callejón). Cada conexión es una puerta North/South/East/West entre dos celdas pegadas. Los parámetros (tamaño, ramas, mínimos, máximos y pesos por tipo) están en el asset `Content/Map/MapGenerationConfig`.

**Sin pasillos.** Al cruzar una puerta, `RoomNavigator` hace un fundido y deja al jugador en la puerta opuesta de la sala vecina, como en Isaac. Solo la sala actual está activa. La cámara es fija por sala (`RoomCamera`): ortográfica, 20° en X y mirando hacia North (el fondo). Oculta la pared South para que no tape al jugador: se vuelve invisible, pero sigue haciendo sombra y chocando.

| Pieza | Capa | Qué hace |
|---|---|---|
| `MapGenerator`, `MapValidator`, `FloorMap`, `RoomNode`, `RoomType`, `Direction`, `GridPos` | Core (`Core/Map/`) | Generar y validar el piso. Sin Unity, con tests |
| `MapGenerationSettings` / `MapGenerationConfig` | Core / Data | Parámetros del generador / asset que los guarda |
| `RoomCatalog` | Data | Formas de sala, contenido por tipo y tamaño de celda (20 × 12 m) |
| `MapBuilder` | Game | Instancia el piso; abre, tapia u oculta cada puerta |
| `RoomController` | Game | Raíz del prefab de una forma de sala |
| `RoomTransitionTrigger` | Game | Uno de los 4 huecos de puerta: pared, abierta u oculta (sala secreta) |
| `RoomNavigator`, `RoomCamera` | Game | Cambio de sala por puerta y cámara por sala |
| `MapDebugTool` | Game | Solo sandbox: genera un piso sin run, flechas para moverse, minimapa |

**Prefabs de sala.** Pivote en el centro del suelo de la celda; mirando hacia +Z, North es la pared del fondo. La pared South se modela normal: la oculta `RoomCamera` (se detecta sola; si algo no debe ocultarse, rellena *Camera Side Renderers* a mano). Un hijo `RoomTransitionTrigger` por cada dirección que admita la forma. La misma forma sirve para cualquier tipo de sala: lo que cambia es el contenido.

**Herramientas.**

- *Balatruc > Mapa > Crear greybox de salas*: crea la sala gris de 4 puertas, el contenido de color por tipo, el catálogo y la configuración.
- *Balatruc > Mapa > Crear prefab de jugador*: crea `Prefabs/Characters/<modelo>.prefab` con `CharacterController`, `ChibiController` (acciones Move y Sprint) y el Animator, a partir del FBX seleccionado (o del chibi).
- *Balatruc > Mapa > Preparar escena abierta*: en Map o Sandbox_Map añade y enlaza `MapBuilder`, `RoomNavigator`, `RoomCamera`, el jugador con `PlayerInteractor` (si no hay uno) y, en las escenas `Sandbox_*`, `MapDebugTool`. En **Boot** añade `RunManager` (con la configuración del mapa) y `Bootstrapper`.
- En Sandbox_Map, `MapDebugTool` crea su propio `RunManager` si no está Boot, así que el flujo es el mismo que en el juego.
- `Tools/MapConsole/` (fuera de `Assets`): `dotnet run -- --semilla 42 --lineas` pinta los pisos y `dotnet run -- --validar 20000` saca estadísticas. Compila el mismo código de `Core/Map`.

## Dónde va cada cosa

```
Assets/_Balatruc/
├── Code/          Scripts (ver capas)
├── Content/       Assets de datos: CardDefinition, ItemDefinition, NpcDefinition, LootTable, DesignTokens, Map/...
├── Art/           Modelos .fbx, texturas, materiales, animaciones, shaders, VFX, fuentes
├── Audio/         Música y efectos
├── Prefabs/       Prefabs montados a partir del arte (FBX + componentes)
└── Scenes/        Escenas (ver arriba)
```

- **Un `.fbx` va en `Art/`; su prefab, en `Prefabs/`.** En las escenas se coloca siempre el prefab, nunca el FBX.
- Agrupa cada modelo con sus texturas, materiales y animaciones: `Art/Characters/Chibi/{Textures,Materials,Animations}`.
- **Cartas de CraftCards:** crea **Prefab Variants** de `Card_Template` en `Prefabs/Cards/`. **No edites nunca los originales** de `Assets/Ace Horizon Studios/`: se pierden al actualizar el asset.
- Las carpetas vacías llevan un `.gitkeep` para que Git las conserve. Bórralo cuando metas el primer archivo.

## Convenciones

- Un tipo por archivo. El archivo se llama exactamente como el tipo.
- Cada clase lleva un `/// <summary>` con su responsabilidad.
- No crees `.meta` a mano: los genera Unity. Súbelos siempre junto a su archivo.
- Los ScriptableObjects aparecen en *Assets > Create > Balatruc*.
- Para campos polimórficos (por ejemplo, una lista de `ICardModifier`) usa `[SerializeReference]`.
- Las acciones de editor sobre un componente van en `[ContextMenu]` (menú ⋮ del componente en el inspector).
- **Textos visibles = tabla de localización `UI`** (`Language/`, idiomas es, en y ca-ES-valencia). En código, un campo `[SerializeField] LocalizedString` con valor por defecto (`new LocalizedString("UI", "map.exit.prompt")`) y suscripción a `StringChanged` para que cambie solo al cambiar de idioma. Claves con prefijo por zona: `menu.*`, `map.*`, `ui.*`, `interact.*`. Para textos con números, `{0}` y `GetLocalizedString(valor)` (no hace falta marcarlos como Smart).

## Tests

- Abre *Window > General > Test Runner > EditMode*.
- Los tests prueban **solo Core**. El asmdef de tests no referencia Data ni Game.
- `MapGeneratorTests` comprueba el generador: 1000 semillas válidas, determinismo, jefe en el último piso y que se llega a todas las salas por puertas.
- Escribe primero el test de la regla y después la lógica. Las reglas del Truc que faltan por decidir están al final del GDD.

## Problemas conocidos

- **CraftCards usa el Input antiguo** en `CardInteraction` y `HoloEffect`. Con *Active Input Handling = Input System Package* lanza excepciones al arrastrar cartas. Hay que ponerlo en **Both** (*Project Settings > Player*) antes de usar CraftCards.
- **CraftCards trae su propio `DeckManager`**, que baraja con `UnityEngine.Random`. No lo uses para la lógica: la baraja es la de `DeckFactory` + `SeededRng`. De CraftCards solo usamos la vista (`CardRenderer`, `HandManager`, `DropZone`, `CardFlipper`).

## Cómo empezar a trabajar

1. Haz `git pull` y abre el proyecto con Unity 6000.3.24f1.
2. Para la lógica del Truc: implementa en `Code/Core/` y comprueba en el Test Runner.
3. Para la mesa de juego: abre `Scenes/_Sandbox/Sandbox_Combat`.
4. Para el mapa: abre `Scenes/_Sandbox/Sandbox_Map`, usa *Balatruc > Mapa > Preparar escena abierta* (la primera vez) y dale a Play.
5. Trabaja en una rama y abre un Pull Request hacia `main`.
