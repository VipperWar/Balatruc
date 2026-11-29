# Balatruc · Cartas Especiales y Arquetipos (GDD §9.3)

**Autor:** Enrique Castrillo Casado  
**Rama:** `feature/Enrique-cartas`  
**Fecha de entrega:** 29 de noviembre de 2026  

---

## 1. Resumen de la Implementación

En cumplimiento con el reparto de tareas del **Game Design Document (GDD §2.1 y §2.2)** y el sistema de arquetipos y rarezas (**GDD §9.3**), se ha diseñado e implementado el sistema de **cartas especiales** de Balatruc en la capa lógica pura `Balatruc.Core` y su integración en `CraftCards` / `PartidaCartasManager`.

El sistema añade:
- Soporte para **familias temáticas**: `Deportes`, `Juegos de mesa`, `TGC/Anime`, `Videojuegos`, `Juegos de azar`, `Criaturas` y `Clásica`.
- Soporte para **rarezas**: `Común`, `Rara` y `Especial`.
- Ganchos de ejecución modulares (`ICardModifier`) para modificar fuerza efectiva en baza, alterar reglas de comparación y desencadenar efectos tras resolver bazas o duelos.
- Gestión de cartas especiales sin palo tradicional y exclusión del cálculo del Envit cuando proceda.
- Batería completa de pruebas unitarias EditMode (`SpecialCardsTests.cs`).
- 8 ScriptableObjects `CardData` de CraftCards generados en `Assets/_Balatruc/Content/Cards/`.

---

## 2. Catálogo de Cartas Especiales Implementadas

### 1. El 50/50 · Todo o nada
- **ID:** `SPC_COIN_FLIP`
- **Familia:** Juegos de azar (`CardFamily.JuegosAzar`)
- **Rareza:** Especial ★ (`CardRarity.Especial`)
- **Palo / Envit:** Sin palo · Fuerza 0 · No cuenta para el envit
- **Descripción:** *«Lanza una moneda. Cara: ganas el duelo al instante. Cruz: pierdes la expedición.»*
- **Lógica implementada:** Al resolver la baza en `CoinFlipModifier`, lanza una moneda mediante RNG (`50% / 50%`). Si sale cara, adjudica la victoria instantánea del duelo (`ScoreBoard.SetInstantWin`). Si sale cruz, derrota inmediata de la run (`ScoreBoard.SetInstantLoss`). Consumible de un solo uso.

---

### 2. Messi · El minuto 90
- **ID:** `SPC_MESSI_COMEBACK`
- **Familia:** Deportes (`CardFamily.Deportes`)
- **Rareza:** Rara ◆ (`CardRarity.Rara`)
- **Palo / Envit:** Copas · Fuerza 4 (50) · Envit 4
- **Descripción:** *«Si vas perdiendo el duelo, esta carta gana automáticamente la baza al jugarla.»*
- **Lógica implementada:** `MessiComebackModifier.ModifyPower` evalúa el marcador del duelo en `TrickContext`. Si el jugador tiene menos tantos que el rival, otorga fuerza máxima de baza (`AutoWinPower = 999`), ganando automáticamente la baza. Si va ganando o empatado, compite con su fuerza base normal (50).

---

### 3. Creeper · Sssss... ¡BOOM!
- **ID:** `SPC_CREEPER_EXPLOSION`
- **Familia:** Videojuegos (`CardFamily.Videojuegos`)
- **Rareza:** Rara ◆ (`CardRarity.Rara`)
- **Palo / Envit:** Sin palo · Fuerza 0 · No cuenta para el envit
- **Descripción:** *«Pierdes esta baza, pero la siguiente carta del rival recibe −3 de fuerza.»*
- **Lógica implementada:** En `CreeperExplosionModifier.OnTrickResolved`, tras ceder la baza con fuerza 0, coloca un estado de penalización pendiente en `TrickContext` para el rival. La próxima carta que juegue el rival sufre una reducción de 15 puntos (3 escalones de jerarquía del Truc) antes de compararse.

---

### 4. UNO Reverse · Cambio de papeles
- **ID:** `SPC_UNO_REVERSE`
- **Familia:** Juegos de mesa (`CardFamily.JuegosMesa`)
- **Rareza:** Rara ◆ (`CardRarity.Rara`)
- **Palo / Envit:** Modificador de baza · No cuenta para el envit
- **Descripción:** *«Al jugarla junto a una carta normal, se invierte la comparación de fuerza en esa baza: gana la carta de menor fuerza.»*
- **Lógica implementada:** En `UnoReverseModifier.BeforeTrickComparison`, activa `InvertPowerComparison = true` en el contexto. `TrickResolver` invierte la comparación: la carta con menor fuerza gana la baza. Las cartas con igual fuerza continúan resolviéndose como parda.

---

### 5. Ditto · Transformación
- **ID:** `SPC_DITTO_TRANSFORM`
- **Familia:** TGC/Anime · Videojuegos (`CardFamily.TGCAnime`)
- **Rareza:** Rara ◆ (`CardRarity.Rara`)
- **Palo / Envit:** Sin palo · Fuerza variable · No cuenta para el envit
- **Descripción:** *«¡Ditto se transforma! Copia la fuerza de la carta normal del rival en esta baza. En caso de empate, se aplican las reglas normales del Truc.»*
- **Lógica implementada:** `DittoTransformModifier.ModifyPower` detecta la carta comprometida por el rival y copia exactamente su fuerza base. Esto provoca un empate en la baza (parda), resolviéndose por las reglas de desempate tradicionales del Truc.

---

