# Balatruc · Implementación de Cartas Especiales y Familias Temáticas (GDD §9.3)

**Responsable:** Enrique Castrillo Casado  
**Rama:** `feature/Enrique-cartas` (creada a partir de la última versión actualizada de `feature/partida`)  
**Fecha:** 29 de noviembre de 2026  

---

## 1. Resumen de la Tarea

Implementación del sistema de **cartas especiales y arquetipos** asignado a Enrique en el apartado 2.1 / 2.2 del GDD (*Creaciones mecánicas especiales: Modificaciones de cartas base y Creación de cartas nuevas en función de arquetipos: Deportes, Juego de mesa, Anime, Criaturas, Videojuegos y Azar*).

Se han incorporado **63 cartas especiales y Reyes** (completando el 100 % de las propuestas originales y del brainstorming oficial con sus 58 ilustraciones):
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
17. `DEP_ALONSO_PITSTOP` (Fernando Alonso · Parada en boxes)
18. `DEP_NADAL_COMEBACK` (Rafa Nadal · Fuerza en tierra batida)
19. `DEP_BILES_ROUTINE` (Simone Biles · Rutina perfecta)
20. `KING_MAGNUS_CARLSEN` (Magnus Carlsen · Gran Maestro)
21. `TGC_VIOLET_LETTER` (Violet Evergarden · La carta de los recuerdos)
22. `KING_SUBARU_NATSUKI` (Subaru Natsuki · Retorno por la Muerte)
23. `KING_ARCEUS_MULTITYPE` (Arceus · Multitipo Alfa)
24. `MON_DULLAHAN_MARK` (Dullahan · Jinete Sin Cabeza)
25. `MON_QUETZALCOATL_RENEWAL` (Quetzalcóatl · Serpiente Emplumada)
26. `KING_SIREN_HEAD` (Siren Head · Frecuencia Terrorífica)
27. `JM_UNO_PLUS2` (¡Uno! +2 · Robo Forzado)
28. `KING_QUESITO_TRIVIAL` (Quesito Trivial · Sabiduría Enciclopédica)
29. `KING_JORMUNGANDR` (Jörmungandr · El ciclo)
30. `MON_GLAUCUS_STEAL` (Dragón azul · Glaucus atlanticus)
31. `MON_MIMIC_ADAPT` (Mimic · Aprender de la derrota)
32. `MON_DEMENTOR_DRAIN` (Dementor · Drenar la esperanza)
33. `MON_FENIX_REBIRTH` (Fénix · Una oportunidad más)
34. `MON_HIDRA_GROWTH` (Hidra · Dos cabezas más)
35. `MON_BASILISCO_GAZE` (Basilisco · Mirada petrificante)
36. `MON_CAMALEON_MIMIC` (Camaleón · El color adecuado)
37. `DEP_MARIN_SHIELD` (Carolina Marín · Mantener la iniciativa)
38. `KING_TONY_HAWK` (Tony Hawk · Cadena de trucos)
39. `DEP_FAKER_READ` (Faker · Lectura perfecta)
40. `DEP_BOLT_START` (Usain Bolt · Salida explosiva)
41. `TGC_NICOL_BOLAS` (Nicol Bolas · Someter al Rey)
42. `KING_DORAEMON_POCKET` (Doraemon · Bolsillo de herramientas)
43. `TGC_MUSASHI_DUEL` (Musashi Miyamoto · Duelo puro)
44. `TGC_DIO_THE_WORLD` (Dio Brando · El mundo detenido)
45. `TGC_MAGIKARP_GYARADOS` (Magikarp · Potencial escondido)
46. `TGC_EDWARD_ELRIC` (Edward Elric · Intercambio equivalente)
47. `SPC_RUDEUS_PREMONITION` (Rudeus Greyrat · Ojo de Premonición)
48–52. `SPC_EXODIA_HEAD`, `SPC_EXODIA_ARM_L`, `SPC_EXODIA_ARM_R`, `SPC_EXODIA_LEG_L`, `SPC_EXODIA_LEG_R` (Exodia · El Prohibido — 5 piezas)
53. `JM_REINA_AJEDREZ` (Reina de ajedrez · Libertad de movimiento)
54. `JM_7WONDERS_EPOCA1` (7 Wonders · Época I)
55. `JM_7WONDERS_EPOCA2` (7 Wonders · Época II)
56. `JM_7WONDERS_EPOCA3` (7 Wonders · Época III)
57. `JM_GATO_EXPLOSIVO` (Gato explosivo · Pásalo)
58. `KING_TRAGAPERRAS` (Máquina tragaperras · Línea premiada)
59. `KING_JENGA` (Jenga · Una planta más)
60. `JM_PEON_AJEDREZ` (Peón de ajedrez · Coronación)
61. `JM_DOBLE_DOMINO` (Doble de dominó · Encajar)
62. `JM_DADO_D20` (Dado de veinte caras · Tirada decisiva)
63. `JM_RELOJ_ARENA` (Reloj de arena · A su tiempo)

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

