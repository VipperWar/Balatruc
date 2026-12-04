# Balatruc · Escena `PartidaCartas`, Reorganización en `_Balatruc` e Integración de Reglas del Truc

**Escena principal:** `Assets/_Balatruc/Scenes/PartidaCartas.unity`  
**Controlador principal:** `Assets/_Balatruc/Code/Combat/PartidaCartasManager.cs`  
**Vistas HUD:** `Assets/_Balatruc/Code/Presentation/Hud/{ScoreBoardView, BetButtonsView, TurnBannerView}.cs`  
**Núcleo de reglas (Core):** `Assets/_Balatruc/Code/Core/{Cards, Truc, AI}/`

---

## 1. Resumen General

Este documento detalla las cuatro grandes tareas realizadas sobre el proyecto y la escena **`PartidaCartas`**:

1. **Tarea 1 — Reorganización de la estructura del proyecto dentro de `Assets/_Balatruc/`**: traslado de todas las carpetas de cartas, imágenes, fondos y limpieza de escenas sueltas fuera de `_Balatruc`, conservando intactos los GUIDs (`.meta`) y actualizando referencias de código y Addressables conforme a `ARCHITECTURE.md`.
2. **Tarea 2 — Integración de las reglas y scripts de `Balatruc.Core` en `PartidaCartas`**: conexión de la escena visual con los scripts de lógica del Truc valencià (`TrucHand`, `BetState`, `ScoreBoard`, `MatchRules`, `TrickResolver`, `TrickPowerTable`, `EnvitCalculator`, `CardModel`, `DeckFactory`, `PlayerAction` e `INpcBrain`/`HeuristicNpcBrain`).
3. **Tarea 3 — Implementación completa del HUD de partida en `PartidaCartas`**: marcador visual de garbanzos (`cigro.png`), panel de botones de apuestas (`Trucar`, `Envit` + visor transparente con el envit actual, `M'en vaig`, `Vull` / `No vull`), anuncios superiores/centrales renderizados por encima de todas las cartas (`sortingOrder = 500`), puntuación final de cada mano (`"0 - 0"`) con resolución diferida del Envit al final de la mano y ocultación por defecto de los botones de prueba superiores.
4. **Tarea 4 — Conexión de los duelos de Mazmorra (`Map`, `Sandbox_Map`, `Tutorial`) con `PartidaCartas`**: sustitución de los placeholders de duelo (`CorridorDuel`, `TutorialDuel`, `FloorExit` en salas `Boss`) por la carga aditiva de la escena `PartidaCartas` mediante `PartidaCartasLauncher`, con configuración de mazos y reyes tanto para el usuario como para el rival (usando automáticamente la baraja española si no se especifica alguno de ellos) y retorno automático a la mazmorra devolviendo el resultado de **Victoria** (`true`) o **Derrota** (`false`).

---

## 2. Tarea 1: Reorganización de Archivos dentro de `Assets/_Balatruc/`

Siguiendo la estructura definida en `ARCHITECTURE.md`, todos los recursos del juego que estaban en la raíz de `Assets/` se han movido dentro de `Assets/_Balatruc/` manteniendo sus archivos `.meta` originales:

| Ubicación anterior (fuera de `_Balatruc`) | Nueva ubicación (dentro de `_Balatruc`) | Contenido |
| :--- | :--- | :--- |
| `Assets/Cartas/espanyola/*.asset` | `Assets/_Balatruc/Content/Cards/espanyola/*.asset` | 22 `CardData` de las cartas jugables del Truc + 4 `CardData` de los Reyes (`Rey_Espadas`, `Rey_Oros`, `Rey_Bastos`, `Rey_Copas`). |
| `Assets/Cartas/{Deportistas, JuegosMesa, Monstruos, TGC&Anime}` | `Assets/_Balatruc/Content/Cards/{Deportistas, JuegosMesa, Monstruos, TGC&Anime}` | Carpetas preparadas para futuras colecciones de cartas. |
| `Assets/Imagenes_Cartas/espanyola/*.png` | `Assets/_Balatruc/Art/Cards/espanyola/*.png` | Sprites de los 4 palos de la baraja española (`01` a `12` de Oros, Copas, Espadas y Bastos) y `reverso.png`. |
| `Assets/Fondos/**` | `Assets/_Balatruc/Art/Cards/Fondos/**` | Texturas de tapete: `Centro/centro.png`, `Lateral/tapete.jpg` y subcarpeta `Juego/`. |
| — *(Nuevo recurso añadido)* | `Assets/_Balatruc/Art/Partida/cigro.png` | Sprite del garbanzo (*cigró*) utilizado para representar cada punto en el marcador de la partida. |
| `Assets/a.unity` y `Assets/a.unity.meta` | *(Eliminados)* | Escena temporal de prueba que estaba suelta en la raíz de `Assets/`. |

