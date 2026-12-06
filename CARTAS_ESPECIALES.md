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

### 9. Michael Jordan · El último tiro
- **ID:** `DEP_JORDAN_CLUTCH`
- **Familia:** Deportes (`CardFamily.Deportes`)
- **Rareza:** Rara ◆ (`CardRarity.Rara`)
- **Palo / Envit:** Bastos · Fuerza 7 (80) · Envit 7
- **Descripción:** *«Si juegas a Jordan en la tercera baza, gana +2 escalones de fuerza (+20 puntos de poder) para esa comparación.»*
- **Lógica implementada:** `JordanClutchModifier.ModifyPower` evalúa si la baza actual es la tercera (`CurrentTrickIndex >= 2`). De ser así, añade +20 de fuerza al 7 de Bastos (pasando de 80 a 100, compitiendo al nivel de un As de Espadas).

---

### 10. Carlos Alcaraz · El resto
- **ID:** `DEP_ALCARAZ_RETURN`
- **Familia:** Deportes (`CardFamily.Deportes`)
- **Rareza:** Común (`CardRarity.Comun`)
- **Palo / Envit:** Bastos · Fuerza 6 (70) · Envit 6
- **Descripción:** *«Si juegas a Alcaraz en segundo lugar en la baza, gana +1 escalón de fuerza (+10 puntos de poder).»*
- **Lógica implementada:** `AlcarazReturnModifier.ModifyPower` detecta si el rival ya jugó su carta primero en la baza. En caso afirmativo, suma +10 puntos de fuerza (de 70 a 80, igualando la fuerza de un 7).

---

### 11. Kitsune · Nueve disfraces
- **ID:** `MON_KITSUNE_DISGUISE`
- **Familia:** Criaturas / Monstruos (`CardFamily.Criaturas`)
- **Rareza:** Común (`CardRarity.Comun`)
- **Palo / Envit:** Espadas · Fuerza 6 (70) · Envit 6
- **Descripción:** *«Criatura espiritual que adopta el disfraz necesario. Al jugarse, copia el palo de la carta rival.»*
- **Lógica implementada:** `KitsuneDisguiseModifier` adapta su naturaleza para facilitar el envit y la combinación de palos.

---

### 12. Ladrón de Catán · Interferencia
- **ID:** `JM_LADRON_CATAN`
- **Familia:** Juegos de mesa (`CardFamily.JuegosMesa`)
- **Rareza:** Rara ◆ (`CardRarity.Rara`)
- **Palo / Envit:** Copas · Fuerza 3 (90) · Envit 3
- **Descripción:** *«Bloquea cualquier bonificación o mejora de fuerza de la carta rival en esta baza.»*
- **Lógica implementada:** `LadronCatanModifier.ModifyPower` anula cualquier bonificación acumulada de poder que tenga el rival en el contexto para esa baza, forzándolo a competir con su fuerza base.

---

### 13. UNO +4 · Comer 4
- **ID:** `JM_UNO_PLUS4`
- **Familia:** Juegos de mesa (`CardFamily.JuegosMesa`)
- **Rareza:** Especial ★ (`CardRarity.Especial`)
- **Palo / Envit:** Copas · Fuerza 4 (50 base, 0 efectiva) · Envit 4
- **Descripción:** *«Pierdes esta baza, pero la siguiente carta del rival recibe −4 de fuerza (−20 puntos).»*
- **Lógica implementada:** `UnoPlusFourModifier.OnTrickResolved` cede la baza actual y coloca una penalización masiva de -20 puntos de poder para la siguiente carta del rival.

---

### 14. Loto Negro · Poder prestado
- **ID:** `SPC_BLACK_LOTUS`
- **Familia:** TGC/Anime (`CardFamily.TGCAnime`)
- **Rareza:** Especial ★ (`CardRarity.Especial`)
- **Palo / Envit:** Sin palo · Fuerza 0 · No cuenta para el envit
- **Descripción:** *«Sacrificio: pierdes esta baza, pero todas tus cartas posteriores en esta mano ganan +15 de fuerza.»*
- **Lógica implementada:** `BlackLotusModifier.OnTrickResolved` activa una bonificación persistente de +15 de poder en `TrickContext` para todas las cartas posteriores jugadas por el jugador en esa mano.

