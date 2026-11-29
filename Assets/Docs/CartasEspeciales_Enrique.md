# Balatruc · Diseño de Cartas Especiales y Arquetipos (GDD §9.3)

**Autor:** Enrique Castrillo Casado  
**Estado:** Propuesta e Implementación de Núcleo (Core)  
**Rama:** `feature/Enrique-cartas`  

---

## 1. Introducción y Contexto

Conforme al apartado **9.3 (Cartas arquetipo y rarezas)** del Game Design Document (GDD) de Balatruc:
- Existen rarezas: **Comunes**, **Raras** y **Especiales**.
- Existen familias y arquetipos temáticos: **Deportes**, **Juegos de mesa**, **TGC/Anime**, **Videojuegos**, **Juegos de azar** y **Criaturas**.
- Rareza, familia, palo, fuerza y valor de envit son propiedades diferenciadas. Una carta especial puede pertenecer a un palo tradicional o carecer de él, y puede tener reglas y modificadores que alteren la baza, el envit o el duelo.

---

## 2. Catálogo de Cartas Especiales Implementadas

### 2.1. El 50/50 · Todo o nada (`SPC_COIN_FLIP`)
- **Tipo:** Carta especial
- **Familia:** Juegos de azar (`CardFamily.JuegosAzar`)
- **Rareza:** Especial ★ (`CardRarity.Especial`)
- **Palo / Fuerza / Envit:** Sin palo · Fuerza 0 · No cuenta para el envit
- **Texto:** «Lanza una moneda. **Cara:** ganas el duelo al instante. **Cruz:** pierdes la expedición.»
- **Mecánica:** Lanza una moneda al 50% / 50%. En caso de cara, establece victoria inmediata (`SetInstantWin`). En caso de cruz, derrota inmediata (`SetInstantLoss`). Uso único.

### 2.2. Messi · El minuto 90 (`SPC_MESSI_COMEBACK`)
- **Tipo:** Carta especial
- **Familia:** Deportes (`CardFamily.Deportes`)
- **Rareza:** Rara ◆ (`CardRarity.Rara`)
- **Palo / Fuerza / Envit:** Copas · Fuerza equivalente a un 4 (50) · Envit 4
- **Texto:** «Si vas perdiendo el duelo, esta carta **gana automáticamente la baza** al jugarla.»
- **Mecánica:** Comprueba si el poseedor va perdiendo en tantos frente al rival. Si es así, adquiere prioridad de victoria de baza (`AutoWinPower = 999`). Si va empatado o ganando, se compara normalmente como fuerza 50.

### 2.3. Creeper · Sssss... ¡BOOM! (`SPC_CREEPER_EXPLOSION`)
- **Tipo:** Carta especial
- **Familia:** Videojuegos (`CardFamily.Videojuegos`)
- **Rareza:** Rara ◆ (`CardRarity.Rara`)
- **Palo / Fuerza / Envit:** Sin palo · Fuerza 0 · No cuenta para el envit
- **Texto:** «Pierdes esta baza, pero la **siguiente carta del rival** recibe **−3 de fuerza**.»
- **Mecánica:** Fuerza 0 (normalmente cede la baza actual). Aplica al rival una penalización de -3 escalones de fuerza (-15 puntos) consumible en su siguiente jugada.

### 2.4. UNO Reverse · Cambio de papeles (`SPC_UNO_REVERSE`)
- **Tipo:** Carta especial / Modificador
- **Familia:** Juegos de mesa (`CardFamily.JuegosMesa`)
- **Rareza:** Rara ◆ (`CardRarity.Rara`)
- **Palo / Fuerza / Envit:** Modificador de baza · No cuenta para el envit
- **Texto:** «Al jugarla junto a una carta normal, **se invierte la comparación de fuerza** en esa baza: gana la carta de menor fuerza.»
- **Mecánica:** Activa `InvertPowerComparison` en el contexto de la baza. La carta de menor fuerza gana la baza. Las cartas con la misma fuerza siguen empatando (parda).

### 2.5. Ditto · Transformación (`SPC_DITTO_TRANSFORM`)
- **Tipo:** Carta especial
- **Familia:** TGC/Anime · Videojuegos (`CardFamily.TGCAnime`)
- **Rareza:** Rara ◆ (`CardRarity.Rara`)
- **Palo / Fuerza / Envit:** Sin palo · Fuerza variable al copiar · No cuenta para el envit
- **Texto:** «¡Ditto se transforma! Copia la fuerza de la carta normal del rival en esta baza. En caso de empate, se aplican las reglas normales del Truc.»
- **Mecánica:** Copia la fuerza base de la carta rival jugada en la misma baza, provocando un empate directo (parda) resuelto por las reglas clásicas del Truc.