### Ajustes adicionales derivados del cambio de rutas
- **`Assets/AddressableAssetsData/AssetGroups/Default Local Group.asset`**: actualizadas las 26 direcciones (`m_Address`) de `Assets/Cartas/espanyola/...` a `Assets/_Balatruc/Content/Cards/espanyola/...`.
- **`Assets/_Balatruc/Code/Combat/PartidaCartasManager.cs`**: actualizada la carga en editor de `reverso.png` a `Assets/_Balatruc/Art/Cards/espanyola/reverso.png` y añadida la referencia a `Assets/_Balatruc/Art/Partida/cigro.png`.
- Eliminados los `.gitkeep` de `Assets/_Balatruc/Art/Cards/` y `Assets/_Balatruc/Content/Cards/` tras poblar ambas carpetas, tal como indica `ARCHITECTURE.md`.

---

## 3. Tarea 2: Conexión de `PartidaCartas` con los Scripts de Reglas (`Balatruc.Core`)

Se han enlazado los scripts de reglas del Truc valencià implementados en `Balatruc.Core` con el flujo visual e interactivo de `PartidaCartasManager`:

### 3.1. Conversión entre `CardData` (CraftCards) y `CardModel` (`Balatruc.Core.Cards`)
- **`PartidaCartasManager.ConvertirCardDataAModelo(CardData)` / `TryConvertirCardDataAModelo`**:
  - Analiza el nombre (`As_Espadas`, `7_Oros`, `3_Bastos`, etc.) y la descripción del `CardData` para construir su `CardModel(Suit, number)` correspondiente.
- **`DeckFactory` (`Assets/_Balatruc/Code/Core/Cards/DeckFactory.cs`)**:
  - Implementados `CreateBaseDeck()` (crea las 22 cartas reglamentarias del Truc: As de espadas, As de bastos y del 3 al 7 de los cuatro palos) y `CreateShuffledDeck(SeededRng rng)`.
  - Añadidos sus tests unitarios en `Assets/_Balatruc/Code/Tests/EditMode/DeckFactoryTests.cs`.

### 3.2. Máquina de estados de la mano (`TrucHand`), turnos y bazas (`TrickResolver`)
- Al repartir 3 cartas al jugador y 3 al rival (`RobarCartas()`), `PartidaCartasManager.InicializarManoTrucActual()` crea los `CardModel` de ambos lados e instancia un nuevo `TrucHand(manoLogicaJugador, manoLogicaRival, openingSide, Rules)`, alternando quién es mano (`_nextOpeningSide`) en cada ronda.
- **Validación de arrastre y caída en `Centro_ZonaJuego` (`DropZone`)**:
  - Se añadió `CustomDropValidator` en `DropZone.cs` conectado a `PartidaCartasManager.ValidarSoltarCartaJugador`.
  - El jugador solo puede arrastrar y soltar una carta en `Centro_ZonaJuego` cuando la partida no ha terminado (`!ScoreBoard.IsFinished`), la mano está esperando acción (`TrucHand.Phase == HandPhase.AwaitingAction`) y es el turno del jugador (`TrucHand.Turn == ScoreBoard.Player`).
  - Al soltar la carta, se invoca `TrucHand.TryApply(PlayerAction.PlayCard(ScoreBoard.Player, indiceJugado))`.

### 3.3. Reglas de apuestas de `Truc` (`BetState`) y de `Envit` (`TrucHand`)
- **Derecho de subida alterno en el Truc (`BetState.cs`)**:
  - Se añadieron `LastCallerSide`, `NextRaiserSide` y `CanSideRaise(int side)`.
  - Cuando un jugador canta **Truc**, solo el rival tiene derecho a responder (**Vull**, **No vull** o subir a **Retruc**).
  - Si el rival acepta el Truc sin subir a Retruc, **el jugador que cantó Truc no puede volver a subir la apuesta por su cuenta** (`CanSideRaise(ScoreBoard.Player) == false`); solo el rival podría cantar **Retruc** más adelante, lo cual devolvería al jugador la opción de subir a **Quatre val** (y después **Joc fora**).
  - Añadido soporte en `TrucHand.TryRaise` para que quien responde a una apuesta pendiente pueda subir directamente al siguiente nivel.
