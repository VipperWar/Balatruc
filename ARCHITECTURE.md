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
| `Tutorial` | Al final (la añade la herramienta) | El sueño del Truc: `MapBuilder` con los catálogos del sueño y `TutorialDirector` | Aditiva; sustituye a MainMenu la primera vez y da paso a Map. También se abre sola |
| `_Sandbox/Sandbox_Map` | — | Map con su propio EventSystem | Se abre sola, para pruebas |
| `_Sandbox/Sandbox_Combat` | — | Combat con EventSystem y AudioListener | Se abre sola, para pruebas |

Reglas:

- **Solo hay un `EventSystem`, el de Boot.** Map y Combat no llevan el suyo porque se cargan a la vez. Las escenas de sandbox sí lo llevan.
- **Combat no tiene AudioListener**, porque ya lo tiene la cámara de Map.
- **Cofres, mazo, compendio, opciones, créditos y fin de run son paneles de UI (prefabs), no escenas.**

### El mapa procedural

La escena `Map` está casi vacía. El mapa se crea en dos pasos:

1. **Datos (Core):** al empezar la run y en cada piso, `RunManager` llama a `MapGenerator` con el rng del mapa (`SeedService.Create(RngSystem.Map, piso)`). Devuelve un `FloorMap` (lista de `RoomNode`: tipo, celda, conexiones, visitada/resuelta) que se guarda en `RunState`.
2. **Escena (Game):** al cargar Map, `MapBuilder` lee `RunState` e instancia en cada celda una forma de sala de `RoomCatalog` y, dentro, el contenido de su tipo.

Continuar una partida solo repite el paso 2.

**Guardar y continuar.** `SaveSystem` guarda `RunState` en JSON (`Application.persistentDataPath/run.json`, una sola partida, con copia `.bak` y escritura por temporal). Autoguardado: al generar cada piso, al entrar en cada sala (`RoomNavigator`) y al ganar un duelo de pasillo. Al elegir el portátil con una partida guardada, el menú pregunta *Continuar / Nueva expedición / Cancelar*; `Bootstrapper.ContinueRun` la carga (`RunManager.TryContinue`) y `MapBuilder` reconstruye el piso desde `RunState`, con las salas visitadas y resueltas y los pasillos. Se aparece en el punto de inicio de la última sala (un pasillo no se guarda como posición). Si cambia `RunState` de forma incompatible, sube `SaveSystem.FormatVersion`. En el sandbox sin Boot, `MapDebugTool` desactiva el guardado (`RunManager.SavingEnabled`).

**HUD de exploración.** `ExplorationHud` (lo añade *Preparar escena abierta* o, si falta, `MapBuilder`): arriba a la izquierda `{semilla} - {piso}/{total}` (semilla solo si `GameplaySettings.MinimapShowSeed`) y el botón ESC; abajo a la derecha TAB (abre y cierra la gestión de mazo; el cierre lo hace `DeckManagementController`) y M (mapa). Monta también:

- `CompassView`: brújula arriba en el centro, oculta por defecto (`GameplaySettings.CompassVisible`). Sala anterior (la última visitada), actual y siguiente en el camino más corto a la salida; en modo pasillos, con los pasillos entre medias. Todo unido sin huecos, con un marco solo de borde.
- Escala de la interfaz (`GameplaySettings.HudScale`, en Opciones): cada grupo del HUD y la brújula crecen desde su esquina.
- `MinimapView`: el mapa del piso, centrado, con M (se cierra con M o Esc; `PauseMenu` le cede el Esc). Sala a sala: salas pegadas con puertas cortas; salas y pasillos: salas separadas con pasillos largos y el actual resaltado. Color por tipo de sala editable en el inspector y por código (`SetColor`; por defecto tesoro amarillo, jefe rojo y el resto blanco); la brújula usa los mismos. Marco de tamaño fijo (`panelSize`); la escala de Opciones solo amplía el contenido y la opacidad afecta a todo.

