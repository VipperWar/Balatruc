# Balatruc · Changelog respecto al GDD v1.1

> **Alcance:** cambios introducidos durante la fase **Creación de mazmorras** (GDD 2.2) frente al GDD v1.1 del 20/10/2026.
> **Fechas:** 23/10/2026 – 08/11/2026 · **Responsables de la fase:** Steven, Daniel. La entrada más reciente va primero.
> Código en el repositorio de Unity (`Assets/_Balatruc/Code`, rama `feature/steven`), validado con los tests de EditMode y `Tools/MapConsole`. **Aún no se ha incorporado al GDD.**

Leyenda: 🔄 cambiado · ➕ nuevo · ✅ se mantiene · ⏳ pendiente

**Formato de las entradas.** Cada entrada empieza con una doble línea y una cabecera con el autor (nombre y primer apellido) y la fecha completa al final de la línea. Debajo, el título de la entrada y sus apartados con la numeración del GDD.

---

---

## Daniel Carracedo · domingo 08/11/2026

**Primeros modelos 3D del aula: pizarra, pupitre y silla, materiales y prueba de integración en el mapa procedural**

> Modelos creados en Blender e incorporados a Unity en `feature/Daniel`. Primera versión del entorno escolar, tomando **Toon Classroom – School scenario** como referente visual principal. La integración utiliza los prefabs, catálogos y componentes existentes del mapa.

### 2.2 Fases y tareas — Creación del entorno visual

| Tarea del GDD | Estado |
|---|---|
| Creación de entorno visual de las salas y pasillos | ➕ Primer conjunto de mobiliario de aula: pizarra, pupitre y silla, con materiales básicos y prefabs reutilizables |
| Aplicación de estándares visuales | ➕ Primera prueba de formas, proporciones y colores en Unity; texturas detalladas y acabado visual pendientes |

### 7.3 Nivel 2: El colegio

- ➕ `Room_Classroom_Test`: variante de `Room_Greybox_4Doors` que hereda la estructura de la sala y sus puertas e incorpora los tres objetos de decoración.
- La pizarra se coloca en la pared norte, a un lado de la puerta, en `(-4, 2, 5.5)` y girada 180° en Y hacia el interior. El pupitre y la silla se sitúan delante, en `(-4, 0, 3.5)` y `(-4, 0, 3)`, respectivamente.
- Pupitre y silla tienen una **escala uniforme de 1,5 en la variante de sala**; sus prefabs de entorno mantienen escala raíz 1. Es un ajuste de composición de esta prueba.

### 9.1 Elementos del escenario

| Elemento | Modelo importado | Prefab reutilizable |
|---|---|---|
| Pizarra con marco, repisa, borrador y tiza | `Art/Environment/Chalkboard/Chalkboard.fbx` | `Prefabs/Environment/ENV_Chalkboard.prefab` |
| Pupitre de aula | `Art/Environment/Table/Pupitre_Aula_02.fbx` | `Prefabs/Environment/ENV_Table.prefab` |
| Silla de aula | `Art/Environment/Chair/Silla_Aula_01.fbx` | `Prefabs/Environment/ENV_Chair.prefab` |

Todas las rutas anteriores parten de `Assets/_Balatruc/`.

- ➕ Materiales extraídos a las carpetas `Materials` de cada modelo: madera escolar, verde de pizarra, fieltro, tiza blanca y metal pintado azul grisáceo. Mesa y silla tienen sus propios archivos de material, aunque compartan nombres y criterio visual.
- ➕ Prefabs con un objeto raíz para colocar el conjunto y el modelo FBX como hijo, conservando su orientación de importación.
- El conjunto constituye una primera versión con colores básicos; las texturas pintadas, marcas de uso y detalles de acabado quedan para una segunda pasada.

### 11.3 Plug-ins y herramientas utilizados — Integración Blender → Unity

- ➕ Exportación de los modelos de Blender a FBX e incorporación de modelos, materiales, prefabs y sus archivos `.meta` al proyecto.
- ➕ `Content/Map/RoomCatalog_Classroom_Test.asset`: catálogo de prueba con `Room_Classroom_Test` como única forma genérica. Conserva el tamaño de celda de **20 × 12 m**, los contenidos por tipo de sala y el contenido del guardián del catálogo original.
- 🔄 `Scenes/_Sandbox/Sandbox_Map.unity`: el campo `Catalog` de `MapBuilder` pasa a referenciar el catálogo de aula. El generador instancia la variante decorada usando el código existente; no se han modificado scripts C# en esta integración.
- ✅ La sala y el catálogo greybox originales se conservan. El cambio de catálogo se aplica al sandbox; la escena `Map` mantiene su configuración anterior.

### 11.4 Complejidad general y nivel de acabado

- ✅ Pizarra probada manualmente por Daniel en el juego: orientación, tamaño respecto al personaje y presencia en las salas generadas. Su silueta se reconoce desde la cámara; la tiza y el borrador tienen poca presencia a esa distancia.
- ➕ Pupitre y silla incorporados a la variante de aula para continuar las comparaciones de proporciones y lectura desde la cámara del juego.
- ⏳ Completar el conjunto con estantería y objetos pequeños, y revisar el acabado del aula como conjunto. Esta entrada documenta la integración de assets y la prueba visual indicada; no supone una nueva validación mediante tests de EditMode ni una comprobación de build.

---

---

## Steven Silva · lunes 26 de octubre de 2026

**Segunda jugabilidad de mapa (salas y pasillos), regla de adyacencia, guardián del piso, mapa seguro nuevo, guardar y continuar, menú de pausa, minimapa y opciones**