- **Flujo completo de `Envit` y `Torne` (`TrucHand.cs` y `PlayerAction.cs`)**:
  - Añadida sobrecarga `PlayerAction.CallEnvit(int side, EnvitLevel level)`.
  - Implementado `TryOfferEnvit` en `TrucHand`: permite cantar **Envit** (2 puntos) durante la primera baza antes de que se haya resuelto (`CanCallEnvit`), subir a **Torne** (3 puntos), aceptar o rechazar (otorgando 1 punto si se rechaza el Envit inicial o 2 puntos si se rechaza el Torne).
  - `PlayerEnvit` y `OpponentEnvit` se calculan y cachean con las 3 cartas iniciales de la mano mediante `EnvitCalculator.Calculate(...)`, de modo que su valor no se altera a medida que los jugadores lanzan cartas a la mesa.
- **Resolución diferida del Envit al final de la mano**:
  - Aunque el Envit se cante y se acepte/rechace al principio de la mano, **sus puntos se suman y se anuncian al final de la mano** junto con el resultado de la mano de Truc.

### 3.4. IA del Rival (`INpcBrain`, `HeuristicNpcBrain`, `NpcPersonality`)
- Implementados `INpcBrain.cs`, `NpcPersonality.cs` y `HeuristicNpcBrain.cs` en `Assets/_Balatruc/Code/Core/AI/`:
  - **Jugar carta (`SelectCardIndex`)**: si el jugador ya tiró carta en la baza (`CurrentTrickFirstCard`), el rival busca la carta de menor fuerza (`TrickPowerTable.GetPower`) que supere a la del jugador; si no puede ganar, busca empatar (parda), y si no, tira su carta más baja. Si el rival abre la baza, juega su carta más fuerte.
  - **Responder al Truc (`DecideBetResponse`)**: evalúa la fuerza máxima de su mano y las bazas ya ganadas para decidir si rechaza (`Reject`), acepta (`Accept`) o sube la apuesta (`Raise` a `Retruc` / `QuatreVal` / `JocFora`).
  - **Responder al Envit (`DecideEnvitResponse`)**: evalúa su `OpponentEnvit` frente a los umbrales de aceptación (26 para Envit, 28 para Torne).

---

## 4. Tarea 3: Elementos Visuales del HUD en la Escena `PartidaCartas`

Todos los elementos visuales pedidos se encuentran dentro de `Canvas_Partida/Zona_Juego` en `Assets/_Balatruc/Scenes/PartidaCartas.unity`:

### 4.1. Marcador de Puntuación con `cigro.png` (Zona izquierda de `Zona_Juego`)
- **Objeto en escena:** `Canvas_Partida/Zona_Juego/Marcador_Puntuacion_Garbanzos`
- **Script:** `Assets/_Balatruc/Code/Presentation/Hud/ScoreBoardView.cs`
- **Sprite utilizado:** `Assets/_Balatruc/Art/Partida/cigro.png`
- **Funcionamiento y disposición:**
  - **Puntuación del Jugador (`Seccion_Puntos_Jugador`, mitad inferior):** 14 garbanzos distribuidos en **dos columnas verticales de 7** (que se van iluminando de abajo hacia arriba) y el **garbanzo 15 situado encima** de ambas columnas en el centro. Los garbanzos conseguidos tienen un **ligero tinte azul** (`_colorActivoJugador = (0.65, 0.85, 1.0, 1.0)`).
  - **Puntuación del Rival (`Seccion_Puntos_Rival`, mitad superior):** 14 garbanzos distribuidos en **dos columnas verticales de 7** (que se van iluminando de arriba hacia abajo) y el **garbanzo 15 situado debajo** de ambas columnas en el centro. Los garbanzos conseguidos tienen un **ligero tinte rojo** (`_colorActivoRival = (1.0, 0.65, 0.65, 1.0)`).
  - **Garbanzos no conseguidos:** todos los garbanzos que aún no se tienen permanecen siempre visibles con **tinte negro** (`_colorInactivo = (0.08, 0.08, 0.08, 0.92)`).