**Opciones.** `OptionsPanel` (prefab `UI_OptionsPanel`, en el menú y en la pausa) va por pestañas (General, Gráficos, Jugabilidad, Sonido, Controles, Accesibilidad), cada una con scroll vertical; una opción nueva es una fila más en `Layout()`. Los ajustes de Gráficos están en `DisplayOptions` (`Run/`) y el resto en `GameplaySettings`. El orden de las capas de interfaz está en `UiLayers` (`Presentation/Hud/`): Opciones va por encima de todo y sus diálogos, por encima de ella. Una secuencia que no se debe interrumpir (el despertar del tutorial; en combate, la resolución de una baza) se marca con `UiLayers.BeginSequence()` / `EndSequence()`, y mientras dure no se abre la pausa.

**Sonido.** `Presentation/Audio/`. `AudioLibrary` (`Resources/AudioLibrary.asset`) dice qué clip suena en cada sitio; para cambiar una pista basta cambiar el clip ahí. `MusicPlayer` se crea solo al arrancar, sobrevive a los cambios de escena y elige la pista por las escenas cargadas: combate (Combat, PartidaCartas), tutorial (Tutorial*), menú (MainMenu) y exploración (Map), con fundido cruzado. `ChibiFootsteps` (en el prefab `Nino`) da un paso suelto (uno al azar de la lista) cada vez que un pie del rig humanoide toca el suelo, así que va sincronizado con cualquier animación de andar o correr (y uno en el acto al echar a andar; también lo lleva el niño de `NewRunCinematic`): suelo de casa en el menú y de madera en el resto. Los volúmenes (general, música y efectos) están en `GameplaySettings` y se cambian en la pestaña Sonido de Opciones. Un efecto nuevo debe multiplicar su volumen por `MasterVolume × SfxVolume`. Efectos sueltos: la puerta de la cinemática de nueva partida (`AudioLibrary.doorOpen`, `door_open.wav`; la reproduce `NewRunCinematic` cuando empieza a girar la hoja).

**Depuración de duelos.** Solo en el editor y en builds de desarrollo (`GameplaySettings.DebugToolsAvailable` = `Debug.isDebugBuild`). *Opciones > Jugabilidad > Ganar los duelos sin jugar* (`GameplaySettings.DebugAutoWinDuels`): `PartidaCartasLauncher.Launch` no carga `PartidaCartas` y devuelve victoria un fotograma después, así que sirven igual los duelos de pasillo, del tutorial y el jefe. Durante una partida, **F9** la gana (`PartidaCartasLauncher.DebugWinKey`). En una build normal la fila no se ve y las dos cosas están apagadas.

**Pausa (Esc).** `PauseMenu` (lo añade *Preparar escena abierta* o, si falta, `MapBuilder`): Continuar, Opciones, Crear otro mapa (confirmación; `RunManager.Reroll` regenera el piso actual con otra semilla, como R en el sandbox), Guardar y salir (guarda y cierra el juego) y Abandonar (confirmación, borra la partida y vuelve al menú). Detiene el tiempo (`timeScale = 0`) y bloquea al jugador.

**Arranque de una run.** Boot carga MainMenu. Al elegir el portátil, `MainMenuController.StartGame` llama a `Bootstrapper.StartRun()`: `RunManager` genera el piso 0, se descarga MainMenu y se carga Map en aditivo. Una expedición nueva pasa antes por la cinemática de la puerta (`NewRunCinematic`, con Cinemachine: la cámara va de `CM_Menu` a `CM_Door` y el fondo funde a negro con el blend, la pared de la puerta y el pasillo crecen desde el suelo, y el niño, que en el menú está sentado en la cama, se levanta, abre la puerta y sale); `StartRun()` se llama cuando acaba. Continuar y el tutorial no la tienen, y con «Reducir animaciones» se salta. **Bajar de piso:** la sala Exit tiene un `FloorExit`; al pulsar E pide confirmación si quedan salas sin visitar (las secretas sin descubrir no cuentan), `RunManager.GoToNextFloor()` genera el siguiente y `MapBuilder` lo reconstruye con un fundido. En la sala Boss, el duelo contra el jefe está pendiente.