> Incluye el trabajo del domingo 25/10. Recoge el cambio de enfoque acordado con Daniel el 25/10: pasar del modelo *Isaac* (puerta → sala) a uno tipo *Darkest Dungeon* (sala → pasillo → sala), **conservando las dos versiones**. Todo en `feature/steven`, **aún sin commit**.
> ⚠️ Con las reglas nuevas activadas en `MapGenerationConfig`, **las semillas dan mapas distintos** a los de las entradas anteriores (también en el modo sala a sala).

### 2.2 Fases y tareas — Creación de mazmorras

| Tarea del GDD | Estado |
|---|---|
| Creación de movimiento en entorno 3D | ➕ **Segunda jugabilidad: salas y pasillos.** Se elige en el menú de opciones y convive con la de sala a sala |
| Creación de piso como conjunto de mapas | 🔄 Reglas nuevas del grafo: regla de adyacencia, una sola puerta en entrada y salida, guardián del piso y mapa seguro nuevo. ➕ La expedición se guarda y se puede continuar |
| Creación de los tipos de "salas" | ➕ Guardián (subjefe) en los pisos sin jefe. 🔴 Sigue faltando el comportamiento de duelo, cofre, tienda y evento; el duelo de pasillo es provisional (diálogo) |

### 7.1 Estructura general y relación entre niveles

#### Dos modos de mapa ➕

| Modo | Duelos | Salas | Estado |
|---|---|---|---|
| **Sala a sala** (*Isaac*) | En las salas de combate | Todas con contenido | ✅ El de siempre |
| **Salas y pasillos** (*Darkest Dungeon*) | En los pasillos | Eventos, tesoros y tienda. Las salas de combate quedan como **salas de paso** | ➕ Greybox jugable en Sandbox_Map |

- Los dos modos usan **el mismo piso** (`FloorMap`): misma semilla, mismas salas. Cada conexión del grafo es un pasillo en el modo nuevo.
- El modo se elige en **Opciones** (menú principal) y se guarda en `PlayerPrefs`. La run lo copia al empezar (`RunState.mapLayout`): cambiarlo a mitad de partida solo afecta a la siguiente.
- Se puede **volver atrás** por un pasillo.

#### Una sola puerta en entrada, salida y jefe ➕

- La entrada, la salida y la sala del jefe tienen **siempre una sola puerta**. `MapValidator` lo exige en todos los pisos (los pisos anteriores ya lo cumplían).
- 🔄 La **tienda y el tesoro** siguen colocándose al fondo de un callejón, pero **pueden ganar puertas** por la regla de adyacencia.

#### Regla de adyacencia ➕ (sustituye a «como máximo una bifurcación por piso»)

- **Una sala con 3 o más salas pegadas abre puerta a todas.** No usa azar.
- No abren ni reciben puertas nuevas la entrada, la salida, el jefe ni la sala secreta.
- Crea **ciclos**: el piso deja de ser un árbol. En pisos de 8 salas, el 29 % tiene algún ciclo; en el piso 1 (6–7 salas, una rama) no hay ninguno.
- Se descartó una primera versión en la que tienda y tesoro también tenían una sola puerta: el piso 1 solo garantiza 1 callejón y el 60 % de las semillas acababan en el mapa seguro.

#### Guardián del piso ➕ (subjefe)

- En los **pisos sin jefe**, el combate asegurado (GDD 7.1) es el **guardián**, siempre en la **antesala de la salida**. Como la salida tiene una sola puerta, esa sala es obligatoria aunque haya ciclos.
- En el **piso del jefe no hay guardián**: el combate asegurado se elige como antes, en una sala obligatoria al azar.
- El guardián cuenta para el mínimo de 2 combates. Tiene contenido propio (`Content_Guardian`, `Content_CorridorGuardian`), más grande y en rojo oscuro.

#### Duelo de sala en el modo pasillos ➕

- El duelo **pertenece a la sala de combate**, no a un pasillo. Cualquier pasillo que entre en ella puede lanzarlo; se juega **en el primero que se cruce hacia ella** y, al ganarlo, la sala queda resuelta (`RoomNode.resolved`) y los demás pasillos quedan libres.
- En un pasillo entre dos salas de combate, el duelo depende del sentido: se disputa la sala hacia la que se avanza.
- Así los dos modos tienen **los mismos duelos y la misma garantía**: todo camino de la entrada a la salida cruza una sala de combate.

#### Garantías y restricciones (estado actualizado)

| Regla | Estado |
|---|---|
| Duelo garantizado en la ruta obligatoria | 🔄 Pisos sin jefe: el guardián. Piso del jefe: una sala obligatoria al azar |
| No se llega al jefe sin pasar por un duelo | ✅ Se mantiene en los dos modos |
| ➕ Nueva | Entrada, salida y jefe con una sola puerta |
| ➕ Nueva | La regla de adyacencia se cumple en todo el piso (también en el mapa seguro) |
| 🔄 Bifurcaciones | Ya no hay máximo: lo deciden la forma de las ramas y la regla de adyacencia |

#### Mapa seguro 🔄

```
       [T]
        |
  [E]--[C]--[G]--[S]        (piso del jefe: [C] en lugar de [G] y [J] en lugar de [S])
             |
            [TS]
```

- Antes era una línea de 6 salas con la tienda y el tesoro en la ruta, y no cumplía las reglas nuevas.
- Ahora tiene 6 salas y una ruta de 4 (los mínimos), la tienda y el tesoro en callejones a lados opuestos, dos combates obligatorios (el de la antesala es el guardián) y cumple la regla de adyacencia. Vale para los dos modos.
- En 20 000 expediciones no se usa ni una vez.

#### Resultados de la validación (20 000 expediciones, reglas del juego)