### 4.2. Botones de Apuestas y Visor de Envit (Esquina inferior derecha de `Zona_Juego`)
- **Objeto en escena:** `Canvas_Partida/Zona_Juego/Panel_Botones_Apuestas`
- **Script:** `Assets/_Balatruc/Code/Presentation/Hud/BetButtonsView.cs`
- **Componentes hijos:**
  1. **`Boton_Trucar`**: color propio naranja (`_colorBotonTrucar`). Muestra dinámicamente `"Trucar"`, `"Retruc"`, `"Quatre val"` o `"Joc fora"` según el nivel actual. Si el jugador ya trucó y el rival solo aceptó (sin subir), se tiñe de **gris** y queda deshabilitado porque la voz la tiene el rival.
  2. **`Boton_Envit`**: color propio azul (`_colorBotonEnvit`). Permite cantar `"Envit"` (o subir a `"Torne"` si el rival cantó Envit). Si ya pasó la primera baza sin envit, si el envit ya se resolvió o si el jugador decidió no seguirlo, se tiñe de **gris** y queda deshabilitado.
  3. **`Rectangulo_Info_Envit` (debajo de `Boton_Envit`)**: rectángulo del mismo color azul que el botón de Envit con **relleno transparente** (`_colorRellenoInfoEnvit`) que muestra siempre de forma directa el envit actual del jugador (`"Envit: X"`). Cuando el envit deja de estar disponible, su borde y relleno también pasan a tinte gris.
  4. **`Boton_MenVaig`**: color propio rojo (`_colorBotonMenVaig`). Permite al jugador retirarse de la mano actual (`Fold`).
  5. **`Contenedor_Respuesta_Apuesta` (`Boton_Vull` y `Boton_NoVull`)**: aparece automáticamente cuando el rival propone una apuesta y el jugador debe aceptar o rechazar.

### 4.3. Textos de Turno, Ganador de Baza/Mano/Partida y Puntuación Final de la Mano
- **Objeto en escena:** `Canvas_Partida/Zona_Juego/Contenedor_Anuncios_Partida`
- **Script:** `Assets/_Balatruc/Code/Presentation/Hud/TurnBannerView.cs`
- **Renderizado por encima de todo:** `Contenedor_Anuncios_Partida` cuenta con un componente `Canvas` propio con `overrideSorting = true` y `sortingOrder = 500` (sin `GraphicRaycaster`), asegurando que los textos se dibujen siempre por encima de todas las cartas de la mesa y de la mano sin bloquear el ratón.
- **Personalización:** todos los textos, fuentes (`_fuentePersonalizada`), tamaños, colores y tiempos están expuestos en el Inspector de `TurnBannerView` y en sus objetos hijos `TextMeshProUGUI`:
  1. **`Banner_TurnoJugador` (Arriba en el centro — Rectángulo morado):**
     - Muestra `"¡Tu turno! Lanza una carta"` cuando le toca al jugador y desaparece más rápido que el resto de textos (`_duracionAvisoTurno = 1.15 s`, o al instante en cuanto el jugador suelta una carta).
  2. **`Banner_AnuncioGanador` (Centro — Rectángulo verde):**
     - Al final de cada baza anuncia quién ganó la baza (`"¡Has ganado la Baza X!"`, `"El Rival gana la Baza X"` o `"¡Baza X en Parda!"`).
     - Al final de cada mano anuncia quién ha ganado la mano y, **si se ha jugado el Envit, añade quién ha ganado el Envit** (por ejemplo: `"¡Has ganado la Mano! · Has ganado el Envit"` o `"¡Has ganado la Mano! · El Rival ha ganado el Envit"`).
     - Al final de la partida (cuando alguien llega a 15 garbanzos) anuncia el ganador de la partida.
  3. **`Banner_PuntuacionFinalMano` (Debajo del centro — Rectángulo amarillo):**
     - Permanece **oculto durante la mano** y **solo se muestra al final de cada mano**.
     - Muestra siempre el formato **`"0 - 0"`** (`_formatoPuntuacionFinalMano = "{0} - {1}"`), donde el primer número son los puntos obtenidos por el usuario en esa mano (incluyendo los puntos del Envit si lo ganó) y el segundo número los puntos obtenidos por el rival en esa mano.

