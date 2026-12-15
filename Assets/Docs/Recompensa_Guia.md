# Balatruc · Guía de la escena `Recompensa`

La escena **`Recompensa`** (`Assets/_Balatruc/Scenes/Recompensa.unity`) centraliza la entrega de **cartas aleatorias y sobres** al jugador desde cualquier punto del juego (victorias en duelos, cofres, eventos, tienda, etc.). Para entregas de cartas concretas sin azar se puede seguir usando `PlayerCardCollection.GiveCard(...)` directamente.

---

## 1. Arquitectura y transición de escenas

- **Carga aditiva sin perder estado (`RewardSceneLauncher`)**:
  Al llamarla desde cualquier escena (`MainMenu`, `Map`, `Sandbox_Map`, `Tutorial`, `Tutorial_PruebaModelos`, etc.), congela de forma síncrona la escena llamante (cámaras, canvas raíz, `EventSystem`, luces, renderers, animadores, partículas, rigidbodies, outlines y fuentes de audio locales) sin desactivar sus objetos raíz ni alterar `Time.timeScale`. Al terminar todas las rondas, descarga `Recompensa` y devuelve el control exactamente al mismo estado.
- **Relevo directo tras ganar una partida (`PartidaCartas → Recompensa → escena origen`)**:
  Si se configura `RecompensaVictoria` en `PartidaCartasSetup` (o en `RunDuel.Launch`), al ganar el duelo se descarga `PartidaCartas` y se abre `Recompensa` manteniendo oculta y congelada la escena desde la que empezó la partida. Al recoger la recompensa se regresa directamente a la escena origen, sin mostrar fotogramas intermedios.
  También funciona si se llama a `RewardSceneLauncher.Launch(...)` mientras `PartidaCartasLauncher.IsActive` sigue activo.
- **Siempre se reciben cartas**: no existen botones de omitir ni saltar; el jugador completa todas las rondas configuradas.

---

## 2. Cómo llamarla

```csharp
using Balatruc.Core.Cards;
using Balatruc.Rewards;
```

### A. Desde cualquier escena (cofres, eventos, tienda, menú, etc.)

```csharp
// Elegir entre 3 cartas aleatorias (1 ronda)
RewardSceneLauncher.Launch(RewardSetup.CreateCardChoice(
    cardsToOffer: 3,
    rounds: 1
));

// Elegir entre 3 sobres de 3 cartas mostrando su palo (por defecto: palos especiales)
RewardSceneLauncher.Launch(RewardSetup.CreateBoosterChoice(
    packsToOffer: 3,
    cardsPerPack: 3,
    showPackSuit: true,
    rounds: 1
));
```

### B. Al ganar una partida de cartas (`RunDuel` o `PartidaCartasSetup`)

```csharp
RunDuel.Launch(
    kind,
    encounterKey,
    mazoJugador,
    mazoRival,
    onFinished: victoria => { /* se ejecuta al volver a la escena origen */ },
    personalidadRival: personalidad,
    recompensaVictoria: RewardSetup.CreateBoosterChoice(
        packsToOffer: 3,
        cardsPerPack: 3,
        showPackSuit: true
    )
);
```

O directamente con `PartidaCartasSetup`:

```csharp
var setup = new PartidaCartasSetup(mazoJugador, mazoRival, onPartidaTerminada)
{
    RecompensaVictoria = RewardSetup.CreateCardChoice(cardsToOffer: 3, rounds: 1)
};
PartidaCartasLauncher.Launch(setup);
```

### C. Desde el Inspector (campo serializable)

`RewardSetup` es `[Serializable]`, por lo que puede añadirse directamente en cualquier `MonoBehaviour` (cofre, NPC, rival, evento):

```csharp
[SerializeField] private RewardSetup recompensa = new RewardSetup();

public void AbrirRecompensa()
{
    RewardSceneLauncher.Launch(recompensa);
}
```

---

## 3. Opciones de personalización (`RewardSetup` y `RewardRoundConfig`)