| | Piso 1 | Piso 2 (jefe) |
|---|---|---|
| Inválidos / mapas seguros | 0 / 0 | 0 / 0 |
| Guardián | 100 % | 0 % |
| Pisos con ciclos | 0 % | 29 % (1 ciclo: 24 % · 2: 5 %) |
| Combates | 2 (72 %) · 3 (28 %) | 3 (67 %) · 4 (29 %) |
| Duelos en el camino más corto | 2 (72 %) · 3 (28 %) | 1 (3 %) · 2 (28 %) · 3 (54 %) · 4 (15 %) |
| Tienda / tesoro en callejón | 100 % / 0 % | 84 % / 84 % |
| Pasillos | 5–6 | 7–9 |

### 9.1 Elementos del escenario

| Elemento | Estado |
|---|---|
| 🔄 Puertas y pasillos | Sala a sala: **sin pasillos**, como antes. Salas y pasillos: cada puerta lleva a un **pasillo de unas 5 unidades de ancho** (greybox de 24 × 5 m) |
| ➕ Pasillo | Todos se recorren **en horizontal** en pantalla. Los que van al oeste se montan al revés, para que la sala del oeste quede a la izquierda. Se montan en una zona aparte del mundo; las salas siguen donde estaban |
| ➕ Capas de fondo | Tres capas con paralaje simulado (`ParallaxLayer`) al estilo *Hollow Knight*, para disimular lo estrecho del pasillo |
| ➕ Duelo de pasillo | Rival y barrera que corta el paso. Provisional: un diálogo y, al cerrarlo, el duelo cuenta como ganado |
| ➕ Sala de paso | En el modo pasillos, las salas de combate quedan vacías |
| ➕ Guardián | Rival más grande en la antesala de la salida (o en su pasillo) |

### 10.1 Diagrama de navegación entre pantallas

- ➕ **Opciones** en el menú principal (objeto «Opciones» de la habitación): panel `UI_OptionsPanel` con el cambio de jugabilidad del mapa y la **elección de idioma** (Español, English, Valencià; cada uno con su nombre en ese idioma). El idioma se aplica al momento y se recuerda en los siguientes arranques. Se cierra con su botón o con Esc.

- ➕ **Continuar partida:** al elegir el portátil con una expedición guardada, se pregunta *Continuar / Nueva expedición / Cancelar*. Si la partida está dañada o es de otra versión, se avisa y se ofrece empezar otra.
- ➕ **Pausa (Esc)** en la exploración: *Continuar*, *Opciones*, *Crear otro mapa* (pide confirmación y regenera el piso actual con otra semilla, como R en el sandbox), *Guardar y salir* (guarda y cierra el juego) y *Abandonar* (pide confirmación, borra la partida y vuelve al menú principal), como pide el GDD 10.1. El tiempo se detiene mientras está abierta.

### 10.2 Interfaz en pantalla (HUD/OSD)

- ➕ **Arriba a la izquierda:** `{semilla} - {piso}/{total}`, solo números (la semilla solo si se activa en *Opciones*; oculta por defecto). Debajo, el botón **ESC**, que abre la pausa.
- ➕ **Brújula arriba en el centro** (oculta por defecto; se activa en *Opciones*):
  - *Sala a sala:* `anterior — ACTUAL — siguiente`.
  - *Salas y pasillos:* `anterior — pasillo — ACTUAL — pasillo — siguiente`; dentro de un pasillo, `anterior — PASILLO — siguiente`.
  - «Anterior» es la sala de la que se viene; «siguiente», la próxima sala del camino más corto hacia la salida o el jefe. Cada sala lleva su color y el nombre de su tipo; la actual, un marco dorado.
  - Salas y pasillos unidos sin huecos, dentro de un marco solo de borde (interior transparente).
- ➕ **Escala de la interfaz** en *Opciones* (0,75–1,5×): agranda el HUD (semilla y piso, ESC, TAB/M y brújula) sin moverlo de su esquina.
- ➕ **Abajo a la derecha:** **TAB** (mazo de la expedición; ⏳ de momento solo avisa de que no existe) y **M** (mapa). Se pueden pulsar con el ratón o con la tecla (GDD 10.4).
- 🔄 **Mapa (M):** el minimapa deja el HUD y se abre centrado con M; se cierra con M o Esc y no pausa. Cambia con el modo de mapa (salas pegadas con puertas cortas, o separadas por pasillos largos con el actual resaltado). **Tesoro amarillo, jefe rojo** y el resto blanco; la actual con marco dorado y las no visitadas apagadas; la secreta aparece al entrar. Marco de tamaño fijo y esquinas rectas: la **escala** de *Opciones* solo amplía el contenido y la **opacidad** afecta a todo el mapa. Los colores por tipo se pueden cambiar en el inspector (⏳ falta el submenú de opciones).

#### Guardado de la expedición ➕

- Una sola partida en JSON (`run.json` en la carpeta de datos del juego), con copia de seguridad: un cierre a mitad de escritura no la estropea.
- **Autoguardado:** al empezar cada piso, al entrar en cada sala y al ganar un duelo de pasillo (GDD 10.1: «al terminar cada sala»). Nunca durante un fundido.
- **Se conserva:** semilla, piso actual, modo de mapa, el piso entero (salas, puertas, guardián), qué salas están visitadas y resueltas, y los pasillos con su estado. Los pisos siguientes salen de la misma semilla.
- **No se conserva** la posición exacta: al continuar se aparece en la última sala; si se guardó dentro de un pasillo, en la sala de la que se venía. Tampoco hay todavía baraja, objetos ni garbanzos que guardar.
- Abandonar borra la partida. Empezar una expedición nueva la sustituye.

### 10.3 Perspectiva de cámara