### 4.4. Botones de Prueba Superiores (Ocultos por defecto)
- **Objeto en escena:** `Canvas_Partida/Zona_Juego/Contenedor_Botones_Prueba`
- Se ha desactivado en la escena (`activeSelf = false`) y controlado mediante el campo `_mostrarBotonesPrueba = false` en `PartidaCartasManager.cs`. Todo el código de prueba (`RobarCartas()`, `RobarCartas(6)`, `JugarCartaRival()`, `ConfigurarBotonesPruebaEnEscena()`) se conserva intacto por si se necesita en el futuro.

---

## 5. Tarea 4: Conexión de los Duelos de Mazmorra con `PartidaCartas`

Se han sustituido los diálogos provisionales (placeholders) de las escenas de mazmorra (`Map.unity`, `Sandbox_Map.unity` y `Tutorial.unity`) por el lanzamiento real de la escena **`PartidaCartas`**.

### 5.1. Configuración de Mazos y Reyes de Usuario y Rival (`PartidaCartasSetup.cs`)
- **`ParticipantDeckConfig`**: clase serializable que permite definir para un participante (`MazoJugador` o `MazoRival`):
  - `List<CardData> cartas`: cartas jugables del participante.
  - `List<CardData> reyes`: reyes del participante (hasta 2 reyes).
- **Fallback automático a la baraja española**:
  - En `PartidaCartasManager.AplicarConfiguracionPartidaSiExiste(PartidaCartasSetup)` y `DeckManager.SetStartingDeck(...)`:
    - Si las cartas de un participante (`MazoJugador` o `MazoRival`) no se especifican (`null` o lista vacía), ese participante utiliza automáticamente las **22 cartas de la baraja española** (`_cartasBarajaEspanyola`).
    - Si los reyes no se especifican (`null` o lista vacía), se mantienen los reyes españoles por defecto configurados en la escena (`Rey_Espadas` y `Rey_Oros`).

### 5.2. Lanzamiento Aditivo y Retorno a la Mazmorra (`PartidaCartasLauncher.cs`)
- **`PartidaCartasLauncher.Launch(...)`**:
  - Suspende temporalmente las cámaras, `AudioListener`, `EventSystem` y Canvas raíz de la mazmorra para que no interfieran con la mesa de Truc.
  - Carga `PartidaCartas` en modo aditivo (`LoadSceneMode.Additive`) y la establece como escena activa.
- **`PartidaCartasLauncher.CompleteMatch(bool victoriaJugador)`**:
  - Cuando `PartidaCartasManager` detecta que alguien ha ganado la partida (`ScoreBoard.IsFinished`), muestra el anuncio de fin de partida en la mesa y notifica a `PartidaCartasLauncher`.
  - Tras mostrar el anuncio final, descarga `PartidaCartas`, restaura la cámara/UI/audio de la mazmorra y ejecuta el callback `OnPartidaTerminada(bool victoria)` devolviendo **`true` (Victoria)** si `ScoreBoard.Winner == ScoreBoard.Player` o **`false` (Derrota)** si ganó el rival.

### 5.3. Puntos de la Mazmorra Conectados
1. **`CorridorDuel.cs` (`Assets/_Balatruc/Code/Map/CorridorDuel.cs`)**:
   - Usado en los pasillos con duelo (`Content_CorridorDuel`, `Content_CorridorGuardian`, `Content_CorridorDuel_Dream`).
   - Al entrar en el trigger del rival, bloquea al jugador y lanza `PartidaCartasLauncher.Launch(mazoJugador, mazoRival, ...)`.
   - En caso de **Victoria (`true`)**: resuelve la sala y el pasillo (`Resolve(roomId)`), oculta la barrera y el rival, guarda la run y dispara `DuelEvents.RaiseWon(roomId)`.
   - En caso de **Derrota (`false`)**: ejecuta `Lose(roomId, player)`, dispara `DuelEvents.RaiseLost(roomId)` y devuelve al jugador a la entrada del pasillo.
2. **`TutorialDuel.cs` (`Assets/_Balatruc/Code/Tutorial/TutorialDuel.cs`)**:
   - Usado en los duelos de sala del tutorial (`Content_FirstDuel` y `Content_Practice`).
   - Al interactuar con `E`, lanza `PartidaCartasLauncher.Launch(mazoJugador, mazoRival, ...)`.
   - En caso de **Victoria (`true`)**: ejecuta `Win()` (marca la sala como resuelta, oculta al rival y dispara `DuelEvents.RaiseWon`, avanzando el `TutorialDirector`).
   - En caso de **Derrota (`false`)**: ejecuta `Lose(player)` (dispara `DuelEvents.RaiseLost` y muestra el diálogo de reintento).
