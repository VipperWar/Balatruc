# Balatruc · Cómo crear objetos y ponerlos en una pool

> Guía para quien añada objetos o cartas a la tienda, la sala secreta, los eventos o las recompensas. Escrita por Steven Silva el miércoles 2 de diciembre de 2026.
> Los cambios y sus motivos están en `CHANGELOG_GDD_Mazmorras.md`, en las entradas del 2/12.
> La ficha de cada objeto que ya existe (tipo, rareza, precio, carga, pools, efecto e icono) está en [Objetos_Catalogo.md](Objetos_Catalogo.md). Si cambias o añades un objeto, actualiza también su ficha.

Los objetos funcionan como en *The Binding of Isaac*. Hay cuatro tipos:

| Tipo | Ejemplo | Qué hace |
|---|---|---|
| **Pasivo** | Un amuleto que siempre te acompaña | Se queda toda la expedición. Sus efectos se aplican al conseguirlo. Se ve debajo del activo, si está activado en Opciones |
| **Activo** | Lentes de la verdad | Va al recuadro del HUD y se usa con **Q** o el **gatillo derecho** cuando su barra de carga está llena. Solo cabe uno |
| **Instantáneo** | Bolsa de garbanzos | Se aplica al cogerlo y desaparece, como las monedas de Isaac. No sale en el HUD y puede volver a salir |
| **Acompañante** | Pau, el de las señas | Interviene dentro del duelo unas veces por duelo (GDD 9.4). Solo cabe uno: cambiarlo pide confirmación y el anterior se pierde. En la mesa de Truc sale como una carta encima de los reyes, con sus usos (●●○); clic o tecla **C** para que intervenga cuando te toca decidir. Lo que dice sale en un bocadillo debajo. ⏳ Aún no sale en el HUD de la mazmorra |

Un **objeto** es un asset con sus datos y lo que hace (sus *efectos*). Una **pool** es otro asset con la lista de lo que puede salir en un sitio y con qué peso. El objeto no sabe en qué pools está: para que salga en varias, se añade a cada una, sin duplicarlo.

| Qué | Dónde | Cómo se crea |
|---|---|---|
| Objetos | `Assets/_Balatruc/Content/Items/Item_*.asset` | *Create › Balatruc › Objetos › Objeto* |
| Pools | `Assets/_Balatruc/Content/LootTables/Pool_*.asset` | *Create › Balatruc › Objetos › Pool de objetos* |
| Cartas (también pueden ir en pools) | `Assets/_Balatruc/Content/Cards/` | *Create › Balatruc › Card Definition* |
| Catálogo de objetos | `Assets/_Balatruc/Resources/ItemCatalog.asset` | Se crea y se rellena solo. **No lo edites a mano** |
| Tipos de efecto (código) | `Assets/_Balatruc/Code/Data/Items/Effects/` | Una clase C# por tipo (ver §6) |
| Iconos | `Assets/_Balatruc/Art/Items/<nombre-en-ingles>.png`; se arrastran al campo *Icon* | Renderizados en Blender (ver *Iconos* abajo) e importados como Sprite |
| Fuente de los iconos | `ArtSource/Blender/item_icons.blend` (fuera de `Assets`: Unity no lo importa) | Una colección por objeto, con la cámara, las luces y el render compartidos |