| | Antes | Ahora |
|---|---|---|
| Salas | Ortográfica, 20° en X | ✅ Igual en los dos modos (`RoomCamera`) |
| ➕ Pasillos | — | **5° en X**, casi lateral, sigue al jugador en X sin salirse del pasillo (`CorridorCamera`). Misma cámara, sin girarla en Y, así que los controles no cambian |

### 10.4 Modo de control y asignación de entradas

- ➕ **Pasillos norte/sur:** W/S recorren el pasillo (además de A/D). Si se sale de una sala por la puerta sur, se sigue pulsando S en el pasillo y en la sala siguiente, y el personaje aparece mirando en el mismo sentido que en el mapa.
- 🔄 **Diálogos y cambios de piso:** el personaje ya no corta la animación al bloquearse. Deja de leer las teclas, frena y pasa a idle con la animación mezclada.
- ➕ Sandbox_Map: **P** cambia de modo y empieza la run otra vez. Con las flechas (sin jugador) se entra y se sale de los pasillos.

### Localización

- ➕ 41 claves nuevas en la tabla `UI` (es, en, ca-ES-valencia): `options.*`, `pause.*`, `menu.continue*`, `menu.newrun`, `ui.close`, `ui.cancel`, `ui.save.error`, `map.corridor.duel.*`.
- ➕ El idioma elegido se guarda en `PlayerPrefs` (`GameplaySettings`) y se aplica antes de cargar la primera escena.

### Arquitectura del código

| Capa | Piezas nuevas |
|---|---|
| **Core** (`Core/Map`) | `MapLayoutMode`, `CorridorNode`, `CorridorEncounter`, `CorridorPlanner` (pasillos sin azar; duelo de sala), reglas nuevas en `MapGenerationSettings` (`linkMinNeighbors`, `guardianRoom`, `loopChance`), `RoomNode.guardian`, `MapValidator.RequiredLinks`, `GuardianSlot`, `EveryPathCrossesCombat` |
| **Data** | `CorridorCatalog` (formas de pasillo y contenido del duelo y del guardián). `RoomCatalog`: contenido del guardián |
| **Game · Map** | `IMapNavigator`, `CorridorNavigator`, `CorridorController`, `CorridorExitTrigger`, `CorridorCamera`, `ParallaxLayer`, `CorridorDuel`, `PlayerTeleport`. `MapBuilder` monta los pasillos y elige el navegador según el modo |
| **Game · Map** (HUD) | `ExplorationHud` (semilla y piso, ESC, TAB, M), `CompassView` (brújula), `MinimapView` (mapa con M) y `PauseMenu` (Esc). Si la escena no los trae, `MapBuilder` los añade |
| **Game · Run** | `SaveSystem` (JSON con copia de seguridad), `GameplaySettings` (modo, idioma y minimapa en `PlayerPrefs`), `RunState.mapLayout` / `currentCorridors`, `RunManager.TryContinue` / `Save` / `Reroll` / `Abandon`, `Bootstrapper.ContinueRun` / `AbandonRun` / `SaveAndQuit` |
| **Game · MainMenu** | `OptionsPanel` (modo de mapa, idioma y minimapa), `MainMenuController.OpenOptions` y la pregunta de continuar |
| **Game · Presentation/Hud** | `ConfirmDialog.Choose`: diálogo de 2–3 opciones |
| **Editor** | *Balatruc > Mapa > Crear greybox de pasillo* y *Crear contenido del guardián*; *Balatruc > Menú > Crear prefab de opciones y enlazar en MainMenu*. *Preparar escena abierta* añade lo del modo pasillos |

- El modo sala a sala no cambia: `RoomNavigator` se mantiene y solo deja de escuchar las puertas cuando la run es de pasillos.

### 11.3 Plug-ins y herramientas utilizados

| Herramienta | Cambio |
|---|---|
| 🔄 `Tools/MapConsole` | Opciones nuevas: `--type sala/pasillo`, `--adyacencia`, `--adyacencia-combate`, `--guardian`, `--duelo-sala`, `--ciclos`, `--max-ciclos`, `--callejones`, `--mapa-seguro`. Estadísticas nuevas: ciclos, pasillos, guardián y duelos en el camino más corto. Sin opciones, la salida es idéntica a la anterior |

### 11.4 Complejidad general y nivel de acabado

| Punto | Estado |
|---|---|
| Plan de pruebas | ➕ 34 tests de EditMode: 33 de Core (pasillos, ciclos, guardián, duelo de sala y mapa seguro con cada combinación de reglas), que pasan con `dotnet test`, y `SaveRoundTripTests` (el piso y los pasillos sobreviven al JSON), que solo corre en Unity. ⏳ Falta pasarlos en el Test Runner |
| Criterio «guardar y continuar debe conservar… recursos» (11.4) | 🔄 Se conserva el mapa y su estado. Baraja, objetos y garbanzos aún no existen |
| Errores corregidos | `MainMenuOptionsSetup` usaba un método de `EditorSceneManager` que no existe en Unity 6.3 (el proyecto entraba en Safe Mode) |
| ⏳ Verificación en Unity | El código de escena del modo pasillos no se ha compilado fuera de Unity: falta probarlo en Sandbox_Map y en Map |

### Pendiente