3. **`FloorExit.cs` (`Assets/_Balatruc/Code/Map/FloorExit.cs`)**:
   - Usado en la sala del jefe de planta (`Content_Boss`, cuando `IsBoss == true`).
   - Al interactuar con `E` sobre el jefe pendiente, lanza `PartidaCartasLauncher.Launch(mazoJugador, mazoRival, ...)`.
   - En caso de **Victoria (`true`)**: marca la sala del jefe como resuelta (`Room.Node.resolved = true`), guarda la run y dispara `DuelEvents.RaiseWon(roomId)`.
   - En caso de **Derrota (`false`)**: dispara `DuelEvents.RaiseLost(roomId)`.

---

## 6. Mapa Completo de Archivos Creados, Movidos o Modificados

| Ruta del Archivo | Estado | Responsabilidad / Cambios |
| :--- | :---: | :--- |
| `Assets/_Balatruc/Scenes/PartidaCartas.unity` | **Modificado** | Escena de la partida con `Marcador_Puntuacion_Garbanzos` (30 garbanzos con `cigro.png`), `Panel_Botones_Apuestas` (`Boton_Trucar`, `Boton_Envit`, `Rectangulo_Info_Envit`, `Boton_MenVaig`, `Contenedor_Respuesta_Apuesta`), `Contenedor_Anuncios_Partida` (`Banner_TurnoJugador`, `Banner_AnuncioGanador`, `Banner_PuntuacionFinalMano` en Canvas con `sortingOrder = 500`) y `Contenedor_Botones_Prueba` desactivado. |
| `Assets/_Balatruc/Code/Combat/PartidaCartasManager.cs` | **Modificado** | Integración completa con `TrucHand`, `ScoreBoard`, `MatchRules`, `INpcBrain`, conversión `CardData -> CardModel`, turnos automáticos del rival, validación de lanzamiento de cartas, resolución diferida del Envit al final de la mano, carga de mazos/reyes personalizados con fallback a la baraja española (`AplicarConfiguracionPartidaSiExiste`) y retorno a la mazmorra al terminar la partida. |
| `Assets/_Balatruc/Code/Combat/PartidaCartasSetup.cs` | **Implementado** | Estructuras `ParticipantDeckConfig` y `PartidaCartasSetup` para pasar las cartas jugables y los reyes del jugador y del rival al iniciar una partida, junto con el callback `OnPartidaTerminada(bool victoria)`. |
| `Assets/_Balatruc/Code/Combat/PartidaCartasLauncher.cs` | **Implementado** | Servicio de transición Mazmorra ↔ `PartidaCartas` (carga aditiva, suspensión temporal de cámara/UI/audio de la mazmorra, descarga al terminar la partida y devolución del resultado Victoria/Derrota). |
| `Assets/_Balatruc/Code/Map/CorridorDuel.cs` | **Modificado** | Sustituido el diálogo placeholder de pasillo por el lanzamiento de `PartidaCartas` con configuración de mazos/reyes y resolución de Victoria (`Resolve`) o Derrota (`Lose`). |
| `Assets/_Balatruc/Code/Tutorial/TutorialDuel.cs` | **Modificado** | Sustituido el diálogo placeholder de los duelos del tutorial por el lanzamiento de `PartidaCartas` con configuración de mazos/reyes y resolución de Victoria (`Win`) o Derrota (`Lose`). |
| `Assets/_Balatruc/Code/Map/FloorExit.cs` | **Modificado** | Sustituido el diálogo placeholder en salas `Boss` por el lanzamiento de `PartidaCartas` con configuración de mazos/reyes y resolución del jefe al ganar. |
| `Assets/Ace Horizon Studios/CraftCards/Scripts/Managers/DeckManager.cs` | **Modificado** | Añadido `SetStartingDeck(IEnumerable<CardData>, bool)` para cargar y barajar mazos personalizados en tiempo de ejecución. |
| `Assets/_Balatruc/Code/Presentation/Hud/ScoreBoardView.cs` | **Implementado** | Marcador visual de 15 garbanzos del jugador (abajo, 2 columnas de 7 + el 15 encima, tinte azul) y 15 del rival (arriba, 2 columnas de 7 + el 15 debajo, tinte rojo), con tinte negro para los puntos no conseguidos. |
| `Assets/_Balatruc/Code/Presentation/Hud/BetButtonsView.cs` | **Implementado** | Botones de `Trucar`, `Envit` (con rectángulo inferior transparente mostrando `Envit: X`), `M'en vaig` y respuesta `Vull` / `No vull`, con colores propios y tinte gris automático cuando una acción no está disponible. |
| `Assets/_Balatruc/Code/Presentation/Hud/TurnBannerView.cs` | **Implementado** | Anuncios configurables en Inspector con `Canvas` propio (`sortingOrder = 500`): aviso rápido de turno arriba, anuncio central de ganador de baza/mano (+ ganador del Envit)/partida, y puntuación final de la mano (`"0 - 0"`) visible solo al terminar cada mano. |
| `Assets/_Balatruc/Code/Core/Truc/BetState.cs` | **Modificado** | Control de quién cantó por última vez (`LastCallerSide`, `CanSideRaise`) para que solo el rival pueda decidir si sube la apuesta tras un canto de Truc. |
| `Assets/_Balatruc/Code/Core/Truc/TrucHand.cs` | **Modificado** | Soporte completo para `CallEnvit` (`Envit` y `Torne`), aceptación/rechazo de Envit, cacheo del envit inicial de 3 cartas y subida directa de Truc durante `AwaitingBetResponse`. |
| `Assets/_Balatruc/Code/Core/Truc/PlayerAction.cs` | **Modificado** | Sobrecarga `PlayerAction.CallEnvit(int side, EnvitLevel level)` para distinguir entre cantar `Envit` y subir a `Torne`. |
| `Assets/_Balatruc/Code/Core/Cards/DeckFactory.cs` | **Implementado** | Creación y barajado determinista (`SeededRng`) de la baraja base de 22 `CardModel` del Truc valencià. |
| `Assets/_Balatruc/Code/Core/AI/INpcBrain.cs` | **Implementado** | Interfaz de decisión del NPC (`Decide(TrucHand, CardModel)`). |
| `Assets/_Balatruc/Code/Core/AI/HeuristicNpcBrain.cs` | **Implementado** | IA heurística del rival para elegir carta según `TrickPowerTable` y responder/subir apuestas de `Truc` y `Envit`. |
| `Assets/_Balatruc/Code/Core/AI/NpcPersonality.cs` | **Implementado** | Umbrales de fuerza configurables para las decisiones de la IA del rival. |
| `Assets/Ace Horizon Studios/CraftCards/Scripts/Interaction/DropZone.cs` | **Modificado** | Añadido `CustomDropValidator` para rechazar cartas arrastradas fuera de turno o en fase de respuesta de apuesta, devolviéndolas al arco de la mano. |
| `Assets/_Balatruc/Code/Tests/EditMode/DeckFactoryTests.cs` | **Implementado** | Tests unitarios de `DeckFactory` (22 cartas sin duplicados y barajado determinista con semilla). |
| `Assets/_Balatruc/Code/Tests/EditMode/TrucBetAndScoreTests.cs` | **Modificado** | Añadido test `BetState_QuienTrucaNoPuedeVolverASubirSiElRivalSoloAcepta`. |
| `Assets/_Balatruc/Code/Tests/EditMode/TrucHandTests.cs` | **Modificado** | Añadidos tests de flujo de `Envit` y subida a `Torne`. |
| `Assets/_Balatruc/Content/Cards/**` | **Movido** | `ScriptableObjects` (`CardData`) de la baraja española (22 cartas + 4 Reyes) y carpetas de colecciones movidas desde `Assets/Cartas/`. |
| `Assets/_Balatruc/Art/Cards/**` | **Movido** | Sprites de la baraja española (`espanyola/*.png`) y fondos (`Fondos/**`) movidos desde `Assets/Imagenes_Cartas/` y `Assets/Fondos/`. |
| `Assets/_Balatruc/Art/Partida/cigro.png` | **Añadido** | Sprite del garbanzo utilizado por `ScoreBoardView`. |
| `Assets/AddressableAssetsData/AssetGroups/Default Local Group.asset` | **Modificado** | Rutas actualizadas a `Assets/_Balatruc/Content/Cards/espanyola/*.asset`. |
