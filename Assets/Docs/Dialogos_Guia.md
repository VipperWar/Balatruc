# Guía del sistema de diálogos de Balatruc

Sistema modular de conversaciones con estética **naipe Balatruc** (Design System §3, §5, §8.4, §9 y §10), voz procedural por personaje, decisiones con consecuencias jugables reales y **bloques NPC intercambiables** mientras se definen los modelos definitivos.

## Probarlo al instante en Unity

1. Abre `Sandbox_Map.unity` o `Map.unity` y pulsa **Play**.
2. **En salas de Evento (`RoomType.Event`):** cada sala de evento coloca automáticamente un NPC con bloques de colores, contorno dorado (`ObjectOutline`) y bocadillo 3D flotante (`● ● ●`). Acércate y pulsa **`[E]`** para hablar.
3. **Probador rápido (`F8` en Editor / Development Build):** pulsa **`F8`** en cualquier momento durante la exploración para abrir el **Probador de Diálogos**:
   - Lanza directamente cualquiera de las **6 conversaciones** (Pau, Trufa, Marta la Coleccionista, Nico el vigía, El Campeón del Recreo, La abuela).
   - Pulsa **«★ Colocar los 6 bloques NPC aquí»** para instanciar los 6 personajes provisionales en semicírculo delante del niño y caminar entre ellos con sus bocadillos 3D.
   - Suma `+20 garbanzos` o reinicia los eventos completados al instante.

## Controles durante un diálogo

- **`E` / `Espacio` / `Intro` / Clic**: completa la frase si la máquina de escribir sigue en curso; si ya terminó, avanza a la siguiente intervención o confirma la opción marcada.
- **`↑` / `↓` o `W` / `S`** (o teclas **`1`–`4`**, o **ratón**): navega y elige decisiones.
- Respeta automáticamente **Opciones › Accesibilidad › Reducir animaciones** (`GameplaySettings.ReduceMotion`), **Escala de la interfaz** (`HudSize`), **Resaltar interactuables** (`HighlightInteractables`) y los volúmenes de sonido.

## Cómo sustituir los bloques por los modelos 3D definitivos (1 clic)

Los bloques provisionales viven aislados dentro de `VisualRoot` en `DialogueNpc`. Cuando lleguen los modelos finales de los NPCs:

1. Ejecuta una vez **`Balatruc > Diálogos > Crear o actualizar catálogo y assets de diálogo`** para generar los assets editables en `Assets/_Balatruc/Content/Npcs/` y `Assets/_Balatruc/Content/Dialogues/`.
2. Abre la ficha del personaje (por ejemplo `Content/Npcs/NPC_pau.asset`) y arrastra su prefab 3D definitivo al campo **`Visual Prefab`**.
3. El bloque provisional desaparece automáticamente y todo lo demás (bocadillo 3D flotante, contorno dorado, giro hacia el jugador, salto de saludo y diálogo) sigue funcionando igual.

## Cómo crear o editar conversaciones

1. `Click derecho > Create > Balatruc > Diálogos > Conversación` (crea un `DialogueSequence`).
2. Asigna `Left Speaker` (normalmente `NPC_nino`) y `Right Speaker`.
3. Añade nodos en `Nodes` con `id`, `emotion`, `side`, `text` (admite etiquetas TMP como `<b>As de Espadas</b>`), `nextNodeId` y `choices` con condiciones (`MinChickpeas`, `MinKeys`, `HasNoCompanion`, `FlagSet`) y consecuencias reales (`GiveChickpeas`, `SpendChickpeas`, `GiveKeys`, `OfferSpecificLoot`, `OfferPoolLoot`, `StartDuel`, `RevealSecretHint`, `SetFlag`).
4. Valida todos los grafos desde **`Balatruc > Diálogos > Validar todos los diálogos`**.

## Arquitectura

- **`Balatruc.Core/Dialogue/`** (C# puro, sin `UnityEngine`): `DialogueTypes`, `DialogueGraphModel`, `IDialogueContext`, `DialogueSession` (validado con `DialogueSystemTests`).
- **`Balatruc.Data/Dialogue/` + `NpcDefinition.cs`**: `NpcDefinition`, `DialogueSequence`, `DialogueCatalog`, `BuiltInSchoolDialogues`.
- **`Balatruc.Game/Dialogue/`**: `DialogueView` (UI naipe), `DialogueVoiceSynth` (blips vocales procedurales), `DialogueRunner` (conexión con `RunManager`, `ItemPickup`, `RunDuel`), `DialogueNpc` (bloques 3D + bocadillo flotante + `ObjectOutline`), `EventRoomDirector` (`Content_Event`), `DialogueShowcaseOverlay` (`F8`).
- **`Balatruc.Editor/DialogueSetupTools.cs`**: menú `Balatruc > Diálogos`.