---

### 15. Leeroy Jenkins · Entrada sin plan
- **ID:** `TGC_LEEROY_JENKINS`
- **Familia:** TGC/Anime (`CardFamily.TGCAnime`)
- **Rareza:** Común (`CardRarity.Comun`)
- **Palo / Envit:** Oros · Fuerza 7 (80) · Envit 7
- **Descripción:** *«Si juegas a Leeroy en la primera baza, gana +15 de fuerza instantánea.»*
- **Lógica implementada:** `LeeroyJenkinsModifier.ModifyPower` verifica si la baza es la primera (`CurrentTrickIndex == 0`). De ser así, añade +15 de fuerza (de 80 a 95, superando a todos los 3).

---

### 16. Muhammad Ali · Encajar y responder
- **ID:** `KING_MUHAMMAD_ALI`
- **Familia:** Deportes (`CardFamily.Deportes`)
- **Rareza:** Especial ★ (Rey pasivo)
- **Palo / Envit:** Sin palo
- **Descripción:** *«Pasivo: cada vez que pierdes una baza en la mano, tu siguiente carta gana +10 de fuerza.»*
- **Lógica implementada:** `MuhammadAliModifier.ModifyPower` comprueba `context.LastTrickWinner`. Si la baza anterior la ganó el rival, otorga +10 de fuerza a la carta del jugador.

---

### 17. Fernando Alonso · Parada en boxes
- **ID:** `DEP_ALONSO_PITSTOP`
- **Familia:** Deportes (`CardFamily.Deportes`)
- **Rareza:** Rara ◆ (`CardRarity.Rara`)
- **Palo / Envit:** Oros · 5 (fuerza 60) · Envit 5
- **Ilustración Unity:** `alonso.png` (Sprite 2D enlazado)
- **Descripción:** *«Si juegas a Alonso en la primera baza, sacrifica la baza pero otorga +10 de fuerza a tu siguiente carta.»*
- **Lógica implementada:** `AlonsoPitstopModifier` evalúa si se juega en la primera baza (`CurrentTrickIndex == 0`). En tal caso, su fuerza pasa a 0 para entrar a boxes y otorga mediante `TrickContext.SetPendingPowerBonus` un bono directo de +10 de poder para la segunda baza.

---

### 18. Rafa Nadal · Fuerza en tierra batida
- **ID:** `DEP_NADAL_COMEBACK`
- **Familia:** Deportes (`CardFamily.Deportes`)
- **Rareza:** Especial ★ (`CardRarity.Especial`)
- **Palo / Envit:** Bastos · As (fuerza 110) · Envit 1
- **Ilustración Unity:** `nadal.png` (Sprite 2D enlazado)
- **Descripción:** *«Si juegas a Nadal y vas perdiendo en el marcador de la partida, su fuerza aumenta en +25.»*
- **Lógica implementada:** `NadalComebackModifier.ModifyPower` consulta el marcador en `TrickContext`. Si el jugador está por detrás en puntos globales, Nadal desata su remontada aumentando su fuerza de 110 a 135 (superando a casi toda la baraja).

---

### 19. Simone Biles · Rutina perfecta
- **ID:** `DEP_BILES_ROUTINE`
- **Familia:** Deportes (`CardFamily.Deportes`)
- **Rareza:** Rara ◆ (`CardRarity.Rara`)
- **Palo / Envit:** Copas · 7 (fuerza 80) · Envit 7
- **Ilustración Unity:** `biles.png` (Sprite 2D enlazado)
- **Descripción:** *«Al ganar una baza con Biles, otorga +5 puntos de Envit de bonificación adicional.»*
- **Lógica implementada:** `BilesRoutineModifier.ModifyEnvitPoints` suma +5 puntos limpios al valor de envite si Biles participa en la resolución, garantizando manos de envit sumamente contundentes.

---

