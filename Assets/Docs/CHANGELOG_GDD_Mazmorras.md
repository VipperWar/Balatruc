# Balatruc · Changelog respecto al GDD v1.1

> **Alcance:** cambios introducidos durante la fase **Creación de mazmorras** (GDD 2.2) frente al GDD v1.1 del 20/10/2026.
> **Fechas:** 23/10/2026 – 24/10/2026 (tarde) · **Responsables de la fase:** Steven, Daniel. La entrada más reciente va primero.
> Código en el repositorio de Unity (`Assets/_Balatruc/Code`, rama `feature/steven`), validado con los tests de EditMode y `Tools/MapConsole`. **Aún no se ha incorporado al GDD.**

Leyenda: 🔄 cambiado · ➕ nuevo · ✅ se mantiene · ⏳ pendiente

---

## Entrada 24/10/2026 (tarde) · Integración en el proyecto de Unity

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

## 2. Planificación del desarrollo

### 2.2 Fases y tareas — Creación de mazmorras

| Tarea del GDD | Estado |
|---|---|
| Creación de mapa único procedural | ✅ Lógica implementada y validada |
| Creación de movimiento en entorno 3D con jugabilidad 3D | 🔄 Cambio de sala por puertas implementado (`NavegadorSalas`); falta el movimiento del personaje dentro de la sala |
| Creación de piso como conjunto de mapas | 🔄 `ConstructorPiso` convierte un mapa en escena; falta encadenar los pisos de la expedición |
| Creación de los tipos de "salas" (combate, evento, tienda, recompensa) | 🔄 Tipos y reglas definidos en datos; contenido por tipo en `CatalogoSalas`. Falta su comportamiento |

---

## 7. Diseño de niveles

### 7.1 Estructura general y relación entre niveles

#### Tamaño del piso

| | GDD v1.1 | Ahora |
|---|---|---|
| Salas por piso | 🔄 «cuatro, cinco o más»; demo: dos pisos de cinco salas | Mínimo **6**, crece al bajar: `6 + piso × 2 + random(0..1)`, **tope 8** |
| Piso 1 / 2 / 3+ | — | 6–7 / 8 / 8 |
| Posición de la salida o jefe | 🔄 «la quinta sala» | La última sala de la ruta principal |
| Primera sala | ✅ Entrada | Entrada |

#### Bifurcaciones y conexiones

| | GDD v1.1 | Ahora |
|---|---|---|
| Número | 🔄 «como máximo una bifurcación por piso» | Hasta **1 por cada 4 salas** (6–7 → 1, 8 → 2), cada una con un 75 % de probabilidad |
| Formas de rama | ➕ — | **Callejón** sin salida (1 sala) · **callejón largo** (2 salas, desde 8 salas) · **sala secreta** |
| Desvíos (caminos que rodean una sala) | ➕ — | **Eliminados.** Conectaban en diagonal, así que no se podían convertir en puerta, y alargaban la expedición |
| Conexiones | ➕ — | Toda conexión une dos celdas pegadas en horizontal o vertical: **cada conexión es una puerta Norte, Sur, Este u Oeste** |
| Callejones garantizados | ➕ — | Al menos 1 en pisos de 6–7 salas y al menos 2 en pisos de 8 |
| Longitud de la ruta principal | ➕ — | Al menos la mitad del piso y nunca menos de 4 salas |

#### Tipos de sala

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

#### Sala secreta ➕

- Es el **2º evento** del piso y se marca con el campo `candidataSecreta` (en la consola sale como `{EV}`).
- Solo puede existir en pisos de **8 salas**, con una probabilidad del **5 %** (`probSalaSecreta`, `salasMinSecreta = 8`).
- Tiene que ser un **callejón sin salida con al menos 2 salas pegadas** (`vecinasMinSecreta`), contando la que le da acceso. Nunca puede estar en una sala con dos caminos.
- Desde la ruta, su puerta está **oculta** (parece pared) hasta que se revela. Desde dentro, la puerta de vuelta es normal.
- Si hay sala secreta, el piso también tiene un 1er evento normal.
- Si no cabe en ningún hueco rodeado de salas, esa sala pasa a ser un callejón normal.

#### Garantías y restricciones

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

#### Semilla, estado y mapa seguro

