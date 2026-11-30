# Balatruc · Implementación de Cartas Especiales y Familias Temáticas (GDD §9.3)

**Responsable:** Enrique Castrillo Casado  
**Rama:** `feature/Enrique-cartas` (creada a partir de la última versión actualizada de `feature/partida`)  
**Fecha:** 29 de noviembre de 2026  

---

## 1. Resumen de la Tarea

Implementación del sistema de **cartas especiales y arquetipos** asignado a Enrique en el apartado 2.1 / 2.2 del GDD (*Creaciones mecánicas especiales: Modificaciones de cartas base y Creación de cartas nuevas en función de arquetipos: Deportes, Juego de mesa, Anime, Criaturas, Videojuegos y Azar*).

Se han incorporado 16 cartas especiales y arquetipos procedentes de las propuestas de diseño y del brainstorming oficial:
1. `SPC_COIN_FLIP` (El 50/50 · Todo o nada)
2. `SPC_MESSI_COMEBACK` (Messi · El minuto 90)
3. `SPC_CREEPER_EXPLOSION` (Creeper · Sssss... ¡BOOM!)
4. `SPC_UNO_REVERSE` (UNO Reverse · Cambio de papeles)
5. `SPC_DITTO_TRANSFORM` (Ditto · Transformación)
6. `SPC_BLUE_SHELL` (Mario Kart · Caparazón azul)
7. `KING_SONIC_RING` (Sonic · Último anillo)
8. `SPC_LUFFY_GEAR5` (Luffy · Gear Fifth)
9. `DEP_JORDAN_CLUTCH` (Michael Jordan · El último tiro)
10. `DEP_ALCARAZ_RETURN` (Carlos Alcaraz · El resto)
11. `MON_KITSUNE_DISGUISE` (Kitsune · Nueve disfraces)
12. `JM_LADRON_CATAN` (Ladrón de Catán · Interferencia)
13. `JM_UNO_PLUS4` (UNO +4 · Comer 4)
14. `SPC_BLACK_LOTUS` (Loto Negro · Poder prestado)
15. `TGC_LEEROY_JENKINS` (Leeroy Jenkins · Entrada sin plan)
16. `KING_MUHAMMAD_ALI` (Muhammad Ali · Encajar y responder)

---

## 2. Cambios en el Núcleo (Core)

- **`CardFamily` (`Assets/_Balatruc/Code/Core/Cards/CardFamily.cs`)**:
  - Enum con familias temáticas: `Clasica`, `Criaturas`, `Deportes`, `JuegosMesa`, `TGCAnime`, `Videojuegos`, `JuegosAzar`.
- **`CardRarity` (`Assets/_Balatruc/Code/Core/Cards/CardRarity.cs`)**:
  - Enum con rarezas: `Comun`, `Rara`, `Especial`.
- **`CardModel` (`Assets/_Balatruc/Code/Core/Cards/CardModel.cs`)**:
  - Adaptado para soportar tanto cartas clásicas (100% retrocompatible con tests previos) como especiales (`Id`, `Name`, `Family`, `Rarity`, `HasSuit`, `CountsForEnvit`, `BasePower`, `Modifier`).
- **`ICardModifier` y `CardModifierBase`**:
  - Contrato con ganchos de ejecución: `ModifyPower`, `BeforeTrickComparison` y `OnTrickResolved`.
- **Modificadores específicos en `Assets/_Balatruc/Code/Core/Cards/Special/`**:
  - `CoinFlipModifier.cs`: resolución 50/50 cara (victoria instantánea) y cruz (derrota).
  - `MessiComebackModifier.cs`: auto-victoria de baza al ir por detrás en el marcador.
  - `CreeperExplosionModifier.cs`: penalización diferida de -3 niveles de fuerza para la próxima carta rival.
  - `UnoReverseModifier.cs`: inversión de comparación de fuerza (la menor gana).
  - `DittoTransformModifier.cs`: copia la fuerza de la carta rival para provocar empate o desempate estándar.
  - `BlueShellModifier.cs`: resta 2 puntos al rival si la desventaja es ≥ 3 tantos.
  - `SonicRingModifier.cs`: reinicia el marcador a 0-0 una única vez tras confirmarse la derrota.
  - `LuffyGearFifthModifier.cs`: reutiliza la fuerza de la mejor carta normal jugada en bazas anteriores de la mano.