| Tarea | Notas |
|---|---|
| Probar en Sandbox_Map | *Balatruc > Mapa > Preparar escena abierta*, Play y **P** para cambiar de modo. Repetir en `Map` |
| Ajustar el greybox del pasillo | Largo, ancho visible de la cámara y factores de paralaje son provisionales |
| Sala secreta con varias puertas | Que abra puertas a las salas pegadas al descubrirla. Falta decidir desde dónde se descubre y validar el piso en los dos estados |
| Duelo real | Sustituir el diálogo de `CorridorDuel` por la mesa de Truc (Ivan y Enrique) y la derrota |
| Submenú de colores del mapa | Los colores ya son editables por código (`MinimapView.SetColor`); falta la UI en Opciones y guardarlos |
| Mazo de la expedición (TAB) | El botón y la tecla existen; falta el panel del mazo |
| Fin de la run | Al vencer al jefe o perder, borrar la partida guardada y liquidar los garbanzos (GDD 5.8) |
| Puerta de la sala secreta | Guardar si se ha descubierto (hoy no hay forma de descubrirla) |
| Recuento de «ramas» en la consola | Con ciclos sale más alto de lo real: redefinirlo |
| Actualizar el GDD y el Design System | 7.1 (regla de adyacencia, guardián, una puerta en entrada y salida), 9.1, 10.1, 10.3, y color del guardián en §3.5 |
| PR de `feature/steven` | Commits hechos y separados por partes; falta el push (con Git LFS) y la PR |

### Anexo A. Decisiones pendientes de validación (nuevas)

| Decisión | Propuesta realizada | Qué debe validar el grupo |
|---|---|---|
| ➕ Dos jugabilidades de mapa | Se mantienen las dos, elegibles en Opciones | Cuál se queda tras probarlas |
| ➕ Duelos en pasillos | El duelo pertenece a la sala y se juega en el primer pasillo hacia ella | Si se quiere un duelo propio por pasillo |
| ➕ Guardián | Subjefe en la antesala de la salida de los pisos sin jefe | Rival, recompensa y si también debe haber algo especial antes del jefe |
| ➕ Jefe como combate asegurado | Hoy el piso del jefe mantiene un combate obligatorio aparte | Si el jefe basta como combate asegurado de su piso |
| 🔄 Bifurcaciones | Regla de adyacencia: sin máximo explícito | Si el 29 % de pisos con ciclos en los pisos de 8 salas es razonable |
| 🔄 Tienda y tesoro | Prefieren callejón, pero pueden ganar puertas (≈ 16 % en pisos de 8) | Si deben ser siempre callejón |
| ➕ Guardado | Una partida; autoguardado al entrar en cada sala, al ganar un duelo y al cambiar de piso; se reanuda en la última sala | Si basta con estos momentos de guardado (GDD 10.1) |
| ➕ Crear otro mapa | Regenera el piso actual con otra semilla (pausa) | Si se queda en la versión final o es solo para pruebas |

---

---

## Steven Silva · sábado 24 de octubre de 2026

**Integración en el proyecto de Unity (tarde)**

> Hasta aquí el código vivía en una carpeta aparte (`BalatrucMazmorras`). Desde esta entrada está en el repositorio, en la rama `feature/steven` (**aún sin commit**), siguiendo las capas de `ARCHITECTURE.md`. La carpeta aparte queda obsoleta.
> Esta entrada **actualiza el estado** de los apartados siguientes; lo que no se menciona sigue igual.

### 2.2 Fases y tareas — Creación de mazmorras (estado actualizado)

| Tarea del GDD | Estado |
|---|---|
| Creación de mapa único procedural | ✅ Generador en `Core/Map` (sin Unity), con tests de EditMode (4, pasan) y la consola `Tools/MapConsole` |
| Creación de movimiento en entorno 3D | ✅ Personaje con `ChibiController`, cambio de sala por puertas con fundido y cámara por sala |
| Creación de piso como conjunto de mapas | ✅ Bajar de piso con confirmación; `RunManager` genera cada piso; arranque Boot → MainMenu → Map |
| Creación de los tipos de "salas" | 🔴 Solo marcadores de color por tipo; falta el comportamiento de duelo, cofre, tienda, evento y jefe |

### Arquitectura del código

| Capa | Piezas |
|---|---|
| **Core** (`Core/Map`, `Core/Common`) | `MapGenerator`, `MapValidator`, `MapGenerationSettings`, `RoomRule`, `FloorMap`, `RoomNode`, `RoomType`, `Direction`, `GridPos`, `SeededRng` |
| **Data** | `MapGenerationConfig` (parámetros del generador), `RoomCatalog` (formas de sala, contenido por tipo y tamaño de celda) |
| **Game · Map** | `MapBuilder`, `RoomController`, `RoomTransitionTrigger`, `RoomNavigator`, `RoomCamera`, `Interactable`, `PlayerInteractor`, `FloorExit`, `MapDebugTool` |
| **Game · Run** | `SeedService`, `RngSystem`, `RunState`, `RunManager`, `Bootstrapper` |
| **Game · Presentation/Hud** | `InteractionPromptView`, `ConfirmDialog` (provisionales, creados por código) |
| **Editor** | Menú *Balatruc > Mapa*: crear greybox de salas, crear prefab de jugador y preparar escena (Map, Sandbox_Map o Boot) |

- 🔄 `RoomType`: se quita `Empty` y se añaden `Event`, `Shop` y `Exit` (`Chest` = tesoro).
- 🔄 Semilla por sistema: el mapa usa `SeedService.Create(RngSystem.Map, piso)`. Con la misma semilla sale el mismo mapa en el juego, en los tests y en la consola. Los mapas concretos de cada semilla **no coinciden** con los de la consola antigua, porque ahora cada piso usa un único rng.
- ➕ `RunState` guarda el piso y la sala actuales: queda preparado para guardar y continuar.

### 7.1 Estructura general y relación entre niveles

| Regla del GDD | Estado |
|---|---|
| Salidas de piso de un solo sentido, con confirmación si quedan salas sin visitar | ✅ **Hecho** (antes ⏳). `FloorExit` pregunta si quedan salas sin visitar; las secretas sin descubrir no cuentan, para no delatarlas |