**Interacción.** Todo lo que se usa con E hereda de `Interactable` (trigger = radio de interacción). `PlayerInteractor`, en el jugador, muestra el aviso y bloquea el movimiento mientras hay un `ConfirmDialog` abierto. Los avisos y diálogos se crean por código (`Presentation/Hud/`) hasta que haya diseño de UI.

**Contorno de los objetos usables.** `ObjectOutline` (`Presentation/Vfx/`) dibuja un contorno de color alrededor de un objeto 3D: color y grosor en reposo y al resaltar, con selector de color en el inspector y visible también sin Play. Es un efecto de pantalla (`ObjectOutlinePass`, Render Graph, shader `Art/Shaders/ObjectOutline.shader`) que se añade solo a cada cámara desde `RenderPipelineManager.beginCameraRendering`: **no hay que tocar `UniversalRenderer.asset`**. En el menú lo llevan los `InteractableObject` de `MainMenu_Room`; el objeto bajo el ratón pasa al color de resaltado y `RoomRaycaster` los oculta mientras está desactivado (intro, Opciones, créditos, cinemática).

**Objetos del menú.** Portátil → Iniciar partida (`StartGame`), temporizador → Opciones (`OpenOptions`), persiana (`shutter_lowpoly`) → Créditos (`OpenCredits`, panel `CreditsPanel`; textos `credits.*` de la tabla UI) y cama → Salir (`QuitGame`: confirmación y `Bootstrapper.Quit`). El armario («Crear mazo») aún no hace nada. **Objetos de varias piezas:** la cama son 7 piezas sueltas del FBX y Unity no deja emparentarlas (el prefab es una variante del modelo), así que se agrupan sin moverlas con `ObjectParts` (`Presentation/Vfx/`) en un objeto `Bed`: `ObjectOutline` dibuja todas, `InteractableObject` las resalta y `RoomRaycaster` acepta el clic en cualquiera (`InteractableObject.Under`). Las piezas no se mueven, así que la cinemática (sus puntos son hijos de `NewRunCinematic`) y la luz horneada no cambian. Se puede apagar en *Opciones > Accesibilidad > Resaltar objetos interactuables* (`GameplaySettings.HighlightInteractables`, activado por defecto); en el editor sin Play se ve siempre.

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

**Ciclos (opcional, desactivado).** Por defecto el piso es un árbol: las ramas son callejones y nunca se unen entre sí. Con `loopChance > 0` (en `MapGenerationConfig`) el generador une salas pegadas de **ramas distintas** (nunca de la ruta principal), hasta `maxLoops` por piso. Quedan fuera la entrada, la salida/jefe, la sala secreta y la tienda o el tesoro si están en un callejón, y se deshace cualquier unión que deje la salida sin duelo obligatorio en salas o en pasillos. Usa un rng derivado aparte: con 0 los pisos son idénticos a los de antes. La entrada y la salida/jefe tienen siempre una sola conexión (`MapValidator` lo comprueba). Con la regla de adyacencia activa, `MapValidator` también exige sus puertas (`RequiredLinks`).

**Regla de adyacencia (activada en `MapGenerationConfig`).** Con `linkMinNeighbors = 3`, una sala con 3 o más salas pegadas abre puerta a todas. Entrada, salida y jefe tienen una sola puerta (ni abren ni reciben puertas nuevas, y `MapValidator` lo exige siempre), y la sala secreta tampoco recibe puertas. Tienda y tesoro prefieren callejón al repartirse, pero la regla les puede abrir puertas. `linkOnlyFromCombat` limita la regla a las salas de combate. No usa azar. En consola: `--adyacencia` y `--adyacencia-combate`.

