# Balatruc · Catálogo de objetos

> **Qué es:** la ficha de cada objeto que hay en el juego: qué hace, de qué tipo es, su rareza y precio, su carga o sus usos, en qué pools sale y su icono.
> **Fuente de verdad:** los assets de `Assets/_Balatruc/Content/Items/` y `Assets/_Balatruc/Content/LootTables/`. Si cambias un objeto, actualiza también su ficha.
> **Cómo crear uno nuevo:** [Objetos_Guia.md](Objetos_Guia.md). **Última revisión:** domingo 13 de diciembre de 2026 (Steven Silva).

Leyenda: ✅ funciona · ⏳ pendiente · ⚠️ ojo

---

## Índice

1. [Resumen](#1-resumen)
2. [Tipos de objeto](#2-tipos-de-objeto)
3. [Pools](#3-pools)
4. [Fichas](#4-fichas)
   - [Lentes de la verdad](#41-lentes-de-la-verdad)
   - [Ristra de petardos](#42-ristra-de-petardos)
   - [Hucha de cerdito](#43-hucha-de-cerdito)
   - [Bolsa de garbanzos](#44-bolsa-de-garbanzos)
   - [Rotulador permanente](#45-rotulador-permanente)
   - [Pau, el de las señas](#46-pau-el-de-las-señas)
   - [Trufa, la perra](#47-trufa-la-perra)
   - [Llave](#48-llave)
5. [Efectos y objetos](#5-efectos-y-objetos)

---

## 1. Resumen

| Objeto | Tipo | Rareza | Precio base | Carga / usos | Pools | Icono |
|---|---|---|---|---|---|---|
| Lentes de la verdad | Activo | Rara | 20 | Barra de 2 partes | Tienda | `lenses-of-truth.png` |
| Ristra de petardos | Activo | Rara | 20 | Barra de 3 partes | Tienda, Recompensas | `firecracker-string.png` |
| Hucha de cerdito | Pasivo | Común | 15 | — | Tienda, Sala secreta | `piggy-bank.png` |
| Bolsa de garbanzos | Instantáneo | Común | 0 | — | Recompensas, Eventos | `chickpea-bag.png` |
| Rotulador permanente | Instantáneo | Común | 12 | — | Tienda, Recompensas, Sala secreta | `permanent-marker.png` |
| Pau, el de las señas | Acompañante | Rara | 25 | 3 usos por duelo | Eventos | `companion-pau.png` |
| Trufa, la perra | Acompañante | Rara | 25 | 1 uso por duelo | Eventos | `companion-trufa.png` |
| Llave | Instantáneo | Común | 8 | — (se acumulan) | Tienda | `key.png` |

- Ningún objeto es todavía de rareza **Especial**.
- Los precios son en **garbanzos**, antes del multiplicador de la pool. Todas las pools tienen el multiplicador a 1, así que hoy el precio en la tienda es el precio base.
- Los iconos están en `Assets/_Balatruc/Art/Items/`; su fuente en Blender, en `ArtSource/Blender/item_icons.blend`.

---

## 2. Tipos de objeto

Como en *The Binding of Isaac* (enum `ItemKind`; el número es el que guarda el asset).

| Tipo | `kind` | Cuántos se llevan | Cómo funciona | Dónde se ve |
|---|---|---|---|---|
| **Pasivo** | 0 | Varios | Se queda toda la expedición. Sus efectos actúan al conseguirlo o, si escuchan eventos de la run (`IItemTriggeredEffect`), mientras se lleva | Lista bajo el recuadro del activo (si está activada en *Opciones › Accesibilidad › Objetos*) |
| **Activo** | 1 | Uno | Se usa con **Q** o el **gatillo derecho** con la barra de carga llena. Llega cargado. Se recarga ganando duelos (1 parte un rival normal; 2 el guardián o el jefe). Cambiarlo pide confirmación y el anterior se pierde | Recuadro del HUD, arriba a la derecha, con la barra a su izquierda |
| **Instantáneo** | 2 | — | Se aplica al cogerlo y desaparece. Puede volver a salir aunque ya se haya cogido | No sale en el HUD (salvo el contador de llaves) |
| **Acompañante** | 3 | Uno | Interviene **dentro del duelo**, unas veces por duelo (se recuperan al empezar el siguiente). Solo cuando le toca decidir al jugador (jugar carta o responder a una apuesta). Cambiarlo pide confirmación y el anterior se pierde | Carta en *Reyes y Compañeros* de la mesa de Truc; clic o **C** para que intervenga. ⏳ Aún no sale en el HUD de la mazmorra |

**Rarezas** (GDD 9.3, enum `Rarity`): 0 Común · 1 Rara · 2 Especial.

---

## 3. Pools

Una pool es la lista de lo que puede salir en un sitio y con qué peso (`LootTable`). Al sortear, **no sale lo que ya se lleva ni lo que se ha perdido** en la expedición; los instantáneos sí pueden repetirse, y una misma oferta no repite objeto.

| Pool | Objetos (peso) | Multiplicador de precio | Dónde se usa |
|---|---|---|---|
| `Pool_Tienda` | Lentes de la verdad (1), Ristra de petardos (1), Hucha de cerdito (1), Rotulador permanente (1), Llave (1) | 1 | ✅ La tienda (`ShopStall`, en `Prefabs/Rooms/Content/Content_Shop.prefab`) |
| `Pool_Recompensas` | Bolsa de garbanzos (1), Ristra de petardos (1), Rotulador permanente (1) | 1 | ⏳ Aún no la usa nada |
| `Pool_Eventos` | Bolsa de garbanzos (1), Pau, el de las señas (1), Trufa, la perra (1) | 1 | ⏳ Aún no la usa nada |
| `Pool_SalaSecreta` | Hucha de cerdito (1), Rotulador permanente (1) | 1 | ⏳ Aún no la usa nada |
| `Pool_CofreTesoro` | Sobre misterioso (3), Bolsa de garbanzos (1), Hucha de cerdito (1), Lentes de la verdad (1), Ristra de petardos (1), Rotulador permanente (1), Pau, el de las señas (1), Trufa, la perra (1) | 1 | ✅ El cofre del tesoro (`TreasureChest`, en `Prefabs/Rooms/Content/Content_Chest.prefab`) |
| `Pool_Sobres` | Sobres de Anime, Deportes, Criaturas y Juegos de Mesa (1 cada uno, 12 garbanzos), Sobre misterioso (1, 20 garbanzos) | 1 | ✅ La fila de sobres de la tienda (`ShopStall`) |

Hoy reparten objetos **la tienda y el cofre del tesoro**. Los acompañantes (Pau y Trufa) y la Bolsa de garbanzos solo salen en el cofre. La llave no está en él porque todavía no hay cerraduras.

**Por objeto:**

| Objeto | Tienda | Cofre | Recompensas | Eventos | Sala secreta |
|---|:---:|:---:|:---:|:---:|:---:|
| Lentes de la verdad | ● | ● | | | |
| Ristra de petardos | ● | ● | ● | | |
| Hucha de cerdito | ● | ● | | | ● |
| Bolsa de garbanzos | | ● | ● | ● | |
| Rotulador permanente | ● | ● | ● | | ● |
| Pau, el de las señas | | ● | | ● | |
| Trufa, la perra | | ● | | ● | |
| Llave | ● | | | | |

---

## 4. Fichas

### 4.1 Lentes de la verdad

| Campo | Valor |
|---|---|
| **Asset** | `Content/Items/Item_LentesDeLaVerdad.asset` |
| **Id** | `lentes_de_la_verdad` |
| **Tipo** | Activo |
| **Rareza** | Rara |
| **Precio base** | 20 garbanzos |
| **Carga** | Barra de **2 partes**, recarga por victorias (2 duelos normales o 1 contra el guardián o el jefe). Llega cargada |
| **Pools** | `Pool_Tienda` (peso 1), `Pool_CofreTesoro` (peso 1) |
| **Efecto** | *Revelar salas secretas* (`RevealSecretRoomsEffect`), sin parámetros |
| **Icono** | `Art/Items/lenses-of-truth.png`: gafas moradas con filigrana dorada y pinchos |

**Texto en el juego:** «Si estás en la sala que da a la sala secreta, la descubren.»

**Cómo funciona.** Cada piso tiene una sala secreta escondida tras una pared falsa. Si el jugador usa las Lentes en la sala que tiene **entrada directa** a la secreta, la descubre: la pared se abre, el pasillo se puede cruzar y la sala aparece en el mapa (apagada hasta entrar). Una secreta descubierta se trata como una sala visitada: guía la brújula y cuenta como sala sin visitar al salir del piso. Queda descubierta al guardar y cargar (`RoomNode.discovered`). Suena *Secret Room Discovered* de `Resources/AudioLibrary.asset`.

**Cuándo no se puede usar.** En cualquier otro sitio (otra sala, un pasillo o la propia secreta) y durante un duelo. El recuadro tiembla y **no gasta la carga**.

**Pendiente:** ⏳ el clip del sonido está vacío; ⏳ ningún efecto visual al descubrirla, solo se abre la pared.

---

### 4.2 Ristra de petardos

| Campo | Valor |
|---|---|
| **Asset** | `Content/Items/Item_RistraDePetardos.asset` |
| **Id** | `ristra_de_petardos` |
| **Tipo** | Activo |
| **Rareza** | Rara |
| **Precio base** | 20 garbanzos |
| **Carga** | Barra de **3 partes**, recarga por victorias (3 duelos normales, o el guardián o el jefe más uno normal). Llega cargada |
| **Pools** | `Pool_Tienda` (peso 1), `Pool_Recompensas` (peso 1), `Pool_CofreTesoro` (peso 1) |
| **Efecto** | *Asustar al rival del pasillo* (`ScareCorridorRivalEffect`) · `guardianHeadStart` = **3** |
| **Icono** | `Art/Items/firecracker-string.png`: manojo de petardos rojos con bandas oro, unidos por la mecha, con la chispa encendida |

**Texto en el juego:** «Tíralos en un pasillo con duelo: el rival se asusta, huye y pasas sin jugar (pero sin premio). El guardián y el jefe no huyen, aunque empiezas el duelo ganando 3–0.»

**Cómo funciona.** Se usa junto a un duelo del pasillo:

- **Rival normal:** huye y el duelo se pasa sin jugar. **No da garbanzos ni carga** el activo.
- **Guardián o jefe:** no huyen, pero su duelo empieza con **3 tantos a favor** del jugador (`guardianHeadStart`). La ventaja se guarda con la partida hasta jugar ese duelo.

**Cuándo no se puede usar.** Sin un duelo al lado, o en el tutorial (sus rivales no se pueden pasar). El recuadro tiembla y **no gasta la carga**.

---

### 4.3 Hucha de cerdito

| Campo | Valor |
|---|---|
| **Asset** | `Content/Items/Item_HuchaDeCerdito.asset` |
| **Id** | `hucha_de_cerdito` |
| **Tipo** | Pasivo |
| **Rareza** | Común |
| **Precio base** | 15 garbanzos |
| **Carga** | — |
| **Pools** | `Pool_Tienda` (peso 1), `Pool_SalaSecreta` (peso 1), `Pool_CofreTesoro` (peso 1) |
| **Efecto** | *Interés de la hucha al cambiar de piso* (`ChickpeaInterestEffect`) · `perChickpeas` = **5** · `maxPerFloor` = **10** |
| **Icono** | `Art/Items/piggy-bank.png`: cerdito rosa de cerámica con un garbanzo entrando por la ranura |

**Texto en el juego:** «Al salir de cada piso, ganas 1 garbanzo por cada 5 que lleves en la bolsa (como máximo, 10).»

**Cómo funciona.** Al conseguirla no pasa nada. Mientras se lleva, **cada vez que se sale de un piso por la salida** (evento `FloorLeft`), suma 1 garbanzo por cada 5 que haya en la bolsa, hasta 10 por piso. Por ejemplo: con 23 garbanzos gana 4; con 60 o más, 10.

**Notas:** es el primer pasivo que actúa durante toda la expedición (`IItemTriggeredEffect`), no solo al cogerlo.

---

### 4.4 Bolsa de garbanzos

| Campo | Valor |
|---|---|
| **Asset** | `Content/Items/Item_BolsaDeGarbanzos.asset` |
| **Id** | `bolsa_de_garbanzos` |
| **Tipo** | Instantáneo |
| **Rareza** | Común |
| **Precio base** | 0 (no se vende) |
| **Carga** | — |
| **Pools** | `Pool_Recompensas` (peso 1), `Pool_Eventos` (peso 1), `Pool_CofreTesoro` (peso 1) |
| **Efecto** | *Dar garbanzos* (`GrantChickpeasEffect`) · `amount` = **10** |
| **Icono** | `Art/Items/chickpea-bag.png`: saco de tela atado con cuerda roja, con garbanzos asomando y otros caídos |

**Texto en el juego:** «Un puñado de garbanzos para la bolsa de la expedición.»

**Cómo funciona.** Al cogerla suma **10 garbanzos** a la bolsa y desaparece. Como es instantánea, puede volver a salir aunque ya se haya cogido.

**Notas:** ⚠️ hoy no se consigue en una partida normal: sus dos pools aún no las usa nada (ver §3).

---

### 4.5 Rotulador permanente

| Campo | Valor |
|---|---|
| **Asset** | `Content/Items/Item_RotuladorPermanente.asset` |
| **Id** | `rotulador_permanente` |
| **Tipo** | Instantáneo |
| **Rareza** | Común |
| **Precio base** | 12 garbanzos |
| **Carga** | — |
| **Pools** | `Pool_Tienda` (peso 1), `Pool_Recompensas` (peso 1), `Pool_SalaSecreta` (peso 1), `Pool_CofreTesoro` (peso 1) |
| **Efecto** | *Cambiar el palo de una carta del mazo* (`RecolorDeckCardEffect`), sin parámetros |
| **Icono** | `Art/Items/permanent-marker.png`: rotulador marfil con la franja de los cuatro palos, punta mojada y capuchón rojo al lado |

**Texto en el juego:** «Elige una carta de tu mazo y cámbiale el palo para el envit durante el resto de la expedición.»

**Cómo funciona.** Al conseguirlo se abre la **gestión de mazo en modo elección**, con un aviso arriba. Tiemblan las cartas que se pueden pintar (con palo y que cuentan para el envit). Al pulsar una se elige el palo nuevo entre los otros tres (o *Otra carta*). La carta cuenta con ese palo **solo para el envit** hasta el final de la expedición. En las bazas sigue siendo la misma carta: el 7 de copas pintado de espadas no es el 7 de espadas, así no se pueden fabricar manillas. La carta pintada lleva una **franja con el color del palo** nuevo en la gestión de mazo y en la mano del duelo. Se guarda con la partida (`RunState.cardPaints`).

- Volver a pintar una carta le cambia el palo; pintarla de su palo real la deja sin pintar.
- Con varias copias de la carta en el mazo, se pinta la primera.
- Salir sin elegir pide confirmación, y **el rotulador se pierde**.

**Pendiente:** ⏳ la franja no sale en la colección (desplegable) si la carta pintada se saca del mazo; ⏳ textos sin localizar; ⏳ sin sonido ni animación al pintar.

---

### 4.6 Pau, el de las señas

| Campo | Valor |
|---|---|
| **Asset** | `Content/Items/Item_PauElDeLasSenas.asset` |
| **Id** | `pau_el_de_las_senas` |
| **Tipo** | Acompañante |
| **Rareza** | Rara |
| **Precio base** | 25 garbanzos |
| **Usos** | **3 por duelo**, no es de un solo uso |
| **Pools** | `Pool_Eventos` (peso 1), `Pool_CofreTesoro` (peso 1) |
| **Efecto** | *Seña de las cartas grandes del rival* (`SignalRivalTopCardsEffect`), sin parámetros |
| **Icono** | `Art/Items/companion-pau.png`: niño chibi pelirrojo con jersey verde, guiñando un ojo y haciendo la V junto a la cara |

**Texto en el juego:** «Tu compañero te hace señas desde detrás del rival. Una vez por mano (3 por duelo), te dice si el rival lleva alguna carta grande: as de espadas, as de bastos, 7 de espadas o 7 de oros.»

**Cómo funciona.** En la mesa de Truc, cuando le toca decidir al jugador, se pulsa su carta (o **C**) y Pau dice en un bocadillo cuáles de las **cuatro cartas grandes** lleva el rival en esta mano, de mayor a menor: as de espadas, as de bastos, 7 de espadas y 7 de oros. Por ejemplo: «Pau te hace una seña: el rival lleva el as de bastos y el 7 de oros». Si no lleva ninguna: «Pau niega con la cabeza: el rival no lleva ninguna carta grande». Las cartas especiales y las que no tienen palo no cuentan.

**Cuándo no se puede usar.** Fuera de un duelo, cuando no le toca decidir al jugador o sin usos. Su carta está apagada y tiembla al pulsarla.

⚠️ **Texto y reglas no coinciden:** la descripción dice «una vez por mano», pero el código solo limita a **3 usos por duelo**: se pueden gastar los tres en la misma mano. Falta decidir si se añade el límite por mano o se cambia el texto.

---

### 4.7 Trufa, la perra

| Campo | Valor |
|---|---|
| **Asset** | `Content/Items/Item_Trufa.asset` |
| **Id** | `trufa` |
| **Tipo** | Acompañante |
| **Rareza** | Rara |
| **Precio base** | 25 garbanzos |
| **Usos** | **1 por duelo**, no es de un solo uso |
| **Pools** | `Pool_Eventos` (peso 1), `Pool_CofreTesoro` (peso 1) |
| **Efecto** | *Enterrar una carta para la mano siguiente* (`BuryCardForNextHandEffect`), sin parámetros |
| **Icono** | `Art/Items/companion-trufa.png`: perrita chibi color chocolate con un naipe de oros en la boca y las patas manchadas de tierra |

**Texto en el juego:** «Una vez por duelo, Trufa entierra una carta de tu mano y te la devuelve en la mano siguiente, en lugar de una de las que te repartan.»

**Cómo funciona.** En el turno del jugador de jugar carta, se pulsa su carta (o **C**) y se elige una carta de la mano. Trufa la entierra y en su lugar se roba otra del mazo, para seguir con tres. La enterrada **vuelve en la mano siguiente**, en lugar de una de las que se repartan. Si el envit aún no se ha cantado, se recalcula con la mano nueva. Si se trata de una carta pintada con el rotulador, vuelve pintada.

- Si se cancela la elección, **no gasta el uso**.
- Si el duelo acaba antes de la mano siguiente, **la carta enterrada se pierde** (para ese duelo).

**Cuándo no se puede usar.** Fuera de un duelo, cuando no le toca jugar al jugador, sin usos, mientras se arrastra una carta o si ya hay otra carta enterrada esperando. Su carta está apagada y tiembla al pulsarla.

---

### 4.8 Llave

| Campo | Valor |
|---|---|
| **Asset** | `Content/Items/Item_Llave.asset` |
| **Id** | `llave` |
| **Tipo** | Instantáneo |
| **Rareza** | Común |
| **Precio base** | 8 garbanzos |
| **Carga** | — (las llaves se acumulan en la expedición) |
| **Pools** | `Pool_Tienda` (peso 1) |
| **Efecto** | *Dar llaves* (`GrantKeysEffect`) · `amount` = **1** |
| **Icono** | `Art/Items/key.png`: llave dorada de anillo redondo, en diagonal con el anillo arriba. Modelo de Sketchfab (ver *Crédito*), engordado y con el dorado de la familia de iconos, en la colección `Key` de `item_icons.blend` |
| **Crédito** | Modelo «[Golden Key](https://sketchfab.com/models/1646dced57074decb0afbb4c6ee9a721)» de **pigeonmage**, en Sketchfab, con licencia **CC BY 4.0** (hay que citarlo). Cambios: material, grosor y encuadre |

**Texto en el juego:** «Suma una llave a la expedición. Cada llave abre una puerta cerrada o un cofre con cerradura, y se gasta al usarla.»

**Cómo funciona.** Como las llaves de *The Binding of Isaac*: al comprarla suma **1 llave** al contador de la expedición (`RunState.keys`, se guarda con la partida) y desaparece. Al ser instantánea, puede volver a salir en la tienda aunque ya se haya comprado, así que se pueden juntar varias. Cada cerradura gastará una (`RunInventory.TrySpendKey`, que guarda la partida).

**Dónde se ve.** En el HUD, a la izquierda de la barra del activo: el icono de la Llave y «×N». Solo si hay alguna. Si el objeto se quedara sin icono, pondría «Llaves ×N».

⚠️ **Todavía no hay cerraduras.** En el juego no existen puertas cerradas (las puertas solo son pared, abiertas u ocultas) ni cofres con cerradura (la sala de cofre aún no tiene comportamiento). Por ahora las llaves solo se cuentan.

**Pendiente:** ⏳ puertas cerradas y cofres con cerradura que gasten la llave (`TrySpendKey` ya está listo para ellos); ⏳ el crédito del modelo en los créditos del juego, cuando existan.

---

## 5. Efectos y objetos

Los tipos de efecto están en `Assets/_Balatruc/Code/Data/Items/Effects/`. El nombre entre comillas es el que sale en el desplegable del inspector.

| Clase | Nombre en el inspector | Parámetros | Objetos | Condición de uso (`IItemUseCondition`) | Actúa mientras se lleva (`IItemTriggeredEffect`) |
|---|---|---|---|---|---|
| `RevealSecretRoomsEffect` | *Revelar salas secretas* | — | Lentes de la verdad | Hay una secreta oculta junto a la sala del jugador | No |
| `ScareCorridorRivalEffect` | *Asustar al rival del pasillo* | `guardianHeadStart` | Ristra de petardos | Hay un duelo al lado que se puede pasar, o es del guardián o el jefe | No |
| `ChickpeaInterestEffect` | *Interés de la hucha al cambiar de piso* | `perChickpeas`, `maxPerFloor` | Hucha de cerdito | — | Sí (`FloorLeft`) |
| `GrantChickpeasEffect` | *Dar garbanzos* | `amount` | Bolsa de garbanzos | — | No |
| `GrantKeysEffect` | *Dar llaves* | `amount` | Llave | — | No |
| `RecolorDeckCardEffect` | *Cambiar el palo de una carta del mazo* | — | Rotulador permanente | — | No |
| `SignalRivalTopCardsEffect` | *Seña de las cartas grandes del rival* | — | Pau, el de las señas | Hay un duelo en curso | No |
| `BuryCardForNextHandEffect` | *Enterrar una carta para la mano siguiente* | — | Trufa, la perra | Duelo en curso, le toca al jugador y no hay otra carta enterrada esperando | No |
