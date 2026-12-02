# Balatruc · Cómo crear objetos y ponerlos en una pool

> Guía para quien añada objetos o cartas a la tienda, la sala secreta, los eventos o las recompensas. Escrita por Steven Silva el miércoles 2 de diciembre de 2026.
> Los cambios y sus motivos están en `CHANGELOG_GDD_Mazmorras.md`, en las entradas del 2/12.

Los objetos funcionan como en *The Binding of Isaac*. Hay tres tipos:

| Tipo | Ejemplo | Qué hace |
|---|---|---|
| **Pasivo** | Un amuleto que siempre te acompaña | Se queda toda la expedición. Sus efectos se aplican al conseguirlo. Se ve debajo del activo, si está activado en Opciones |
| **Activo** | Lentes de la verdad | Va al recuadro del HUD y se usa con **Q** o el **gatillo derecho** cuando su barra de carga está llena. Solo cabe uno |
| **Instantáneo** | Bolsa de garbanzos | Se aplica al cogerlo y desaparece, como las monedas de Isaac. No sale en el HUD y puede volver a salir |

Un **objeto** es un asset con sus datos y lo que hace (sus *efectos*). Una **pool** es otro asset con la lista de lo que puede salir en un sitio y con qué peso. El objeto no sabe en qué pools está: para que salga en varias, se añade a cada una, sin duplicarlo.

| Qué | Dónde | Cómo se crea |
|---|---|---|
| Objetos | `Assets/_Balatruc/Content/Items/Item_*.asset` | *Create › Balatruc › Objetos › Objeto* |
| Pools | `Assets/_Balatruc/Content/LootTables/Pool_*.asset` | *Create › Balatruc › Objetos › Pool de objetos* |
| Cartas (también pueden ir en pools) | `Assets/_Balatruc/Content/Cards/` | *Create › Balatruc › Card Definition* |
| Catálogo de objetos | `Assets/_Balatruc/Resources/ItemCatalog.asset` | Se crea y se rellena solo. **No lo edites a mano** |
| Tipos de efecto (código) | `Assets/_Balatruc/Code/Data/Items/Effects/` | Una clase C# por tipo (ver §6) |
| Iconos | Donde quieras dentro de `Art/`; se arrastran al campo *Icon* | Sprite (*Texture Type: Sprite (2D and UI)*) |

Pools que hay: `Pool_Tienda`, `Pool_SalaSecreta` (vacía), `Pool_Eventos` y `Pool_Recompensas`.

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
| **Icon** | El sprite. Sin icono, el HUD muestra las iniciales del nombre |
| **Rarity** | *Common*, *Rare* o *Special* (GDD 9.3) |
| **Base Price** | Garbanzos en la tienda, antes del multiplicador de la pool |
| **Kind** | *Passive*, *Active* o *Instant* (ver la tabla de arriba) |
| **Effects** | Lo que hace. Pulsa **+** y elige el tipo en el desplegable; debajo salen sus parámetros. Puede tener varios y se aplican en orden |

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
| *Revelar salas secretas* | — | ⏳ Aún sin funcionalidad: solo deja un aviso en la consola |

> ⚠️ **Pasivos:** de momento sus efectos se aplican **una vez, al conseguirlo** (por ejemplo, «dar garbanzos»). Los efectos que duran toda la expedición, como «+1 de vida» o «las copas puntúan doble», llegarán cuando exista el sistema que los lea.

## 2. La barra de carga de los activos

- El activo **llega con la barra llena**. Se usa solo con la barra llena, y al usarlo la barra se vacía.
- **Se recarga ganando duelos**: un rival normal llena **1 parte**; el guardián o el jefe, **2**. En el tutorial funciona igual. Los eventos y los cofres no cargan nada.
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
| **V** | Simula una victoria contra un rival normal (+1 parte) |
| **B** | Simula una victoria contra el guardián o el jefe (+2 partes) |
| **Q** / gatillo derecho | Usa el activo |

  Las teclas de prueba no llevan Mayús porque Mayús es correr.

  La consola explica lo que pasa con mensajes que empiezan por `[Objetos]`.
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
- `Apply` se llama al conseguir un pasivo o un instantáneo, y **cada vez que se usa** un activo.
- Si necesita tocar algo de la partida que aún no está en `IItemContext` (`Code/Data/Items/IItemContext.cs`), añade allí el método y hazlo en `RunInventory` (`Code/Run/RunInventory.cs`), que es quien lo cumple. Los efectos no deben buscar objetos de la escena por su cuenta.
- **No renombres ni cambies de namespace una clase de efecto** que ya usen objetos: los assets guardan el nombre de la clase y se romperían.

## 7. Dónde está el código

| Pieza | Archivo | Para qué |
|---|---|---|
| `LootDefinition` | `Code/Data/LootDefinition.cs` | Lo común a objetos y cartas: id, nombre, icono, rareza y precio |
| `ItemDefinition` | `Code/Data/ItemDefinition.cs` | El objeto: tipo, barra de carga y efectos |
| `ItemKind` | `Code/Data/Items/ItemKind.cs` | Pasivo, activo o instantáneo |
| `ActiveCharge` | `Code/Core/Items/ActiveCharge.cs` | Las cuentas de la barra: llenar, recargar por tiempo y perder lo que sobra. Tiene tests en `Code/Tests/EditMode/ActiveChargeTests.cs` |
| `LootTable` | `Code/Data/LootTable.cs` | La pool. `Roll(rng, cuántos, run.Items.CanAppear)` sortea y `PriceOf` da el precio |
| `RunInventory` | `Code/Run/RunInventory.cs` | Los objetos de la partida (`RunManager.Instance.Items`): dar, usar, recargar y perder |
| `ItemPickup.Offer` | `Code/Map/ItemPickup.cs` | **Lo que deben llamar la tienda, los cofres y los eventos** para dar algo. Pide la confirmación si cambia el activo |
| `ActiveItemCharger` | `Code/Map/ActiveItemCharger.cs` | Recarga el activo con las victorias (`DuelEvents.Won`) y con el tiempo de exploración |
| `ItemsHudView` | `Code/Map/ItemsHudView.cs` | El recuadro del activo, su barra y los pasivos del HUD |
| Ajustes | `Code/Run/GameplaySettings.cs` (`ShowPassiveItems`, `PassiveItemsOpacity`) y `Code/MainMenu/OptionsPanel.cs` | Las opciones de los pasivos |
| Textos | Tabla `UI` de Localization: `hud.item.swap`, `hud.item.swap.yes`, `options.items.*` | Diálogo de cambio y opciones |