**Mapa seguro.** Si tras `maxAttempts` intentos no sale un piso válido, se usa uno fijo de 6 salas que cumple todas las reglas (guardián, adyacencia, ciclos y los dos modos): ruta E–C–C/G–S/J, tienda y tesoro en callejones a lados opuestos. `FallbackMapTests` lo comprueba con cada combinación. En consola: `--mapa-seguro`.

**Guardián del piso (activado en `MapGenerationConfig`).** Con `guardianRoom`, en los pisos sin jefe el combate asegurado va siempre en la antesala de la salida (`RoomNode.guardian`). Como la salida tiene una sola puerta, esa sala es obligatoria aunque haya ciclos. En el piso del jefe no hay guardián y el combate asegurado se elige como siempre. Cuenta para el mínimo de combates. En consola: `--guardian`.

**Duelo de sala en modo pasillos.** `CorridorPlanner.Plan(map, roomDuels: true)`: el duelo pertenece a la sala de combate; cualquier pasillo que entre en ella puede lanzarlo, se juega en el primero que se cruce y al ganarlo se resuelve la sala (`CorridorPlanner.DuelRoom`). La garantía pasa a ser `MapValidator.EveryPathCrossesCombat`, la misma en los dos modos. En consola: `--duelo-sala`. En el juego, `RunManager` planifica con `roomDuels: true` y `CorridorDuel` decide al entrar según el sentido (`CorridorController.EnteredFromRoomId`). El guardián tiene contenido propio en los dos catálogos (*Balatruc > Mapa > Crear contenido del guardián*).

**Prefabs de sala.** Pivote en el centro del suelo de la celda; mirando hacia +Z, North es la pared del fondo. La pared South se modela normal: la oculta `RoomCamera` (se detecta sola; si algo no debe ocultarse, rellena *Camera Side Renderers* a mano). Un hijo `RoomTransitionTrigger` por cada dirección que admita la forma. La misma forma sirve para cualquier tipo de sala: lo que cambia es el contenido.

**Herramientas.**

- *Balatruc > Mapa > Crear greybox de salas*: crea la sala gris de 4 puertas, el contenido de color por tipo, el catálogo y la configuración.
- *Balatruc > Mapa > Crear prefab de jugador*: crea `Prefabs/Characters/<modelo>.prefab` con `CharacterController`, `ChibiController` (acciones Move y Sprint) y el Animator, a partir del FBX seleccionado (o del chibi).
- *Balatruc > Mapa > Preparar escena abierta*: en Map o Sandbox_Map añade y enlaza `MapBuilder`, `RoomNavigator`, `RoomCamera`, el jugador con `PlayerInteractor` (si no hay uno) y, en las escenas `Sandbox_*`, `MapDebugTool`. En **Boot** añade `RunManager` (con la configuración del mapa) y `Bootstrapper`.
- En Sandbox_Map, `MapDebugTool` crea su propio `RunManager` si no está Boot, así que el flujo es el mismo que en el juego.
- `Tools/MapConsole/` (fuera de `Assets`): `dotnet run -- --semilla 42 --lineas` pinta los pisos y `dotnet run -- --validar 20000` saca estadísticas. Compila el mismo código de `Core/Map`. Con `--type pasillo` pinta y valida la capa de pasillos (`--type sala`, el modo de siempre, es el valor por defecto). Con `--ciclos 0.5 --max-ciclos 2` prueba la regla de ciclos (abajo).
- *Balatruc > Mapa > Crear greybox de pasillo*: `Prefabs/Rooms/Greybox/Corridor_Greybox.prefab` (24 × 5 m, tres capas de fondo), `Content_CorridorDuel` y `Content/Map/CorridorCatalog_Greybox`. No toca las salas. *Preparar escena abierta* lo crea si falta y añade `CorridorNavigator` y `CorridorCamera`.
- *Balatruc > Tutorial > Crear o actualizar el sueño*: todo el tutorial (ver «El tutorial» más abajo).
- *Balatruc > Menú > Crear prefab de opciones y enlazar en MainMenu*: crea `Prefabs/UI/UI_OptionsPanel.prefab`, lo asigna a `MainMenuController` y enlaza `OpenOptions` al objeto «Opciones» de la habitación.
- *Balatruc > Menú > Montar habitación nueva y cinemática en MainMenu*: ajusta el import de `MainMenu_Room.fbx`, crea `Prefabs/Rooms/MainMenu_Room.prefab` (copia del prefab viejo los objetos interactuables y oculta paredes delanteras, puerta y pasillo con `MainMenuRoomParts`), lo pone en MainMenu en lugar de la habitación vieja y crea `CM_Menu`, `CM_Door` y `NewRunCinematic`. También ajusta el import de las animaciones del niño (`nino_unity_mejorado_anims.fbx`: bucles y Bake Into Pose), crea el controller `Art/Characters/Nino/Nino_MainMenu`, el punto `BedSeatPoint`, el cielo de las ventanas (`WindowSky`) y `LightProbes_Room`. Se puede repetir; no hornea la luz. También monta lo de la herramienta siguiente.
- *Balatruc > Menú > Montar créditos (persiana) y salir (cama)*: en `MainMenu_Room.prefab` hace interactuables la persiana y la cama (grupo `Bed` con `ObjectParts`, MeshCollider en cada pieza y el contorno del portátil) y en MainMenu enlaza sus On Click a `OpenCredits` y `QuitGame`. Se puede repetir.