| Parámetro | Tipo | Qué controla | Por defecto |
| :--- | :--- | :--- | :--- |
| `mode` | `RewardMode` | `ChooseCard` (elegir entre X cartas aleatorias) o `ChooseBoosterPack` (elegir entre X sobres con Y cartas). | `ChooseCard` |
| `rounds` | `int` | Número de rondas consecutivas (ignorado si se usa `customRounds`). Si es `> 1`, muestra la insignia `RONDA X / Y`. | `1` |
| `allowedFamilies` | `List<CardFamily>` | Palos especiales / familias permitidas: `Anime`, `Deportes`, `Criaturas`, `JuegosMesa`, `Videojuegos`, `JuegosAzar`, `Clasica`. Vacío = todas. | Vacío |
| `allowedSuits` | `List<Suit>` | Palos de la baraja española permitidos: `Oros`, `Copas`, `Espadas`, `Bastos`. Vacío = sin restricción. | Vacío |
| `cardsToOffer` | `int` | *(Modo cartas)* Cuántas cartas aleatorias se muestran en la ronda. | `3` |
| `cardsToPick` | `int` | *(Modo cartas)* Cuántas cartas elige el jugador de las ofrecidas. | `1` |
| `packsToOffer` | `int` | *(Modo sobres)* Cuántos sobres se muestran a elegir. | `3` |
| `cardsPerPack` | `int` | *(Modo sobres)* Cuántas cartas contiene cada sobre. | `3` |
| `cardsToPickFromPack` | `int` | *(Modo sobres)* `0` (o `>= cardsPerPack`) = el jugador recibe **todas** las cartas del sobre. Un valor `1..cardsPerPack-1` = el jugador elige solo esa cantidad de cartas del sobre abierto. | `0` (todas) |
| `showPackSuit` | `bool` | *(Modo sobres)* `true` muestra icono, color y nombre del palo; `false` los oculta como sobre **Misterioso** (`?`). | `true` |
| `packGrouping` | `RewardPackGrouping` | *(Modo sobres)* `Auto`, `BySpecialFamily` o `BySpanishSuit` (ver sección 4). | `Auto` |
| `includeKings` | `bool` | Permite que aparezcan cartas de tipo Rey en las ofertas aleatorias. | `true` |
| `includeClassicSpanishCards` | `bool` | Incluye cartas clásicas de la baraja española además de las especiales. | `false` |
| `grantToCollection` | `bool` | Si es `true`, añade automáticamente las cartas obtenidas a `PlayerCardCollection` y guarda en disco. Si es `false` (p. ej. tutorial), solo las entrega en `OnCompleted`. | `true` |
| `titleOverride` | `string` | Título personalizado opcional para la cabecera. Si está vacío se genera automáticamente. | `""` |
| `customRounds` | `List<RewardRoundConfig>` | Si contiene elementos, ejecuta cada ronda en orden con su propia configuración independiente (permite mezclar sobres y cartas). | Vacío |
| `Seed` | `int?` | Semilla opcional para generación determinista. | `null` |
| `CustomCatalogOverride` | `IReadOnlyList<CardData>` | Catálogo alternativo opcional (útil para pools a medida o pruebas). | `null` |
| `OnCompleted` | `Action<IReadOnlyList<CardData>>` | Callback invocado al regresar a la escena origen con todas las cartas obtenidas en todas las rondas. | `null` |

---

## 4. Palos y logos en sobres (`RewardPackGrouping`)

En Balatruc la mayoría de recompensas entregan **cartas especiales**, por lo que `packGrouping = RewardPackGrouping.Auto` sigue estas reglas:

1. **Sin filtros (`allowedFamilies` y `allowedSuits` vacíos, `includeClassicSpanishCards = false`)**: agrupa los sobres por los **4 palos especiales principales** (`Anime`, `Deportes`, `Criaturas`, `JuegosMesa`) con sus logos dedicados.
2. **Con `allowedFamilies` relleno**: agrupa los sobres por esas familias y muestra sus logos especiales.
3. **Con `allowedSuits` relleno (y `allowedFamilies` vacío)**: agrupa los sobres por los palos españoles indicados (`Oros`, `Copas`, `Espadas`, `Bastos`) y muestra sus logos clásicos.
4. **Sin filtros y con `includeClassicSpanishCards = true`**: mezcla sobres de palos especiales y sobres de palos clásicos españoles.
5. **`BySpecialFamily` / `BySpanishSuit`**: fuerza explícitamente la agrupación y el tipo de logo mostrado.

Los sprites de todos los palos viven en `Assets/_Balatruc/Art/Cards/Fondos/Palos/` y se enlazan centralmente en `Assets/_Balatruc/Resources/CardTooltipAssets.asset` (vía `Balatruc > Cartas > Configurar ventana de ayuda (Tooltip)` o `Balatruc > Recompensas > Montar escena Recompensa`):

- Palos especiales: `logo_anime.png`, `logo_deportes.png`, `logo_criaturas.png`, `logo_juegos_mesa.png`.
- Palos españoles: `logo_oros.png`, `logo_copas.png`, `logo_espadas.png`, `logo_bastos.png`.

---

## 5. Ejemplos frecuentes

### 5.1. Elegir 1 carta entre 3 de Anime o Criaturas (2 rondas)

```csharp
RewardSceneLauncher.Launch(RewardSetup.CreateCardChoice(
    cardsToOffer: 3,
    rounds: 2,
    allowedFamilies: new[] { CardFamily.Anime, CardFamily.Criaturas },
    onCompleted: cartas => Debug.Log($"Obtenidas {cartas.Count} cartas.")
));
```