## 3. Integración con CraftCards, Ilustraciones y Assets

- **Ilustraciones Oficiales y Personalizadas (`Assets/_Balatruc/Art/Cards/Special/`)**:
  - Incorporadas las 58 ilustraciones del Brainstorming más 5 ilustraciones originales `300×450` (`luffy-gear5.png`, `blue-shell.png`, `creeper.png`, `coin-flip.png`, `sonic-ring.png`), totalizando **63 sprites 2D únicos** con sus `.png.meta` (`spriteMode: 1`, `textureType: 8`).
  - Las 63 cartas especiales y Reyes poseen su campo `illustration` enlazado 1-a-1 con su `guid` exclusivo.
- **`PartidaCartasManager.TryConvertirCardDataAModelo`**:
  - Consulta `SpecialCardCatalog.TryGet(data.id)` y `data.name` para instanciar el modelo lógico correspondiente.
- **Creación de ScriptableObjects `CardData` (`.asset` y `.meta`)**:
  - Deportistas: `SPC_MESSI_COMEBACK`, `DEP_JORDAN_CLUTCH`, `DEP_ALCARAZ_RETURN`, `KING_MUHAMMAD_ALI`, `DEP_ALONSO_PITSTOP`, `DEP_NADAL_COMEBACK`, `DEP_BILES_ROUTINE`.
  - Juegos de Mesa: `SPC_UNO_REVERSE`, `JM_LADRON_CATAN`, `JM_UNO_PLUS4`, `JM_UNO_PLUS2`, `KING_MAGNUS_CARLSEN`, `KING_QUESITO_TRIVIAL`.
  - Criaturas / Monstruos: `MON_KITSUNE_DISGUISE`, `MON_DULLAHAN_MARK`, `MON_QUETZALCOATL_RENEWAL`, `KING_SIREN_HEAD`.
  - TGC & Anime: `SPC_DITTO_TRANSFORM`, `SPC_LUFFY_GEAR5`, `SPC_BLACK_LOTUS`, `TGC_LEEROY_JENKINS`, `TGC_VIOLET_LETTER`, `KING_SUBARU_NATSUKI`, `KING_ARCEUS_MULTITYPE`.
  - Videojuegos: `SPC_CREEPER_EXPLOSION`, `SPC_BLUE_SHELL`, `KING_SONIC_RING`.
  - Juegos de Azar: `SPC_COIN_FLIP`.

---

## 4. Pruebas Unitarias (EditMode)

Añadido `Assets/_Balatruc/Code/Tests/EditMode/SpecialCardsTests.cs` con más de 25 pruebas unitarias cubriendo exhaustivamente:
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
- Clutch de Michael Jordan en 3ª baza.
- Resto de revés de Carlos Alcaraz.
- Disfraz cambiante de Kitsune.
- Bloqueo de baza con Ladrón de Catán.
- Penalización de fuerza de UNO +4 y UNO +2.
- Bono global permanente de Loto Negro.
- Ataque impetuoso de Leeroy Jenkins en 1ª baza.
- Pasiva de aguante de Muhammad Ali tras perder baza.
- Parada en boxes y aceleración de Fernando Alonso.
- Remontada épica de Rafa Nadal al ir perdiendo puntos.
- Rutina perfecta de Simone Biles sumando tantos al Envit.
- Predicción y pasiva de Magnus Carlsen para Juegos de Mesa.
- Copia y amplificación de Envit con Violet Evergarden.
- Retorno por la Muerte de Subaru Natsuki en baza final.
- Bono universal omnipotente de Arceus Multitipo.
- Marca de la Muerte de Dullahan al rival.
- Renacimiento de Quetzalcóatl en ronda decisiva.
- Frecuencia terrorífica de Siren Head potenciando Monstruos.
- Maestría del Quesito Trivial premiando familias combinadas.