### Dos modos de mapa

El modo se elige en el panel de opciones del menú (`OptionsPanel` → `GameplaySettings.MapLayout`, en PlayerPrefs) y la run lo copia al empezar en `RunState.mapLayout`, así que cambiarlo no afecta a la partida en curso.

| Modo | `MapLayoutMode` | Duelos | Estado |
|---|---|---|---|
| Sala a sala (Isaac) | `RoomToRoom` (0, por defecto) | En salas de combate | Implementado |
| Salas y pasillos (Darkest Dungeon) | `RoomCorridorRoom` (1) | En pasillos | Greybox jugable; duelo provisional (diálogo) |

Los dos modos usan **el mismo `FloorMap`**: misma semilla, mismas salas. `CorridorPlanner.Plan(map)` (Core) lee el piso sin usar rng ni modificarlo y devuelve un `CorridorNode` por conexión, orientado desde la entrada. El duelo de cada sala de combate pasa al pasillo por el que se llega a ella (la sala queda como sala de paso, `IsTransitRoom`), y el pasillo de la sala secreta está oculto y sin duelo. Así se conservan el número de duelos y la garantía de un duelo en la ruta obligatoria. En escena (modo pasillos):

- `RunManager` guarda los pasillos del piso en `RunState.currentCorridors` (llevan estado: visitado y duelo ganado).
- `MapBuilder` coloca las salas igual que siempre y, además, un pasillo por conexión en una zona aparte (`corridorsOrigin`, en fila hacia −Z), todos **a lo largo de X**: Start (−X) da a `fromId` y End (+X) a `toId`, salvo en los pasillos hacia el oeste, que se montan al revés para que la sala del oeste quede a la izquierda (`CorridorController.RoomAt` / `EndFor`). En el pasillo (vista lateral) el personaje solo anda a lo largo de X, sobre la línea de los puntos de aparición, y nunca en profundidad (`ChibiController.LockToLine`; si algo lo empuja de lado, vuelve a la línea). En los pasillos este/oeste, W/S no hacen nada; en los norte/sur recorren el pasillo, así la tecla que se lleva pulsada coincide con el mapa al entrar y al salir. Cada pasillo usa su propio rng visual (`Derive(visualSeed, 1, id)`) para no cambiar las formas de las salas. Las salas de combate se quedan sin contenido.
- `MapBuilder.Navigator` devuelve `CorridorNavigator` en este modo y `RoomNavigator` en el otro. `RoomNavigator` sigue moviendo las salas (`EnterRoom` / `LeaveRoom`) pero deja de escuchar las puertas (`HandlesDoors = false`).
- Cámara: en las salas sigue `RoomCamera` (20°, ortográfica); en el pasillo manda `CorridorCamera` (sigue al jugador en X sin salirse). Las dos van en la misma cámara y con yaw 0, así que las teclas no cambian. `CorridorCamera` puede ser ortográfica o de perspectiva: en perspectiva (el tutorial `Tutorial_PruebaModelos`: 15°, 22° de ángulo de visión) calcula la distancia para ver `visibleWidth` en el plano del pasillo, y el paralaje sale de la profundidad real de cada capa, como en Hollow Knight.
- Zoom: `CameraZoom` (en la misma cámara; lo añade `RoomCamera` o `CorridorCamera` si falta) suma la rueda del ratón al Size que calcula cada una, entre `minSize` (3) y `maxSize` (6,5). Solo con la opción *Zoom con la rueda* activada (`GameplaySettings.WheelZoom`, desactivada por defecto). En el pasillo en perspectiva ese Size es el medio alto visible y solo se puede alejar (la cámara retrocede sin cambiar el ángulo): al acercarse, el marco de nubes de delante taparía el puente.
- `ParallaxLayer` simula el paralaje de las capas de fondo cuando la cámara es ortográfica; en perspectiva no hace nada.
- Mar de nubes del sueño (`DreamCloudField`, tipo `CorridorSea`): capas que se alejan por detrás y por debajo del puente (`DreamCloudSettings.corridorSeaLayers`: Cerca, Media, Honda y Abismo), cada una con su velo de bruma detrás. Está pensado para la cámara de perspectiva.
- Planos de profundidad de los pasillos del sueño (`*_PruebaModelos`), de fondo a cámara: mar de nubes blanco y borroso → objetos lejanos (`SegundaCapa` z 22, `TerceraCapa` z 30) → nubes del horizonte (`Clouds_Fondo`, z 15) → objetos (`PrimeraCapa` z 7,5, `CapaAbajo`) → puente (z 0) → `Delante`: nubes lila y marco de nubes oscuras (`DreamCloudField` tipo `CorridorFront`, `DreamCloudSettings.corridorFrontLayers`; el marco usa `frameMaterials`, siluetas de `Textures/CloudsFrame` hechas en Blender con el color y el desenfoque ya puestos; cada nube de delante lleva un `sortingOrder` fijo, más alto cuanto más cerca, porque las de una fila están en el mismo plano y ordenadas por distancia saltaban al mover la cámara) y objetos cercanos (zonas `Objetos_Arriba` y `Objetos_Abajo` del `DreamDecorationGenerator`). En los pasillos el generador tiene `castShadows` desactivado: los objetos flotan en el vacío y su sombra no caería sobre nada. Lo de `Delante` se coloca en pantalla con el encuadre de `CorridorCamera` (`TryGetDefaultView`) para no tapar el puente, y `CorridorZoomFollow` lo acompaña a medias con el zoom (al alejar, se queda algo atrás sin tapar el puente); las nubes de delante se recolocan solas si cambia la forma de la pantalla, porque con ella cambia la distancia de la cámara. En el pasillo, `CorridorCamera` ordena los transparentes por profundidad (`transparencySortMode = Orthographic`): con la distancia en línea recta, las nubes solapadas cambiaban de orden al recorrer el pasillo. `DreamFlyingCards` (en la raíz del pasillo) hace cruzar una carta por delante de la cámara cada 15–30 s, por arriba o por abajo; no sale con *Reducir movimiento*.
- `CorridorDuel` es un `Interactable`: corta el paso con una barrera y el duelo no empieza al llegar, sino al pulsar Interact (E) delante del rival («Retar al rival», `map.corridor.duel.prompt`). Al ganar resuelve la sala de combate a la que lleva el pasillo.
- Si falta el catálogo de pasillos o el `CorridorNavigator`, `MapBuilder` avisa y juega sala a sala.
- En Sandbox_Map, **P** cambia de modo y empieza la run otra vez.