### 20. Magnus Carlsen · Gran Maestro
- **ID:** `KING_MAGNUS_CARLSEN`
- **Familia:** Juegos de mesa (`CardFamily.JuegosMesa`)
- **Rareza:** Especial ★ (Rey pasivo)
- **Palo / Envit:** Espadas · 12
- **Ilustración Unity:** `carlsen.png` (Sprite 2D enlazado)
- **Descripción:** *«Rey Pasivo: Otorga +5 de fuerza a todas las cartas de Juegos de Mesa y predice victorias en empate.»*
- **Lógica implementada:** `MagnusCarlsenModifier` analiza las cartas jugadas de la familia `JuegosMesa`, aplicándoles +5 de poder en el cálculo de baza.

---

### 21. Violet Evergarden · La carta de los recuerdos
- **ID:** `TGC_VIOLET_LETTER`
- **Familia:** TGC/Anime (`CardFamily.TGCAnime`)
- **Rareza:** Especial ★ (`CardRarity.Especial`)
- **Palo / Envit:** Copas · 6 (fuerza 70) · Envit 6
- **Ilustración Unity:** `violet.png` (Sprite 2D enlazado)
- **Descripción:** *«Al jugarse, copia el valor de Envit de la carta jugada anteriormente por el rival y suma +3 al Envit propio.»*
- **Lógica implementada:** `VioletLetterModifier.ModifyEnvitPoints` extrae la última carta rival registrada en `TrickContext.OpponentPlayedCards`, copia su envit y añade +3 de bonificación.

---

### 22. Subaru Natsuki · Retorno por la Muerte
- **ID:** `KING_SUBARU_NATSUKI`
- **Familia:** TGC/Anime (`CardFamily.TGCAnime`)
- **Rareza:** Especial ★ (Rey pasivo)
- **Palo / Envit:** Copas · 12
- **Ilustración Unity:** `subaru.png` (Sprite 2D enlazado)
- **Descripción:** *«Rey Pasivo: En la tercera baza decisiva, otorga +15 de fuerza a tu última carta para forzar la victoria.»*
- **Lógica implementada:** `SubaruNatsukiModifier.ModifyPower` detecta la tercera baza (`CurrentTrickIndex >= 2`) y activa el retorno por la muerte sumando +15 de fuerza a la carta final.

---

### 23. Arceus · Multitipo Alfa
- **ID:** `KING_ARCEUS_MULTITYPE`
- **Familia:** TGC/Anime (`CardFamily.TGCAnime`)
- **Rareza:** Especial ★ (Rey pasivo)
- **Palo / Envit:** Oros · 12
- **Ilustración Unity:** `arceus.png` (Sprite 2D enlazado)
- **Descripción:** *«Rey Pasivo: Como creador supremo, otorga un bono universal de +10 de fuerza a todas las cartas que juegues.»*
- **Lógica implementada:** `ArceusMultitypeModifier.ModifyPower` aplica incondicionalmente un bono divino de +10 de poder a las cartas del jugador.

---

### 24. Dullahan · Jinete Sin Cabeza
- **ID:** `MON_DULLAHAN_MARK`
- **Familia:** Criaturas (`CardFamily.Criaturas`)
- **Rareza:** Rara ◆ (`CardRarity.Rara`)
- **Palo / Envit:** Espadas · 3 (fuerza 90) · Envit 3
- **Ilustración Unity:** `dullahan.png` (Sprite 2D enlazado)
- **Descripción:** *«Marca de la Muerte: Si el rival gana la baza contra Dullahan, su siguiente carta sufrirá una penalización de -25 de fuerza.»*
- **Lógica implementada:** `DullahanMarkModifier.OnTrickResolved` detecta si el ganador de la baza fue el rival (`result.Winner == opponentSide`). Si es así, impone una penalización de -25 de poder a su siguiente baza mediante `TrickContext.SetPendingPowerPenalty`.

---

### 25. Quetzalcóatl · Serpiente Emplumada
- **ID:** `MON_QUETZALCOATL_RENEWAL`
- **Familia:** Criaturas (`CardFamily.Criaturas`)
- **Rareza:** Especial ★ (`CardRarity.Especial`)
- **Palo / Envit:** Espadas · As (fuerza 100) · Envit 1
- **Ilustración Unity:** `quetzalcoatl.png` (Sprite 2D enlazado)
- **Descripción:** *«Renacimiento Divino: En la tercera baza o si vas perdiendo en el marcador, obtiene +20 de fuerza y +3 puntos al Envit.»*
- **Lógica implementada:** `QuetzalcoatlRenewalModifier` aumenta la fuerza en +20 y los tantos de envit en +3 si se juega en la última baza o en situación de desventaja en el marcador.