- **`SpecialCardCatalog` (`Assets/_Balatruc/Code/Core/Cards/SpecialCardCatalog.cs`)**:
  - Catálogo central para registro, instanciación y búsqueda por ID de todas las cartas especiales.
- **`TrickContext` (`Assets/_Balatruc/Code/Core/Truc/TrickContext.cs`)**:
  - Estado contextual de la baza: acceso a marcador (`ScoreBoard`), penalizaciones acumuladas, histórico de cartas jugadas e inversión de fuerza.
- **`TrickResolver` (`Assets/_Balatruc/Code/Core/Truc/TrickResolver.cs`)**:
  - Soporte de resolución con `TrickContext`, invocación secuencial de modificadores y soporte de victorias/derrotas inmediatas.
- **`ScoreBoard` (`Assets/_Balatruc/Code/Core/Truc/ScoreBoard.cs`)**:
  - Métodos añadidos: `Subtract`, `SetInstantWin` y `SetInstantLoss`.
- **`EnvitCalculator` (`Assets/_Balatruc/Code/Core/Cards/EnvitCalculator.cs`)**:
  - Filtra cartas que no participan en el envit (`CountsForEnvit == false`) y calcula combinaciones correctas con especiales que poseen palo.
- **`TrucHand` (`Assets/_Balatruc/Code/Core/Truc/TrucHand.cs`)**:
  - Admite `TrickContext` opcional en constructor y gestiona victorias instantáneas producidas durante la baza.

---

## 3. Integración con CraftCards y Assets

- **`PartidaCartasManager.TryConvertirCardDataAModelo`**:
  - Consulta `SpecialCardCatalog.TryGet(data.id)` y `data.name` para instanciar el modelo lógico correspondiente.
- **Creación de ScriptableObjects `CardData` (`.asset` y `.meta`)**:
  - `Assets/_Balatruc/Content/Cards/Deportistas/SPC_MESSI_COMEBACK.asset`
  - `Assets/_Balatruc/Content/Cards/JuegosMesa/SPC_UNO_REVERSE.asset`
  - `Assets/_Balatruc/Content/Cards/TGC&Anime/SPC_DITTO_TRANSFORM.asset`
  - `Assets/_Balatruc/Content/Cards/TGC&Anime/SPC_LUFFY_GEAR5.asset`
  - `Assets/_Balatruc/Content/Cards/Videojuegos/SPC_CREEPER_EXPLOSION.asset`
  - `Assets/_Balatruc/Content/Cards/Videojuegos/SPC_BLUE_SHELL.asset`
  - `Assets/_Balatruc/Content/Cards/Videojuegos/KING_SONIC_RING.asset`
  - `Assets/_Balatruc/Content/Cards/JuegosAzar/SPC_COIN_FLIP.asset`

---

## 4. Pruebas Unitarias (EditMode)

Añadido `Assets/_Balatruc/Code/Tests/EditMode/SpecialCardsTests.cs` cubriendo exhaustivamente:
- Integridad y metadatos de las cartas en `SpecialCardCatalog`.
- Envit con cartas especiales con y sin palo.
- Activación de remontada con Messi (ganando vs perdiendo).
- Penalización diferida de Creeper.
- Inversión de comparación con UNO Reverse.
- Copia de fuerza de Ditto y producción de parda.
- Resta de tantos con Caparazón azul (con ventaja suficiente y sin ventaja).
- Lanzamiento de moneda 50/50 determinista (victoria y derrota).
- Reutilización de fuerza con Luffy Gear Fifth.
- Intervención de rescate de Sonic y consumo único.