**Iconos.** Tienen icono todos los objetos: `lenses-of-truth`, `firecracker-string`, `piggy-bank`, `permanent-marker`, `companion-pau`, `companion-trufa`, `chickpea-bag` y `key`. El de la Llave parte de un modelo de Sketchfab con licencia CC BY: su crédito está en la ficha del [catálogo](Objetos_Catalogo.md#48-llave). Si usas otro modelo de fuera, apunta autor, enlace y licencia en su ficha.

- **Estilo:** objeto 3D de juguete, formas redondeadas, colores saturados con brillo suave y **sin contorno**, en 3/4 ligeramente desde arriba, centrado y ocupando ~80 % del lienzo. Tiene que leerse a **64 px** (el recuadro del HUD) y sobre fondo tinta: nada de detalles finos ni colores muy oscuros en el borde.
- **PNG:** 256×256, RGBA, fondo transparente.
- **Importación** (igual que `lenses-of-truth.png`): *Texture Type* Sprite (2D and UI), *Sprite Mode* **Multiple** con un único sprite `<nombre>_0` de 256×256, *Alpha Is Transparency*, sin mipmaps. El campo *Icon* apunta a ese `_0`.
- **Render de los seis iconos escolares.** Cycles, 12 muestras con reducción de ruido y vista Standard. La bolsa usa [Hessian 230 de Poly Haven](https://polyhaven.com/a/hessian_230) de Rico Cilliers y colormass, empaquetada en el archivo de Blender.
- **Cambiar de icono en Blender.** La escena abre con Pau. Tras cargar las funciones de `icon_lib.py`, usa `solo('Pau')`, `solo('Piggy')` o `solo('ChickpeaBag')` para mostrar el modelo correspondiente con la misma cámara y las mismas luces en el visor y el render.
- **Uno nuevo en Blender:** en `item_icons.blend` hay un texto `icon_lib.py` con las funciones. Crea una colección con un vacío `ROOT_<Nombre>` como padre de todas las piezas; `fit('<Colección>', 'ROOT_<Nombre>')` lo escala y centra para que ocupe el 80 % del encuadre y `render('<Colección>', ruta)` renderiza solo esa colección. No muevas la cámara `IconCam` ni las luces de la colección `Rig`: así todos salen con el mismo tamaño aparente y la misma luz.

Pools que hay:

| Pool | Qué tiene |
|---|---|
| `Pool_Tienda` | Lentes de la verdad, ristra de petardos, hucha de cerdito, rotulador permanente y llave |
| `Pool_Recompensas` | Bolsa de garbanzos, ristra de petardos y rotulador permanente |
| `Pool_Eventos` | Bolsa de garbanzos y los acompañantes: Pau, el de las señas, y Trufa, la perra |
| `Pool_SalaSecreta` | Hucha de cerdito y rotulador permanente |
| `Pool_Sobres` | Los sobres de cartas de la tienda: Anime, Deportes, Criaturas, Juegos de Mesa y misterioso |
| `Pool_CofreTesoro` | El sobre misterioso, los acompañantes y todos los objetos menos la llave |

Un **sobre** es otro tipo de botín (`BoosterPackDefinition`, *Create › Balatruc › Objetos*, en `Content/Packs`): palos, cuántas cartas trae y cuántas se queda el jugador. Su nombre en pantalla es la clave `pack.{id}` de la tabla `UI`. Puede ir en cualquier pool.

---

## 1. Crear un objeto

1. En `Content/Items`, haz clic derecho › *Create › Balatruc › Objetos › Objeto* y llámalo `Item_NombreSinEspacios`.
2. Rellena el inspector. Solo salen los campos que cuentan para el tipo elegido, y debajo hay una nota que lo explica.

**Campos comunes:**

| Campo | Qué poner |
|---|---|
| **Id** | Identificador único, en minúsculas y con guiones bajos: `lentes_de_la_verdad`. Es lo que guarda la partida, así que **no lo cambies** si ya hay partidas guardadas. Tampoco lo repitas, ni siquiera con una carta |
| **Display Name** | Nombre que ve el jugador. Si se deja vacío, se usa el del asset |
| **Description** | Texto de la tienda o del cofre |
| **Icon** | El sprite (el `_0` del PNG, ver *Iconos* arriba). Lo usan el recuadro del activo y la lista de pasivos del HUD, la tienda y la carta del acompañante en la mesa de Truc. Sin icono, muestran las iniciales del nombre |
| **Rarity** | *Common*, *Rare* o *Special* (GDD 9.3) |
| **Base Price** | Garbanzos en la tienda, antes del multiplicador de la pool |
| **Kind** | *Passive*, *Active*, *Instant* o *Companion* (ver la tabla de arriba) |
| **Effects** | Lo que hace. Pulsa **+** y elige el tipo en el desplegable; debajo salen sus parámetros. Puede tener varios y se aplican en orden |

**Solo en los acompañantes:**

| Campo | Qué poner |
|---|---|
| **Single Use** | Se marcha tras intervenir una vez y se pierde en la expedición |
| **Uses Per Duel** | Veces que puede intervenir en cada duelo (1–5). Se recupera al empezar el siguiente. Si no es de un solo uso |

Solo puede intervenir en la ventana del GDD 9.4: hay una mano en juego y te toca decidir (jugar carta o responder a una apuesta). Fuera de ella, o sin usos, su carta está apagada y tiembla al pulsarla.

**Solo en los activos** (ver §2):

| Campo | Qué poner |
|---|---|
| **Single Use** | Se gasta al usarlo: un solo uso, sin barra, y se pierde en la expedición |
| **Charges** | Partes de la barra de carga (1–12). Si no es de un solo uso |
| **Recharge** | Solo con 1 parte. *Victories*: se llena ganando un duelo. *Time*: se llena con el tiempo |
| **Recharge Seconds** | Solo con recarga *Time*. Segundos de exploración para llenarla |

Tipos de efecto que hay:

| Efecto | Parámetros | Qué hace |
|---|---|---|
| *Dar garbanzos* | `Amount` | Suma garbanzos a la bolsa de la expedición, o los resta si es negativo |
| *Dar llaves* | `Amount` | Llave. Suma llaves a la expedición (`RunState.keys`), o las resta si es negativo; nunca bajan de 0. Se ven en el HUD, a la izquierda de la barra del activo (icono de la Llave y «×N»). Cada cerradura gastará una con `RunInventory.TrySpendKey`. ⏳ Aún no hay puertas ni cofres con cerradura |
| *Revelar salas secretas* | — | Lentes de la verdad. Si estás en una sala con entrada directa a una sala secreta aún sin descubrir, la descubre: su pared falsa se abre, su pasillo se puede cruzar, sale en el mapa y sigue así al guardar. Suena *Secret Room Discovered* de `Resources/AudioLibrary.asset` (vacío: nada). En cualquier otro sitio (otra sala, un pasillo, la propia secreta) no pasa nada: el recuadro tiembla y no gasta la carga |
| *Asustar al rival del pasillo* | `Guardian Head Start` | Ristra de petardos. Con un rival normal al lado (en su pasillo), huye y se pasa sin jugar: sin garbanzos ni carga. El guardián o el jefe no huyen, pero su duelo empieza con esos tantos a favor (se guarda con la partida hasta jugarlo). Sin duelo al lado, o en el tutorial, no se puede usar y no gasta la carga |
| *Seña de las cartas grandes del rival* | — | Pau, el de las señas. En el duelo, dice cuáles de las cartas grandes lleva el rival en esta mano (as de espadas, as de bastos, 7 de espadas y 7 de oros), o que no lleva ninguna. Solo dentro de un duelo |
| *Enterrar una carta para la mano siguiente* | — | Trufa. En tu turno de jugar carta, eliges una carta de tu mano y la entierra: en su lugar robas otra del mazo (para seguir con tres) y la enterrada vuelve en la mano siguiente, en lugar de una de las que te repartan. Si el envit aún no se ha cantado, se recalcula. Si cancelas la elección, no gasta el uso. Si el duelo acaba antes, la carta se pierde |
| *Interés de la hucha al cambiar de piso* | `Per Chickpeas`, `Max Per Floor` | Hucha de cerdito (pasivo). Al salir de cada piso por la salida, +1 garbanzo por cada `Per Chickpeas` de la bolsa, hasta `Max Per Floor`. Al conseguirlo no hace nada |
| *Cambiar el palo de una carta del mazo* | — | Rotulador permanente. Al conseguirlo se abre la gestión de mazo en modo elección: tiemblan las cartas del mazo que se pueden pintar (con palo y que cuentan para el envit); se pulsa una y se elige el palo nuevo (o *Otra carta*). La carta cuenta con ese palo **solo para el envit** hasta el final de la expedición: en las bazas sigue siendo la misma carta (el 7 de copas pintado de espadas no es el 7 de espadas). Lleva una franja con el palo nuevo en la gestión de mazo y en la mano del duelo. Salir sin elegir pide confirmación y se pierde el rotulador. Se guarda con la partida (`RunState.cardPaints`) |

> ⚠️ **Pasivos:** de momento sus efectos se aplican **una vez, al conseguirlo** (por ejemplo, «dar garbanzos»). Los efectos que duran toda la expedición, como «+1 de vida» o «las copas puntúan doble», llegarán cuando exista el sistema que los lea.

## 2. La barra de carga de los activos

- El activo **llega con la barra llena**. Se usa solo con la barra llena, y al usarlo la barra se vacía.
- **Se recarga ganando duelos**: un rival normal llena **1 parte**; el guardián o el jefe, **2**. En el tutorial funciona igual. Los eventos y los cofres no cargan nada, ni un duelo que se pasa sin jugar.
- Lo que sobra al llenarla se pierde. Por ejemplo, con 1 parte libre y una victoria contra el jefe, la segunda parte se pierde.
- **Con 1 parte** puedes elegir **por tiempo** (*Recharge: Time*). El tiempo solo cuenta mientras se explora; no cuenta en pausa, con un diálogo o las opciones abiertos, ni en un duelo. Ganar un duelo también la llena.
- **Con más de 1 parte**, siempre se recarga ganando duelos.
- Si pulsas Q sin carga, el recuadro tiembla y no pasa nada más.
- **Un solo uso** (*Single Use*): no tiene barra. Al usarlo, desaparece y se pierde en la expedición.

En el HUD, la barra va a la izquierda del recuadro, en vertical, con un hueco por parte, y se llena de abajo arriba. La de tiempo se llena poco a poco. Llena, la barra y el marco se ponen de color oro.

**Partes según la fuerza del activo:**

| Partes | Duelos para recargarlo | Para un activo… |
|---|---|---|
| 1 | 1 duelo (o tiempo) | Pequeño, para usarlo a menudo |
| 2–3 | 1–3 duelos | Normal |
| 4–6 | 2–6 duelos | Fuerte |
| *Single Use* | No se recarga | Muy fuerte, de una vez |

## 3. Ponerlo en una pool

1. Abre la pool (`Content/LootTables/Pool_…`).
2. En **Entries**, pulsa **+**, arrastra el objeto o la carta al campo **Loot** y ponle un **Weight**. Con peso 2 sale el doble que con 1; con 0 no sale.
3. **Price Multiplier** (de toda la pool): 1 = precio normal; 0,5 = la mitad.

Durante una partida, al sortear una pool:

- **No sale lo que ya tienes** (el activo o un pasivo) ni **lo que has perdido** en esa expedición, como el activo que cambiaste o uno de un solo uso que gastaste.
- Lo que viste en la tienda y no compraste **sí puede volver a salir**.
- **Los instantáneos siempre pueden salir**, aunque ya los hayas cogido.
- Una misma oferta no repite un objeto.

Cambiar de activo pide confirmación, y el anterior se pierde en la expedición.

## 4. Opciones del jugador

En *Opciones › Accesibilidad › Objetos*:

- **Mostrar objetos pasivos**: desactivado por defecto. Si está desactivado, los pasivos no se ven en el HUD, pero siguen funcionando.
- **Opacidad de los pasivos**: va de 30 % a 100 %, con 70 % por defecto. Solo se puede cambiar si se muestran los pasivos.

La tecla para usar el activo es la acción **Player/UseItem** de `Assets/Settings/InputSystem_Actions.inputactions` (Q en el teclado y gatillo derecho en el mando). El HUD muestra la tecla que tenga asignada.

## 5. Comprobar

- **Balatruc › Validar contenido** avisa de ids vacíos o repetidos, de objetos sin efectos o con un efecto sin tipo, y de pools vacías, con entradas sin objeto, repetidas o con peso 0.
- **En Play** (solo en el editor y en *development build*):

| Tecla | Hace |
|---|---|
| **I** | Te da, por turnos, cada objeto del catálogo que pueda salir (con la confirmación si cambia el activo). Primero los activos y los pasivos; los instantáneos, cuando ya no queda ninguno, porque no se ven en el HUD |
| **O** | Te quita todos los objetos y olvida los perdidos |
| **V** | Simula una victoria contra un rival normal: +15 garbanzos, +1 parte y el suceso `DuelWon`. No despeja ningún pasillo |
| **B** | Simula una victoria contra el guardián: +20 garbanzos, +2 partes y `DuelWon` |
| **Q** / gatillo derecho | Usa el activo |

  Las teclas de prueba no llevan Mayús porque Mayús es correr.

  La consola explica lo que pasa con mensajes que empiezan por `[Objetos]` (filtra por esa palabra). Salen en el editor y en builds de desarrollo, no en la build final (`ItemLog`):

  | Mensaje | Cuándo |
  |---|---|
  | `▶ Usa el activo X.` / `▶ Interviene el acompañante X (uso 1/3).` | Se usa un activo o interviene el acompañante |
  | `  · X → Efecto` | Cada efecto que se aplica (también al conseguir un pasivo o un instantáneo) |
  | `  · X → Efecto: qué ha pasado` | El resultado de los efectos que reaccionan solos: la hucha al salir del piso, los petardos (huye o empieza con ventaja). Lentes, rotulador, Pau y Trufa dicen lo que pasa con sus propios mensajes |
  | `✗ X: no se usa. Motivo` | No se ha podido usar: sin activo, barra sin llenar (`1/3`) o recargándose, el efecto no se puede ahora (sin duelo al lado, no estás en la sala de la secreta...) o el acompañante fuera de un duelo, sin usos o sin que te toque |

  Para un efecto nuevo: escribe lo que hace con `ItemLog.Effect(nombre, this, "qué ha pasado")`; si tiene condición (`IItemUseCondition`), añade su motivo en `RunInventory.WhyNot`.
- Si un objeto nuevo no aparece con I, usa **Balatruc › Objetos › Actualizar catálogo**.

---

## 6. Crear un tipo de efecto nuevo (programación)

Cuando ningún efecto de la lista sirve, crea uno nuevo en `Code/Data/Items/Effects/`:

```csharp
using System;
using UnityEngine;

namespace Balatruc.Data
{
    [Serializable, TypeLabel("Curar al acompañante")]   // nombre en el desplegable
    public sealed class HealCompanionEffect : IItemEffect
    {
        [Tooltip("Vida que recupera.")]
        public int amount = 1;                           // parámetros: campos públicos o [SerializeField]

        public void Apply(IItemContext context) => context.HealCompanion(amount);
    }
}
```

- Aparece solo en el desplegable de *Effects*.
- `Apply` se llama al conseguir un pasivo o un instantáneo, y **cada vez que se usa** un activo o interviene un acompañante.
- La lógica del objeto va **en su efecto**. `IItemContext` (`Code/Data/Items/IItemContext.cs`) solo da capacidades generales de la partida, que cumple `RunInventory` (`Code/Run/RunInventory.cs`). Si falta una, añádela allí como capacidad general, no como «hacer lo del objeto X». Los efectos no deben buscar objetos de la escena por su cuenta.

Un efecto puede implementar, además de `IItemEffect`, estas interfaces (en `Code/Data/Items/`):

| Interfaz | Para qué | Ejemplo |
|---|---|---|
| `IItemUseCondition` | `CanApply(context)`: si dice que no, el activo no se usa, no gasta la carga y el recuadro tiembla | Ristra de petardos: solo con un duelo cerca (`context.CurrentEncounter != null`) |
| `IItemTriggeredEffect` | `OnRunEvent(context, runEvent)`: actúa cuando pasa algo **mientras se lleva** el objeto (activo, acompañante o pasivo; los instantáneos no lo reciben). Así se hacen los pasivos que duran toda la expedición | Hucha de cerdito: con `FloorLeft`, suma el interés. Su `Apply` no hace nada |

Sucesos (`RunEvent`, `RunEventKind`):

| Suceso | Cuándo | Qué trae |
|---|---|---|
| `DuelStarting` | Antes de cada duelo de la expedición (`RunDuel`) | `Preparation`: se pueden sumar tantos de salida a cada lado con `AddStartScore` |
| `DuelWon` | Al ganar, después de la recompensa y la carga | `Duel`: tipo de rival (`DuelKind`: normal, guardián o jefe) |
| `DuelLost` | Al perder | `Duel` |
| `DuelSkipped` | Al pasar un duelo sin jugarlo (el rival huye) | `Duel` |
| `FloorLeft` | Al salir del piso por la salida, antes de generar el siguiente | `FloorIndex`: el piso que se deja |

Lo que da `IItemContext`:

| Miembro | Qué es |
|---|---|
| `Chickpeas`, `AddChickpeas(n)` | La bolsa de la expedición |
| `FloorIndex`, `IsTutorial` | Piso actual y si es el tutorial |
| `CurrentEncounter` | El duelo pendiente junto al jugador (`IDuelEncounter`): el rival del pasillo en el que está o el jefe de la sala, o `null`. Tiene `Kind`, `CanBeSkipped`, `Skip()` (el rival se va: pasillo despejado sin recompensa ni carga) y `AddStartScore(jugador, rival)` (ventaja guardada para cuando se juegue, que se borra al cambiar de piso) |
| `CurrentDuel` | La partida de Truc en curso (`IDuelSession`), o `null` fuera de un duelo. Para los acompañantes: `PlayerCanAct`, el marcador (`PlayerScore`, `RivalScore`, `TargetScore`), las cartas que quedan en cada mano (`PlayerHand`, `RivalHand`), `Announce(texto)` (el bocadillo del acompañante), `ChooseCard(pregunta, cartas, alElegir)` (el jugador elige una carta; -1 si cancela) y `CanSetAsideCard` / `SetAsideCardForNextHand(índice)` (apartar una carta: se roba otra y la apartada vuelve en el próximo reparto) |
| `RefundCompanionUse()` | El acompañante no ha llegado a intervenir (p. ej., el jugador canceló la elección): devuelve el uso. No sirve para los de un solo uso, que ya se han marchado |
| `ChooseDeckCardToPaint()` | Abre la gestión de mazo para pintar una carta (Rotulador permanente). Lo cumple `DeckPaintFlow` (`Run/`) con `DeckManagementLauncher.LaunchToPick` |
| `ConcealedSecretRoomsNextToPlayer`, `RevealSecretRoomsNextToPlayer()` | Salas secretas sin descubrir con entrada directa desde la sala en la que está el jugador (0 en un pasillo, cambiando de sala o en un duelo), y descubrirlas. Lo cumple `MapBuilder` (`IExplorationMap`, por `MapExploration.Current`) |
- **No renombres ni cambies de namespace una clase de efecto** que ya usen objetos: los assets guardan el nombre de la clase y se romperían.

## 7. Dónde está el código

| Pieza | Archivo | Para qué |
|---|---|---|
| `LootDefinition` | `Code/Data/LootDefinition.cs` | Lo común a objetos y cartas: id, nombre, icono, rareza y precio |
| `ItemDefinition` | `Code/Data/ItemDefinition.cs` | El objeto: tipo, barra de carga y efectos |
| `ItemKind` | `Code/Data/Items/ItemKind.cs` | Pasivo, activo, instantáneo o acompañante |
| `ActiveCharge` | `Code/Core/Items/ActiveCharge.cs` | Las cuentas de la barra: llenar, recargar por tiempo y perder lo que sobra. Tiene tests en `Code/Tests/EditMode/ActiveChargeTests.cs` |
| `LootTable` | `Code/Data/LootTable.cs` | La pool. `Roll(rng, cuántos, run.Items.CanAppear)` sortea y `PriceOf` da el precio |
| `RunInventory` | `Code/Run/RunInventory.cs` | Los objetos de la partida (`RunManager.Instance.Items`): dar, usar, recargar y perder |
| `ItemPickup.Offer` | `Code/Map/ItemPickup.cs` | **Lo que deben llamar la tienda, los cofres y los eventos** para dar algo. Pide la confirmación si cambia el activo |
| `ActiveItemCharger` | `Code/Map/ActiveItemCharger.cs` | Recarga por tiempo el activo mientras se explora |
| `RunDuel` | `Code/Map/RunDuel.cs` | **Único punto para lanzar un duelo de la expedición** (pasillos, jefe y tutorial): aplica las ventajas guardadas y el suceso `DuelStarting`, y al acabar llama a `RunManager.ReportDuel` |
| `RunManager.ReportDuel` | `Code/Run/RunManager.cs` | Cierra un duelo: recompensa en garbanzos (`duelRewards` en el inspector: 15, 20 y 25), carga del activo, sucesos y guardado. También guarda las ventajas de cada duelo (`AddDuelBoon`) |
| `RunInventory.UseCompanion` | `Code/Run/RunInventory.cs` | El acompañante interviene: comprueba la ventana y los usos (`CanUseCompanion`), aplica sus efectos y gasta un uso. `BeginDuel` (lo llama `RunDuel`) le devuelve los usos |
| `DuelCompanionSession` | `Code/Combat/DuelCompanionSession.cs` | El acompañante en la mesa de Truc (carta, usos, tecla C y bocadillo) y la partida vista desde los objetos (`IDuelSession`). Lo añade `PartidaCartasManager` al despertar |
| `DuelSessions` | `Code/Run/DuelSessions.cs` | La partida en curso (`IItemContext.CurrentDuel`) |
| Apartar una carta | `PartidaCartasManager.ApartarCartaJugadorParaSiguienteMano` y `TrucHand.TryReplaceCard` | Cambia una carta de la mano del jugador por otra del mazo y guarda la apartada para el próximo reparto (Trufa) |
| `CardNames` | `Code/Data/Items/CardNames.cs` | Cómo se nombran las cartas en los textos de los objetos: «el 7 de oros», «As de Bastos» |
| `DuelEncounters` | `Code/Run/DuelEncounters.cs` | Qué duelo pendiente hay junto al jugador (`IItemContext.CurrentEncounter`). Se apuntan `CorridorDuel` y `FloorExit` (jefe) |
| `DuelKind`, `ChickpeaRules` | `Code/Core/Map/DuelKind.cs`, `Code/Core/Economy/ChickpeaRules.cs` | Tipo de rival, tabla de recompensas e interés de la bolsa. Tests en `ChickpeaRulesTests.cs`; los efectos, con un contexto falso, en `ItemEffectsTests.cs` |
| `ItemsHudView` | `Code/Map/ItemsHudView.cs` | El recuadro del activo, su barra y los pasivos del HUD |
| Ajustes | `Code/Run/GameplaySettings.cs` (`ShowPassiveItems`, `PassiveItemsOpacity`) y `Code/MainMenu/OptionsPanel.cs` | Las opciones de los pasivos |
| Textos | Tabla `UI` de Localization: `hud.item.swap`, `hud.item.swap.yes`, `options.items.*` | Diálogo de cambio y opciones |