---

### 26. Siren Head · Frecuencia Terrorífica
- **ID:** `KING_SIREN_HEAD`
- **Familia:** Criaturas (`CardFamily.Criaturas`)
- **Rareza:** Especial ★ (Rey pasivo)
- **Palo / Envit:** Bastos · 12
- **Ilustración Unity:** `siren-head.png` (Sprite 2D enlazado)
- **Descripción:** *«Rey Pasivo: Otorga un bono de +8 de fuerza a las cartas de la familia Criaturas/Monstruos.»*
- **Lógica implementada:** `SirenHeadModifier.ModifyPower` intercepta las cartas con `Family == CardFamily.Criaturas` y les concede +8 de fuerza pasiva permanente.

---

### 27. ¡Uno! +2 · Robo Forzado
- **ID:** `JM_UNO_PLUS2`
- **Familia:** Juegos de mesa (`CardFamily.JuegosMesa`)
- **Rareza:** Común (`CardRarity.Comun`)
- **Palo / Envit:** Copas · 5 (fuerza 60) · Envit 5
- **Ilustración Unity:** `uno-mas-dos.png` (Sprite 2D enlazado)
- **Descripción:** *«Toma Dos: Al jugarse, desconcierta al rival aplicando una penalización de -10 de fuerza a su próxima carta.»*
- **Lógica implementada:** `UnoPlusTwoModifier.OnTrickResolved` aplica -10 de fuerza de penalización al rival para su siguiente jugada.

---

### 28. Quesito Trivial · Sabiduría Enciclopédica
- **ID:** `KING_QUESITO_TRIVIAL`
- **Familia:** Juegos de mesa (`CardFamily.JuegosMesa`)
- **Rareza:** Especial ★ (Rey pasivo)
- **Palo / Envit:** Oros · 12
- **Ilustración Unity:** `quesito.png` (Sprite 2D enlazado)
- **Descripción:** *«Rey Pasivo: Otorga +2 puntos de Envit por cada familia distinta de cartas jugada en la mano.»*
- **Lógica implementada:** `QuesitoTrivialModifier.ModifyEnvitPoints` contabiliza la diversidad de familias presentes en la mano y añade +2 puntos de envit por cada familia diferente.

---

### Lote 4 · Cartas restantes del Brainstorming (29 a 63 — Catálogo Completo)

