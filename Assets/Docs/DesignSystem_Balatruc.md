# Balatruc · Bases del Design System

> **Versión 0.1 · 20/10/2026** — Primer borrador del sistema visual de Balatruc, extraído del logo y de los concept arts de personajes y niveles del GDD v1.1. Sirve como referencia común para la UI en Unity, el arte de cartas y los documentos del proyecto. Todo lo marcado como *propuesta* debe validarlo el equipo.

![Logo de Balatruc](assets/logo-balatruc.png)

## Índice

1. [Principios](#1-principios)
2. [Fuentes de verdad](#2-fuentes-de-verdad)
3. [Color](#3-color)
4. [Tipografía](#4-tipografía)
5. [Forma, contorno y profundidad](#5-forma-contorno-y-profundidad)
6. [Espaciado y retícula](#6-espaciado-y-retícula)
7. [Iconografía](#7-iconografía)
8. [Componentes base](#8-componentes-base)
9. [Movimiento](#9-movimiento)
10. [Accesibilidad](#10-accesibilidad)
11. [Voz y tono de los textos](#11-voz-y-tono-de-los-textos)
12. [Implementación en Unity](#12-implementación-en-unity)
13. [Aplicación en documentos](#13-aplicación-en-documentos)
14. [Pendiente de definir](#14-pendiente-de-definir)

---

## 1. Principios

| Principio | Qué significa en la práctica |
|---|---|
| **Lo cotidiano, visto con imaginación** | Los espacios siguen siendo un aula, un patio o un parque reconocibles; la fantasía la ponen las cartas, las coronas de papel, los destellos y las reacciones. |
| **Naipe primero** | Cada pieza de UI se comporta como una carta física: cara crema, contorno tinta, esquinas redondeadas y sombra dura. |
| **Contorno tinta + extrusión cálida** | Es la firma del logo: cara crema → canto oro → sombra naranja/roja → contorno casi negro. Se reutiliza en títulos, botones importantes y marcadores. |
| **El color significa algo** | Palos, rarezas, tipos de sala y estados tienen color propio y siempre van acompañados de forma o símbolo (GDD 10.2). |
| **Legibilidad antes que espectáculo** | Durante el duelo, cartas y HUD priorizan lectura sobre realismo (GDD 10.3). Ningún efecto tapa un valor o una regla. |
| **Tokens, no valores sueltos** | Nadie escribe un hexadecimal a mano en una escena: se usa el token. Cambiar el token cambia todo el juego. |

---

## 2. Fuentes de verdad

| Fuente | Qué aporta | Archivo |
|---|---|---|
| Logo | Paleta núcleo, contorno, extrusión, destellos de 4 puntas, palos dibujados (espada, basto, oro). | `assets/logo-balatruc.png` |
| Hoja «El niño» | Paleta de protagonista, expresiones (curioso, contento, derrotado), accesorios (mochila, estuche de cartas). | `assets/personaje-nino.png` |
| Hoja «El Campeón del Recreo» | Paleta de antagonista, actitud (seguro, exagerado, deportivo), carta del Rey del Patio. | `assets/personaje-campeon-recreo.png` |
| «El sueño del Truc» | Paleta nocturna del tutorial, iconos de sala (cartas, corona, avión de papel, amanecer). | `assets/nivel-sueno-del-truc.png` |
| «El colegio» | Paleta del primer sector, lenguaje de rutas / interacción / límite en el suelo. | `assets/nivel-colegio.png` |
| «Sectores de ampliación» | Paletas de calles, centro joven, parque y río. | `assets/sectores-ampliacion.png` |
| Concept de portada | Tono general: luz de atardecer, ciudad que se transforma. | `assets/concept-portada.jpg` |

Los valores hexadecimales de este documento se han muestreado de esas imágenes y se han ajustado ligeramente para que funcionen en pantalla.

---

## 3. Color

### 3.1 Paleta núcleo (del logo)

| Token | Nombre | Hex | Uso principal |
|---|---|---|---|
| `color.core.tinta` | Tinta | `#032027` | Contornos, texto sobre claro, fondos de banda/título, HUD oscuro. |
| `color.core.tinta-700` | Tinta suave | `#2E3B3F` | Texto de párrafo. |
| `color.core.crema` | Crema naipe | `#FBEBC9` | Cara de cartas y paneles, texto sobre tinta. |
| `color.core.marfil` | Marfil | `#FFF8EC` | Fondos claros, filas alternas, interior de tarjetas. |
| `color.core.oro` | Oro (de oros) | `#F9AC13` | Acento principal: cabeceras, selección, recompensas, garbanzos. |
| `color.core.naranja` | Naranja corona | `#EF7D1A` | Segundo acento: extrusión, viñetas, subrayados. |
| `color.core.rojo` | Rojo envit | `#E04A1F` | Duelo, apuestas, énfasis fuerte, derrota. |
| `color.core.madera` | Madera de basto | `#5A3E1D` | Texto secundario cálido, detalles de madera, notas. |

### 3.2 Acentos secundarios (del Campeón del Recreo)

| Token | Nombre | Hex | Uso |
|---|---|---|---|
| `color.accent.azul` | Azul recreo | `#0C7FC7` | Contrapunto frío: información, propuestas, enlaces, rareza «rara». |
| `color.accent.azul-texto` | Azul recreo (texto) | `#0A6DAE` | Versión apta para texto sobre blanco. |
| `color.accent.marino` | Marino patio | `#222D4C` | Texto sobre tintes azules, fondos del rival. |

### 3.3 Variantes aptas para texto

Los acentos puros se usan para rellenos, iconos y texto grande. Para texto pequeño sobre fondos claros se usan estas variantes (contraste ≥ 4,5:1 sobre blanco):

| Token | Hex | Contraste sobre blanco | Sobre marfil |
|---|---|---|---|
| `color.text.rojo` | `#B8361A` | 5,86 | 5,55 |
| `color.text.oro` | `#96600A` | 5,28 | 5,00 |
| `color.text.azul` | `#0A6DAE` | 5,51 | 5,22 |
| `color.text.verde` | `#3F7330` | 5,67 | 5,37 |
| `color.text.lavanda` | `#7A4FB0` | 5,88 | 5,57 |
| `color.text.gris` | `#7A6A55` | 5,22 | — |

### 3.4 Combinaciones validadas

| Texto / fondo | Contraste | Apto para |
|---|---|---|
| Tinta sobre blanco | 16,9 | Todo |
| Crema sobre tinta | 14,4 | Todo (títulos y HUD oscuro) |
| Tinta sobre oro | 8,8 | Todo (cabeceras de tabla, botones primarios) |
| Madera sobre crema | 8,3 | Todo |
| Tinta sobre naranja | 6,2 | Todo |
| Blanco sobre azul recreo | 4,3 | Texto grande o en negrita |
| Blanco sobre rojo envit | 4,1 | Texto grande o en negrita |
| Crema sobre rojo envit | 3,7 | Solo texto grande (≥ 24 px) |
| Blanco sobre oro | 1,9 | **Nunca** |
| Blanco sobre naranja | 2,8 | **Nunca** para texto |

### 3.5 Color semántico de juego

**Palos de la baraja española**

| Token | Palo | Hex | Forma de respaldo |
|---|---|---|---|
| `color.suit.oros` | Oros | `#F9AC13` | Moneda redonda |
| `color.suit.copas` | Copas | `#C8362B` | Copa |
| `color.suit.espadas` | Espadas | `#3E6FA8` | Hoja vertical |
| `color.suit.bastos` | Bastos | `#4E8A3A` | Garrote con hojas |

**Rarezas** (GDD 9.3)

| Token | Rareza | Hex | Símbolo | Tratamiento del marco |
|---|---|---|---|---|
| `color.rarity.comun` | Común | `#8C8F85` | ● círculo | Marco crema, contorno tinta, sin brillo |
| `color.rarity.rara` | Rara | `#0C7FC7` | ◆ rombo | Filete azul interior + destello pequeño |
| `color.rarity.especial` | Especial | `#8A5BC4` | ★ estrella | Filete lavanda + brillo animado. El lavanda viene del *sueño*: lo especial es lo que no existe en el Truc clásico |

**Tipos de sala** (GDD 7.1, mapa e iconos)

| Token | Sala | Hex | Tinte de fondo | Icono |
|---|---|---|---|---|
| `color.room.entrada` | Entrada | `#D9C6A0` | `#FFF4DC` | Puerta |
| `color.room.duelo` | Duelo | `#E04A1F` | `#FCE0D6` | Dos cartas |
| `color.room.evento` | Evento | `#8A5BC4` | `#EFE6F8` | Bocadillo |
| `color.room.tesoro` | Tesoro | `#F9AC13` | `#FFF0C7` | Caja de cromos |
| `color.room.tienda` | Tienda | `#4E8A3A` | `#E3F0DC` | Bolsa de garbanzos |
| `color.room.jefe` | Jefe / salida | `#032027` + `#F9AC13` | — | Corona |

**Apuesta del Truc** (escalado de intensidad, GDD 5.5)

| Canto | Token | Hex |
|---|---|---|
| Sin canto | `color.bet.0` | `#E9D7B0` |
| Truc | `color.bet.1` | `#F9AC13` |
| Retruc | `color.bet.2` | `#EF7D1A` |
| Quatre val | `color.bet.3` | `#E04A1F` |

**Estados**

| Token | Estado | Hex |
|---|---|---|
| `color.state.victoria` | Victoria / aceptar | `#4E8A3A` |
| `color.state.derrota` | Derrota / rechazar | `#E04A1F` |
| `color.state.seleccion` | Selección / foco | `#F9AC13` |
| `color.state.info` | Información / ayuda | `#0C7FC7` |
| `color.state.deshabilitado` | Deshabilitado | `#8C8F85` al 60 % |

**Equipo** (planificación y Gantt): Ivan y Enrique `#0C7FC7` · Steven y Daniel `#EF7D1A` · Todos `#4E8A3A` · Hito `#E04A1F`.

### 3.6 Paletas de personaje

Muestreadas de las muestras de color de cada hoja de personaje.

| El niño | Hex | | El Campeón del Recreo | Hex |
|---|---|---|---|---|
| Mostaza (sudadera) | `#C59E49` | | Azul chándal | `#0085D4` |
| Naranja (camiseta) | `#DD7537` | | Blanco | `#E7E7E7` |
| Vaquero | `#4F728D` | | Amarillo (franjas) | `#EBC22D` |
| Rojo (zapatillas) | `#A93636` | | Marino | `#273155` |
| Marrón (mochila) | `#644A40` | | Gris (silbato) | `#707070` |
| Piel | `#DDB498` | | Piel | `#E1B191` |

Regla: el protagonista lee **cálido** (mostaza, naranja, rojo) y el antagonista **frío** (azul, marino). En la UI del duelo, la zona del jugador puede usar tintes mostaza (`#F6E6BE`) y la del rival tintes azules (`#D9EBF8`).

### 3.7 Paletas de sector

Cada sector tiene paleta propia, pero comparte tinta, crema y oro del núcleo para que el juego se lea como un todo (GDD 11.5).

| Sector | Colores | Ambiente |
|---|---|---|
| **El sueño del Truc** (tutorial) | `#2E3560` noche · `#516796` azul noche · `#CFB7DB` lavanda · `#C6A363` oro viejo | Nocturno, nubes, plataformas flotantes, luz de lámpara |
| **El colegio** | `#E7C284` arena · `#DD9951` naranja tiza · `#B0483D` ladrillo · `#6DADC7` cielo · `#DAC754` tiza amarilla | Luz de mañana, pasillos cálidos, patio abierto |
| **Calles del barrio** | `#D9733B` terracota · `#EFCBA4` fachada · `#67493D` sombra | Atardecer mediterráneo, toldos, balcones |
| **Centro joven** | `#9B4F96` magenta · `#D1A9A0` rosa polvo · `#503744` ciruela | Interior, lámparas colgantes, carteles de anime |
| **Parque** | `#7A8E4F` musgo · `#394B2A` bosque · `#C7D484` brote | Selva imaginada, luciérnagas, bichos gigantes |
| **Río** | `#7FB7C9` agua · `#BFCDA9` ribera · `#ECF1E6` bruma · `#525752` piedra | Abierto, aireado, puentes y bicis |

---

## 4. Tipografía

### 4.1 Familias

| Rol | Familia | Por qué | Licencia |
|---|---|---|---|
| **Display** (títulos, marcadores, botones de apuesta, nombres de carta) | **Lilita One** | Redondeada, gruesa y con aire de rotulado a mano: es lo más parecido al lettering del logo que sigue siendo legible a tamaño pequeño. | SIL OFL |
| **Texto y UI** (descripciones, reglas, diálogos, menús) | **Nunito** (Regular, Bold, Italic) | Sans redondeada, muy legible, acentos y signos del castellano y del valenciano completos (à è ò ç ï ü ·). | SIL OFL |

Reglas:

- Lilita One **nunca** en párrafos ni en textos de más de una línea en tamaño pequeño.
- El logo no se recompone con fuentes: se usa siempre la imagen.
- Etiquetas en mayúsculas (p. ej. `GAME DESIGN DOCUMENT`, `ENVIT`) con espaciado entre letras de +8 a +12 %.
- Los números del marcador (0–15) van en Lilita One con contorno tinta.

### 4.2 Escala (UI a 1920×1080)

| Token | Uso | Familia | Tamaño | Interlineado |
|---|---|---|---|---|
| `type.display.xl` | Pantalla de título, victoria/derrota | Lilita One | 96 px | 1,0 |
| `type.display.l` | Título de sector o de jefe | Lilita One | 64 px | 1,05 |
| `type.display.m` | Marcador de garbanzos, nombre del rival | Lilita One | 44 px | 1,1 |
| `type.title` | Nombre de carta, cabecera de panel | Lilita One | 32 px | 1,15 |
| `type.button` | Botones de apuesta (TRUC, ENVIT…) | Lilita One | 28 px | 1,0 |
| `type.body.l` | Diálogos | Nunito Regular | 26 px | 1,35 |
| `type.body` | Efecto de carta, reglas, tooltips | Nunito Regular | 22 px | 1,35 |
| `type.label` | Chips de familia/rareza, etiquetas | Nunito Bold | 18 px | 1,2 |
| `type.caption` | Registro de efectos, notas | Nunito Italic | 16 px | 1,3 |

Mínimo absoluto en pantalla: 16 px a 1080p. Todo el texto escala con la opción de tamaño (ver §10).

### 4.3 Localización

- El juego se localizará al menos a castellano y valenciano: reservar **+30 %** de anchura en botones y paneles.
- No cortar textos con «…» en información reglamentaria; el panel debe crecer.
- Los términos del Truc se escriben con la grafía elegida para cada idioma y se mantienen iguales en todo el juego (glosario pendiente: Truc/Truco, Retruc/Retruco, Quatre val/Cuatre val, Envit, Torne).

---

## 5. Forma, contorno y profundidad

| Token | Valor (1080p) | Uso |
|---|---|---|
| `stroke.s` | 2 px tinta | Iconos pequeños, chips |
| `stroke.m` | 3 px tinta | Cartas, paneles, botones |
| `stroke.l` | 5 px tinta | Elementos héroe: marcador, carta inspeccionada, banda de título |
| `radius.s` | 6 px | Chips, etiquetas |
| `radius.m` | 12 px | Botones, paneles |
| `radius.card` | ≈ 7 % del ancho de la carta | Esquinas de naipe |
| `shadow.card` | Sombra dura, desplazada 4×6 px, tinta al 100 %, sin desenfoque | Cartas, botones, nodos de diagramas |
| `shadow.float` | Desenfoque 18 px, desplazada 0×10 px, negro al 35 % | Paneles flotantes, tooltips |
| `extrusion` | Cara crema → canto oro → base naranja/roja → contorno tinta | Títulos importantes y botón primario |

**Destellos:** estrella de 4 puntas con contorno tinta, en oro o crema (como en el logo). Se usan como recompensa o énfasis, nunca más de 3 a la vez en pantalla.

**Garbanzo:** círculo crema-dorado (`#ECC478`) con contorno madera. Es a la vez punto del marcador y moneda de la bolsa; el HUD debe distinguir ambos usos por posición y por etiqueta (GDD 9.5).

**Fondo de duelo** (*propuesta*): espiral pixelada inspirada en Balatro con la paleta tinta/teal/rojo/naranja (la misma de la portada del GDD), siempre oscurecida para que las cartas destaquen.

---

## 6. Espaciado y retícula

- Unidad base: **8 px** (a 1080p). Escala: `space.1` 4 · `space.2` 8 · `space.3` 12 · `space.4` 16 · `space.5` 24 · `space.6` 32 · `space.7` 48 · `space.8` 64.
- Márgenes seguros de pantalla: 64 px laterales, 48 px arriba y abajo.
- Separación mínima entre cartas de la mano: `space.3`; al inspeccionar, la carta seleccionada sube `space.5` y escala 1,12.
- Proporción de carta: vertical, aproximadamente 2:3, como el naipe español.
- Distribución del HUD de duelo (GDD 10.2): rival y mano oculta arriba, mesa de bazas en el centro, mano propia abajo, apuestas a la derecha, Reyes y acompañante a la izquierda, marcadores en la franja media.

---

## 7. Iconografía

- **Estilo:** trazo tinta de grosor constante (`stroke.m`), formas redondeadas, relleno plano con un único color semántico y, como mucho, una luz crema.
- **Palos:** dibujados como en el logo (espada con empuñadura dorada, basto de madera con hojas, moneda de oro con efigie, copa roja). En tamaño pequeño se simplifican a silueta.
- **Salas del mapa:** dos cartas (duelo), bocadillo (evento), caja de cromos (tesoro), bolsa de garbanzos (tienda), corona (jefe), amanecer (despertar del tutorial), avión de papel (acompañante).
- **Señales en el escenario** (de «El colegio»): flechas de color en el suelo para **ruta**, carta sobre la mesa para **interacción**, línea roja para **límite**. Un decorado no interactivo nunca usa esas señales (GDD 9.1).
- Los símbolos ● ◆ ★ y los iconos de palo se integran en TextMeshPro como *sprite asset*, porque Nunito no incluye esos glifos.

---

## 8. Componentes base

### 8.1 Carta

Anatomía (de arriba abajo):

1. **Esquina superior:** valor + icono de palo (siempre visibles, también en la mano abanicada).
2. **Ilustración:** marco interior con `radius.card` menos 4 px.
3. **Nombre** (`type.title`, Lilita One).
4. **Chips:** familia (criaturas, deportes, juegos de mesa, tgc/anime) y rareza con símbolo.
5. **Texto de efecto** (`type.body`, Nunito) con valores concretos, nunca «aumenta la fuerza» sin número (GDD 5.5).

| Estado | Tratamiento |
|---|---|
| Normal | Cara crema, `stroke.m`, `shadow.card` |
| Hover / inspección | Escala 1,12, sube `space.5`, `stroke.l`, panel de efecto ampliado |
| Seleccionada | Filete exterior oro de 4 px + destello |
| No jugable | Desaturada al 60 % + candado o icono de motivo; el tooltip explica por qué |
| Jugada en la mesa | Sin hover; indicador de quién ganó la baza |

### 8.2 Marcador de garbanzos

- Dos marcadores separados (jugador y rival), cada uno de 0 a 15.
- Número grande en `type.display.m` + fila de garbanzos (15 huecos, en grupos de 5).
- Al sumar: los garbanzos «caen» uno a uno; al llegar a 15, extrusión dorada y destello.

### 8.3 Botones de apuesta

- Botón primario: fondo oro, texto tinta en Lilita One, `stroke.m`, `shadow.card`.
- El color de fondo sigue el escalado de `color.bet.*` según el canto.
- Botones de respuesta: **Vull / Quiero** (verde victoria) y **No vull / No quiero** (rojo derrota), según el idioma. Siempre con la consecuencia en una segunda línea: «si rechazas, el rival gana 2» (GDD 10.2).
- Las apuestas nunca están asignadas a teclas de movimiento.

### 8.4 Paneles y diálogo

- Panel claro: marfil, `radius.m`, `stroke.m`, `shadow.float`.
- Panel oscuro (HUD, pausa): tinta al 92 %, texto crema, filete oro superior de 3 px.
- Bocadillo de diálogo: crema con contorno tinta y cola hacia el personaje; nombre del hablante en Lilita One con el color del personaje (mostaza para el niño, azul para el Campeón).

### 8.5 Avisos de reglas

| Variante | Fondo | Barra izquierda | Uso |
|---|---|---|---|
| Base (decidido) | `#FFF3D3` | Oro | Regla aprobada |
| Propuesta (por validar) | `#E6F2FB` | Azul recreo | Regla en pruebas |
| Cita / texto narrativo | Marfil | Naranja | Cartas de la abuela, frases de NPC |

### 8.6 Banda de título

Fondo tinta, texto crema en Lilita One, número de capítulo en oro, barra izquierda oro y filete inferior naranja. Se usa en pantallas de sector, en la presentación del jefe y en los capítulos del GDD.

---

## 9. Movimiento

| Token | Duración | Curva | Uso |
|---|---|---|---|
| `motion.fast` | 120 ms | ease-out | Hover de carta y botones |
| `motion.base` | 220 ms | ease-out-back (rebote suave) | Jugar carta, abrir panel |
| `motion.slow` | 360 ms | ease-in-out | Transición de cámara a la mesa, cambio de pantalla |
| `motion.emphasis` | 320 ms | pulso + sacudida de 2 px | Subir apuesta, cantar Truc o Envit |

Reglas:

- Una animación nunca cambia un resultado ni puede repetir un efecto (GDD 5.4); la lógica se resuelve antes de animar.
- Con **«Reducir animaciones»** activado, los movimientos se sustituyen por fundidos de 120 ms y se eliminan sacudidas y partículas.

---

## 10. Accesibilidad

- **Nunca solo color:** palos con forma, rarezas con símbolo, salas con icono, estados con texto (GDD 10.2).
- Texto con contraste mínimo **4,5:1**, o **3:1** a partir de 24 px o en negrita grande (ver §3.4).
- **Tamaño de texto** configurable: 100 % · 125 % · 150 %. Los paneles crecen en vez de cortar texto.
- **Daltonismo:** el par rojo/verde de aceptar/rechazar también se distingue por icono (✓ / ✕) y posición fija.
- Volúmenes separados (música, efectos, voces) y equivalente visual de todo sonido importante.
- Foco de teclado o mando siempre visible: filete oro de 4 px.

---

## 11. Voz y tono de los textos

- **Cercano y con humor infantil**, sin ser condescendiente. El niño es curioso y humilde; los rivales tienen personalidad, pero no son villanos.
- **Las reglas, claras y con números:** «Si aceptas, la mano vale 2. Si rechazas, el rival gana 1.»
- **Frases cortas** en duelo: una o dos líneas por intervención (GDD 8.4).
- La derrota invita a volver: «¿Otra partida? Esta vez con otra combinación.»

---

## 12. Implementación en Unity

### 12.1 Estructura de carpetas (*propuesta*)

```
Assets/_Balatruc/DesignSystem/
├── Tokens/          BalatrucPalette.asset, BalatrucTypography.asset, BalatrucMotion.asset
├── Fonts/           LilitaOne SDF.asset, Nunito-Regular SDF.asset, Nunito-Bold SDF.asset, Nunito-Italic SDF.asset
├── Materials/       LilitaOne - Contorno.mat, LilitaOne - Extrusion.mat
├── Sprites/         Palos.asset, Rarezas.asset (TMP Sprite Assets), Iconos-Sala/
└── Prefabs/UI/      Carta, Marcador, BotonApuesta, Panel, Bocadillo, BandaTitulo
```

### 12.2 Paleta como ScriptableObject con Odin

```csharp
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

public enum Palo { Oros, Copas, Espadas, Bastos }
public enum Rareza { Comun, Rara, Especial }
public enum TipoSala { Entrada, Duelo, Evento, Tesoro, Tienda, Jefe }

[CreateAssetMenu(menuName = "Balatruc/Design System/Paleta", fileName = "BalatrucPalette")]
public class BalatrucPalette : ScriptableObject
{
    [Title("Núcleo (logo)")]
    public Color tinta   = new Color32(0x03, 0x20, 0x27, 0xFF);
    public Color crema   = new Color32(0xFB, 0xEB, 0xC9, 0xFF);
    public Color marfil  = new Color32(0xFF, 0xF8, 0xEC, 0xFF);
    public Color oro     = new Color32(0xF9, 0xAC, 0x13, 0xFF);
    public Color naranja = new Color32(0xEF, 0x7D, 0x1A, 0xFF);
    public Color rojo    = new Color32(0xE0, 0x4A, 0x1F, 0xFF);
    public Color madera  = new Color32(0x5A, 0x3E, 0x1D, 0xFF);

    [Title("Acentos")]
    public Color azulRecreo  = new Color32(0x0C, 0x7F, 0xC7, 0xFF);
    public Color marinoPatio = new Color32(0x22, 0x2D, 0x4C, 0xFF);

    [Title("Semántica de juego")]
    [DictionaryDrawerSettings(KeyLabel = "Palo", ValueLabel = "Color")]
    public Dictionary<Palo, Color> palos = new();          // requiere SerializedScriptableObject
    [TableList] public List<EstiloRareza> rarezas = new();
    [TableList] public List<EstiloSala> salas = new();

    [Serializable]
    public class EstiloRareza
    {
        public Rareza rareza;
        public Color color;
        [PreviewField(40)] public Sprite simbolo;   // ●, ◆, ★
    }

    [Serializable]
    public class EstiloSala
    {
        public TipoSala tipo;
        public Color acento;
        public Color tinte;
        [PreviewField(40)] public Sprite icono;
    }
}
```

> Si se usa el `Dictionary`, la clase debe heredar de `SerializedScriptableObject` (serializador de Odin). Con `ScriptableObject` normal, sustituirlo por una lista como en rarezas y salas.

Uso recomendado:

- Un único asset `BalatrucPalette` referenciado por un `ThemeProvider` en la escena de arranque.
- Componentes como `ThemedImage` o `ThemedText` leen un token (enum o clave) en lugar de un color fijo, para que un cambio de paleta se propague sin tocar prefabs.
- Registrar la paleta núcleo también en las preferencias de Odin (apartado *Color Palettes*) como «Balatruc» y usar `[ColorPalette("Balatruc")]` en los campos `Color` de cartas, Reyes y NPC: así el equipo elige siempre colores del sistema desde el inspector.

### 12.3 TextMeshPro

- Crear los *Font Assets* SDF con el juego de caracteres **Latin-1 + Latin Extended-A** (cubre castellano y valenciano, incluido el punto volado de *l·l*).
- *Fallback*: Nunito → una fuente amplia (p. ej. Noto Sans) para glifos raros.
- Material «Lilita One – Contorno» (*punto de partida*): cara crema, *outline* tinta de grosor 0,2, *underlay* tinta desplazado hacia abajo y a la derecha, sin suavizado. Ajustar a ojo frente al logo.
- Material «Lilita One – Extrusión»: como el anterior, con un segundo *underlay* naranja más desplazado para imitar el canto del logo.

### 12.4 Cartas con CraftCards

- Crear una plantilla de carta por rareza y que lea colores y símbolos de `BalatrucPalette` (no de valores incrustados en la plantilla).
- Separar los **datos de diseño** (ScriptableObject de la carta: palo, valor, familia, rareza, efecto) del **estado de la expedición** (mejoras temporales), como pide el GDD 11.3.
- Comprobar qué expone el asset para color de marco, textos y VFX antes de decidir si los tokens se aplican desde la plantilla o desde un componente propio.

### 12.5 Nomenclatura

- Tokens: `categoria.subcategoria.nombre` en minúsculas y con guiones (`color.room.tesoro`, `type.body`, `motion.fast`).
- Prefabs de UI: `UI_<Componente>_<Variante>` (`UI_BotonApuesta_Primario`, `UI_Carta_Especial`).
- Sprites: `ICO_<Grupo>_<Nombre>` (`ICO_Sala_Tienda`, `ICO_Palo_Oros`).

---

## 13. Aplicación en documentos

El GDD v1.1 ya aplica este sistema; sirve de ejemplo para futuras entregas:

| Elemento | Tratamiento |
|---|---|
| Portada | Espiral pixelada tinta/rojo/naranja, logo, concept art enmarcado como naipe, panel crema con datos |
| Capítulos (Título 1) | Banda tinta, texto crema en Lilita One, número oro, filete naranja |
| Apartados (Título 2) | Lilita One tinta, número en rojo envit, barra izquierda oro |
| Subapartados (Título 3) | Nunito Bold, azul recreo |
| Cuerpo | Nunito 10 pt, tinta suave, interlineado 1,13 |
| Tablas | Cabecera oro con texto tinta; filas alternas marfil; color semántico en la primera columna (salas, sectores, rarezas, cantos, equipo) |
| Avisos | «Base del proyecto» en oro, «Propuesta» en azul, citas en naranja |
| Imágenes | Esquinas redondeadas y contorno tinta, como un naipe |
| Diagramas | Nodos crema con contorno tinta y sombra dura; colores semánticos por tipo |

Las fuentes van incrustadas en el .docx, así que el documento se ve igual aunque no estén instaladas.

---

## 14. Pendiente de definir

- [ ] Validar la paleta núcleo y las paletas de sector con el arte 3D real (iluminación de Unity).
- [ ] Diseñar el set definitivo de iconos (palos, salas, familias) y exportarlo como TMP Sprite Asset.
- [ ] Plantillas de carta por rareza en CraftCards y prueba de legibilidad a 1080p y 720p.
- [ ] Glosario bilingüe de términos del Truc (castellano / valenciano).
- [ ] Maqueta del HUD de duelo aplicando el sistema (a partir del boceto del GDD 10.2).
- [ ] Identidad sonora alineada con el movimiento (cantos, subida de apuesta, garbanzos).
- [ ] Decidir si el fondo en espiral del duelo cambia de color por sector.

### Encuadre de prueba del aula 03

La cámara de exploración tiene 39° de inclinación y 36° de campo visual vertical. Para revisar una variante, recorrer las cuatro esquinas y comprobar que el niño conserva pies y cabeza dentro del encuadre. La pizarra queda al norte y la pared sur se oculta desde la cámara. Las placas identifican el aula desde el pasillo.

### Patio y pasillo exterior

El prefab jugable conserva la orientación del suelo y los fondos. Cada lado tiene su cierre, portillo y variante de fachada de 16 o 24 m. La primera llegada elige la fachada y los retornos respetan esa elección. Si el edificio ocupa el sur se oculta la fachada alta para encuadrar al jugador. La valla sur queda visible en las demás distribuciones. Limitar la cámara y las colisiones al suelo jugable, excluyendo el terreno decorativo.

Para el patio jugable, dimensionar el terreno decorativo según el borde superior de la vista panorámica con la cámara alejada. No incluirlo en los límites de movimiento. El perímetro de 64 × 32 m lleva 104 baldosas de 4 × 4 m agrupadas en una malla, con el patio de 24 × 16 m libre en su interior. Conservar las texturas originales `T_Pradera_24` y `T_Sendero` al preparar los mapas de 4 m. El césped del patio usa UV continuas para mantener las sombras en su sitio. Las tres piezas independientes usan zonas sin sombras. Centrar los caminos sobre el eje del portillo, con el inicio de la primera pieza en el umbral. Colocarlos 14 mm por encima del césped con recorte alfa, sin colisión. Hay cinco piezas en cada lateral, tres al norte y una al sur. Cada grupo Sendero depende del portillo de su lado. Los dos laterales tienen recorridos distintos. En los planos de vegetación dejar un margen vertical del 1 % en las UV y usar `Clamp` para evitar que el extremo opuesto de la textura aparezca al pie de las plantas. Usar planos de una cara para la pintura de la pista y la tiza.

En la composición de 24 × 16 m, centrar los accesos en cada lado y mantener despejado el eje entre portillos. El ejemplo lleva la fachada al oeste. El camino del este tiene su propio reparto de flores y arbustos. El fondo norte prolonga el camino hasta el borde del césped sin mostrar el edificio de destino. En el patio se ven el murete bajo, la valla de rejilla y el portillo sur. La abertura identifica la salida sin flechas en el suelo. Reservar la ocultación frontal para paredes interiores que tapen al personaje.

Distribuir cada margen del camino por separado. Alternar claros de hierba, árboles sueltos y grupos de flores de distinta composición, sin repetir hileras en espejo. En el fondo norte, dejar 62 cm como mínimo entre el plano de flores y el borde de tierra a su altura. Comprobar la proyección desde el portillo y durante el seguimiento lateral al cambiar la curva o la cámara.

El fondo norte de `Fondos_Patio_01` tiene seis capas fijas. El pivote común se alinea con el portillo. Usar material opaco para pradera y sendero y recorte alfa sin proyección de sombras para las cuatro capas de vegetación. La separación entre planos produce el paralaje. En la prueba de 24 × 16 m a 16:9, con inclinación de 39°, campo vertical de 36° y límite de 3,05 m, se ven hasta 7,98 m del sendero de 15,25 m. Mantener la cámara de salas y reservar el bosque opcional para vistas más bajas.

En el borde del camino, colocar el seto al fondo, alternar arbustos bajos con plantas de hojas largas y agrupar flores en primer plano sin invadir el paso. En los alcorques, reservar espacio para las raíces y dejar visible parte de la tierra. Las doce piezas de `Vegetacion_Patio_01` comparten el atlas opaco `T_Vegetacion_Patio.png`. Usar UV2 independientes para hornear iluminación.

La fuente de patio conserva la gota y el pulsador cálido de la fuente interior sobre un pedestal azul. Dejar libre el frente de la cubeta. La rejilla mide 18 mm de alto y comparte el atlas de la fuente. En la prueba se sitúa a 41,9 cm por delante del eje del pedestal y se hunde 8 mm en el pavimento. Evitar que la rejilla añada un escalón de colisión.

Las marcas de juegos de patio usan tiza pastel con bordes irregulares. Colocar la base 2 mm por encima del pavimento y las X y O a 6 mm del suelo. Usar recorte alfa, sin proyección de sombras ni colisión en los dibujos. Mantener el eje de acceso despejado. El concepto aprobado del pasillo exterior se guarda en `Arboles_Bancos_Patio_01/Concepto_Pasillo_Exterior.png`.

En el patio, agrupar el banco de listones miel y metal azul con un árbol de copa ancha y un alcorque de ladrillo teja. Para espacios estrechos usar la copa alta, el alcorque bajo y el banco corto. Mantener libres las líneas de paso y la vista de los portillos.

Desde el portillo norte dejar el camino abierto entre flores, matorrales y árboles. Evitar que se vea el final del recorrido desde el patio. El pasillo exterior tendrá un recorrido lateral de arena clara fina, con arbustos y árboles entre el camino y la fachada del fondo. La puerta lateral del edificio de destino conduce directamente al aula. Pendiente de montaje.

La fachada de 3,05 m combina revoco crema, franja salvia, base de ladrillo y ventanas azules con reflejos pintados. Usar los conjuntos de 16 m en los lados cortos y de 24 m en los largos. El origen coincide con el centro del umbral a ras del suelo. Girar el conjunto completo hacia el patio sin escalarlo en negativo. Para una entrada lateral de pasillo usar el conjunto de 4 m. Si la fachada sur oculta al jugador, ocultar sus elementos visuales desde la cámara conservando el acceso jugable.

El portillo usa barras verticales y un tirador mostaza para distinguir la entrada de la cuadrícula fija. En el hueco de 2 m, alinear el centro de `Portillo_Doble_01` con el suelo. Las hojas giran en sentidos opuestos sobre ejes a 0,95 m del centro. Mantener los anclajes fijos al muro y al poste. Con ambas hojas a 90° quedan unos 1,70 m de paso entre manillas.

La valla usa acero azul grisáceo mate con cuadrícula abierta de varillas 3D. Las medidas de los paneles se toman entre centros de poste. Colocar los paneles a 0,80 m y elegir el poste según el apoyo, `Poste_Murete_080` o `Poste_Pilar_092`. Los remates quedan a 2,156 m. Compartir un único poste en los giros y usar el tramo de 75 cm para enlazar el pilar de acceso con la retícula.

El murete de ladrillo teja lleva cuatro hiladas, zócalo tostado y albardilla crema de 36 cm de ancho. La valla se apoyará a 80 cm del suelo. La esquina reserva 1 m por lado medido desde el cruce de los ejes. Los pilares de remate ocupan 50 cm cada uno y alcanzan 92 cm. Dejar 2 m libres entre sus caras interiores para el portillo de prueba.

En el primer patio, concentrar la media pista teja en el lado izquierdo y reservar la derecha para sombra y encuentro. Desde el portillo norte, alinear el camino con una entrada escolar a distancia media. Repetir su silueta, el zócalo salvia y la carpintería azul en la fachada de llegada del pasillo exterior. Los árboles enmarcan la entrada sin taparla.

### Pasillo exterior y fachadas del colegio

`Corridor_Pasillo_Exterior_02` usa el eje X, con el portillo a la izquierda y la puerta simple a la derecha. Los umbrales visuales quedan en ±11,36 m y el recorrido nominal mide 24 m. Mantener el camino despejado y agrupar la vegetación a distintas profundidades. El pavimento del patio y el alcorque continúan al otro lado de la valla.

En `Art/Environment/Colegio/Pasillo_Exterior` se guardan las piezas, los materiales URP y las texturas. Para los cinco fondos usar Unlit, recorte alfa de 0,45 salvo en el cielo opaco y sombras desactivadas. Las capas de pabellón, arboleda, lomas, sierra y cielo quedan a 16, 21, 28, 39 y 53 m. La perspectiva produce el paralaje. Conservar los materiales del patio cuando se reutilicen sus texturas.

`Patio/Fachada_Patio_02` incluye las versiones de 16 m para este y oeste y 24 m para norte y sur. En la sala jugable cada cubierta pertenece a su edificio, con dos faroles hexagonales en el portal. Incluir la cubierta sur en `cameraSideRenderers`. Los portillos y vallas conservan su visibilidad.

En `CorridorCatalog_School_Test`, asignar el exterior a `Playground Path` y reservar `Shapes` para los interiores. Las formas fijas tienen prioridad. Los catálogos sin camino exterior conservan su selección habitual. `ExteriorCorridorLayout` refleja solo el grupo `Paisaje` en X cuando el portillo corresponde a `End`. Mantener fuera del grupo el suelo de colisión, los puntos de aparición, los disparadores y el anclaje del duelo. Si ambos extremos son portillos, se sustituye el colegio por una segunda entrada de patio.

### Pasillo interior del colegio

En las dos paredes laterales, colocar las placas junto al marco hacia el fondo del pasillo (Z local +0,80 m). Así quedan dentro del encuadre cuando la cámara alcanza el límite de cada extremo.

Colocar la identificación del aula junto a la puerta y reservar la señal superior de salida para el acceso al patio. Las aulas genéricas usan las placas 01–06 y, desde la 07, una placa con texto variable. La numeración sigue el orden de identificadores de las aulas genéricas de la planta. En las tres aulas básicas, el módulo de puerta tiene un desplazamiento de 0,15 m hacia fuera en el eje Z local del hueco para alinear su pared interior. Mantener el trigger y el punto de aparición en sus posiciones originales.

Las flechas de la pared del fondo indican el destino físico de cada extremo. `CorridorSignage` conserva la flecha izquierda arriba y la derecha abajo aunque se recorra el pasillo en sentido inverso. En el prefab de sala, `RoomController > Sign Destination` admite `Classroom` (Aulas), `Playground` (Patio), `Library` (Biblioteca) y `Unknown` (flecha sin texto). Para un aula especializada, elegir `Classroom` y asignar su placa específica en `Corridor Plate`. Evitar números fijos en formas reutilizables. Los anclajes se rellenan al generar el mapa y quedan vacíos en la vista del prefab.

En `Corridor_Pasillo_Interior_02` las puertas cierran los laterales y el frente queda abierto a cámara. La referencia de Blender usa una perspectiva lateral de 3,75° de inclinación y unos 26° de campo vertical en 16:9. Son valores de composición para comparar con la cámara del juego. Mantener el eje de paso libre, alternar las familias de taquillas y reservar asientos para los NPC. Las placas de orientación van en la pared y deben coincidir con los destinos del patrón.