| | GDD v1.1 | Ahora |
|---|---|---|
| Semilla | ✅ Recargar no cambia el contenido | Una sola semilla de run; cada piso e intento usa una subsemilla derivada. Misma semilla → mismo mapa **y mismas formas de sala** |
| Estado de las salas | ✅ Rivales y cofres no se reinician | Campos `visitada` y `resuelta` en `Sala`; el mapa se puede serializar con `JsonUtility` |
| Mapa seguro si falla el generador | ✅ Se mantiene | Lineal de 6 salas: Entrada · Combate · Tienda · Combate · Tesoro · Salida/Jefe. En 20 000 expediciones no se ha usado ni una vez |
| Salidas de un solo sentido con confirmación | ⏳ Pendiente (escena) | — |
| Tutorial con mapa fijo | ⏳ Pendiente | — |

> ⏳ La **Figura 2** (estructura de niveles) del GDD ya no refleja la topología actual.

### 7.3 Nivel 2: El colegio

| | GDD v1.1 | Ahora |
|---|---|---|
| Pisos de la demo | 🔄 Dos pisos de cinco salas | Piso 1 de 6–7 salas y piso 2 de 8 salas, con el jefe |
| Sala secreta en la demo | ➕ — | Posible en el piso 2 (≈ 5 % de las runs) |

---

## 9. Elementos y recursos

### 9.1 Elementos del escenario

| Elemento | Estado |
|---|---|
| 🔄 Puertas y pasillos | **Sin pasillos.** Al cruzar una puerta hay un fundido corto y el jugador aparece en la puerta opuesta de la sala vecina (como en *Isaac*). Solo la sala actual está activa |
| ➕ Formas de sala | Prefabs reutilizables (decorado + 4 huecos de puerta). La misma forma sirve para cualquier tipo: el **contenido** (mesa de duelo, cofre, puesto…) se coloca aparte según el tipo. Las puertas que no llevan a ninguna sala se tapian |
| ➕ Puerta oculta | Entrada a la sala secreta. ⏳ Falta definir cómo se descubre, su señal visual y su recompensa |
| 🔄 Tienda y tesoro | Al fondo de callejones: el jugador tiene que desviarse de la ruta para llegar |

---

## 10. Interacción y navegación

### 10.2 Interfaz en pantalla (HUD/OSD)

| | Estado |
|---|---|
| Minimapa | 🔄 Más sencillo: ruta recta con callejones, sin desvíos. Debe ocultar la sala secreta hasta descubrirla. Hay un minimapa de depuración en `PruebaExpedicion` |

### 10.3 Perspectiva de cámara

| | GDD v1.1 | Ahora |
|---|---|---|
| Tipo de cámara | 🔄 «Tercera persona oblicua con seguimiento lateral» | **Fija por sala**, casi ortogonal (proyección ortográfica), **inclinada 20° en X**, mirando al fondo de la sala (Norte). Salta a la nueva sala al cruzar una puerta (`CamaraSala`) |
| Límites por sala | ✅ Se mantiene | La sala entera cabe en pantalla |
| Consecuencia para el arte | ➕ — | Con 20° de inclinación, la pared frontal (Sur) taparía la sala: debe ser baja o no tener geometría |

---

## 11. Otras consideraciones

### 11.2 Aspectos experimentales

| Punto del GDD | Estado |
|---|---|
| «Si caminar entre salas no aporta, habrá que acortar distancias» | 🔄 Aplicado desde el principio: sin pasillos y con tope de 8 salas, para validar antes si el duelo es divertido |

### 11.3 Plug-ins y herramientas utilizados

| Herramienta | Cambio |
|---|---|
| ➕ App de consola .NET 8 (`MazmorrasConsola`) | Prueba el generador sin abrir Unity: pinta mapas (`--lineas`) y valida en masa (`--validar N`). Compila los mismos `.cs` del juego con sustitutos de `UnityEngine`. No forma parte del build |
| ➕ ScriptableObject `ConfigGeneradorPiso` | Todos los parámetros del generador. Datos de diseño separados del estado de la expedición, como pide la tabla de este apartado |
| ➕ ScriptableObject `CatalogoSalas` | Formas de sala y contenido por tipo, uno por sector. Tamaño de celda de la retícula |
| 🔄 Odin Inspector | **Descartado.** No aparecía en el GDD, pero sí en el ejemplo del Design System §12.2 |

### 11.4 Complejidad general y nivel de acabado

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

## Anexo A. Decisiones pendientes de validación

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

## Otros documentos afectados

| Documento | Apartado | Cambio necesario |
|---|---|---|
| Design System | §12.2 | Reescribir el ejemplo de `BalatrucPalette` sin Odin (`ScriptableObject` normal con listas) |
| Design System | §3.5 Tipos de sala | Añadir color e icono para la **sala secreta** y separar **Salida** de **Jefe**. La vista de depuración usa naranja `#EF7D1A` para la salida |