### 6. Mario Kart · Caparazón azul
- **ID:** `SPC_BLUE_SHELL`
- **Familia:** Videojuegos (`CardFamily.Videojuegos`)
- **Rareza:** Especial ★ (`CardRarity.Especial`)
- **Palo / Envit:** Sin palo · Fuerza 0 · No cuenta para el envit
- **Descripción:** *«¡Caparazón azul! Si el rival te aventaja por 3 o más tantos, le restas 2 tantos. Después pierdes esta baza.»*
- **Lógica implementada:** En `BlueShellModifier.OnTrickResolved`, si la diferencia de puntos a favor del rival es ≥ 3, resta 2 tantos del marcador rival mediante `ScoreBoard.Subtract(opponentSide, 2)` (sin bajar de 0). La baza se pierde al tener fuerza 0.

---

### 7. Sonic · Último anillo
- **ID:** `KING_SONIC_RING`
- **Familia:** Videojuegos (`CardFamily.Videojuegos`)
- **Rareza:** Especial ★ (`CardRarity.Especial`)
- **Palo / Envit:** Rey pasivo / Rescate
- **Descripción:** *«¡Aún te queda un anillo! Una vez por expedición, si pierdes un duelo, repítelo desde 0–0 contra el mismo rival.»*
- **Lógica implementada:** Al confirmarse la derrota en un duelo (el rival alcanza 15 tantos), el pasivo `SonicRingModifier.TryRescue` interviene: reinicia el marcador del duelo a 0–0 y se consume para el resto de la run (1 activación por expedición).

---

### 8. Luffy · Gear Fifth
- **ID:** `SPC_LUFFY_GEAR5`
- **Familia:** TGC/Anime (`CardFamily.TGCAnime`)
- **Rareza:** Especial ★ (`CardRarity.Especial`)
- **Palo / Envit:** Bastos · Fuerza 4 (50) · Envit 4
- **Descripción:** *«¡Gear Fifth! Juega esta carta y vuelve a jugar una de tus cartas normales ya utilizadas en esta mano. Al terminar, ambas cartas quedan descartadas.»*
- **Lógica implementada:** A partir de la segunda baza de una mano, `LuffyGearFifthModifier.ModifyPower` inspecciona las cartas normales jugadas por el jugador en bazas anteriores de la misma mano (registradas en `TrickContext`) y adopta la fuerza de la más alta (ej. reutilizando la fuerza 100 de un As de Espadas jugado en la primera baza).

---

## 3. Estructura de Archivos Añadidos y Modificados

```
Assets/
├── Docs/
│   ├── CHANGELOG_Enrique_CartasEspeciales.md   # Registro de cambios detallado
│   └── CartasEspeciales_Enrique.md             # Especificación completa de diseño
├── _Balatruc/
│   ├── Code/
│   │   ├── Core/Cards/
│   │   │   ├── CardFamily.cs                   # Enum de familias/arquetipos
│   │   │   ├── CardRarity.cs                   # Enum de rarezas
│   │   │   ├── CardModel.cs                    # Modelo lógico ampliado (retrocompatible)
│   │   │   ├── ICardModifier.cs                # Contrato de modificadores
│   │   │   ├── CardModifierBase.cs             # Clase base de modificadores
│   │   │   ├── SpecialCardCatalog.cs           # Catálogo central y fábricas
│   │   │   ├── TrickPowerTable.cs              # Tabla de fuerza con soporte para cartas especiales
│   │   │   ├── EnvitCalculator.cs              # Cálculo de envit filtrando cartas sin palo
│   │   │   └── Special/
│   │   │       ├── CoinFlipModifier.cs         # El 50/50
│   │   │       ├── MessiComebackModifier.cs    # Messi Minuto 90
│   │   │       ├── CreeperExplosionModifier.cs # Creeper
│   │   │       ├── UnoReverseModifier.cs       # UNO Reverse
│   │   │       ├── DittoTransformModifier.cs   # Ditto
│   │   │       ├── BlueShellModifier.cs        # Caparazón Azul
│   │   │       ├── SonicRingModifier.cs        # Sonic Último Anillo
│   │   │       └── LuffyGearFifthModifier.cs   # Luffy Gear 5
│   │   ├── Core/Truc/
│   │   │   ├── ScoreBoard.cs                   # Añadidos Subtract, SetInstantWin, SetInstantLoss
│   │   │   ├── TrickContext.cs                 # Contexto de resolución de baza y duelo
│   │   │   ├── TrickResolver.cs                # Sobrecarga contextual de resolución
│   │   │   └── TrucHand.cs                     # Soporte de TrickContext y fin instantáneo
│   │   ├── Combat/
│   │   │   └── PartidaCartasManager.cs         # Mapeo de CardData de CraftCards a SpecialCardCatalog
│   │   └── Tests/EditMode/
│   │       └── SpecialCardsTests.cs            # Batería de 10 pruebas unitarias EditMode
│   └── Content/Cards/
│       ├── Deportistas/SPC_MESSI_COMEBACK.asset
│       ├── JuegosMesa/SPC_UNO_REVERSE.asset
│       ├── TGC&Anime/
│       │   ├── SPC_DITTO_TRANSFORM.asset
│       │   └── SPC_LUFFY_GEAR5.asset
│       ├── Videojuegos/
│       │   ├── SPC_CREEPER_EXPLOSION.asset
│       │   ├── SPC_BLUE_SHELL.asset
│       │   └── KING_SONIC_RING.asset
│       └── JuegosAzar/SPC_COIN_FLIP.asset
└── CARTAS_ESPECIALES.md                        # Este documento en la raíz
```