### 2.6. Mario Kart · Caparazón azul (`SPC_BLUE_SHELL`)
- **Tipo:** Carta especial
- **Familia:** Videojuegos (`CardFamily.Videojuegos`)
- **Rareza:** Especial ★ (`CardRarity.Especial`)
- **Palo / Fuerza / Envit:** Sin palo · Fuerza 0 · No cuenta para el envit
- **Texto:** «¡Caparazón azul! Si el rival te aventaja por 3 o más tantos, le restas 2 tantos. Después pierdes esta baza.»
- **Mecánica:** Comprueba si la ventaja del rival es ≥ 3 tantos. Si se cumple, resta 2 tantos del marcador rival (mínimo 0). La carta tiene fuerza 0 y pierde la baza actual.

### 2.7. Sonic · Último anillo (`KING_SONIC_RING`)
- **Tipo:** Rey pasivo / Intervención
- **Familia:** Videojuegos (`CardFamily.Videojuegos`)
- **Rareza:** Especial ★ (`CardRarity.Especial`)
- **Palo / Fuerza / Envit:** No aplica
- **Texto:** «¡Aún te queda un anillo! Una vez por expedición, si pierdes un duelo, repítelo desde 0–0 contra el mismo rival.»
- **Mecánica:** Si el rival alcanza el objetivo de victoria (15 tantos), Sonic se activa una única vez por run, reiniciando el marcador a 0-0 y consumiéndose.

### 2.8. Luffy · Gear Fifth (`SPC_LUFFY_GEAR5`)
- **Tipo:** Carta especial
- **Familia:** TGC/Anime (`CardFamily.TGCAnime`)
- **Rareza:** Especial ★ (`CardRarity.Especial`)
- **Palo / Fuerza / Envit:** Bastos · Fuerza equivalente al 4 (50) · Envit 4
- **Texto:** «¡Gear Fifth! Juega esta carta y vuelve a jugar una de tus cartas normales ya utilizadas en esta mano. Al terminar, ambas cartas quedan descartadas.»
- **Mecánica:** A partir de la segunda baza de una mano, reutiliza la mayor fuerza de entre las cartas normales jugadas por el jugador previamente en esa misma mano.

---

## 3. Arquitectura del Código

1. **`CardModel` (`Assets/_Balatruc/Code/Core/Cards/CardModel.cs`)**:
   - Ampliado para soportar tanto cartas clásicas (retrocompatible al 100%) como especiales (`Id`, `Name`, `Family`, `Rarity`, `HasSuit`, `CountsForEnvit`, `BasePower`, `Modifier`).
2. **`ICardModifier` y `CardModifierBase`**:
   - Ganchos `ModifyPower`, `BeforeTrickComparison` y `OnTrickResolved`.
3. **`TrickContext` (`Assets/_Balatruc/Code/Core/Truc/TrickContext.cs`)**:
   - Proporciona acceso al `ScoreBoard`, penalizaciones de fuerza pendientes (Creeper), inversión de comparación (UNO Reverse), e historial de cartas jugadas en la mano (Luffy).
4. **`TrickResolver` (`Assets/_Balatruc/Code/Core/Truc/TrickResolver.cs`)**:
   - Sobrecarga enriquecida que integra `TrickContext`, invocación de ganchos de cartas especiales, cálculo de modificadores y resolución de victorias instantáneas.
5. **`ScoreBoard` (`Assets/_Balatruc/Code/Core/Truc/ScoreBoard.cs`)**:
   - Añadidos métodos `Subtract`, `SetInstantWin` y `SetInstantLoss`.
6. **`EnvitCalculator` (`Assets/_Balatruc/Code/Core/Cards/EnvitCalculator.cs`)**:
   - Actualizado para ignorar cartas con `CountsForEnvit == false` y computar correctamente combinaciones con cartas especiales con palo.
7. **`SpecialCardCatalog` (`Assets/_Balatruc/Code/Core/Cards/SpecialCardCatalog.cs`)**:
   - Fábrica y catálogo con identificadores estables para lookup rápido por código o desde Unity (`CardData`).
8. **Assets ScriptableObject (`CardData`)**:
   - Generados los 8 `.asset` correspondientes en las subcarpetas de `Assets/_Balatruc/Content/Cards/`.