### 9.1 Elementos del escenario

| Elemento | Estado |
|---|---|
| ➕ Salida del piso | Acercarse y pulsar E («Bajar al siguiente piso») |
| ➕ Sala del jefe | Aviso provisional: el duelo llega con la mesa de Truc |

### 10.2 Interfaz en pantalla (HUD/OSD)

- ➕ Aviso de interacción («[E] Bajar al siguiente piso») y diálogo de confirmación. Provisionales, creados por código; se sustituirán por prefabs de UI.

### 10.3 Perspectiva de cámara

- 🔄 La pared South **ya no se modela baja**: `RoomCamera` la oculta. Sigue haciendo sombra y chocando.
- ➕ Fundido a negro al cambiar de sala y de piso.

### 10.4 Modo de control y asignación de entradas

- ➕ E (`Player/Interact`) para interactuar. Basta con pulsar, aunque la acción tenga *Hold*.
- ➕ El movimiento se bloquea durante los diálogos y el cambio de piso.

### Localización (➕ nuevo, no figura en el GDD)

- Tabla `UI` con 14 claves en es, en y ca-ES-valencia (`menu.*`, `map.*`, `ui.*`, `interact.*`).
- Localizados los avisos, los diálogos y el menú principal. `MainMenuController` refactorizado: estados, pistas y opciones del menú desde la tabla, y arranque mediante `Bootstrapper`.
- El idioma del proyecto está en inglés. Traducciones al valenciano revisadas ✅.

### 11.3 Plug-ins y herramientas utilizados

| Herramienta | Cambio |
|---|---|
| 🔄 Consola de mapas | Ahora en el repositorio (`Tools/MapConsole`) y compila el código de `Core/Map` del juego. Excepción añadida en `.gitignore` |
| ➕ Unity Localization | Referencia añadida al asmdef `Balatruc.Game` |

### 11.4 Complejidad general y nivel de acabado

| Punto | Estado |
|---|---|
| Rendimiento | El juego va a menos de 1 ms por fotograma. Las bajadas del Profiler venían del editor (`EditorLoop`), no del juego |
| ⚠️ Personaje del niño | 21 materiales (el chibi tiene 1): pasa el renderizado de 0,5 a 2,9 ms. Hay que unificarlo en 1–2 materiales con una textura de paleta. Su prefab debe crearse con el menú, para que lleve Animator Controller |
| ✅ Verificado en Unity | El proyecto compila con Localization en Unity 6 y `MapGeneratorTests` pasa 4/4 en el Test Runner (EditMode, 0,275 s) |
| Errores corregidos | Cambio de piso: el jugador se soltaba durante el cambio, las salas viejas duraban un fotograma más y un error al construir dejaba al jugador en el vacío. Añadida red de seguridad contra caídas. Eliminada la basura por fotograma del minimapa de depuración |

### Pendiente

| Tarea | Notas |
|---|---|
| **Commit y PR** de `feature/steven` | Nada de lo integrado está todavía en Git |
| **Tipos de sala** (2.2) | Duelo (cargar Combat; depende de la lógica del Truc de Ivan y Enrique), cofre, tienda, evento y jefe; marcar `resolved` al terminar |
| Personaje del niño | Unificar materiales en Blender y recrear su prefab con el menú |
| Sala secreta | Decidir cómo se descubre y qué ofrece |
| Minimapa real (10.2, tecla M) | Hoy solo hay el de depuración |
| Guardar y continuar | `SaveSystem` vacío; el mapa ya se puede guardar en JSON |
| Tutorial con mapa fijo (7.2) | Sin empezar |
| Actualizar el GDD y el Design System | Aplicar este changelog (Figura 2, 7.1, 9.1 y 10.3) y los puntos de «Otros documentos afectados» |

---

---

## Steven Silva · viernes 23 de octubre de 2026

**Generador de pisos y salas: primera versión (carpeta aparte `BalatrucMazmorras`)**

> Trabajo del 23/10 y de la mañana del 24/10. Los nombres de código de esta entrada (`GeneradorPiso`, `ConfigGeneradorPiso`, `NavegadorSalas`…) son los de la carpeta aparte; la entrada del 24/10 los sustituye por los del repositorio.

### 2. Planificación del desarrollo

#### 2.2 Fases y tareas — Creación de mazmorras

| Tarea del GDD | Estado |
|---|---|
| Creación de mapa único procedural | ✅ Lógica implementada y validada |
| Creación de movimiento en entorno 3D con jugabilidad 3D | 🔄 Cambio de sala por puertas implementado (`NavegadorSalas`); falta el movimiento del personaje dentro de la sala |
| Creación de piso como conjunto de mapas | 🔄 `ConstructorPiso` convierte un mapa en escena; falta encadenar los pisos de la expedición |
| Creación de los tipos de "salas" (combate, evento, tienda, recompensa) | 🔄 Tipos y reglas definidos en datos; contenido por tipo en `CatalogoSalas`. Falta su comportamiento |

---

### 7. Diseño de niveles

#### 7.1 Estructura general y relación entre niveles

##### Tamaño del piso

| | GDD v1.1 | Ahora |
|---|---|---|
| Salas por piso | 🔄 «cuatro, cinco o más»; demo: dos pisos de cinco salas | Mínimo **6**, crece al bajar: `6 + piso × 2 + random(0..1)`, **tope 8** |
| Piso 1 / 2 / 3+ | — | 6–7 / 8 / 8 |
| Posición de la salida o jefe | 🔄 «la quinta sala» | La última sala de la ruta principal |
| Primera sala | ✅ Entrada | Entrada |

##### Bifurcaciones y conexiones