### 5.2. Elegir entre 3 sobres de 3 cartas de palos especiales (te llevas las 3 del sobre)

```csharp
RewardSceneLauncher.Launch(RewardSetup.CreateBoosterChoice(
    packsToOffer: 3,
    cardsPerPack: 3,
    showPackSuit: true,
    rounds: 1
));
```

### 5.3. Sobres misteriosos de palos españoles, eligiendo solo 1 carta de 4 (estilo Balatro)

```csharp
RewardSceneLauncher.Launch(RewardSetup.CreateBoosterChoice(
    packsToOffer: 2,
    cardsPerPack: 4,
    cardsToPickFromPack: 1,
    showPackSuit: false,
    rounds: 2,
    allowedSuits: new[] { Suit.Oros, Suit.Espadas }
));
```

### 5.4. Rondas mixtas (Ronda 1: sobre misterioso, Ronda 2: elegir 1 de 4 cartas de Deportes)

```csharp
RewardSceneLauncher.Launch(RewardSetup.CreateCustomRounds(
    new[]
    {
        new RewardRoundConfig
        {
            mode = RewardMode.ChooseBoosterPack,
            packsToOffer = 3,
            cardsPerPack = 3,
            showPackSuit = false
        },
        new RewardRoundConfig
        {
            mode = RewardMode.ChooseCard,
            cardsToOffer = 4,
            cardsToPick = 1,
            allowedFamilies = new[] { CardFamily.Deportes },
            titleOverride = "ELIGE UN DEPORTISTA"
        }
    },
    onCompleted: cartas => Debug.Log($"Total obtenidas: {cartas.Count}")
));
```

---

## 6. Audio, interacción y pruebas en el Editor

- **Música**: `MusicPlayer` detecta automáticamente la escena `Recompensa` con máxima prioridad, realiza fundido cruzado a `AudioLibrary.rewardMusic` (`Assets/_Balatruc/Audio/Music/recompensa.mp3`) y vuelve a la música previa al cerrarla.
- **Efectos de sonido**: reutiliza los mismos SFX de `PartidaCartas` mediante `SfxPlayer` (`PlayCardShuffle`, `PlayDealCard`, `PlayTossCard`, `PlayButtonClick` y `PlayHandVictory`).
- **Interacción**:
  - **Sobres**: se abren arrastrando la pestaña superior hasta el umbral de rasgado (mecánica adaptada de `CraftCards.Demo.BoosterPack`) o haciendo clic directo sobre el sobre.
  - **Cartas**: se reparten boca abajo y se giran en 3D con `CraftCards.CardFlipper` usando el reverso español; clic derecho o mantener el cursor 2 segundos abre `CardTooltipView`.
- **Herramientas de Editor (`Assets/_Balatruc/Code/Editor/RewardSceneSetup.cs`)**:
  - `Balatruc > Recompensas > Montar escena Recompensa`: actualiza `CardDataCatalog`, `CardTooltipAssets`, `AudioLibrary`, regenera `Recompensa.unity` y la asegura en Build Settings.
  - `Balatruc > Recompensas > Probar (Play) > ...`: atajos para lanzar pruebas en Play Mode encima de cualquier escena activa.
  - También puedes abrir `Recompensa.unity` directamente, ajustar `Standalone Preview Setup` en el componente `RewardSceneController` de `RecompensaManager` y pulsar Play.

---

## 7. Mapa de archivos relacionados

| Archivo | Responsabilidad |
| :--- | :--- |
| `Assets/_Balatruc/Scenes/Recompensa.unity` | Escena 2D de recompensas (en Build Settings). |
| `Assets/_Balatruc/Code/Rewards/RewardSetup.cs` | Configuración (`RewardSetup`, `RewardRoundConfig`, `RewardMode`, `RewardPackGrouping`). |
| `Assets/_Balatruc/Code/Rewards/RewardCardPool.cs` | Filtrado por palos/familias, agrupación de sobres y reparto sin duplicados. |
| `Assets/_Balatruc/Code/Rewards/RewardSceneLauncher.cs` | Carga aditiva, congelado/restauración de escena y relevo tras partidas ganadas. |
| `Assets/_Balatruc/Code/Rewards/RewardSceneController.cs` | Orquestador de rondas, reparto/volteo de cartas, selección y entrega a colección. |
| `Assets/_Balatruc/Code/Rewards/RewardBoosterPackView.cs` | Vista interactiva de sobre (rasgado por arrastre o clic, logo de palo o misterioso). |
| `Assets/_Balatruc/Code/Editor/RewardSceneSetup.cs` | Generador de escena, enlace de música y menús de prueba. |
| `Assets/_Balatruc/Code/Tests/EditMode/RewardPoolTests.cs` | Pruebas unitarias de filtrado, sobres, rondas y logos. |