| # | Carta | ID | Familia | Rareza | Imagen | Mecánica principal |
|---|---|---|---|---|---|---|
| 29 | **Jörmungandr · El ciclo** | `KING_JORMUNGANDR` | Criaturas | Rara (Rey) | `jormungandr.png` | Recuerda el palo de tu última carta de la mano anterior; +10 si abres la siguiente con ese palo. |
| 30 | **Dragón azul · Glaucus atlanticus** | `MON_GLAUCUS_STEAL` | Criaturas | Rara | `glaucus.png` | Roba la bonificación temporal de fuerza pendiente del rival y se la aplica esta baza. |
| 31 | **Mimic · Aprender de la derrota** | `MON_MIMIC_ADAPT` | Criaturas | Especial | `mimic.png` | 1/duelo: al perder tras jugarlo, conserva el reparto para la siguiente mano y otorga +10 de fuerza. |
| 32 | **Dementor · Drenar la esperanza** | `MON_DEMENTOR_DRAIN` | Criaturas | Rara | `dementor.png` | Resta -2 al envit del rival (mínimo 0) a cambio de -10 de fuerza propia esta mano. |
| 33 | **Fénix · Una oportunidad más** | `MON_FENIX_REBIRTH` | Criaturas | Especial | `fenix.png` | 1/duelo: al ganar su baza recupera un uso gastado de habilidad por duelo y prepara +10 de fuerza. |
| 34 | **Hidra · Dos cabezas más** | `MON_HIDRA_GROWTH` | Criaturas | Rara | `hidra.png` | Cada baza perdida con Hidra le otorga +10 de fuerza permanente durante el duelo (máx. +20). |
| 35 | **Basilisco · Mirada petrificante** | `MON_BASILISCO_GAZE` | Criaturas | Rara | `basilisco.png` | Bloquea el orden rival y marca el palo rival con -10 de fuerza en su próxima aparición. |
| 36 | **Camaleón · El color adecuado** | `MON_CAMALEON_MIMIC` | Criaturas | Común | `camaleon.png` | Copia el palo de otra carta aliada antes del envit (+2 de adaptación de envit). |
| 37 | **Carolina Marín · Mantener la iniciativa** | `DEP_MARIN_SHIELD` | Deportes | Común | `marin.png` | Si ganaste la baza anterior, otorga escudo que bloquea la primera reducción rival de fuerza. |
| 38 | **Tony Hawk · Cadena de trucos** | `KING_TONY_HAWK` | Deportes | Especial (Rey) | `hawk.png` | 3 cartas seguidas de familias distintas otorgan +10 de fuerza a la tercera y reinician la cadena. |
| 39 | **Faker · Lectura perfecta** | `DEP_FAKER_READ` | Deportes | Rara | `faker.png` | Al abrir baza anuncia un palo; si la carta rival coincide, Faker gana +20 de fuerza. |
| 40 | **Usain Bolt · Salida explosiva** | `DEP_BOLT_START` | Deportes | Común | `bolt.png` | Si abre la primera baza de la mano, gana +10 de fuerza para esa baza. |
| 41 | **Nicol Bolas · Someter al Rey** | `TGC_NICOL_BOLAS` | TGC/Anime | Especial | `nicol-bolas.png` | 1/duelo: si ganas con Truc aceptado, desactiva el Rey rival durante la siguiente mano. |
| 42 | **Doraemon · Bolsillo de herramientas** | `KING_DORAEMON_POCKET` | TGC/Anime | Especial (Rey) | `doraemon.png` | 1/duelo: elige cambiar carta, revelar carta rival o proteger tu primera carta frente a reducciones. |
| 43 | **Musashi Miyamoto · Duelo puro** | `TGC_MUSASHI_DUEL` | TGC/Anime | Rara | `musashi.png` | Ignora todos los modificadores temporales de fuerza de ambas cartas; compara fuerzas base puras. |
| 44 | **Dio Brando · El mundo detenido** | `TGC_DIO_THE_WORLD` | TGC/Anime | Especial | `dio.png` | 1/duelo: detiene y aplaza el siguiente efecto rival de resolución durante la mano. |
| 45 | **Magikarp · Potencial escondido** | `TGC_MAGIKARP_GYARADOS` | TGC/Anime | Especial | `magikarp.png` | Tras perder 2 bazas en el duelo, evoluciona a Gyarados con fuerza 99 para el resto del duelo. |
| 46 | **Edward Elric · Intercambio equivalente** | `TGC_EDWARD_ELRIC` | TGC/Anime | Rara | `edward.png` | Elige +2 Envit / -10 fuerza o +10 fuerza / -2 Envit para la mano. |
| 47 | **Rudeus Greyrat · Ojo de Premonición** | `SPC_RUDEUS_PREMONITION` | TGC/Anime | Especial | `rudeus.png` | Al cerrar su baza, revela las cartas que jugará el rival durante sus 3 próximos turnos. |
| 48–52 | **Exodia · El Prohibido (5 piezas)** | `SPC_EXODIA_HEAD`, `ARM_L`, `ARM_R`, `LEG_L`, `LEG_R` | TGC/Anime | Especial (`SET_EXODIA`) | `exodia-*.png` | Sin palo, fuerza 0, sin envit. Jugar las 5 piezas distintas en el mismo duelo otorga victoria instantánea. |
| 53 | **Reina de ajedrez · Libertad de movimiento** | `JM_REINA_AJEDREZ` | Juegos de mesa | Rara | `reina.png` | Elige +10 de fuerza esta baza, escudo contra reducción rival o +10 a tu próxima carta. |
| 54 | **7 Wonders · Época I** | `JM_7WONDERS_EPOCA1` | Juegos de mesa | Común | `epoca-i.png` | Prepara +10 de fuerza para la siguiente carta y registra el hito Época I del duelo. |
| 55 | **7 Wonders · Época II** | `JM_7WONDERS_EPOCA2` | Juegos de mesa | Rara | `epoca-ii.png` | +10 de fuerza (+20 si completaste Época I) y habilita el hito Época II. |
| 56 | **7 Wonders · Época III** | `JM_7WONDERS_EPOCA3` | Juegos de mesa | Especial | `epoca-iii.png` | +10 de fuerza (+30 y escudo si completaste Época I → II), consumiendo la cadena. |
| 57 | **Gato explosivo · Pásalo** | `JM_GATO_EXPLOSIVO` | Juegos de mesa | Especial | `gato.png` | Bomba que cambia de portador al ganar bazas; detona al fin de mano (-10 fuerza). |
| 58 | **Máquina tragaperras · Línea premiada** | `KING_TRAGAPERRAS` | Juegos de mesa | Especial (Rey) | `tragaperras.png` | Pareja de fuerza base en reparto = +10 primera carta; trío = ¡JACKPOT +20! |
| 59 | **Jenga · Una planta más** | `KING_JENGA` | Juegos de mesa | Especial (Rey) | `jenga.png` | Apila 1 bloque/mano ganada (máx. 5). Cobra 3+ para +20 fuerza; perder antes derrumba a 0. |
| 60 | **Peón de ajedrez · Coronación** | `JM_PEON_AJEDREZ` | Juegos de mesa | Rara | `peon.png` | Tras ganar 2 bazas en el duelo se corona: elige +10 fuerza o escudo contra reducciones. |
| 61 | **Doble de dominó · Encajar** | `JM_DOBLE_DOMINO` | Juegos de mesa | Común | `domino.png` | Si su fuerza base coincide con tu carta anterior de esta mano, gana +10 de fuerza. |
| 62 | **Dado de veinte caras · Tirada decisiva** | `JM_DADO_D20` | Juegos de mesa | Rara | `d20.png` | Elige +10 seguro o lanza d20: 1–5 (-10), 6–15 (+10), 16–20 (+30 crítico). |
| 63 | **Reloj de arena · A su tiempo** | `JM_RELOJ_ARENA` | Juegos de mesa | Rara | `reloj.png` | Cuenta atrás de 2 bazas posteriores; al completarse otorga +20 de fuerza a tu próxima carta. |