| | GDD v1.1 | Ahora |
|---|---|---|
| Número | 🔄 «como máximo una bifurcación por piso» | Hasta **1 por cada 4 salas** (6–7 → 1, 8 → 2), cada una con un 75 % de probabilidad |
| Formas de rama | ➕ — | **Callejón** sin salida (1 sala) · **callejón largo** (2 salas, desde 8 salas) · **sala secreta** |
| Desvíos (caminos que rodean una sala) | ➕ — | **Eliminados.** Conectaban en diagonal, así que no se podían convertir en puerta, y alargaban la expedición |
| Conexiones | ➕ — | Toda conexión une dos celdas pegadas en horizontal o vertical: **cada conexión es una puerta Norte, Sur, Este u Oeste** |
| Callejones garantizados | ➕ — | Al menos 1 en pisos de 6–7 salas y al menos 2 en pisos de 8 |
| Longitud de la ruta principal | ➕ — | Al menos la mitad del piso y nunca menos de 4 salas |

##### Tipos de sala

Se sustituye la tabla de pesos del GDD (Duelo 45 · Evento 20 · Tesoro 20 · Tienda 15) por **reglas por tipo**, editables en el asset `ConfigGeneradorPiso`:

| Tipo | Mín | Máx | Peso | Peso si ya hay una | Otras reglas |
|---|---|---|---|---|---|
| Combate (duelo) | **2** | sin límite | 30 | 30 | Uno siempre en la ruta obligatoria |
| Tienda | **1** | **1** | 70 | — | 🔄 Fija en todos los pisos. Va en un callejón |
| Tesoro | 0 | **1** | 20 | — | Aparece en el **99 %** de los pisos. Va en un callejón |
| Evento | 0 | **2** | 25 | 0 | El 2º evento solo existe como **sala secreta** |

Cómo se asignan:
1. Entrada y salida/jefe fijas.
2. Un duelo en una sala obligatoria (todas las de la ruta lo son, porque ya no hay desvíos).
3. Mínimos de cada tipo, y la presencia del tesoro (dado del 99 %).
4. Tienda y tesoro se colocan primero en callejones sin salida, como en *The Binding of Isaac*.
5. El resto de huecos se sortea por pesos, sin superar los máximos.

##### Sala secreta ➕

- Es el **2º evento** del piso y se marca con el campo `candidataSecreta` (en la consola sale como `{EV}`).
- Solo puede existir en pisos de **8 salas**, con una probabilidad del **5 %** (`probSalaSecreta`, `salasMinSecreta = 8`).
- Tiene que ser un **callejón sin salida con al menos 2 salas pegadas** (`vecinasMinSecreta`), contando la que le da acceso. Nunca puede estar en una sala con dos caminos.
- Desde la ruta, su puerta está **oculta** (parece pared) hasta que se revela. Desde dentro, la puerta de vuelta es normal.
- Si hay sala secreta, el piso también tiene un 1er evento normal.
- Si no cabe en ningún hueco rodeado de salas, esa sala pasa a ser un callejón normal.

##### Garantías y restricciones

| Regla del GDD 7.1 | Estado |
|---|---|
| Duelo garantizado en la ruta obligatoria | ✅ Se mantiene |
| Recompensa accesible antes del jefe | 🔄 El tesoro sale en el 99 % de los pisos: 1 de cada 100 se queda sin tesoro, a propósito, como «mala suerte» |
| Sin salas aisladas | ✅ Se mantiene |
| Sin tiendas consecutivas | ✅ Se mantiene (ahora es redundante con un máximo de 1 tienda) |
| No se llega al jefe sin pasar por el duelo obligatorio | ✅ Se mantiene |
| ➕ Nueva | Ninguna celda con dos salas |
| ➕ Nueva | Todas las conexiones son ortogonales (se pueden convertir en puerta) |
| ➕ Nueva | Mínimos y máximos de cada tipo según el tamaño del piso |
| ➕ Nueva | Sala secreta solo en un callejón rodeado de salas y solo con un 1er evento |

##### Semilla, estado y mapa seguro

| | GDD v1.1 | Ahora |
|---|---|---|
| Semilla | ✅ Recargar no cambia el contenido | Una sola semilla de run; cada piso e intento usa una subsemilla derivada. Misma semilla → mismo mapa **y mismas formas de sala** |
| Estado de las salas | ✅ Rivales y cofres no se reinician | Campos `visitada` y `resuelta` en `Sala`; el mapa se puede serializar con `JsonUtility` |
| Mapa seguro si falla el generador | ✅ Se mantiene | Lineal de 6 salas: Entrada · Combate · Tienda · Combate · Tesoro · Salida/Jefe. En 20 000 expediciones no se ha usado ni una vez |
| Salidas de un solo sentido con confirmación | ⏳ Pendiente (escena) | — |
| Tutorial con mapa fijo | ⏳ Pendiente | — |

> ⏳ La **Figura 2** (estructura de niveles) del GDD ya no refleja la topología actual.

#### 7.3 Nivel 2: El colegio

| | GDD v1.1 | Ahora |
|---|---|---|
| Pisos de la demo | 🔄 Dos pisos de cinco salas | Piso 1 de 6–7 salas y piso 2 de 8 salas, con el jefe |
| Sala secreta en la demo | ➕ — | Posible en el piso 2 (≈ 5 % de las runs) |

---

### 9. Elementos y recursos

#### 9.1 Elementos del escenario

