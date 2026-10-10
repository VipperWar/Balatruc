# Arquitectura de Balatruc

Guía para trabajar en el proyecto sin tener que preguntar dónde va cada cosa. El diseño del juego (reglas, run, progresión) está en el [GDD de jugabilidad](https://claude.ai/code/artifact/13ed42cf-41eb-48c7-90b1-c14f4ba60ff9).

- **Motor:** Unity 6000.3.24f1, URP con Universal Renderer (3D).
- **Input:** Input System (paquete nuevo).
- **Assets de terceros:** CraftCards (cartas sobre Canvas). Odin Inspector está previsto pero **todavía no está importado**.

## Estado actual

Casi todo el código son **esqueletos**: clases con su `/// <summary>` y un `// TODO: implementar`. Indican qué hace falta y dónde va, no qué hace ya el juego.

| Funciona | Esqueleto |
|---|---|
| `Map/ChibiController` (moverse, correr con Shift, Animator `Speed`) | Todo `Core/` (reglas del Truc, IA, eventos) |
| `MainMenu/*` (menú en una habitación 3D) | Todo `Data/` (ScriptableObjects) |
| Escenas creadas y orden de build | `Run/`, `Combat/`, `Presentation/`, `DesignSystem/`, `Map/` salvo `ChibiController` |
| | Tests: los 4 están en `Inconclusive` |

## Capas de código

El código se divide en tres capas. **Las dependencias solo van hacia abajo**: Game → Data → Core.

| Capa | Carpeta | Assembly | Qué contiene | Puede usar |
|---|---|---|---|---|
| **Core** | `Code/Core/` | `Balatruc.Core` | Reglas del Truc en C# puro: cartas, bazas, envit, truc, IA del NPC, eventos, RNG con semilla | Nada. Ni `UnityEngine` ni Odin. |
| **Data** | `Code/Data/` | `Balatruc.Data` | ScriptableObjects de definición (cartas, objetos, NPCs, encuentros, botín) | Core, Unity, Odin |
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

1. **Datos:** al empezar la run, `MapGenerator` genera la lista de `RoomNode` (tipo, posición, conexiones) a partir de la semilla y la guarda en `RunState`.
2. **Escena:** al cargar Map, `MapBuilder` lee `RunState` e instancia los prefabs de `Prefabs/Rooms/`.

Continuar una partida solo repite el paso 2.

## Dónde va cada cosa

```
Assets/_Balatruc/
├── Code/          Scripts (ver capas)
├── Content/       Assets de datos: CardDefinition, ItemDefinition, NpcDefinition, LootTable, DesignTokens...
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

## Tests

- Abre *Window > General > Test Runner > EditMode*.
- Los tests prueban **solo Core**. El asmdef de tests no referencia Data ni Game.
- Escribe primero el test de la regla y después la lógica. Las reglas del Truc que faltan por decidir están al final del GDD.

## Problemas conocidos

- **Odin no está importado.** `ModifierDefinition`, `ItemDefinition` y `CardDatabaseWindow` usan `#if ODIN_INSPECTOR`, así que compilan con o sin Odin. Los scripts de `MainMenu/` se portaron sin Odin: los botones del inspector son `[ContextMenu]` (menú ⋮ del componente).
- **CraftCards usa el Input antiguo** en `CardInteraction` y `HoloEffect`. Con *Active Input Handling = Input System Package* lanza excepciones al arrastrar cartas. Hay que ponerlo en **Both** (*Project Settings > Player*) antes de usar CraftCards.
- **CraftCards trae su propio `DeckManager`**, que baraja con `UnityEngine.Random`. No lo uses para la lógica: la baraja es la de `DeckFactory` + `SeededRng`. De CraftCards solo usamos la vista (`CardRenderer`, `HandManager`, `DropZone`, `CardFlipper`).

## Cómo empezar a trabajar

1. Haz `git pull` y abre el proyecto con Unity 6000.3.24f1.
2. Para la lógica del Truc: implementa en `Code/Core/` y comprueba en el Test Runner.
3. Para la mesa de juego: abre `Scenes/_Sandbox/Sandbox_Combat`.
4. Para el mapa: abre `Scenes/_Sandbox/Sandbox_Map`.
5. Trabaja en una rama y abre un Pull Request hacia `main`.