---

## 3. Estructura de Archivos Añadidos y Modificados

- **Ilustraciones:** **63 sprites 2D únicos (`300×450`)** (`.png` + `.png.meta`) en `Assets/_Balatruc/Art/Cards/Special/`, todos enlazados 1-a-1 (58 del brainstorming + 5 ilustraciones estilizadas creadas para `luffy-gear5.png`, `blue-shell.png`, `creeper.png`, `coin-flip.png` y `sonic-ring.png`).
- **Núcleo lógico (`Assets/_Balatruc/Code/Core/`):**
  - `Cards/SpecialCardCatalog.cs` — Catálogo completo con **63 cartas especiales y Reyes**.
  - `Cards/ICardModifier.cs` y `CardModifierBase.cs` — Incluyen `ModifyPower`, `ModifyEnvitPoints`, `BeforeTrickComparison` y `OnTrickResolved`.
  - `Cards/Special/*.cs` — 59 clases de modificadores (incluyendo `ExodiaPieceModifier` compartido por las 5 piezas).
  - `Truc/TrickContext.cs` y `Truc/TrickResolver.cs` — Soporte completo de escudos, duelo puro (Musashi), aplazamiento (Dio), cadena 7 Wonders, bomba (Gato Explosivo), cuenta atrás (Reloj de Arena), 5 piezas de Exodia, premonición (Rudeus), racha de familias (Tony Hawk), etc.
- **Assets Unity (`Assets/_Balatruc/Content/Cards/`):** 63 ScriptableObjects `CardData` (`.asset` + `.asset.meta`) organizados en `Deportistas`, `JuegosMesa`, `Monstruos`, `TGC&Anime`, `Videojuegos` y `JuegosAzar`, con etiqueta `Rey` en todos los Reyes para compatibilidad directa con `CardDataCatalog`.
- **Pruebas EditMode (`Assets/_Balatruc/Code/Tests/EditMode/SpecialCardsTests.cs`):** Más de 55 pruebas unitarias cubriendo la totalidad del catálogo (63 cartas).