### El tutorial («El sueño del Truc»)

Es un piso **hecho a mano** que monta el mismo `MapBuilder`, así que funciona en los dos modos de mapa (el de Opciones):

- **Piso:** `Core/Map/TutorialLayout` (4 salas en línea: Sueño → Primer duelo → Corona → Práctica, con puertas Este y Norte). No usa `MapGenerator` ni semilla. Tests: `TutorialLayoutTests`.
- **Salas y pasillos fijos:** `RoomCatalog.FixedRoom` (forma y contenido por id de sala, y contenido de paso para el modo pasillos) y `CorridorCatalog.FixedCorridor` (forma por id de pasillo). Tienen prioridad sobre el azar y están vacíos en los catálogos normales.
- **Run:** `TutorialDirector.Awake` llama a `RunManager.StartTutorial(TutorialLayout.Build())` antes de que construya `MapBuilder`. `RunState.tutorial`: no se guarda, no hay «Crear otro mapa» y abandonarlo no borra la partida guardada.
- **Guion (`Code/Tutorial/`):** `TutorialDirector` cierra las puertas hacia delante hasta resolver la sala (`RoomNode.resolved`), muestra avisos (`TutorialHintView`) y escucha `DuelEvents.Won`. Contenido: `TutorialSign` (carta, enseña la E), `TutorialDuel` (duelo de sala provisional; derrota repetible), `KingPedestal` (Rey), `CompanionPickup` (avión de papel) y, en el pasillo 0→1, `CorridorDuel` con textos del tutorial y derrota. Al ganar la práctica: `TutorialWakeView` (amanecer y carta de la abuela).
- **Flujo:** `GameplaySettings.TutorialCompleted` (PlayerPrefs). Portátil sin partida guardada y sin tutorial hecho → `Bootstrapper.StartTutorial`. Al despertar o saltar → `Bootstrapper.FinishTutorial`: descarga Tutorial, `StartNewRun` y carga Map. Saltar: primer aviso y pausa (`PauseMenu.TutorialSkip`). Volver a verlo: Opciones > *Ver el tutorial*.
- **Plano onírico:** sin paredes visibles. Bordes = colliders sin malla + velo lavanda por proximidad (`BoundaryHint`). Puertas abiertas = marco con haz de luz blanca tenue abajo (`DoorBeam`); cerradas = borde. `DreamFloat` mueve el atrezo. `LastSafeGround` en el jugador: la red contra caídas lo devuelve a su último punto firme.
- **Niebla:** shader `Art/VFX/Niebla/SG_Niebla` (ruido en el plano del quad, bordes suaves y fundido por profundidad; necesita *Depth Texture* en el URP Asset). Cada isla lleva el prefab `Prefabs/VFX/VFX_Niebla` (tres capas tumbadas) y cada pasillo dos capas de pie. `FogLayers` (`Presentation/Vfx/`) cambia velocidad, tamaño y densidad por capa con `MaterialPropertyBlock`, así basta un material por zona. Su inspector (`Editor/FogLayersEditor`) controla toda la niebla del objeto, cada capa y el material.
- **Cámara:** `RoomCamera` con *Follow Player* (35°, 18 m de ancho; apagado por defecto en el juego) y `CorridorCamera` en los pasillos.
- **Generarlo:** *Balatruc > Tutorial > Crear o actualizar el sueño* crea texturas y materiales de la paleta del sueño (Design System §3.7), prefabs (`Prefabs/Rooms/Dream`), catálogos (`Content/Map/Tutorial`) y `Scenes/Tutorial.unity`, y la añade al build. Se puede repetir.
- **Probar:** abre `Scenes/Tutorial` y dale a Play (crea su propio `RunManager` sin guardado). **P** cambia de modo de mapa y repite el tutorial (editor y builds de desarrollo). Sin Boot, al despertar se repite.

**No toques `MapGenerator` para el modo pasillos:** cualquier cambio en cómo consume el rng cambia los pisos del modo sala a sala (`CorridorPlannerTests.Plan_DoesNotChangeTheMap` lo vigila).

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