| Elemento | Estado |
|---|---|
| 🔄 Puertas y pasillos | **Sin pasillos.** Al cruzar una puerta hay un fundido corto y el jugador aparece en la puerta opuesta de la sala vecina (como en *Isaac*). Solo la sala actual está activa |
| ➕ Formas de sala | Prefabs reutilizables (decorado + 4 huecos de puerta). La misma forma sirve para cualquier tipo: el **contenido** (mesa de duelo, cofre, puesto…) se coloca aparte según el tipo. Las puertas que no llevan a ninguna sala se tapian |
| ➕ Puerta oculta | Entrada a la sala secreta. ⏳ Falta definir cómo se descubre, su señal visual y su recompensa |
| 🔄 Tienda y tesoro | Al fondo de callejones: el jugador tiene que desviarse de la ruta para llegar |

---

### 10. Interacción y navegación

#### 10.2 Interfaz en pantalla (HUD/OSD)

| | Estado |
|---|---|
| Minimapa | 🔄 Más sencillo: ruta recta con callejones, sin desvíos. Debe ocultar la sala secreta hasta descubrirla. Hay un minimapa de depuración en `PruebaExpedicion` |

#### 10.3 Perspectiva de cámara

| | GDD v1.1 | Ahora |
|---|---|---|
| Tipo de cámara | 🔄 «Tercera persona oblicua con seguimiento lateral» | **Fija por sala**, casi ortogonal (proyección ortográfica), **inclinada 20° en X**, mirando al fondo de la sala (Norte). Salta a la nueva sala al cruzar una puerta (`CamaraSala`) |
| Límites por sala | ✅ Se mantiene | La sala entera cabe en pantalla |
| Consecuencia para el arte | ➕ — | Con 20° de inclinación, la pared frontal (Sur) taparía la sala: debe ser baja o no tener geometría |

---

### 11. Otras consideraciones

#### 11.2 Aspectos experimentales

| Punto del GDD | Estado |
|---|---|
| «Si caminar entre salas no aporta, habrá que acortar distancias» | 🔄 Aplicado desde el principio: sin pasillos y con tope de 8 salas, para validar antes si el duelo es divertido |

#### 11.3 Plug-ins y herramientas utilizados

| Herramienta | Cambio |
|---|---|
| ➕ App de consola .NET 8 (`MazmorrasConsola`) | Prueba el generador sin abrir Unity: pinta mapas (`--lineas`) y valida en masa (`--validar N`). Compila los mismos `.cs` del juego con sustitutos de `UnityEngine`. No forma parte del build |
| ➕ ScriptableObject `ConfigGeneradorPiso` | Todos los parámetros del generador. Datos de diseño separados del estado de la expedición, como pide la tabla de este apartado |
| ➕ ScriptableObject `CatalogoSalas` | Formas de sala y contenido por tipo, uno por sector. Tamaño de celda de la retícula |
| 🔄 Odin Inspector | **Descartado.** No aparecía en el GDD, pero sí en el ejemplo del Design System §12.2 |

#### 11.4 Complejidad general y nivel de acabado

| Punto | Estado |
|---|---|
| Criterio «los mapas deben tener salida alcanzable» | ✅ Verificado en 20 000 expediciones × 4 pisos: 0 mapas inválidos y 0 mapas seguros. Además, se llega a todas las salas cruzando solo puertas |
| Criterio «mismo estado → mismo resultado» | ✅ Determinismo comprobado regenerando cada semilla |
| ➕ Plan de pruebas | Tests de EditMode (`GeneradorPisoTests`): 1000 semillas válidas, determinismo, jefe en el piso final y guardado en JSON |
| Riesgo «Run demasiado larga» | 🔄 Mitigado con el tope de 8 salas por piso y sin pasillos |

Resultados de la validación (20 000 expediciones de 4 pisos):

| | Piso 1 | Pisos 2+ |
|---|---|---|
| Salas | 6–7 | 8 |
| Combates (lo habitual) | 2 | 3 (66 %) o 4 (29 %) |
| Pisos con tienda | 100 % | 100 % |
| Pisos con tesoro | 99 % | 99 % |
| Tienda en callejón | 100 % | 100 % |
| Tesoro en callejón | 0 % | 100 % |
| Pisos con 1 evento | 23 % | 67 % |
| Pisos con sala secreta `{EV}` | 0 % | ≈ 5 % |

---

### Anexo A. Decisiones pendientes de validación

| Decisión | Propuesta realizada | Qué debe validar el grupo |
|---|---|---|
| 🔄 Jefes y pisos | Pisos de 6 a 8 salas que crecen al bajar; varias ramas | Número de pisos de la demo; si se acepta romper la regla de «una bifurcación por piso» |
| 🔄 Exploración sin pasillos | Cambio de sala por puerta con fundido | Si se mantiene cuando la jugabilidad esté probada |
| ➕ Desvíos | Eliminados | Si falta variedad, se puede añadir un bucle de 2 salas (ortogonal) |
| ➕ Sala secreta | 2º evento, al 5 %, en un callejón rodeado de salas, en pisos de 8 | Cómo se descubre y qué ofrece |
| ➕ Tesoro no garantizado | 99 % por piso | Si un 1 % de pisos sin tesoro es aceptable para el equilibrio |
| ➕ Tesoro en el piso 1 | Va en la ruta, porque el único callejón es para la tienda | Si se garantizan 2 callejones también en el piso 1 (`callejonesMin = 2`) |
| 🔄 Cámara | Fija por sala, ortográfica, 20° en X | Sustituye a la cámara de seguimiento lateral del 10.3 |

---

### Otros documentos afectados

| Documento | Apartado | Cambio necesario |
|---|---|---|
| Design System | §12.2 | Reescribir el ejemplo de `BalatrucPalette` sin Odin (`ScriptableObject` normal con listas) |
| Design System | §3.5 Tipos de sala | Añadir color e icono para la **sala secreta** y separar **Salida** de **Jefe**. La vista de depuración usa naranja `#EF7D1A` para la salida |
