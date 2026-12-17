# Balatruc · Changelog respecto al GDD v1.1

> **Alcance:** cambios introducidos durante la fase **Creación de mazmorras** (GDD 2.2) frente al GDD v1.1 del 20/10/2026.
> **Fechas:** 23/10/2026 – 17/12/2026 · **Responsables de la fase:** Steven, Daniel. La entrada más reciente va primero.
> Código en el repositorio de Unity (`Assets/_Balatruc/Code`, rama `feature/steven`), validado con los tests de EditMode y `Tools/MapConsole`. **Aún no se ha incorporado al GDD.**

Leyenda: 🔄 cambiado · ➕ nuevo · ✅ se mantiene · ⏳ pendiente · 🐛 error corregido

**Formato de las entradas.** Cada entrada empieza con una doble línea y una cabecera con el autor (nombre y primer apellido) y la fecha completa al final de la línea. Debajo, el título de la entrada y sus apartados con la numeración del GDD.

---

---

## Steven Silva · jueves 17 de diciembre de 2026

**10.1 y 10.4 · Pausa y abandono en combate**

Esc abre [PauseMenu](../_Balatruc/Code/Map/PauseMenu.cs) con Continuar, Opciones y Abandonar. Cerrar Opciones devuelve a la pausa. Al confirmar el abandono, [PartidaCartasLauncher](../_Balatruc/Code/Combat/PartidaCartasLauncher.cs) descarga el duelo sin resolver la victoria ni la derrota y devuelve el control al flujo de abandono de la expedición. Se bloquean los atajos de acompañante y victoria de depuración durante la pausa.

Unity 6000.3.24f1 compiló el proyecto local sin errores, con dos avisos de API obsoleta en ShopView y DialogueView. Pendiente probar en Play Mode la cancelación, la reanudación y el regreso al menú al confirmar.

---

---

## Steven Silva · jueves 17 de diciembre de 2026

**10.4 · Opciones de jugabilidad**

[OptionsPanel](../_Balatruc/Code/MainMenu/OptionsPanel.cs) retira el selector Sala–Sala y sus descripciones del menú principal y la pausa. En Unity se verificó que las filas antiguas quedan ocultas y se mantienen brújula y semilla. Pendiente revisar la navegación en partida.

---

---

## Steven Silva · jueves 17 de diciembre de 2026

**2.2 · Cabina de tienda y barreras de pasillo**

La cabina de El sueño del Truc sustituye el cubo de Content_Shop y conserva ShopStall y su radio de interacción. Content_CorridorDuel y Content_CorridorGuardian ocultan la barrera hasta que el duelo libera el paso. MapGreyboxBuilder conserva ambos cambios al regenerar.

El [editable](../../Blender_Source/CabinaSueno/Cabina.blend) incluye cinco texturas. El [prefab URP](../_Balatruc/Art/Environment/CabinaSueno/CabinaSueno.prefab) mide 2,78 m de alto. Se comprobaron escala unitaria y rotación cero en Blender y Unity, las cinco texturas y los dos colisionadores activos. Pendiente probar una compra y el desbloqueo en partida.

---

---

## Steven Silva · jueves 17 de diciembre de 2026

**7.2, 9.2 y 9.4 · Personajes, sobres, cofre y final del tutorial**

| Pieza | Cambio |
|---|---|
| Catálogo de personajes (`RivalCatalog`, `RivalModel`) | ➕ Guarda los prefabs de los rivales. Seis personajes sustituyen a los bloques rojo, naranja y negro de los duelos: cuatro normales, un guardián y un jefe |
| Tienda (`ShopStall`, `ShopView`) | ➕ Vende tres sobres. Los de un palo cuestan 12 garbanzos y te quedas 1 de 3 cartas; el misterioso cuesta 20 y te quedas las 3 |
| Duelos (`DuelCardRewards`) | ➕ Además de garbanzos dan cartas: 1 entre 3 (rival normal), 1 de un sobre a elegir entre 3 (guardián) o el sobre entero (jefe) |
| Cofre (`TreasureChest`) | ➕ Se abre con E y da algo de `Pool_CofreTesoro`: el sobre misterioso, un objeto o un acompañante |
| Corona del tutorial (`KingPedestal`) | 🔄 Se elige entre Goku y Magnus Carlsen, y el elegido se juega en el último duelo |
| Último duelo (`TutorialDuel`, `CompanionPickup`) | 🔄 Trufa sustituye al avión de papel: se une, espera junto a la mesa y se puede usar en la partida. Antes de empezar se explican las reglas |
| Primer duelo del sueño | 🔄 La rival es la abuela, con su retrato, en lugar de la cápsula roja |
| `GameContentSetup` | ➕ Herramienta que monta todo lo anterior. Se puede repetir |

- **Validado** en Play con la semilla 1234, en los dos pisos: duelos, cofre, tienda y jefe. También la corona, Trufa y el último duelo del tutorial. Los duelos se ganaron con las herramientas de depuración, sin jugarlos enteros.
- ⏳ El personaje de los eventos y la salida de piso siguen siendo bloques de color.
- ⏳ La llave no sale en el cofre: todavía no hay cerraduras.

---

---

## Steven Silva · jueves 17 de diciembre de 2026

**2.2 · Las salas del colegio pasan a Map, y perfiles de build para la feria**

| Pieza | Cambio |
|---|---|
| `Map` | 🔄 Usa los modelos de `Sandbox_Map`: aula, patio en los eventos, pasillo interior y camino exterior. También su cámara en perspectiva y su luz, con las que se diseñaron |
| `SchoolMapSetup` | ➕ Herramienta que trae esos ajustes de `Sandbox_Map`. Se puede repetir |
| `MapGreyboxBuilder` | 🐛 *Preparar escena abierta* ya no cambia los catálogos de una escena por los greybox |
| `Feria_Windows`, `Feria_Linux` | ➕ Perfiles de build. El de Linux usa IL2CPP y necesita dos paquetes nuevos (`com.unity.sdk.linux-x86_64` y `com.unity.toolchain.win-x86_64-linux`) |

- **Validado** en Play con la semilla 1234: se recorren todas las salas y pasillos sin bloqueos. Los dos perfiles compilan y el ejecutable de Windows arranca.
- ⏳ El ejecutable de Linux no se ha probado en un equipo con Linux.

---

---

## Steven Silva · miércoles 16 de diciembre de 2026

**7.2 · La partida de la abuela es el primer duelo del sueño**

| Pieza | Cambio |
|---|---|
| `RunDuel` | ➕ En la run del tutorial, el primer duelo (en el pasillo o en la sala) abre `PartidaCartasTutorial`. El de práctica sigue siendo una partida normal |
| `PartidaCartasLauncher` | 🐛 Esconde los objetos 3D y los contornos de la escena de detrás mientras dura la partida. En el sueño tapaban parte de la mesa y de las cartas |
| `MusicPlayer`, `Bootstrapper`, `DreamFlyingCards` | 🔄 La partida de la abuela lleva la música de duelo y se descarga al volver al menú. Las cartas voladoras del sueño no salen durante una partida |

- **Validado** en Play desde `Tutorial_PruebaModelos`, con el duelo en el pasillo: al acabar se vuelve al pasillo, el duelo queda ganado y se cobran los garbanzos.
- ⏳ Falta jugar las siete manos seguidas.

---

---

## Steven Silva · miércoles 16 de diciembre de 2026

**2.3 · Menú principal y textos de la partida de la abuela**

| Pieza | Cambio |
|---|---|
| Partida tutorial (`PartidaCartasTutorial`) | ➕ Sus 141 textos pasan a la tabla `UI` (`tutorial.match.*`) en español, inglés y valenciano. El bocadillo abierto cambia si se cambia de idioma en Opciones |
| `MainMenuController` | 🔄 Fuera los botones *Salir* y *Créditos*: ya están en la cama y en la persiana |
| `ObjectOutline` | 🐛 El contorno ya no se ve encima de lo que tapa al objeto. Vale también para los personajes del mapa |
| `InteractableObject` | ➕ Con el ratón encima, el objeto se aclara con un pulso suave y crece un 4 %. La persiana no crece. Con *Reducir animaciones* solo se aclara |
| Contorno del menú | 🔄 De dorado a crema suave |

- 🐛 La flecha de los botones de la abuela salía como un cuadrado: la fuente no tiene ese símbolo.
- ✅ Los 423 textos comprobados en el bocadillo: caben y no les faltan letras.
- ⏳ El panel de la partida, sus botones y las fichas de las cartas siguen solo en español.

---

---

## Steven Silva · miércoles 16 de diciembre de 2026

**2.2 · Acabado visual, fase 5: medición y guía**

| Pieza | Cambio |
|---|---|
| `RenderingBenchmark` | ➕ Mide la GPU en salas y pasillos de `Map` y del tutorial, en los tres niveles y sin cada efecto, y guarda una captura de cada sitio. Solo en builds de desarrollo, con `-rendering-benchmark`. No guarda partida ni ajustes |
| `Rendering_Guia.md` | ➕ Dónde se ajusta cada cosa, reglas, cómo añadir un sector, cómo medir y los resultados |
| `com.unity.springbone` | 🐛 Su carpeta `Editor` se compilaba dentro del juego y no se podía hacer ninguna build. Ahora es solo de editor |

- **Medido** en una build de desarrollo a 1920 × 1080 con una RTX 5070 Ti: en Alta, sombras, SSAO, antialiasing y postprocesado cuestan entre 0,39 y 0,67 ms de GPU, con el aula, el pasillo interior y el patio. El máximo orientativo es de 4 ms.
- ➕ Requisitos mínimos y recomendados, estimados, en la guía.
- ⏳ Falta medir en un equipo modesto, y la partida de cartas.

---

---

## Steven Silva · miércoles 16 de diciembre de 2026

**2.2 · Panel de bazas de la partida minimizable**

| Pieza | Cambio |
|---|---|
| `MatchInfoPanelView` (`Panel_Info_Partida`) | ➕ Se minimiza y se abre pulsando su cabecera o el botón − / + de la esquina. Minimizado queda una barra con los tres círculos de las bazas. Se recuerda de una partida a otra (`GameplaySettings.MatchInfoMinimized`) |
| `BetButtonsView` | 🔄 Con el panel minimizado, los botones tienen más sitio para crecer con la *Escala de la interfaz* |
| `TutorialMatchController` | ✅ En la partida del tutorial el panel se ve siempre entero y sin el botón, porque la abuela lo explica |

- **Validado** en Play con clics simulados, a 1× y 2×. Las acciones del rival que llegan con el panel minimizado se ven al abrirlo.

---

---

## Steven Silva · miércoles 16 de diciembre de 2026

**2.2 · Acabado visual, fase 4: niveles de calidad**

| Nivel | Cambio |
|---|---|
| Baja | ➕ Sin MSAA, FXAA, sombras duras de 1024 y sin SSAO |
| Media | ➕ MSAA 2x, SMAA medio, sombras suaves de 2048 y SSAO a media resolución |
| Alta | 🔄 MSAA 4x, SMAA alto, sombras suaves de 4096 (antes, 2048) y SSAO completo. Es el nivel por defecto en ordenador |

| Pieza | Cambio |
|---|---|
| `QualitySettings.asset` | 🔄 Tres niveles en vez de los seis de Unity, que se veían todos igual. Cada uno tiene su URP Asset: `UniversalRP_Low`, `UniversalRP_Medium` y `UniversalRP` (alta) |
| `GraphicsQualityApplier` | ➕ Pone el antialiasing del nivel en las cámaras con postprocesado, también en las escenas que se cargan encima |
| `DisplayOptions` | 🔄 Quien hubiera elegido un nivel pasa al equivalente: muy baja y baja → baja; media y alta → media; muy alta y ultra → alta |
| Opciones, pestaña Gráficos | 🔄 Baja, Media y Alta en los tres idiomas. La nota ya no dice que la calidad no cambia nada |
| `RenderingSetup` | 🔄 *Configurar escenas de mapa* crea también los niveles |
| `QualityLevelsTests` | ➕ Comprueba los niveles, sus URP Assets y el paso de los valores guardados |

- **Validado** en Play: el nivel cambia al momento y se recuerda al volver a entrar. La cámara del mazo, sin postprocesado, no se toca.
- ⏳ Sin medir el coste de cada nivel en una build.

---

---

## Steven Silva · miércoles 16 de diciembre de 2026

**2.2 · Opciones durante la partida y nueva escala de la interfaz**

| Pieza | Cambio |
|---|---|
| `PauseMenu` | 🐛 En la partida de cartas, Esc no hacía nada. Ahora abre Opciones por encima de la mesa y detiene el juego hasta cerrarlas, también en la partida del tutorial. Abre Opciones y no la pausa: guardar, abandonar o crear otro mapa dejaría el duelo a medias |
| `BetButtonsView` | ➕ Trucar, Envit, M'en vaig y Vull / No vull siguen la *Escala de la interfaz*, al momento. Crecen desde su esquina y paran donde taparían el panel de bazas o la mano: a 16:9, a partir de 1,47× ya no crecen más, y en pantallas 21:9 se quedan siempre en 0,96× |
| `GameplaySettings` | 🔄 El tamaño que antes era 0,75× es el nuevo 1×, también por defecto. La opción va de 1× a 2×, que son los mismos tamaños de antes (0,75–1,5×). Quien la hubiera cambiado conserva su tamaño. Para escalar un elemento se usa `HudSize` |
| `TutorialMatchOverlayView`, `PartidaCartasLauncher` | 🔄 Con Opciones abiertas, Espacio e Intro no avanzan el texto de la abuela y F9 no gana la partida |
| `BetButtonsScaleTests` | ➕ Los botones no tapan el panel ni la mano a 16:9, 4:3 y 21:9 |

- **Validado** en Play: Esc abre y cierra Opciones en la partida normal y en la del tutorial. Botones a 1×, 1,33× y 2× en 1920 × 1080, 1024 × 768, 1680 × 720 y 1458 × 676, siempre dentro de la pantalla.
- ✅ Los diálogos conservan su tamaño mínimo (0,85 del diseño) para que se lean.

---

---

## Steven Silva · miércoles 16 de diciembre de 2026

**2.2 · Acabado visual, fase 3: postprocesado**

| Pieza | Cambio |
|---|---|
| `PP_Base`, `PP_Sector_Dream`, `PP_Sector_School` y `PP_State_Duel` (`Settings/Rendering/`) | ➕ Perfiles con bloom, viñeta, temperatura, saturación, contraste y tinte de sombras y luces. Tonemapping Neutral y exposición +0,25 en el base, para que los blancos no queden grises. Respecto al plan, temperatura más suave (colegio +4, sueño −6) y tintes al 40 %: con los valores de partida, los verdes azulados del colegio tiraban a oliva y el crema del sueño se apagaba |
| `PostProcessDirector` | ➕ Mezcla los perfiles: el del sector de la escena y, en los pasillos con el rival pendiente, el de duelo, que deja los colores neutros. Funde en 360 ms al cambiar de espacio, en 320 ms al ganar el duelo y en 120 ms con *Reducir animaciones*. Durante la partida espera: el fundido se ve al volver |
| `RenderingSetup` | 🔄 *Configurar escenas de mapa* crea los perfiles y los Volumes en `Map`, `Sandbox_Map` y `Tutorial_PruebaModelos`. No cambia un efecto que ya esté en su perfil |
| `QualitySettings.asset` | 🔄 MSAA 4x en el nivel activo: URP lo copia de `UniversalRP.asset` (fase 2) |
| `PostProcessProfilesTests` | ➕ Comprueba que los perfiles solo usan los efectos acordados y que el tonemapping es Neutral |

- **Validado** en Play: isla y pasillo del sueño, aula, patio y pasillo interior. Los fundidos duran lo previsto y no dan saltos. Una muestra `#FBEBC9` sale exacta en la UI, tanto en la mazmorra como en la partida; dibujada por la cámara de la partida, que no lleva postprocesado, sale `#FBEBC8`.
- ⏳ Sin medir el coste en una build.

---

---

## Steven Silva · miércoles 16 de diciembre de 2026

**2.2 · Pasillos del sueño: el marco de nubes va pegado a la cámara**

| Pieza | Cambio |
|---|---|
| `DreamCloudFrame` | ➕ Las nubes moradas del marco siguen a la cámara del pasillo: están siempre en los mismos bordes de la pantalla, al andar y con el zoom de la rueda. Antes estaban quietas en el pasillo y, al alejar, encogían hacia el centro. El puente y los objetos se mueven por detrás, y eso da la profundidad |
| `DreamCloudField` (`CorridorFront`) | 🐛 El marco está a 3 m de la cámara (antes, a 7): las cartas que cruzan volando, que van a 4–6 m, ya no lo atraviesan y pasan por detrás. 🔄 Sus nubes se reparten de borde a borde de la pantalla, no a lo largo del pasillo. 🔄 Quitado el cuerpo plano de debajo: solo tapaba el vacío que dejaba el marco al encoger |
| `DreamCloudSettings` | 🔄 **Marco**: 6 nubes abajo y 2 arriba, una en cada esquina. 🔄 Quitados `corridorFrameFillColor`, `corridorFrameFillTop` y `corridorFrameFillFade` |

- **Validado** en Play en el pasillo 0→1 de `Tutorial_PruebaModelos`: con y sin zoom a 4:3, 2,16:1 y 21:9, en el centro y cerca de los dos extremos, y con cartas cruzando por arriba y por abajo. Al volver a la sala el marco desaparece.
- ⏳ `DreamSky` mide 460 m de ancho y no llega a los lados en pantallas más anchas de 1,97:1: se ve un corte vertical en el cielo. Ya pasaba antes.

---

---

## Steven Silva · miércoles 16 de diciembre de 2026

**2.2 · Acabado visual, fase 2: antialiasing y SSAO**

| Pieza | Cambio |
|---|---|
| `UniversalRP.asset` | 🔄 MSAA 4x (antes, desactivado). Vale para todas las cámaras del juego |
| Cámara de `Map`, `Sandbox_Map` y `Tutorial_PruebaModelos` | 🔄 SMAA en calidad alta. Para que URP lo aplique, la cámara tiene activado el postprocesado; el perfil por defecto es neutro y no cambia los colores |
| `UniversalRenderer_Mazmorra.asset` | ➕ Copia del renderer normal (Forward) con SSAO: Depth Normals, intensidad 0,8, radio 0,25 y luz directa 0,25. Solo lo usa la cámara de mapa: el menú, la partida y el mazo siguen sin SSAO. Usa un patrón de ruido fijo porque el que trae URP por defecto cambia en cada fotograma y, sin TAA, parpadea |
| `RenderingSetup` | 🔄 El menú *Configurar luz y sombras* pasa a llamarse *Balatruc > Rendering > Configurar escenas de mapa* y aplica también esto |

- **Validado** en Play: aula, patio, pasillo interior y exterior, y sala y pasillo del sueño. En la verja del patio, los píxeles que dan saltos al mover la cámara menos de un píxel bajan de 13.613 a 1.885 (1280 × 720). La niebla se funde igual que antes y no deja halo alrededor del personaje, ni con MSAA 2x ni con 4x.
- ⏳ Sin medir el coste en una build. No se ha comprobado con el Frame Debugger, sino comparando capturas.

---

---

## Steven Silva · miércoles 16 de diciembre de 2026

**2.2 · Fondo negro fuera de las salas y paisajes de las ventanas**

| Pieza | Cambio |
|---|---|
| Cámara de `Map` y `Sandbox_Map` | 🔄 Lo que queda fuera de las salas y tras las puertas abiertas se ve negro. Antes salía el cielo gris por defecto de Unity. El sueño conserva su azul noche |
| `Room_Aula_Basica_02` y `_03` | 🐛 Las láminas del paisaje asomaban por encima del muro oeste y, vistas de lado, dejaban un hueco en el marco de la ventana. Ahora son un 25 % más anchas, un 10 % más bajas y van casi juntas. Así tampoco se ve la franja negra del huerto y del barrio, que es el recorte que cada lámina lleva para la de delante |
| `RenderingSetup` | ➕ Menú *Balatruc > Rendering > Ajustar paisajes de las ventanas*. El color de fondo lo pone *Configurar luz y sombras* |

- **Validado** en `Room_Aula_Basica_03` con la cámara de sala a 5:4, 4:3, 16:9, 21:9 y 32:9, con tres zooms y 15 posiciones del jugador: sin huecos en las ventanas ni láminas por encima del muro (antes, hasta 2241 y 6781 píxeles). En Play, ni el patio ni el pasillo exterior enseñan el negro por los bordes a 4:3, 16:9 y 21:9.
- Las rendijas de 1 px del techo del pasillo interior se ven ahora negras en vez de grises.

---

---

## Steven Silva · miércoles 16 de diciembre de 2026

**2.2 · Acabado visual, fase 1: luz y sombras**

| Pieza | Cambio |
|---|---|
| Luz direccional | 🔄 Desde el sureste en `Map` y `Sandbox_Map` (55°, −30°); `Tutorial_PruebaModelos` ya venía de ahí (55°, −35°). El plan pedía el noroeste, pero así la pared del fondo, las taquillas y las caras quedaban en sombra. Color e intensidad, sin cambios |
| `RoomController` | 🔄 La pared sur oculta ya no proyecta sombra dentro de la sala. Su collider sigue funcionando |
| Ambiente | 🔄 En degradado (Trilight) con los colores del Design System: cielo y marfil en el colegio, noche y lavanda en el sueño |
| `UniversalRP.asset` | 🔄 Sombras suaves activadas (calidad media) y distancia de 45 m en vez de 50. Sigue en 2048 y 1 cascada |
| `ShadowDistanceController` | ➕ Distancia de sombras por espacio: 42 m en las salas (45 en el tutorial) y, en los pasillos, la que pide el encuadre (25 m en el interior). Solo cambia el valor mientras se dibuja la cámara de exploración; el asset no se queda modificado |
| `CorridorRimLight` | ➕ Contraluz suave y sin sombras que solo se enciende en los pasillos |
| `ParallaxLayer` | 🔄 Las capas de fondo ni proyectan ni reciben sombras. Se aplica por código, así que vale también al regenerar los prefabs |
| `RenderingSetup` | ➕ Menú *Balatruc > Rendering > Configurar luz y sombras*. Se puede repetir. `TutorialDreamBuilder` usa la misma configuración |

- **Validado** en Play: aula, pasillo interior y patio de `Sandbox_Map`, sala y pasillo del tutorial, y sala y pasillo de `Map` con el zoom al máximo. Pasan los 4 tests de `MapLightingTests`.
- ⏳ No se ha probado el modo sala a sala ni se ha medido el coste en una build. Al guardar las escenas, Unity ha escrito también campos que otros scripts habían añadido y que faltaban en ellas.

---

---

## Steven Silva · miércoles 16 de diciembre de 2026

**10.3 · Pasillo interior en todas las resoluciones**

| Pieza | Cambio |
|---|---|
| `CorridorCamera` | 🐛 En el pasillo interior se veía el vacío por encima del techo y por debajo del suelo. El ancho visible era fijo y el alto salía de la proporción de la pantalla: a 16:9 ya asomaba un poco y a 4:3 ocupaba un tercio de la imagen. Ahora, si el pasillo es cerrado, el alto visible tiene un tope y la cámara se acerca lo justo. El zoom de la rueda también lo respeta. A 16:9 se ven unos 7,4 m de ancho en vez de 8,2 |
| `CorridorCamera` | 🐛 Al entrar por un extremo, el primer encuadre usaba un ancho que no era el real y en pantallas muy anchas asomaba el vacío por el lado |
| `CorridorController` | ➕ *Encuadre (pasillos cerrados)*: `limitView`, `viewFloor`, `viewCeiling` y `viewFront`. Desactivado por defecto: los pasillos abiertos (sueño, exterior, greybox) encuadran lo mismo que antes |
| `Corridor_Pasillo_Interior_02` | 🔄 Límite activado: suelo 0, techo 3,05 y borde delantero −2,5 |

- **Validado** con la cámara y el prefab reales en el editor, a 5:4, 4:3, 16:10, 16:9, 21:9 y 32:9, en el centro y en los dos extremos: sin vacío en los bordes. Pasan los 16 tests nuevos de `CorridorCameraTests`.
- Comprobado también en Play a 4:3 y 16:9.
- ⏳ Quedan rendijas de 1 px entre las placas del techo y la pared, que son del modelo.
- ⏳ Al pasar todos los tests de EditMode fallan dos de `SpecialCardsTests` (número de cartas del catálogo), ajenos a este cambio.

---

---

## Codex · miércoles 16 de diciembre de 2026

**2.2 · Pasillo exterior y fachadas del patio**

- Importados 36 FBX con prefabs individuales, 11 texturas nuevas y 10 materiales externos nuevos. Se reutilizan dos materiales del patio. El prefab de recorrido `Corridor_Pasillo_Exterior_02` incluye los dos extremos y cinco capas de paisaje.
- Las cuatro fachadas de `Room_Patio_Basico_24x16_01` incorporan tejas, remates y faroles. Se conserva la ocultación de la fachada sur.
- Verificados en el editor el montaje respecto a Blender y los materiales.
- La primera llegada al patio fija la fachada. MapBuilder asigna el camino exterior a las conexiones con portillo y conserva el encuentro previsto. Solo se invierte el paisaje según el extremo que corresponde al patio.
- Pasaron siete pruebas de pasillos y seis de tutorial en edición. En Sandbox_Map con semilla 1234 se comprobaron las transiciones 0 → 1 → 2 → 1 → 0 en Play Mode. La prueba automática trasladó al personaje entre extremos para omitir el combate.

**2.2 · Patio del colegio en pantallas panorámicas**

- Se sustituye el terreno recortado por baldosas de 4 × 4 m con las texturas originales de pradera y tierra adaptadas a los módulos. Cada portillo activa su propio sendero. La fachada y los cierres dejan el césped libre. El área jugable sigue siendo de 24 × 16 m. Se conservan la cámara, los accesos y sus colisiones.
- Se ajustan las UV de la vegetación y el filtrado de las texturas. La pista y los dibujos de tiza conservan solo su cara superior para evitar superficies superpuestas.

---

---

## Codex · martes 15 de diciembre de 2026

**Pruebas de exploración · Victoria automática**

- Se incorpora la parte de depuración de `4910bbf` de Steven. En el editor y en versiones de desarrollo, **Opciones → Jugabilidad → Ganar los duelos sin jugar (depuración)** resuelve los duelos nuevos sin abrir la escena de cartas. F9 permite ganar una partida ya cargada.
- La preferencia es local y afecta a todos los duelos que pasan por `PartidaCartasLauncher`. Viene desactivada por defecto y se ignora en versiones normales.

---

---

## Codex · martes 15 de diciembre de 2026

**Patio jugable en Sandbox_Map · GDD 2.2 y 7.1**

- **Mapa.** El catálogo de pruebas `RoomCatalog_Patio_Test` asigna el patio a los eventos y usa el aula como forma genérica. Mantiene el contenido de cada encuentro. Con semilla 1234 se llega por el este de la sala inicial.
- **Accesos.** `RoomNavigator` comunica la primera llegada a `PlaygroundLayout`. El nodo guarda el vecino de procedencia para que la fachada permanezca en ese lado. `MapBuilder` restaura la distribución al reconstruir el piso. Un vecino adicional recibe portillo y camino. Los lados libres y los secretos sin revelar quedan cerrados.
- **Física y cámara.** Suelo de 24 × 16 m, obstáculos, cuatro disparadores con topes y puntos de entrada interiores. La cámara mantiene visible la valla sur y puede ocultar la fachada alta cuando corresponde al sur.
- **Validación.** En el editor se comprobaron las 16 combinaciones de conexiones, 32 entradas y la revelación de un acceso oculto. En Play Mode sin gráficos, con semilla 1234, se comprobó la ida y vuelta por el pasillo entre el aula y el patio con el controlador del personaje, el contacto con el suelo, ambos cierres y seis obstáculos. Queda la revisión visual en Game.
- **Pendiente.** El catálogo de pasillos de prueba sigue usando el modelo interior en todas las conexiones hasta disponer del pasillo exterior.

---

---

## Codex · lunes 14 de diciembre de 2026

**Importación del patio de 24 × 16 m · GDD 2.2**

- **Arte.** Se mantiene visible la valla sur de rejilla y se retira la marca del umbral en Blender y Unity. La ocultación frontal se reserva para interiores con paredes que obstruyan la cámara.
- **Unity.** Se importan 67 modelos independientes, los cierres alternativos y una única composición completa. Los 69 FBX comparten 31 materiales externos y 26 texturas entre las que se reutiliza el esmalte de la papelera del aula. Los prefabs del patio y de cierres orientan sus grupos con el norte hacia +Z y la fachada al oeste.
- **Pendiente.** El prefab de sala es visual. Faltan la física, los disparadores, la vinculación al mapa y las pruebas en partida.

---

---

## Codex · lunes 14 de diciembre de 2026

**Patio básico de 24 × 16 m · GDD 2.2**

- **Arte.** Se monta en Blender el patio con fachada oeste y tres portillos, caminos al norte y al este, vegetación asimétrica y fondo recortado. Se prepara un recorrido con la cámara de salas y un indicador para la salida sur.
- **Entrega.** FBX del conjunto y cierres alternativos con origen común. Quedan pendientes el prefab, la física y la selección de acceso y pasillo según el mapa en Unity.

---

---

## Codex · lunes 14 de diciembre de 2026

**Vegetación del sendero norte**

- **Arte.** Se sustituyen las franjas repetidas por grupos pequeños con distribuciones distintas a cada lado. Se reduce la cobertura de vegetación y se actualizan las sombras de la pradera. Los planos de flores se separan al menos 62 cm de la tierra.
- **Montaje.** Se mantienen el pivote, las seis capas, la geometría del sendero y la cámara de salas. El nuevo reparto suma 392 triángulos.

---

---

## Codex · lunes 14 de diciembre de 2026

**Continuidad del sendero norte**

- **Diseño.** Se mantiene la cámara de salas. El siguiente edificio se revela al final del pasillo exterior. Se conserva la fachada del pasillo interior de procedencia.
- **Arte.** Se retira el pabellón del fondo norte. La pradera crece de 36 a 42 m de profundidad y el sendero de 6,25 a 15,25 m. Se amplían las franjas de vegetación y se exportan seis capas y el FBX conjunto.
- **Prueba.** La cámara de Blender conserva el seguimiento de sala durante los 621 fotogramas. Queda pendiente probar el montaje en Unity.

---

---

## Codex · lunes 14 de diciembre de 2026

**Fondos del patio y prueba de cámara**

- **Arte.** Siete capas exportadas individualmente y en `Fondos_Norte.fbx`. El suelo y el sendero combinan con imágenes de los modelos propios del colegio.
- **Comprobación.** En Blender, `Patio_Camara_Salas.blend` incluye el recorrido del niño durante 621 fotogramas con el encuadre de `RoomCamera.ApplyPerspective` y una alternativa de anticipo. Pendientes la decisión de cámara, la integración y la medición del rendimiento en Unity.

---

---

## Codex · lunes 14 de diciembre de 2026

**Vegetación para el patio y el pasillo exterior**

- **Arte.** Doce FBX independientes en `Vegetacion_Patio_01` con dos arbustos, un seto de tres piezas, tres plantas bajas y cuatro flores. Comparten una textura opaca.
- **Comprobación.** Se reimportaron los FBX en Blender y se revisaron las piezas en los alcorques y en una muestra lateral de camino. Pendiente de integración en Unity.

---

---

## Codex · lunes 14 de diciembre de 2026

**Fuente de agua del patio**

- **Arte.** Fuente de pedestal y rejilla corta en dos FBX con una textura compartida en `Fuente_Patio_01`. El pulsador y la boquilla son decorativos.
- **Comprobación.** Reimportación en Blender y prueba de colocación junto a los árboles en una copia del patio. Pendiente de integración en Unity.

---

---

## Codex · lunes 14 de diciembre de 2026

**Juegos de tiza del patio**

- **Arte.** Ocho FBX y seis texturas en `Juegos_Patio_01`. Rayuela con piedra, tres en raya con marcas independientes y circuito con dos chapas. La composición reutiliza la papelera del aula a escala 1,35.
- **Comprobación.** Piezas reimportadas en Blender y revisadas sobre las losas. Pendientes los materiales con recorte alfa y la prueba en Unity. Son elementos decorativos.

---

---

## Codex · lunes 14 de diciembre de 2026

**Zona de sombra del patio**

- **Arte.** Siete FBX independientes en `Arboles_Bancos_Patio_01` con dos árboles, dos alcorques, dos bancos y una mata. Se reimportaron en Blender y se montaron en una copia del patio. Queda pendiente su integración en Unity.
- **Dirección visual.** El pasillo exterior tiene una propuesta de concepto pendiente de valoración. La maqueta de terreno verde y camino de la fachada anterior queda fuera del montaje del patio.

---

---

## Codex · lunes 14 de diciembre de 2026

**Fachada modular del colegio**

- **Arte.** Doce módulos de Blender y tres conjuntos FBX en `Fachada_Patio_01`. El acceso, la hoja, la marquesina y los faroles permanecen separados.
- **Comprobación.** En Blender se reimportaron los quince FBX. Se probaron las cuatro orientaciones del patio y una entrada lateral de pasillo con apertura de la puerta hasta 90°. Pendiente de integración en Unity.

---

---

## Codex · lunes 14 de diciembre de 2026

**Portillo de doble hoja**

- **Arte.** Se añadió a la biblioteca de Blender el conjunto `Portillo_Patio_01`, con dos hojas independientes y soportes superior e inferior. Se reimportaron los FBX en Blender y se comprobó el giro independiente y simultáneo en el acceso norte del patio. Pendiente de integración en Unity.

---

---

## Codex · lunes 14 de diciembre de 2026

**Valla modular del patio**

- **Arte.** Cinco tramos y dos postes independientes en `Valla_Patio_01`, con un atlas de color compartido. Se reimportaron los siete FBX en Blender y se comprobó el encaje sobre los muretes en una copia del patio de 24 × 16 m. Quedan pendientes los portillos y la integración en Unity.

---

---

## Codex · lunes 14 de diciembre de 2026

**Muretes modulares del patio**

- **Arte.** Se prepararon cuatro longitudes de murete, esquina y pilar de remate en `Muretes_Patio_01`. Los seis FBX comparten tres texturas. Se comprobó la reimportación en Blender. La integración en Unity queda pendiente.

---

---

## Codex · lunes 14 de diciembre de 2026

**Primera base del patio en Blender**

- **Arte.** `Patio_Base_01` reúne losas, pista lisa, marcas intercambiables, canasta y balón. Los cinco FBX se reimportaron con texturas en Blender. Pendiente de integración en Unity.
- **Recorrido.** Se documentó la continuidad visual entre el portillo del patio, el camino exterior y el siguiente edificio escolar.

---

---

## Codex · lunes 14 de diciembre de 2026

**Alineación de las puertas y numeración de aulas**

- **Visibilidad.** Se movieron los dos anclajes de las placas hacia el fondo del pasillo. En la prueba de cámara desde los puntos de aparición, las doce placas de los seis pasillos quedaron dentro del encuadre.
- **10.3.** Se desplazaron 15 cm hacia fuera los doce módulos de puerta de las tres aulas básicas y se orientaron los cierres ciegos de las variantes 01 y 02. Se mantuvieron los puntos de aparición y las zonas de transición.
- **Orientación.** Las aulas genéricas reciben un número por planta en orden de ID. Los accesos comparten la misma placa, con texto variable desde la 07. La señal superior de salida se reserva para puertas hacia el patio.
- **Prueba en Sandbox_Map.** Se comprobaron los doce extremos de los seis pasillos y la numeración de las siete aulas. En conexiones simuladas con patio a la izquierda y a la derecha solo apareció la salida del lado correspondiente.

---

---

## Steven Silva · sábado 12 de diciembre de 2026

**Retoques de Pau, la hucha y la bolsa de garbanzos (GDD 9 y 10.2)**

| Pieza | Cambio |
|---|---|
| Pau, el de las señas | 🔄 Flequillo de mechones curvos, manga flexionada y mano con los dedos separados de la cara para leer la V a 64 px. |
| Hucha de cerdito | 🔄 Ranura con cavidad y bisel de cerámica, garbanzo con pico y surco, orejas redondeadas y cola en espiral. |
| Bolsa de garbanzos | 🔄 Base ancha, pliegues de yute en el cuello y el pie, lazo de dos vueltas y garbanzos modelados de una pieza. |
| Blender | 🔄 La escena abre con Pau visible. La función de aislamiento del texto `icon_lib.py` sincroniza el visor y el render. |
| Unity | 🔄 Se conservan las referencias originales. AssetDatabase confirmó los tres sprites. En Play se probó a Pau en la carta de PartidaCartas cargada sobre Sandbox_Map y se mostraron la hucha y la bolsa en celdas temporales del HUD para comparar su legibilidad. La bolsa sigue siendo instantánea. |

---

---

## Codex · lunes 14 de diciembre de 2026

**Señalización dinámica del colegio**

- **10.3.** `MapBuilder` consulta las salas de ambos extremos mediante `RoomAt`. `CorridorSignage` coloca en el pasillo las flechas de Aulas, Patio o Biblioteca y las placas opcionales definidas por las salas. Las tres formas de aula se identifican como `Classroom`.
- **Prueba en Sandbox_Map.** Las siete salas eran aulas y los seis pasillos indicaron Aulas en ambos sentidos. En copias temporales se probaron las conexiones este y oeste con patio, norte con biblioteca y sur con destino desconocido (flecha neutra).

---

---

## Steven Silva · sábado 12 de diciembre de 2026

**Revisión de los seis iconos escolares (GDD 9 y 10.2)**

| Pieza | Cambio |
|---|---|
| Pau y Trufa | 🔄 Dedos separados en V, flequillo asimétrico y carta de oros más baja para dejar visibles ambos ojos de Trufa. |
| Ristra, hucha y rotulador | 🔄 Bandas doradas, ranura más visible y gota de tinta en la punta. |
| Bolsa de garbanzos | ➕ Yute Hessian 230 de Poly Haven empaquetado en Blender, pliegues y lazo rojo más grande. |
| Escena y sprites | 🔄 Cycles con cámara y luces compartidas. Se conservan los GUID y las seis referencias de ItemDefinition. |
| Pruebas | 🔄 PNG revisados a 64 px. AssetDatabase confirmó los seis sprites. En Play en Sandbox_Map se comprobó la imagen activa del HUD (60 × 60) y la de Pau y Trufa en una instancia temporal de DuelCompanionSession (152 × 122). |
| Mesa | 🔄 Prueba visual en Play desde Sandbox_Map con PartidaCartas cargada de forma aditiva. Se mostraron los petardos en el HUD y, por separado, Pau y Trufa en la carta real de DuelCompanionSession sin iniciales. La prueba inyectó los objetos en las vistas y no recorrió un duelo completo. |

---

---

## Codex · lunes 14 de diciembre de 2026

**Giro rápido al cruzar una puerta**

- **Transiciones.** El niño se detiene durante el fundido. Un tope físico en la mitad exterior del umbral evita que salga del mapa. Si alcanza la puerta durante el bloqueo y sigue avanzando hacia fuera, el cruce se reintenta al terminar el bloqueo.
- **Prueba en Sandbox_Map.** En Play Mode se simularon 18 cruces con inversión de dirección durante el fundido, nueve en cada extremo del pasillo. El niño se mantuvo sobre el suelo. También se probó soltar la dirección antes de terminar un bloqueo ampliado temporalmente a 1,25 s en ambos extremos, sin retornos involuntarios.

---

---

## Steven Silva · domingo 13 de diciembre de 2026

**Mensajes de consola de los objetos, para depurar**

| Pieza | Cambio |
|---|---|
| `ItemLog` (`Data/Items/`) | ➕ Mensajes de los objetos, todos con «[Objetos]»: uso (▶), efecto aplicado (·), resultado de un efecto y motivo de que no se use (✗). Solo en el editor y en builds de desarrollo (`Debug.isDebugBuild`) |
| `ItemDefinition.Apply` | 🔄 Escribe cada efecto que aplica. ➕ `BlockingEffect`: el efecto que no deja usarlo ahora |
| `RunInventory.UseActive` | 🔄 Dice por qué no se usa: sin activo, barra sin llenar con cuánto lleva (`1/3`) o los segundos que le faltan, o qué efecto lo impide y por qué (`WhyNot`: sin duelo al lado, fuera de la sala de la secreta, en un duelo...) |
| `RunInventory.UseCompanion` | 🔄 Dice el uso que gasta (`uso 1/3`) y por qué no interviene: fuera de un duelo, sin usos, aún no te toca o su efecto no puede |
| Hucha de cerdito, Ristra de petardos | ➕ Dicen lo que hacen: el interés y por qué (o que no hay), y si el rival huye o empieza con ventaja |

**Validación:** compila en Unity sin errores. Los tests de los objetos (`ItemEffectsTests`, `CardPaintTests`, `SecretRoomTests`: 32) pasan **llamados dentro del editor**. Fuera de Unity fallan 6 de ellos (hucha y petardos) porque ahora escriben en la consola y `Debug.Log` es una llamada nativa de Unity: es una limitación de ese ejecutor, no del juego. **Probado en Play** (Sandbox_Map), leyendo la consola: Q sin activo; Lentes fuera de la sala de la secreta (motivo y sin gastar carga) y desde el tesoro (▶, el efecto, «Sala secreta 4 descubierta» y luego «barra sin llenar»); petardos sin duelo al lado; barra a 1/3; hucha y bolsa al conseguirlas y el interés al salir del piso (+2 con 10 garbanzos); Pau fuera de un duelo.

---

---

## Codex · lunes 14 de diciembre de 2026

**Pasillo interior del colegio**

- **10.3.** Se añadió `Corridor_Pasillo_Interior_02` en `Prefabs/Rooms/Colegio` con las dos salidas, puntos de aparición y anclaje de encuentro del pasillo gris. Se mantuvieron el catálogo y la cámara del juego.
- **Arte.** Se incorporaron 55 prefabs de entorno, sus FBX, 54 texturas y 54 materiales externos. La composición usa cinco módulos de taquillas, dos mochilas y puertas laterales.
- **Comprobación.** Se revisaron las referencias, los materiales y tres vistas en el editor. Queda probar el recorrido y las transiciones en Play Mode.

---

---

## Steven Silva · domingo 13 de diciembre de 2026

**Llave: nuevo objeto de la tienda y contador de llaves (GDD 9)**

Decisiones de diseño: la Llave es un **consumible acumulable**, como las llaves de *The Binding of Isaac*: cada compra suma una y cada cerradura gastará una. Es **instantánea** y **común**, así que puede volver a salir en la tienda.

| Pieza | Cambio |
|---|---|
| `Item_Llave.asset` | ➕ Llave: instantáneo, común, 8 garbanzos, efecto *Dar llaves* ×1. Texto: «Suma una llave a la expedición. Cada llave abre una puerta cerrada o un cofre con cerradura, y se gasta al usarla.» |
| `Pool_Tienda` | 🔄 Añadida la Llave (peso 1). Al guardarla, Unity cambia `item:` por `loot:` en las demás entradas (el campo ya se llamaba así, con `FormerlySerializedAs`): mismo contenido |
| `GrantKeysEffect` (*Dar llaves*) | ➕ Suma (o resta) llaves; nunca bajan de 0 |
| `RunState.keys`, `SaveSystem` | ➕ Llaves de la expedición, guardadas con la partida. Las partidas de antes cargan con 0 (no cambia `FormatVersion`); un valor negativo se corrige a 0 |
| `IItemContext.Keys`, `AddKeys` · `RunInventory` | ➕ Leer y sumar llaves; `TrySpendKey()` gasta una y guarda, para las cerraduras. `Clear()` también las vacía |
| HUD (`ItemsHudView`) | ➕ Contador a la izquierda de la barra del activo: icono de la Llave (del catálogo) y «×N». Solo con alguna llave; sin icono, «Llaves ×N» |
| `ItemCatalog` | 🔄 Incluye la Llave |
| Icono `Art/Items/key.png` | ➕ Llave dorada de anillo redondo, de «Golden Key» de **pigeonmage** en Sketchfab (CC BY 4.0, hay que citarlo; crédito en la ficha del catálogo). Importada con el MCP de Blender de la comunidad a la colección `Key` de `item_icons.blend`, engordada y con el dorado de la familia de iconos, y renderizada con la luz y la cámara compartidas. `.meta` como el de las Lentes; asignado a `Item_Llave.icon` |
| Tests | ➕ 2 en `ItemEffectsTests` (se acumulan; nunca bajan de 0) |
| `Objetos_Catalogo.md`, `Objetos_Guia.md` | 🔄 Ficha de la Llave, pool de la tienda y efecto *Dar llaves* |

**Validación:** compila en Unity sin errores. Tests de EditMode en Unity: 142 bien, incluidos los 2 nuevos; fallan 6 de `SpecialCardsTests` (cartas especiales, que no se han tocado). **Probado en Play** (escena `Tutorial_PruebaModelos`, que no guarda en disco): 3 llaves dadas y 1 gastada dejan `keys` = 2 y el HUD muestra «Llaves ×2»; con el icono ya puesto, 2 llaves muestran el icono `key_0` y «×2». La Llave puede volver a salir (`CanAppear`). El icono se revisó a 64 px sobre el fondo tinta junto a los demás. `run.json` no cambió.

**Pendiente:** ⏳ citar el modelo en los créditos del juego cuando existan; ⏳ **no hay cerraduras todavía**: ni puertas cerradas (las puertas solo son pared, abiertas u ocultas) ni cofres (la sala de cofre aún no tiene comportamiento). Las llaves solo se cuentan hasta que existan.

---

---

## Codex · domingo 13 de diciembre de 2026

**Aula 03 y seguimiento de cámara en Sandbox_Map**

- **10.3.** El prefab del aula activa el seguimiento en perspectiva mediante la altura del muro norte. El encuadre usa los límites del suelo y tiene en cuenta la relación de aspecto.
- **Exploración.** Cuatro filas de seis puestos con colisiones, librería y perchero. Las salidas activas muestran la hoja abierta y la placa exterior. El catálogo de prueba selecciona el aula 03. Se separaron el calendario y el reloj de la pizarra, se añadió colisión a las hojas y se elevaron las cajas de bloqueo del mobiliario bajo para evitar que el personaje se suba al rozarlo.
- **Comprobación.** En Play Mode se confirmó el encuadre inicial y la salida este activa. Falta recorrer la sala y cruzar el pasillo con el personaje.

---

---

## Steven Silva · domingo 13 de diciembre de 2026

**Catálogo de objetos (GDD 9)**

| Pieza | Cambio |
|---|---|
| `Objetos_Catalogo.md` | ➕ Documento nuevo con la ficha de cada uno de los siete objetos: asset, id, tipo, rareza, precio base, carga o usos, pools (con su peso), efecto con sus parámetros, icono, texto del juego, cómo funciona, cuándo no se puede usar y lo pendiente. Incluye un resumen, los tipos de objeto, las pools (con qué tiene cada una y dónde se usa) y la tabla de efectos |
| `Objetos_Guia.md` | 🔄 Enlaza al catálogo y pide mantener la ficha al cambiar un objeto |

**Revisado contra el código y los assets:** solo `Pool_Tienda` se usa en el juego (la tienda); `Pool_Recompensas`, `Pool_Eventos` y `Pool_SalaSecreta` aún no las usa nada, así que hoy Pau, Trufa y la Bolsa de garbanzos solo se consiguen con las herramientas de depuración.

**Pendiente:** ⏳ la descripción de Pau dice «una vez por mano (3 por duelo)», pero el código solo limita los 3 usos por duelo: hay que decidir si se añade el límite por mano o se cambia el texto; ⏳ conectar las otras tres pools a las recompensas, los eventos y la sala secreta.

---

---

## Steven Silva · sábado 12 de diciembre de 2026

**Iconos de los objetos (GDD 9 y 10.2)**

Hasta ahora solo las Lentes de la verdad tenían icono; el resto salía con sus iniciales. Los nuevos imitan a las Lentes: objeto 3D de juguete, sin contorno, en 3/4 desde arriba y ocupando ~80 % del lienzo, con la paleta del sistema de diseño (§3).

| Pieza | Cambio |
|---|---|
| `Art/Items/firecracker-string.png` | ➕ Ristra de petardos: manojo de petardos rojos con bandas oro y tapas crema, unidos por la mecha, con la chispa encendida |
| `Art/Items/piggy-bank.png` | ➕ Hucha de cerdito: cerdito rosa de cerámica con un **garbanzo** (con su pico y su surco) entrando por la ranura |
| `Art/Items/permanent-marker.png` | ➕ Rotulador permanente: cuerpo marfil con la franja de los cuatro palos (oros, copas, espadas, bastos), punta mojada y capuchón al lado. Capuchón y tinta en **rojo envit**: en azul marino desaparecían sobre el HUD oscuro |
| `Art/Items/companion-pau.png` | ➕ Pau, el de las señas: busto chibi guiñando un ojo y haciendo la V junto a la cara. **Pelirrojo** con jersey verde, para que no se confunda con el protagonista (castaño, sudadera mostaza) y se lea sobre fondo oscuro |
| `Art/Items/companion-trufa.png` | ➕ Trufa: perrita chibi color chocolate con un naipe de oros en la boca, collar rojo y las patas manchadas de tierra |
| `Art/Items/chickpea-bag.png` | ➕ Bolsa de garbanzos: saco de tela atado con cuerda roja, con garbanzos asomando y otros caídos delante |
| Importación de los PNG | ➕ Los mismos ajustes que `lenses-of-truth.png.meta`: Sprite (2D and UI), *Sprite Mode* Multiple con un único sprite `<nombre>_0` de 256×256, *Alpha Is Transparency*, sin mipmaps |
| `Item_*.asset` (los seis) | 🔄 Campo `icon` asignado al sprite `_0` de su PNG. Unity, al guardarlos, parte en varias líneas las descripciones largas (el texto no cambia) y añade `usesPerDuel: 1` (su valor por defecto) a la Bolsa de garbanzos |
| `ArtSource/Blender/item_icons.blend` | ➕ Fuente de los iconos, fuera de `Assets`. Una colección por objeto; cámara (`IconCam`, 70 mm), tres luces de área y el render (EEVEE, AgX Punchy, 256×256 transparente) compartidos en la colección `Rig`. El texto `icon_lib.py` trae `fit` (escala y centra cada objeto al 80 % del encuadre) y `render` (renderiza solo una colección) |
| `Objetos_Guia.md` | 🔄 Dónde van los iconos, su estilo, cómo se importan y cómo hacer uno nuevo con el `.blend` |

**Validación:** cada PNG revisado a 256 px y reducido a **64 px sobre fondo tinta** (el del HUD), junto a las Lentes. Con `AssetDatabase`, los siete `ItemDefinition` tienen `icon` (ninguno vacío). **Probado en Play** (Sandbox_Map, sin guardado): la ristra de petardos sale en el recuadro del activo y la hucha en la lista de pasivos; en la mesa de Truc, la carta del acompañante (`DuelCompanionSession`) muestra el icono de Pau y luego el de Trufa en lugar de las iniciales. Para abrir la mesa se desactivó un momento `DebugAutoWinDuels` y se volvió a dejar activado; `run.json` no cambió.

**Pendiente:** ⏳ el recuadro del activo y la carta del acompañante muestran el icono bastante pequeño (el objeto ya deja un 10 % de margen por lado, más el margen de la propia UI); ⏳ el saco de garbanzos y la perrita son de tonos marrones oscuros y pierden algo de contraste sobre el fondo tinta.

---

---

## Steven Silva · sábado 12 de diciembre de 2026

**Rotulador permanente: pintar una carta para el envit (GDD 9.2 «mejora temporal»)**

Decisiones de diseño: la carta pintada cambia de palo **solo para el envit** (en las bazas conserva su fuerza, así no se pueden fabricar manillas) y se elige en la **gestión de mazo**.

| Pieza | Cambio |
|---|---|
| Rotulador permanente (`RecolorDeckCardEffect`, instantáneo) | ✅ Funciona. Al conseguirlo se abre la gestión de mazo con el aviso arriba; tiemblan las cartas que se pueden pintar (con palo y que cuentan para el envit). Al pulsar una, se elige el palo entre los otros tres (el suyo sale como *(el suyo)* si ya estaba pintada) u *Otra carta*. Al pintarla, la franja aparece, el aviso dice «¡Carta pintada!» y la gestión se cierra sola al segundo. Salir (botón o Tab) sin elegir pide confirmación: se pierde el rotulador |
| `CardModel` (Core) | ➕ `EnvitSuit`, `IsPainted` y `WithEnvitSuit(palo)`: la misma carta con otro palo para el envit; `Suit`, la fuerza y el nombre no cambian. 🔄 `EnvitCalculator` cuenta `EnvitSuit` |
| `CardPaint`, `CardPaints` (Core) y `RunState.cardPaints` | ➕ Cartas pintadas de la expedición (clave de la carta y palo), guardadas con la partida. Volver a pintar cambia el palo; pintarla de su palo real la deja sin pintar. Con varias copias en el mazo, se pinta la primera |
| Duelo (`RunDuel`, `PartidaCartasSetup`, `PartidaCartasLauncher`, `PartidaCartasManager`) | ➕ `CartasPintadasJugador`. El manager cambia en el mazo del jugador la carta pintada por una copia del `CardData` (así no se pinta la misma carta del rival) y la convierte con su palo del envit, también al reponer mano (Trufa). 🐛 El lanzador copiaba la configuración sin este campo y no llegaba al duelo: corregido |
| `PaintedSuitBadge` (`Deck/`) | ➕ Franja del color del palo (oros amarillo, copas rojo, espadas azul, bastos verde) con su nombre en la parte baja de la carta, en la gestión de mazo (también en la carta seleccionada) y en la mano del duelo |
| Gestión de mazo (`DeckManagementLauncher.LaunchToPick`, `DeckCardPick`, `DeckManagementController`) | ➕ Modo elección reutilizable: aviso, solo se pueden pulsar las cartas que admite, sin intercambios, confirmación al salir y cierre automático. 🔄 Tab no la cierra con un diálogo abierto |
| `DeckPaintFlow` (`Run/`), `IItemContext.ChooseDeckCardToPaint()` | ➕ Monta la elección del rotulador y pinta la carta (`RunManager.PaintCard`, se guarda) |
| Tienda | 🐛 Con la gestión de mazo abierta encima (rotulador comprado en la tienda), Esc ya no cierra la tienda de detrás |
| Tests | ➕ `CardPaintTests` (5: el envit cuenta el palo pintado, la fuerza y el nombre no cambian, sin pintar usa el real, repintar y despintar, solo la primera copia) y 1 en `ItemEffectsTests` |

**Validación:** compila en Unity sin errores. Tests fuera de Unity: 122 bien; fallan los mismos 10 de antes. **Probado en Play** (Sandbox_Map): al dar el rotulador se abre la gestión de mazo con el aviso y las 22 cartas temblando; salir pide confirmación y *Seguir eligiendo* la deja abierta; al pulsar el 7 de copas salen Oros, Espadas, Bastos y Otra carta; con Espadas, `cardPaints` = `026 → Espadas`, aparece la franja y se cierra sola. Al volver a abrirla con Tab, la franja sigue. **Duelo** con un mazo de 7 de copas, 5 de espadas y 4 de bastos: el 7 de copas lleva la franja «ESPADAS», el envit es **32** (antes 7) y su fuerza sigue siendo 80 (el 7 de espadas es 98). Sandbox_Map no guarda en disco: **no se ha probado cargar una partida** con una carta pintada.

**Pendiente:** ⏳ la franja no sale en las cartas de la colección (desplegable) si la pintada se saca del mazo; ⏳ textos sin localizar (como el resto de diálogos del objeto); ⏳ sin sonido ni animación al pintar.

---

---

## Steven Silva · sábado 12 de diciembre de 2026

**Lentes de la verdad: descubrir la sala secreta (GDD 7.1 y 9)**

| Pieza | Cambio |
|---|---|
| Lentes de la verdad (`RevealSecretRoomsEffect`) | ✅ Funcionan. Al usarlas en una sala con **entrada directa** a la sala secreta, la descubren: la pared falsa se abre, el pasillo se puede cruzar y la sala sale en el mapa. En cualquier otro sitio (otra sala, un pasillo, la propia secreta) no pasa nada: el recuadro tiembla y **no se gasta la carga** (`IItemUseCondition`). Descripción del objeto actualizada |
| Sala secreta descubierta (`RoomNode.discovered`, `RoomNode.Concealed`) | ➕ Se guarda con el piso, así que sigue descubierta al cargar. Hasta ahora la secreta no se podía descubrir de ninguna forma: las Lentes son la manera |
| `FloorMap` | ➕ `IsDoorConcealed` (la puerta aún parece pared), `ConcealedSecretsNextTo` y `DiscoverSecretsNextTo`. ✅ `IsHiddenDoor` sigue siendo solo la forma del piso: `CorridorPlanner` no cambia y los duelos tampoco |
| `MapBuilder` (`IExplorationMap`, `MapExploration`) | ➕ Sabe en qué sala está el jugador (en un pasillo o cambiando de sala, ninguna) y descubre la secreta: abre la puerta (`RoomTransitionTrigger.Reveal`), quita `hidden` al pasillo y guarda. 🔄 Monta las puertas con `IsDoorConcealed` |
| Mapa, brújula, salida y `MapDebugTool` | 🔄 Una secreta descubierta se trata como una visitada: sale en el mapa (apagada hasta entrar), guía la brújula y cuenta como sala sin visitar al salir del piso |
| `IItemContext` | 🔄 `RevealSecretRooms()` pasa a `ConcealedSecretRoomsNextToPlayer` y `RevealSecretRoomsNextToPlayer()` (0 durante un duelo) |
| Sonido (`AudioLibrary`) | ➕ **Secret Room Discovered** y su volumen, en *Efectos* de `Resources/AudioLibrary.asset`: suena al descubrir la secreta, sin posición en el espacio y con el volumen general y el de efectos de Opciones. Va en la biblioteca y no en la puerta porque la puerta está en cada prefab de sala (4 huecos por forma): habría que ponerlo en todos. ⏳ Falta el clip: vacío, no suena nada |
| Tests | ➕ `SecretRoomTests` (4: solo desde la sala de la entrada, la forma no cambia, desde otra sala nada, la visitada no está oculta) y 2 en `ItemEffectsTests` |

**Validación:** compila en Unity sin errores. Tests fuera de Unity: 116 bien; fallan los mismos 10 de antes. **Probado en Play** (Sandbox_Map, semilla 1234, secreta = sala 4, con entrada desde el tesoro): desde la entrada, las Lentes no se usan y no gastan carga; desde el tesoro, se gasta la carga, la puerta sur pasa de oculta a abierta y el pasillo deja de estar oculto; se cruza el pasillo y se entra en la secreta. El estado pasa por JSON y vuelve igual (`discovered` y el pasillo). Sandbox_Map no guarda en disco, así que **no se ha probado cargar una partida** con la secreta descubierta. El sonido se probó poniendo un clip un momento en la biblioteca: suena al descubrirla (después se dejó vacío).

**Pendiente:** el clip del sonido. Ningún efecto visual al descubrirla, solo se abre la pared.

---

---

## Steven Silva · sábado 12 de diciembre de 2026

**Trufa, la perra: enterrar una carta para la mano siguiente (GDD 9.4)**

| Pieza | Cambio |
|---|---|
| Trufa (`BuryCardForNextHandEffect`) | ✅ Funciona. Una vez por duelo, en tu turno de jugar carta, eliges una carta de tu mano (diálogo de opciones) y Trufa la entierra. En su lugar robas otra del mazo, para seguir con tres y poder jugar las tres bazas. La enterrada vuelve en la mano siguiente, en lugar de una de las que te repartan. Si cancelas, no gasta el uso. Si el duelo acaba antes de la mano siguiente, la carta se pierde |
| Envit | 🔄 Si aún no se ha cantado ni jugado ninguna baza, tu envit se recalcula con la mano nueva (`TrucHand.TryReplaceCard`) y el panel lo muestra |
| `TrucHand.TryReplaceCard` | ➕ Cambia una carta de la mano de un lado, solo cuando le toca jugar carta. Tests en `TrucHandTests` (3) |
| `PartidaCartasManager` | ➕ `PuedeApartarCartaJugador` y `ApartarCartaJugadorParaSiguienteMano`: cambia la carta (lógica, datos y vista; la nueva entra como en el reparto) y guarda la apartada. `RobarCartas` la devuelve como primera carta del siguiente reparto. Se olvida al empezar otra partida |
| `IDuelSession` / `IItemContext` | ➕ `CanSetAsideCard`, `SetAsideCardForNextHand` y `RefundCompanionUse` (devolver el uso si el jugador cancela) |
| `CardNames` | ➕ Nombres de carta para los textos de los objetos («el 6 de espadas», «As de Bastos»); lo usan Trufa y el diálogo de elección |
| Tests | ➕ 5 en `ItemEffectsTests` (condición de uso, entierro, cancelar y la mesa que se niega devuelven el uso, nombres de carta) |

**Validación:** compila en Unity sin errores. Tests fuera de Unity: 110 bien; fallan los mismos 10 de antes. **Probado en Play** (Sandbox_Map, duelo con `RunDuel`): cancelar devuelve el uso; enterrar el 6 de espadas lo cambia por el 6 de copas en la mano (lógica, datos y vista) y el envit pasa de 27 a 6; en el reparto siguiente vuelve el 6 de espadas como primera carta. 🐛 En la prueba, la carta enterrada seguía en el abanico: `HandManager.ForceUpdateLayout` vuelve a registrar a los hijos activos, así que ahora se desactiva y se saca de la mano antes de destruirla.

**Pendiente:** la carta nueva se coloca al final del abanico, no en el hueco de la enterrada (el juego empareja las cartas por sus datos, así que no afecta a las jugadas). La carta enterrada no se ve en ningún sitio mientras espera.

---

---

## Steven Silva · sábado 12 de diciembre de 2026

**Acompañantes en el duelo y la seña de Pau (GDD 9.4 y 10.2)**

| Pieza | Cambio |
|---|---|
| Acompañante en la mesa de Truc (`Combat/DuelCompanionSession.cs`) | ➕ Si la expedición lleva acompañante, sale como una carta en `Seccion_Companeros` (encima de los reyes, el hueco que ya tenía la escena): nombre, icono o iniciales, y sus usos en este duelo (●●○). Clic o tecla **C**: interviene. Lo que dice sale en un bocadillo debajo de la carta durante unos segundos. Fuera de la ventana del GDD 9.4 (no te toca decidir) o sin usos, la carta está apagada; al pulsarla tiembla y explica por qué |
| Partida vista desde los objetos (`IDuelSession`, `IItemContext.CurrentDuel`) | ➕ Lo que pueden leer y pedir los acompañantes: si te toca decidir, el marcador, las cartas que quedan en cada mano, `Announce` (el bocadillo) y `ChooseCard` (elegir una carta de una lista, con el diálogo de opciones). Sin referencias a la escena: los efectos se prueban con una partida falsa |
| Usos por duelo (`RunInventory`) | ➕ `BeginDuel` (lo llama `RunDuel` antes de cada duelo) devuelve los usos; `CanUseCompanion` / `UseCompanion` comprueban la ventana, los usos y las condiciones del efecto, aplican y gastan. Los de un solo uso se marchan tras intervenir. Los usos no se guardan: los duelos no se guardan a medias |
| `PartidaCartasManager` | 🔄 Una línea en `Awake`: añade `DuelCompanionSession`. Nada más del duelo cambia |
| Pau, el de las señas (`SignalRivalTopCardsEffect`) | ✅ Funciona. Dice cuáles de las cartas grandes lleva el rival en esta mano (as de espadas, as de bastos, 7 de espadas, 7 de oros) o que no lleva ninguna. 3 usos por duelo |
| Tests | ➕ 4 en `ItemEffectsTests` para Pau (solo dentro de un duelo, orden y lista de cartas, ninguna carta grande) |

**Validación:** compila en Unity sin errores. Tests fuera de Unity: 102 bien; fallan los mismos 10 de antes (6 de `SpecialCardsTests` y 4 que el ejecutor propio no sabe correr). **Probado en Play** (Sandbox_Map, duelo lanzado con `RunDuel`): la carta sale encima de los reyes; Pau dice las cartas del rival; los usos bajan 3 → 0; con 0 usos la carta se apaga y avisa. No se ha probado la tecla C a mano ni el aviso de «espera a que te toque decidir» durante el turno del rival.

**Pendiente:** Trufa necesita que el duelo deje quitar una carta de la mano y devolverla en la siguiente (hay que tocar el reparto de `PartidaCartasManager` y `TrucHand`). El acompañante aún no sale en el HUD de la mazmorra. Icono para Pau y Trufa (ahora, iniciales).

---

---

## Steven Silva · sábado 12 de diciembre de 2026

**Efectos de la Hucha de cerdito y la Ristra de petardos (GDD 9.5)**

| Pieza | Cambio |
|---|---|
| Hucha de cerdito (`ChickpeaInterestEffect`) | ✅ Funciona. Pasivo que escucha `FloorLeft`: al salir de cada piso por la salida, +1 garbanzo por cada 5 de la bolsa, como mucho 10 (`ChickpeaRules.Interest`). Al conseguirla no hace nada. En la demo (2 pisos) cobra una vez por expedición, al salir del piso 1 |
| Ristra de petardos (`ScareCorridorRivalEffect`) | ✅ Funciona. Condición de uso (`IItemUseCondition`): hace falta un duelo pendiente al lado (`CurrentEncounter`). Rival normal: huye (`Skip`), el pasillo queda despejado sin garbanzos ni carga y la barrera y el rival desaparecen. Guardián o jefe: no huyen, pero su duelo empieza 3–0 (`AddStartScore`, guardado en `RunState.duelBoons` hasta jugarlo; se acumula si se usa otra vez). Sin duelo al lado, o en el tutorial (sus rivales no se pueden pasar), el recuadro tiembla y no se gasta la carga |
| Tests | ➕ `ItemEffectsTests` (11) con un contexto y un encuentro falsos: interés, tope, sin interés con otros sucesos, huida del rival normal, ventaja contra guardián y jefe, petardos sin duelo o en el tutorial, y el tope de 14 tantos de salida. El asmdef de los tests añade `Balatruc.Data` |

**Validación:** compila sin errores (Core, Data, Game, Editor y tests). Tests de EditMode fuera de Unity con el ejecutor propio: 98 bien, incluidos los 11 nuevos. Fallan los mismos 6 de `SpecialCardsTests` de antes y 4 que el ejecutor no sabe correr. **No se ha probado en Play**: falta ver la huida del rival en el pasillo, el 3–0 en el marcador contra el guardián y el interés al bajar de piso.

**Pendiente:** al usar los petardos contra el guardián no se ve nada hasta empezar el duelo (solo un mensaje en la consola). Haría falta un aviso en pantalla, por ejemplo «El guardián se pone nervioso: empiezas 3–0».

---

---

## Steven Silva · sábado 12 de diciembre de 2026

**Bases para los objetos: los duelos dan garbanzos, sucesos de la expedición, condiciones de uso y ventajas de salida (GDD 9.4, 9.5)**

Antes de hacer los efectos de los objetos nuevos, se revisó de qué dependía cada uno. Faltaban piezas del juego que no son de ningún objeto concreto: los duelos no daban garbanzos, los pasivos solo actuaban al conseguirlos, un activo no podía negarse a usarse, los objetos no sabían qué duelo tenían delante y la mesa de Truc no podía empezar con ventaja. Los cinco «envoltorios» que había en `IItemContext` (uno por objeto) se quitan: ahora el contexto da capacidades generales y cada efecto hará su lógica.

| Pieza | Cambio |
|---|---|
| 9.5 · Recompensa de los duelos (`RunManager.ReportDuel`, `DuelRewardTable`) | ➕ **Ganar un duelo da garbanzos a la bolsa**: 15 contra un rival normal, 20 contra el guardián y 25 contra el jefe (GDD 9.5: «15 o más»). Se ajusta en el inspector de `RunManager` (`duelRewards`). 🔄 La carga del activo por victorias pasa de `ActiveItemCharger` a `ReportDuel`, que también avisa a los objetos y guarda. `ActiveItemCharger` solo recarga por tiempo |
| `RunDuel` | ➕ **Único punto para lanzar los duelos de la expedición**. `CorridorDuel`, `FloorExit` (jefe) y `TutorialDuel` dicen qué tipo de rival es (`DuelKind`: normal, guardián o jefe; la práctica del tutorial cuenta como jefe) en vez de deducirlo del id de la sala. Prepara el duelo (`DuelPreparation`) con la ventaja guardada y el suceso `DuelStarting`, y al acabar llama a `ReportDuel` antes de avisar a quien lo lanzó |
| Mesa de Truc (`PartidaCartasSetup`, `PartidaCartasLauncher`, `PartidaCartasManager`) | ➕ `PuntosInicialesJugador` y `PuntosInicialesRival`: la partida puede empezar con tantos a favor de cada lado. Se quedan como mucho a uno de 15, para que siempre se juegue. Es el único cambio en el código del duelo |
| Sucesos para los objetos (`RunEvent`, `IItemTriggeredEffect`, `RunInventory.Raise`) | ➕ Los efectos de lo que se lleva (activo, acompañante y pasivos) pueden escuchar `DuelStarting`, `DuelWon`, `DuelLost`, `DuelSkipped` y `FloorLeft`. Resuelve el aviso de la guía: los pasivos ya pueden durar toda la expedición. Un efecto que falla no para a los demás |
| Condiciones de uso (`IItemUseCondition`) | ➕ Un activo cargado puede negarse a usarse (`RunInventory.UseResult.Unavailable`): no gasta la carga y el recuadro tiembla |
| Encuentros (`IDuelEncounter`, `DuelEncounters`, `IItemContext.CurrentEncounter`) | ➕ Los objetos saben qué duelo pendiente tienen al lado sin buscar en la escena: el del pasillo en el que está el jugador (`CorridorDuel`) o el del jefe (`FloorExit`). Pueden pasarlo sin jugar (`Skip`, solo rivales normales y fuera del tutorial: pasillo despejado, sin recompensa ni carga, `DuelEvents.Skipped`) o guardarle una ventaja (`AddStartScore`) |
| `RunState` | ➕ `duelBoons`: ventajas guardadas por duelo, con la partida, que se gastan al jugarlo o pasarlo y se borran al cambiar de piso. `SaveSystem` rellena los campos nuevos en partidas antiguas (sin cambiar `FormatVersion`) |
| `IItemContext` | 🔄 Se quitan los cinco métodos de un solo objeto. ➕ `Chickpeas`, `FloorIndex`, `IsTutorial` y `CurrentEncounter`. Los cinco efectos nuevos siguen sin funcionalidad: avisan ellos mismos en la consola |
| Teclas de prueba V y B (`ExplorationHud`) | 🔄 Simulan la victoria completa con `ReportDuel` (garbanzos, carga y sucesos) |
| `Objetos_Guia.md` | 🔄 Sucesos, condiciones, contexto, `RunDuel` y piezas de código nuevas |

**Validación:** el código compila sin errores (Core, Data, Game, Editor y tests de EditMode, fuera del Editor con el Roslyn de Unity 6000.3.24f1). Tests de EditMode ejecutados fuera de Unity con un ejecutor propio: 87 bien, incluidos los 5 nuevos de `ChickpeaRulesTests`. Fallan los mismos 6 de `SpecialCardsTests` de antes y 4 que el ejecutor no sabe correr (3 de `FallbackMapTests` con `[Values]` y `SaveRoundTripTests`, que necesita el motor). **No se ha abierto Unity ni probado en Play**: falta ver que la partida empieza con la ventaja en el marcador, que la bolsa sube al ganar y que el tutorial sigue igual.

**Pendiente (otras bases):**
- **Acompañantes en el duelo** (Pau y Trufa): botón para intervenir en la mesa de Truc con sus usos por duelo, lectura de la mano del rival y guardar una carta para la mano siguiente. Es código del duelo (`PartidaCartasManager`).
- **Mazo de la expedición** (Rotulador): hoy el mazo es la colección permanente (`PlayerCardCollection`). Para cambiar el palo de una carta solo durante la expedición hace falta un mazo de la run con mejoras por carta (GDD 9.2, «mejora temporal»), que la mesa de Truc lea al convertir las cartas.
- Enseñar la bolsa en el HUD de exploración (GDD 10.2); hoy solo se ve en la tienda.

---

---

## Steven Silva · sábado 12 de diciembre de 2026

**Cinco objetos nuevos y el tipo Acompañante, con efectos aún sin funcionalidad (GDD 9.2, 9.4 y 9.6)**

| Pieza | Cambio |
|---|---|
| 9.4 · `ItemKind.Companion` | ➕ Cuarto tipo de objeto, el **acompañante**: interviene dentro del duelo unas veces por duelo (`usesPerDuel`, 1–5) o una sola vez (`singleUse`: se marcha tras intervenir). Solo cabe uno. `ItemDefinition` añade `IsCompanion` y `UsesPerDuel`; el inspector (`ItemDefinitionEditor`) solo enseña los campos del acompañante cuando toca |
| `RunState`, `RunInventory` | ➕ `companionItemId`: la ranura del acompañante se guarda con la partida (sin cambiar `FormatVersion`: las partidas viejas la leen vacía). Cambiar de acompañante pide confirmación con el mismo diálogo que el activo (`WouldReplace`) y el anterior se pierde en la expedición. Mientras se lleva, no sale en las pools |
| `IItemContext` + efectos | ➕ Cinco tipos de efecto, **todavía sin funcionalidad** (solo escriben un aviso `[Objetos]` en la consola, como *Revelar salas secretas*): *Asustar al rival del pasillo* (`guardianHeadStart`), *Seña de las cartas grandes del rival*, *Enterrar una carta para la mano siguiente*, *Interés de la hucha al cambiar de piso* (`perChickpeas`, `maxPerFloor`) y *Cambiar el palo de una carta del mazo* |
| `Content/Items` | ➕ **Ristra de petardos** (activo, 3 partes, rara, 20), **Pau, el de las señas** (acompañante, 3 usos por duelo, rara, 25), **Trufa, la perra** (acompañante, 1 uso por duelo, rara, 25), **Hucha de cerdito** (pasivo, común, 15) y **Rotulador permanente** (instantáneo, común, 12). Sin icono: el HUD enseña las iniciales |
| `Content/LootTables` | 🔄 Tienda: + petardos, hucha y rotulador. Recompensas: + petardos y rotulador. Eventos: + Pau y Trufa (el GDD 9.2 dice que los acompañantes salen en eventos). Sala secreta (antes vacía): hucha y rotulador |
| `Objetos_Guia.md` | 🔄 Tipo acompañante, sus campos, los efectos nuevos y el contenido de las pools |

**Validación:** el código compila sin errores (Core, Data, Game, Editor y tests de EditMode, compilados fuera del Editor con el Roslyn de Unity 6000.3.24f1, porque el Editor estaba cerrado y no hay SDK de .NET). **No se ha abierto Unity**: falta que importe los assets y los `.cs.meta` nuevos, actualice el catálogo de objetos y pasar *Balatruc › Validar contenido*. No se ha probado en Play.

**Pendiente:** hacer la funcionalidad de cada efecto, uno a uno. Los acompañantes, además, necesitan el botón de intervenir en la mesa de Truc (`PartidaCartasManager`) y su recuadro en el HUD (hoy `ItemsHudView` no los enseña).

---

---

## Steven Silva · lunes 7 de diciembre de 2026

**Tienda provisional: el cubo de la sala abre la interfaz de compra (GDD 7.1, 9.1, 9.5)**

| Pieza | Cambio |
|---|---|
| `ShopStall` (`Content_Shop`) | ➕ El cubo de la sala de la tienda es interactuable: «[E] Ver la tienda». Oferta de 3 huecos sacada de `Pool_Tienda` con el rng de botín de la run (misma run, misma oferta). Compra con la bolsa sin deuda (GDD 9.5) y entrega con `ItemPickup.Offer` (pregunta si cambia el activo). *Renovar* cuesta 5 garbanzos y vuelve a sortear. ⏳ La oferta aún no se guarda en la partida |
| `ShopView` | ➕ Interfaz de la tienda creada por código con el Design System: título, bolsa, piso, *Renovar* (verde) y *Salir* (rojo) a la izquierda; objetos con precio, rareza y descripción a la derecha (GDD 9.1: «mostrar inventario, precio y resultado de cada compra»); sin bolsa, el botón dice cuánto falta. ⏳ Huecos de **cartas** y **mejoras** (GDD 9.2) vacíos, «Próximamente». Esc o *Salir* la cierran. En builds de desarrollo, botón *+25 garbanzos* |
| `PauseMenu`, `ExplorationHud` | 🔄 Con la tienda abierta no se abre la pausa ni funcionan M, Tab, Q ni las teclas de prueba; el HUD de exploración se oculta y vuelve al cerrarla |
| `MapGreyboxBuilder` | ➕ `Content_Shop` se crea con `ShopStall` y la pool de la tienda. ➕ *Balatruc > Mapa > Hacer interactuable la tienda (greybox)* lo añade al prefab que ya existe |
| Tabla UI | ➕ `map.shop.prompt` y `shop.*` (22 textos, ids 10189–10210) en castellano, inglés y valenciano |

**Validación:** compila sin errores. En Play, Sandbox_Map con la semilla 1234: tras ganar el duelo del pasillo de la tienda, en la sala se abre la tienda con *Lentes de la verdad* a 20 garbanzos (los otros dos huecos vacíos porque `Pool_Tienda` solo tiene ese objeto). Sin bolsa, «Te faltan 20»; con +25, se compra: la bolsa baja a 5, las lentes pasan a ser el activo y el hueco queda «Vendido». *Salir* cierra, devuelve el control y vuelve el HUD. Consola sin excepciones. **No se ha probado** la compra con otro activo puesto (diálogo de cambio), *Renovar* con objetos de sobra, el mando ni el tutorial.

---

---

## Steven Silva · lunes 7 de diciembre de 2026

**Sala del tesoro en todos los pisos, siempre tras un duelo, y un duelo más por piso (GDD 7.1)**

| Pieza | Cambio |
|---|---|
| 7.1 · Tesoro (`MapGenerationSettings`, `MapGenerationConfig`) | 🔄 El tesoro pasa de estar en el 70 % de los pisos a estar **en todos** (mínimo 1, máximo 1), como la tienda. Con 6 salas, el piso 1 siempre lleva lo mismo: entrada, salida, tienda, tesoro, un evento y la secreta (ninguna vacía). En el piso 2, 1 sala vacía en el 20 % de los pisos (antes el 43 %). ✅ En el piso 1 el único callejón visible sigue siendo para la tienda, así que el tesoro va en la ruta; en el piso 2, los dos al fondo de un callejón |
| 7.1 · Duelos (`CorridorPlanner`, `treasureDuel`) | ➕ **El tesoro siempre se gana**: duelo en el pasillo que entra en la sala del tesoro (`TreasureCorridor`; `MapValidator` lo exige). 🔄 **Un duelo más por piso**: 3 en el piso 1 y 4 en el 2 (`duelsByFloor`). En el piso 2 tienen duelo todos los pasillos visibles menos el del jefe, así que la tienda también va siempre tras un duelo (en el piso 1, en la mitad). 🔄 Para llegar a la salida hay que ganar al menos 2 duelos (antes, 1 en un tercio de los pisos); en la mitad de los pisos 1, 3 |

**Validación:** consola, 20 000 expediciones de 2 pisos: tesoro en el 100 % de los pisos y siempre tras un pasillo con duelo, 3 y 4 duelos, al menos 2 en el mejor camino, 0 pisos inválidos, 0 mapas seguros, deterministas. Mapa seguro válido con cada combinación de reglas. Tests de EditMode: 100 bien (nuevo `Treasure_AlwaysBehindADuel`); los mismos 6 de `SpecialCardsTests` que ya fallaban. Los pisos de la semilla 1234 cambian (el sorteo de tipos ya no tira la presencia del tesoro). **No se ha probado** en Play.

---

---

## Steven Silva · sábado 5 de diciembre de 2026

**Solo pasillos de duelo: sin salas de combate, guardián en el pasillo de la salida y una sala secreta por piso (GDD 7.1)**

| Pieza | Cambio |
|---|---|
| 7.1 · Duelos (`CorridorPlanner`, `CorridorNode`) | 🔄 **Ya no hay salas de duelo**: todos los duelos van en los pasillos; la única sala con duelo es la del jefe. ➕ Número fijo por piso (`duelsByFloor`): 2 en el piso 1 y 3 en el 2 (antes, 2–4 salas de combate). ✅ Uno siempre obligatorio. Los demás, en pasillos al azar (pueden guardar la tienda o el tesoro). Nunca en el pasillo oculto de la secreta ni en el que entra en la salida o el jefe (salvo el guardián). Salen de un rng derivado del piso: misma semilla, mismos duelos, y no cambian las salas |
| 7.1 · Guardián | 🔄 El guardián del piso deja de ser una sala (antesala de la salida) y pasa a ser **el duelo del pasillo que entra en la salida** (`CorridorNode.guardian`), obligatorio porque la salida tiene una sola puerta. ✅ Sin guardián en el piso del jefe: allí el duelo obligatorio es un pasillo obligatorio al azar |
| 7.1 · Tipos de sala (`RoomType.Empty`) | ➕ **Sala vacía**: sin contenido, rellena los huecos (peso 10). 🔄 Más eventos para que haya pocas vacías: peso 40, hasta 3 contando la secreta (el 94 % de los pisos 1 y el 56 % de los 2 no tienen ninguna vacía). 🔄 Tesoro en el 70 % de los pisos (antes 99 %). ✅ Tienda siempre, al fondo de un callejón |
| 7.1 · Tamaño y forma (`MapGenerationSettings`, `MapGenerationConfig`) | 🔄 Punto medio con el GDD (5 salas): **6 salas en el piso 1 y 7 en el 2** (antes 6–8 y 8). ➕ **Una sala secreta en cada piso** (`requireSecret`; antes 5 % desde 8 salas): si no cabe, el piso se reintenta. 🔄 Sin regla de adyacencia (`linkMinNeighbors` 0) ni ciclos: el piso es un árbol con 1 o 2 callejones visibles. 🔄 Se quita `linkOnlyFromCombat` (ya no hay salas de combate) |
| `MapValidator` + mapa seguro | 🔄 Rechaza salas de combate y salas de guardián, exige la secreta y comprueba los duelos de los pasillos (`CorridorPlanner.Check`). 🔄 Mapa seguro nuevo de 7 salas (E–EV–vacía–S/J, tienda, tesoro y secreta) |
| `CorridorDuel`, `TutorialDirector`, `ActiveItemCharger`, `MapBuilder` | 🔄 El duelo es del pasillo: corta el paso en los dos sentidos hasta ganarlo y al ganarlo se despeja el pasillo (antes se resolvía la sala de combate de destino). `DuelEvents.Won` sigue llevando la sala a la que se iba. El tutorial resuelve esa sala para abrir su puerta, como antes. La carga de objetos activos cuenta el guardián (avisa con la salida). El pasillo del guardián se nombra y monta con `CorridorNode.guardian` |
| `RunManager`, `SaveSystem` | 🔄 Las runs y el tutorial son **siempre con pasillos** (el modo sala a sala queda sin uso, pendiente de borrar). 🔄 `FormatVersion` 2: se descartan las partidas guardadas con salas de duelo |
| Minimapa, brújula, `MapDebugTool` + tabla UI | ➕ Sala vacía: color gris en el minimapa, «·» en el sandbox y texto `map.room.empty` («Sala vacía» / «Empty room» / «Sala buida») |
| Tutorial (`TutorialLayout.Corridors`) | ✅ Sin cambios de recorrido: su duelo sigue en el pasillo Sueño → Primer duelo y la práctica en su sala. ⏳ Que la sala tras el duelo sea una tienda (la Corona hace de tesoro) |
| `Tools/MapConsole` | 🔄 Vuelve a probar el código de Core (fuera el prototipo). ➕ `--duelos`, `--peso-eventos`, `--peso-vacias`, `--sin-guardian`, `--sin-secreta`, `--salas`. 🐛 `build.sh` ejecutaba el binario anterior si fallaba la compilación |

**Validación:** consola, 20 000 expediciones de 2 pisos: 0 pisos inválidos, 0 mapas seguros, deterministas; secreta y guardián en el 100 % de los pisos que tocan; en el mejor camino hay que ganar 1 duelo en el 33 % de los pisos y 2 en el resto. Mapa seguro válido con cada combinación de reglas. Tests de EditMode: 99 bien; fallan 6 de `SpecialCardsTests` (cartas, no tocan el mapa; ya fallaban). En Play, Sandbox_Map con la semilla 1234: el piso 1 y el 2 salen igual que en la consola; el pasillo de la tienda tiene barrera y rival, al ganarlo (ganar sin jugar) se despeja y sigue despejado al volver; el guardián está en el pasillo de la salida y se despeja igual; el piso 2 tiene 3 duelos y el pasillo del jefe sin duelo. Tutorial: su pasillo de duelo funciona y al ganarlo se abre la puerta a la Corona. Consola sin excepciones. **No se ha probado** con el jugador andando (los pasos se dieron por código), ni el jefe, ni una partida guardada vieja.

---

---

## Steven Silva · sábado 5 de diciembre de 2026

**Opción de depuración para ganar los duelos y sonido de la puerta**

| Pieza | Cambio |
|---|---|
| `GameplaySettings` + `PartidaCartasLauncher` | ➕ **Ganar los duelos sin jugar** (depuración, para avanzar rápido): con `DebugAutoWinDuels`, `Launch` no carga `PartidaCartas` y devuelve victoria un fotograma después. Vale para todos los duelos (pasillo, tutorial y jefe), porque pasan por el launcher. ➕ Durante una partida, **F9** la gana (salida en 0,3 s). Las dos cosas solo existen en el editor y en builds de desarrollo (`DebugToolsAvailable` = `Debug.isDebugBuild`) |
| `OptionsPanel` + tabla UI | ➕ Fila *Jugabilidad > Ganar los duelos sin jugar (depuración)* (Sí/No), que se crea sola y no se ve en una build normal. Texto nuevo `options.debug.autowin` («Ganar los duelos sin jugar (depuración)» / «Win duels without playing (debug)» / «Guanyar els duels sense jugar (depuració)») |
| `AudioLibrary` + `NewRunCinematic` | ➕ Sonido de la puerta (`Audio/SFX/Casa/door_open.wav`) al abrirla en la cinemática de nueva partida, justo cuando empieza a girar la hoja. Clip en `AudioLibrary.doorOpen` con su volumen (`doorOpenVolume` 0,8), multiplicado por el general y el de efectos de Opciones. Sin posición en el espacio |

**Validación:** compila sin errores. En Play: la cinemática de MainMenu suena con la puerta en el momento de abrirse (AudioSource sonando en `onDoorOpening`). En el pasillo del duelo del tutorial, con la opción activa, E delante del rival da la sala por ganada sin cargar `PartidaCartas` y el jugador sigue con el control. Con la opción apagada, una partida lanzada y F9 vuelve a la mazmorra con victoria. La fila sale en Jugabilidad con su texto y «No». **No se ha probado** en una build de desarrollo ni con el jefe (`FloorExit`).

---

---

## Steven Silva · sábado 5 de diciembre de 2026

**Marco de nubes sin vacío al alejar, Tab abre y cierra el mazo y los duelos de pasillo empiezan con E**

| Pieza | Cambio |
|---|---|
| `DreamCloudField` (`CorridorFront`) + `DreamCloudSettings` | 🐛 Al alejar con la rueda, el marco de nubes se quedaba atrás y encogía (no va pegado a la cámara, `CorridorZoomFollow` con `follow` 0,5) y por debajo de sus nubes se veía el vacío. ➕ **Cuerpo del marco:** un degradado del color de sus nubes (`hazeMaterial`, el de los velos del mar) que empieza en el borde de abajo de la pantalla y baja 1,5 pantallas. Sin zoom no se ve; al alejar, lo que asoma bajo el marco es cuerpo de nube. Va delante de sus nubes para tapar el ribete claro de su borde de abajo, que sobre el cuerpo se veía como una raya. Ajustes nuevos: `corridorFrameFillColor` (alfa 0 = sin cuerpo), `corridorFrameFillTop` (0) y `corridorFrameFillFade` (0,08). ✅ Se mantienen el zoom y el marco sin pegar a la cámara |
| `DeckManagementController` | 🔄 Tab abría la gestión de mazo (`ExplorationHud`) pero solo se cerraba con «Salir». Ahora Tab también la cierra. Como «Salir», no hace nada con un intercambio de cartas a medias. No se vuelve a abrir en el mismo fotograma (`DeckManagementLauncher.ClosedThisFrame`) |
| `CorridorDuel` | 🔄 El duelo empezaba solo al entrar en el trigger del pasillo. Ahora es un `Interactable`: el trigger es el radio de interacción y el duelo empieza al pulsar E delante del rival, con el aviso «[E] Retar al rival». La barrera sigue cortando el paso hasta ganarlo. `TutorialDuel` y el jefe (`FloorExit`) ya funcionaban así |
| Tabla UI | ➕ `map.corridor.duel.prompt` («Retar al rival» / «Challenge the rival» / «Reptar el rival»). 🔄 `tutorial.hint.duel.corridor`: «Avanza hasta el rival» → «Acércate al rival y pulsa E para retarle» (y en inglés y valenciano) |

**Validación:** compila sin errores. En Play, en el pasillo del duelo del tutorial (`Tutorial_PruebaModelos`): renders sin zoom (igual que antes) y con el zoom al máximo (sin vacío ni raya bajo el marco). Con pulsaciones simuladas en el Input System: Tab abre el mazo, Tab lo cierra y no se reabre; junto al rival el duelo no empieza solo, sale el aviso «[E] Retar al rival» y con E se carga `PartidaCartas`. Consola sin errores. **No se ha probado** con mando ni el cuerpo del marco al cambiar la forma de la ventana.

---

---

## Steven Silva · sábado 5 de diciembre de 2026

**Sonido normalizado y niebla de las islas que deja ver al personaje**

| Pieza | Cambio |
|---|---|
| Música (`AudioLibrary`, `MusicPlayer`) | 🔄 Las pistas no sonaban igual de fuertes. Medidas en RMS: menú −17,7 dBFS, combate −20,4 y tutorial −21,0. El menú, lo primero que se oye, iba 3 dB por encima. ➕ Cada pista tiene ahora su volumen de normalización en `AudioLibrary` (menú 0,68, combate 0,93, tutorial y exploración 1), sin tocar los WAV. `MusicPlayer` lo aplica también durante el fundido. Si se cambia una pista, hay que volver a medirla |
| Volumen de la música por defecto (`GameplaySettings`) | 🔄 0,6 → 0,45. Solo afecta a quien no lo haya cambiado en Opciones (se guarda en PlayerPrefs) |
| Pasos (`Audio/SFX/Casa`, `Audio/SFX/Madera`) | 🔄 Entre un paso y otro había hasta 7 dB de diferencia (`step_casa_04` mucho más flojo que `step_casa_05`). Los 12 WAV, reescalados a −15 dBFS en su ventana de 50 ms más fuerte, sin saturar (el pico más alto queda en −1,2 dBFS). Los de casa quedan unos 3 dB más bajos que antes |
| Prefab `VFX_Niebla` | 🔄 Las capas a 0,5 y 0,9 m tapaban al niño (mide 1,25 m), que se veía gris y lavado, igual que el pedestal. Capas a 0,15 / 0,5 / 0,9 → **0,08 / 0,25 / 0,45 m**. `FogLayers` › *Densidad ×* 1,25 → 0,8 |
| `SG_Niebla` + `NieblaDepthFade.hlsl` | ➕ Máscara de centro (`NieblaCenterMask`): la niebla se aclara hacia el centro del plano y se queda espesa junto a los bordes. Propiedades nuevas `_CenterDensity` (1 = sin efecto, valor por defecto, así que pasillos y colegio no cambian) y `_CenterStart` |
| `M_Niebla_Sueno` | 🔄 La niebla cubría la isla por igual y parecía un estampado de camuflaje en el suelo. `_Contrast` (0,05, 0,55) → (0,15, 0,6): jirones con huecos. `_CenterDensity` 0,35 y `_CenterStart` 0,12: centro despejado. `_EdgeSoftness` 0,25 → 0,06: con 0,25 la niebla desaparecía en el cuarto exterior de la isla y quedaba una franja en el medio, al revés de lo buscado |

**Validación:** compila sin errores y el shader importa sin errores ni avisos. Renders de la primera sala del tutorial (`Tutorial_PruebaModelos`) en Play, antes y después, con la cámara del juego y con una vista de toda la isla: el niño recupera sus colores, el centro se ve despejado y la niebla enmarca los bordes. Volúmenes medidos antes y después con un script propio (RMS y ventana de 50 ms). **No se ha escuchado en el juego** el nuevo equilibrio entre música y pasos.

---

---

## Steven Silva · sábado 5 de diciembre de 2026

**Nubes del sueño: sin saltos en el fondo, el marco aguanta al redimensionar y se aleja con el zoom**

| Pieza | Cambio |
|---|---|
| `CorridorCamera` | 🐛 Las nubes del fondo (mar de nubes y `Clouds_Fondo`) parecían tener z-fighting. Unity ordenaba los transparentes por la distancia en línea recta a la cámara y, como la cámara recorre el pasillo de lado, dos nubes solapadas cambiaban de orden al pasar. En el pasillo la cámara ordena ahora por profundidad a lo largo de la vista (`transparencySortMode = Orthographic`), que no cambia al moverse de lado. Al acabar el pasillo vuelve a `Default` |
| `DreamCloudField` (`CorridorFront`) | 🐛 Las nubes de delante se colocaban una vez, con la forma de la pantalla de ese momento. La cámara se acerca o se aleja según esa forma para ver siempre 16 m de pasillo: al ensanchar la ventana avanzaba unos metros y atravesaba las capas de 7 y 14 m, que desaparecían. Ahora se recolocan solas cuando la forma de la pantalla cambia y lleva 0,15 s quieta |
| `CorridorZoomFollow` | 🔄 Con el zoom, las nubes y objetos de delante acompañaban del todo a la cámara y parecían pegados a ella. Ahora la acompañan a medias (`follow` = 0,5): al alejar del todo, el marco pasa de 7 a unos 12 m y encoge. Calculado con la cámara del tutorial: su borde queda justo por debajo del puente (a 0,33 del alto de pantalla, con el borde del puente a 0,36); con 0 llegaría a taparlo (0,38) |

**Validación:** compila sin errores. URP respeta `transparencySortMode`: comprobado con dos planos en una escena de previsualización, el orden se invierte como debe. Barrido del pasillo largo con solo las nubes del fondo: la cámara recorre 30 m en pasos de 10 cm y se mide cuánto cambia la imagen en cada paso. Por distancia hay 11 saltos (hasta 6,25 % de píxeles, frente al 1,9 % de un paso normal); por profundidad, ninguno (máximo 2,01 %). **No se ha probado en Play** el cambio de tamaño de la ventana ni el zoom.

---

---

## Steven Silva · viernes 4 de diciembre de 2026

**Correcciones: paso de más al parar, nubes delanteras que saltaban, cinemática antes del tutorial y sonido en la partida de cartas**

| Pieza | Cambio |
|---|---|
| `ChibiFootsteps` | 🐛 Sonaba un paso de más al soltar la tecla: contaba como «andando» con una velocidad suavizada que tardaba 0,2 s en caer, y el pie que baja al volver a Idle sonaba como pisada. Ahora el suavizado es de unos 25 ms y el umbral, 1 m/s (en el prefab había quedado guardado 0,4). Simulado: el paso tardío pasa de 133 de 300 paradas a ninguna. Un salto a más de 20 m/s cuenta como teletransporte |
| `DreamCloudField` (capas de delante) | 🐛 Las nubes de una fila están en el mismo plano y se solapan (en el marco, 62 abajo a unos 0,8 m de distancia y de 2 a 3 m de ancho). Unity ordena los transparentes por distancia y cuál iba delante cambiaba de golpe al pasar la cámara: parecía un choque en z. Ahora cada nube tiene un `sortingOrder` fijo y las capas cercanas van encima de las lejanas. Son lo más cercano a la cámara (7 y 14 m; los objetos de Dani están a más de 30 m), así que van por encima del resto de transparentes |
| `MainMenuController` | 🔄 La cinemática de la puerta también se reproduce antes del tutorial. Antes solo en una expedición nueva y, mientras el tutorial no estaba completado, «Nueva partida» iba directo al sueño sin cinemática |
| `NewRunCinematic` | 🔄 El niño de la cinemática conserva `ChibiFootsteps` (antes se borraban todos sus scripts y andaba en silencio): pasos de casa al ir a la puerta y al salir |
| `Nino.prefab` | 🔄 Valores de `ChibiFootsteps` actualizados (había campos de la versión en bucle) |
| `PartidaCartasLauncher` | 🐛 En la partida de cartas no se oía nada, tampoco la música de combate: al abrirla se apagaban los `AudioListener` del mapa y la escena `PartidaCartas` no tiene ninguno. Ahora solo se apagan, ya cargada la escena, si trae uno propio. `MusicPlayer` ya elegía `combat` para `PartidaCartas` |

**Validación:** compila sin errores. El orden de las nubes se ha comprobado en el prefab largo: 69 órdenes distintos en el marco y 22 en la capa lila. **No se ha probado en Play** (el editor sin foco no avanza). Falta oír la parada, ver las nubes con la cámara en marcha, ver la cinemática antes del tutorial y oír la música de combate en la partida de cartas.

---

---

## Steven Silva · viernes 4 de diciembre de 2026

**Primer sonido del juego: música por escena, pasos del niño y volúmenes en Opciones**

> Hasta ahora el juego no tenía ningún sonido y la pestaña Sonido de Opciones estaba vacía. Se añaden tres pistas de música y pasos sueltos sincronizados con la animación del niño.

### Recursos

| Archivo | Uso |
|---|---|
| `Audio/Music/Cafe-bar-music-pack-by-Tomu/Menus.wav` (60 s) | Menú principal |
| `…/tutorial.wav` (55 s) | Tutorial y, por ahora, exploración del mapa (no hay pista propia) |
| `…/combat.wav` (60 s) | Combate |
| `Audio/SFX/Casa/step_casa_01…05.wav` (0,22–0,41 s) | Pasos en la habitación del menú |
| `Audio/SFX/Madera/step_madera_01…07.wav` (0,18–0,22 s) | Pasos en el mapa y en el sueño |

Los pasos son pisadas sueltas, recortadas de las grabaciones y normalizadas a −3 dB. Las carpetas `_descartes/` no se usan.

Importación: la música, en *Streaming* (Vorbis 70 %, carga en segundo plano), para no tener 60 s descomprimidos en memoria. Los pasos, en mono, PCM y precargados, para que suenen sin retraso en el instante de la pisada. Licencia de la música (`readme.txt` del pack): gratis para uso no comercial; el crédito a Tom1J es opcional.

### Código

| Pieza | Cambio |
|---|---|
| `AudioLibrary` (`Presentation/Audio/`, `Resources/AudioLibrary.asset`) | ➕ Qué música suena en el menú, el tutorial, la exploración y el combate, el fundido entre pistas (1,5 s) y las listas de pasos de casa y de madera |
| `MusicPlayer` | ➕ Se crea solo al arrancar y no se destruye al cambiar de escena. Elige la pista por las escenas cargadas (combate > tutorial > menú > exploración), con fundido cruzado en tiempo real. Al cerrar el combate vuelve la del mapa |
| `ChibiFootsteps` (en `Nino.prefab`) | ➕ Un paso cada vez que un pie toca el suelo en la animación: sigue los huesos de los pies del rig humanoide, así que va a tiempo al andar, al correr y en la cinemática del menú. Cada paso es uno al azar de la lista, sin repetir el anterior, con una pequeña variación de tono y volumen; al correr suena un poco más fuerte. Sin pasos al pararse, en el aire, en la gestión del mazo o con el juego en pausa. La animación de correr no cierra bien el bucle (un pie baja de golpe al reiniciarse) y se ignora ese salto para no dar un paso de más. Al echar a andar suena un paso en el acto (la primera pisada de la animación llega medio paso después, 0,3–0,7 s, y parecía ir con retraso) y la siguiente espera 0,25 s para no sonar doble. Sin rig humanoide, da los pasos por distancia. Suelo automático: casa en `MainMenu`, madera en el resto |
| `ProjectSettings/AudioManager` | 🔄 Búfer DSP de 1024 a 256 muestras («Best latency»): el retardo de salida baja de unos 85 ms a unos 21 ms |
| `GameplaySettings` | ➕ `MasterVolume` (100 %), `MusicVolume` (60 %) y `SfxVolume` (80 %), guardados en PlayerPrefs |
| `OptionsPanel` | 🔄 Pestaña Sonido: deslizadores de volumen general, música y efectos (0–100 %), al momento. Se quita el texto «Aún no hay opciones» |
| Tabla `UI` | ➕ `options.sound.master`, `options.sound.music` y `options.sound.sfx` en castellano, inglés y valenciano |

**Validación:** compila sin errores. En Play, con `Tutorial_PruebaModelos`: suena `tutorial` al 60 %. Pasos: con un niño de prueba andando y corriendo, suena un paso cada 0,41 s al andar y cada 0,29 s al correr, justo dos por ciclo de animación (0,83 s y 0,58 s), y ninguno al pararse; una simulación con las curvas de los pies da lo mismo a 165, 60 y 30 fps. Retardo de la tecla al primer paso, simulado con la aceleración del `ChibiController`, el damping del Animator y la mezcla del Blend Tree: de 0,48 s de media (hasta 0,70) a 0,04 s con el paso de arranque. La pestaña Sonido muestra las tres filas con sus textos y valores, y bajar la música al 30 % baja la pista al momento (captura). El volumen de prueba se dejó como estaba. **No se ha probado** el paso por menú, mapa y combate seguidos, ni el sonido en una build.

### Pendiente

- ⏳ Una pista propia para la exploración del mapa (ahora repite la del tutorial; se cambia en `AudioLibrary`).
- ⏳ Poner el crédito de la música (Tom1J) en Créditos y revisar la licencia si el juego llega a ser comercial.
- ⏳ `DeckManagementLauncher` pausa todos los `AudioSource` al abrir la gestión del mazo, también la música.

---

---

## Steven Silva · viernes 4 de diciembre de 2026

**Pasillos del sueño en 7 planos: nubes oscuras de marco delante, nubes claras y borrosas detrás, y cartas que cruzan la cámara**

> Boceto de partida, de fondo a cámara: fondo → objetos → nubes → objetos → puente (z 0) → nubes → objetos → nubes. Las nubes más cercanas a la cámara son oscuras y hacen de marco del encuadre; las blancas y borrosas van al fondo. Decisiones: claras atrás y oscuras delante; marco fuerte abajo y suave arriba; una carta cruza volando cada 15–30 s; las zonas de objetos de Daniel se reorganizan en los planos nuevos.

### 9.1 Elementos del escenario: planos de los pasillos del sueño (`*_PruebaModelos`)

| Plano | Qué hay |
|---|---|
| 1. Fondo | Mar de nubes (`CloudSea`), ahora más claro, y con su bruma lila |
| 2. Objetos lejanos | `SegundaCapa` (z 15,5 → 22) y `TerceraCapa` (z 23,5 → 30) |
| 3. Nubes del horizonte | `Clouds_Fondo` (z 11 → 15), ahora borrosas |
| 4. Objetos | `PrimeraCapa` (z 7,5) y `CapaAbajo` (sin cambios) |
| 5. Puente | z 0 |
| 6. Nubes lila | Semitransparentes, a 14 m de la cámara, solo abajo |
| 7. Objetos cercanos | Zonas nuevas `Objetos_Arriba` y `Objetos_Abajo` (8 y 4 objetos en el largo; 5 y 3 en el corto) |
| 8. Marco | Nubes morado oscuro desenfocadas, a 7 m de la cámara: muchas abajo y alguna arriba |

Lo de delante del puente (planos 6 a 8) va en un objeto nuevo `Delante` de cada prefab.

| Pieza | Cambio |
|---|---|
| `DreamCloudField` | ➕ Tipo `CorridorFront`: coloca los planos de `corridorFrontLayers` por su altura en pantalla, a partir del encuadre sin zoom de `CorridorCamera`. Las nubes de abajo se colocan por su borde de arriba y las de arriba por su borde de abajo, así nunca suben hasta el puente. A lo largo del pasillo están quietas: al andar pasan más deprisa que el puente porque están más cerca. 🔄 `CorridorBackground` puede ir desenfocado |
| `DreamCloudSettings` | ➕ `corridorFrontLayers` (**Lila** y **Marco**: distancia a la cámara, alturas en pantalla, densidad, ancho en anchos de pantalla, color, desenfoque y deriva) y `corridorBackgroundBlurred`. 🔄 Mar y bruma más claros (bruma 0,74/0,71/0,87) |
| `CorridorZoomFollow` | ➕ Nuevo. Mueve su objeto con la cámara cuando se aleja con el zoom, para que lo de delante guarde su sitio en pantalla |
| `CorridorCamera` | ➕ `TryGetDefaultView` (encuadre sin zoom) y `ZoomOffset`. 🔄 En perspectiva el zoom de la rueda solo aleja: al acercarse, el puente bajaba en pantalla y el marco lo tapaba. Las salas no cambian |
| `DreamFlyingCards` | ➕ Nuevo, en la raíz del pasillo. Cada 15–30 s una carta de la decoración cruza la pantalla en 1–2 s, girando, a 4–6 m de la cámara, por la franja de arriba o la de abajo; ocupa un 20–26 % del alto de la pantalla y no tapa el puente. Solo en juego, en perspectiva, fuera de la gestión del mazo y sin *Reducir movimiento* |
| `DreamDecorationGenerator` | ➕ `Cards`, de solo lectura, para que `DreamFlyingCards` use las mismas cartas |

### Nubes del marco hechas en Blender

Las nubes de **Marco** eran las texturas blancas de siempre teñidas de morado, y por dentro quedaban grises. Ahora tienen arte propio: 4 siluetas a contraluz, de cuerpo morado oscuro y filo lila arriba, con el desenfoque ya hecho.

| Pieza | Cambio |
|---|---|
| `Textures/CloudsFrame/T_Dream_CloudFrame_01–04.png` | ➕ 4 nubes anchas (1244–1392 × 512, unos 2,5:1). Hechas como las otras: mallas, *Mesh to Volume*, el mismo ruido y Cycles. Sol a contraluz, luz ambiente morada, desenfoque gaussiano de 9 px y recorte a lo ancho. Se importan sin escalar a potencia de dos (`npotScale = None`), para que no se deforme la proporción |
| `M_Dream_CloudFrame_01–04.mat` | ➕ Unlit transparente blanco, uno por textura |
| `DreamCloudSettings` | ➕ `frameMaterials`. ➕ `FrontLayer.frame`: el plano usa las nubes del marco. **Marco**: `frame` activado, color blanco, sin `blurred` (el color y el desenfoque vienen en la textura), ancho 0,45–0,7 pantallas y borde de arriba a 0,14–0,2 |
| `DreamCloudField` | 🔄 `Spawn` acepta una lista de materiales propia. `CorridorFront` le pasa `frameMaterials` en los planos con `frame` |
| `TutorialDreamBuilder` | 🔄 Crea también los materiales de `Textures/CloudsFrame` y los guarda en `frameMaterials`. Van en su propia carpeta para que no se mezclen con las nubes normales ni con sus copias borrosas |

### Rendimiento: sin sombras en la decoración flotante de los pasillos

Medido en el pasillo largo: 82 objetos de decoración, unos 25 600 triángulos (el niño solo tiene unos 33 000), 195 renderers y 221 materiales. Los triángulos no son el problema, así que no se pasan a sprites. Lo que costaba era que todos proyectaban sombra: cada uno se dibujaba otra vez en el mapa de sombras (distancia de sombras de 50 m), y esas sombras no caen sobre nada.

| Pieza | Cambio |
|---|---|
| `DreamDecorationGenerator` | ➕ `castShadows` (activado por defecto: las islas siguen igual). Desactivado, los objetos que coloca no proyectan sombra |
| `Corridor_Dream_{Short,Long}_PruebaModelos` | 🔄 `castShadows` desactivado: 221 → 0 dibujos de la decoración en el mapa de sombras |

**Validación:** la misma vista renderizada con y sin sombras en la misma llamada, en dos puntos del pasillo. Cambia el 0,05–0,31 % de los píxeles: solo la sombra del mantel sobre las patas de la mesa y un poco en un pedestal. El puente y las nubes no cambian.

Archivos de Blender (fuera del repositorio): `Documents/Projects Blender/nubes_marco.blend` es una copia de `nubes_respaldo.blend` con la escena `Nubes_Marco`. Los renders están en `Nubes_Unity/Marco/`: `nube_marco_0X_nitida.png` sin desenfocar y `nube_marco_0X.png` la versión final.

**Validación:** compila sin errores. En el editor, con el puente de cartas, la decoración y la cámara real de la escena, capturas de los dos pasillos: en el centro y en los extremos, sin zoom y con el zoom alejado, más el perfil, y con dos cartas volando simuladas en su posición. El marco y las nubes lila no tapan el puente y cubren todo el ancho. Con las nubes del marco nuevas se repitió la captura del pasillo largo, sin zoom y con el zoom alejado. **No se ha probado en Play** (cartas volando de verdad, deriva, zoom con la rueda).

### Pendiente

- ⏳ Probar en Play las cartas que cruzan (frecuencia, giro, que se vean de cara) y el zoom.
- ⏳ Algunas cartas flotantes siguen viéndose grises por detrás.
- ⏳ Si se quiere más marco arriba, subir `topPerScreen` de **Marco** en `DreamCloudSettings.asset`.

---

---

## Steven Silva · viernes 4 de diciembre de 2026

**Pasillos del sueño en perspectiva y mar de nubes por capas (profundidad al estilo Hollow Knight)**

> Hollow Knight no simula el paralaje: coloca sus decorados planos a distintas profundidades y usa una cámara de perspectiva, así que lo lejano se mueve menos y se ve más pequeño. Nuestra cámara de pasillo era ortográfica: las capas de objetos flotantes (`PrimeraCapa` a z 7,5, `SegundaCapa` a 15,5, `TerceraCapa` a 23,5) se movían igual que el puente y se veían del mismo tamaño, como un único decorado plano.

### Cámara de los pasillos

| Pieza | Cambio |
|---|---|
| `CorridorCamera` | ➕ Modo perspectiva (`orthographic` desactivado) con `fieldOfView` (22° por defecto). La distancia se calcula para ver `visibleWidth` (16 m) en el plano del pasillo, así que encuadra lo mismo que antes. El zoom de la rueda acerca o aleja la cámara sin cambiar el ángulo. En ortográfica funciona como antes |
| `ParallaxLayer` | 🔄 Con cámara de perspectiva no hace nada (la capa se queda en su sitio): si no, el paralaje se sumaría dos veces |
| `Tutorial_PruebaModelos.unity` | 🔄 La cámara de los pasillos pasa a perspectiva (inclinación 15°, la que ya tenía; 22° de ángulo de visión). Las salas siguen en ortográfica con `RoomCamera` |

### 9.1 Elementos del escenario: mar de nubes por capas

Con la cámara en perspectiva mirando hacia abajo (de 4° a 26° bajo la horizontal), lo que hay delante y por debajo del puente queda fuera de cuadro, y la mitad de abajo de la pantalla enseña lo que hay detrás y por debajo de él. Las tres filas del mar estaban delante del puente: con la perspectiva se veía el fondo azul marino vacío.

| Pieza | Cambio |
|---|---|
| `DreamCloudSettings` | 🔄 `corridorSeaLayers`: lista de capas (nombre, distancia detrás del puente, altura, ancho de las nubes, densidad, color, desenfoque, deriva y velo de bruma). Por defecto: **Cerca** (z 5, claras, nítidas), **Media** (z 16), **Honda** (z 32, desenfocadas) y **Abismo** (z 55, casi del color de la bruma, con un velo opaco que hace de fondo). Cuanto más lejos, más arriba en pantalla, más pequeña y más tenue. Se quitan `corridorSeaPer10m`, `corridorSeaMid`, `corridorSeaDeep`, `corridorFrontHaze*`, `corridorSeaBlurredRows` y `corridorSeaDrift`, que ahora van por capa |
| `DreamCloudField.BuildSea` | 🔄 Coloca cada capa y su velo. Las capas lejanas son más anchas (unos 0,8 m más por metro de fondo), porque la vista se abre con la distancia. El velo de detrás de cada capa tapa las capas de detrás por debajo de su borde y deja ver sus cimas |
| `TutorialDreamBuilder` | 🔄 Ya no escribe los dos colores del mar que se han quitado |

**Validación:** compila sin errores. Probado en el editor con el pasillo largo, el puente de cartas (`MapBuilder.PlaceCorridorCards`), la decoración flotante (`DreamDecorationGenerator`) y la cámara real de la escena. Capturas a 16 m de ancho y con el zoom al máximo (Size 6,5), en el principio, el centro y los extremos del pasillo, más una vista de perfil con el campo de visión. Ya no se ve el fondo vacío y las capas cubren los lados con el zoom alejado. **No se ha probado en Play.**

### Pendiente

- ⏳ Ver en Play el paso de sala a pasillo y vuelta (la cámara cambia de ortográfica a perspectiva), el zoom con la rueda y la deriva de las nubes.
- ⏳ `TerceraCapa` (z 23,5): en perspectiva sus objetos se ven muy pequeños; conviene que sean más grandes o solo siluetas. Algunas cartas flotantes se ven grises (parece la cara de atrás sin textura).
- ⏳ El tutorial viejo (`Tutorial.unity`, cámara ortográfica) usa los mismos ajustes de nubes, y su mar ya no le encaja. No se usa desde el merge (Boot carga `Tutorial_PruebaModelos`).

---

---

## Steven Silva · viernes 4 de diciembre de 2026

**Tutorial nuevo (`Tutorial_PruebaModelos`): las nubes y la niebla del sueño, con los mismos valores**

> Los prefabs `Prefabs/Rooms/Dream/Prototype/*_PruebaModelos` se copiaron de los originales antes de añadir las nubes (2/12), así que no tenían nubes y su niebla no tenía los ajustes generales.

### 9.1 Elementos del escenario

| Prefab | Cambio |
|---|---|
| `Island_{Dream,FirstDuel,Crown,Practice}_PruebaModelos` | ➕ `Decor/Clouds` con `DreamCloudField` (nubes lejanas de la isla), copiado del original: mismos ajustes (`DreamCloudSettings.asset`), tamaño 22,5 × 15, inclinación 35 y la misma semilla |
| `Corridor_Dream_{Short,Long}_PruebaModelos` | ➕ `CloudSea` (mar de nubes bajo el puente, con la bruma `Haze` y paralaje 0), copiado tal cual del original |
| ″ | ➕ `Decor/Clouds_Fondo`: nubes del horizonte (`DreamCloudField` de tipo fondo, `ParallaxLayer` 0,5, z = 11). En el original iban en `Background/Layer_Mid`, que en estos prefabs está dentro de `Decor/DecoAnterior`, desactivado; por eso van en un objeto propio |
| Niebla (`VFX_Niebla_Pasillo`) | ✅ Ya tenía las mismas tres capas. Los ajustes generales (densidad 1, velocidad 1, color lavanda sin forzar) no estaban guardados, pero Unity los cargaba con esos mismos valores por defecto; ahora quedan escritos en el prefab |

Al guardar, Unity también escribe `drift` y `wrapWidth` (0) de `DreamFloat` en los objetos que no los tenían, con el valor que ya usaban.

**Validación:** las nubes se generan al abrir los prefabs en el editor y no se guardan en ellos (ninguna `~Cloud_` en los archivos). No se ha probado en Play.

---

---

## Steven Silva · viernes 4 de diciembre de 2026

**Merge: traer a `feature/steven` la integración de todas las ramas**

> `origin/main` no ha cambiado (sigue en el 8/10). La integración de todas las ramas está en `origin/feature/Ivan`, que incluye Daniel, Enrique, Enrique-cartas, partida y `feature/steven` hasta el 2/12. Se ha traído esa rama.

| Archivo en conflicto | Resolución |
|---|---|
| `Scenes/Boot.unity` | Versión de Ivan: el tutorial que arranca el juego es `Tutorial_PruebaModelos`, que también es el valor por defecto de `Bootstrapper.tutorialScene`. Esa escena ya usa `Nino.prefab`, así que tiene el modelo nuevo |
| `Scenes/Tutorial.unity` | Versión de Ivan. Las dos ramas habían cambiado el Chibi por el niño de la misma forma; solo cambiaban los identificadores internos |
| Este changelog | Se conservan las entradas de Steven del 12/11 al 4/12, que se habían borrado al resolver el merge en `feature/Ivan`. Se mantiene la fecha de la cabecera puesta por Ivan |

**Validación:** sin marcas de conflicto en el proyecto; nada apunta a los modelos del niño que se borraron (`nino_unity`, `nino_unity_mixamo_anims`). Unity estaba cerrado: falta abrirlo, dejar que reimporte y compilar.

---

---

## Steven Silva · viernes 4 de diciembre de 2026

**Menú principal: cama de Salir rehecha, Boot y modelo `chibi_unity_suave`**

> Todo en `feature/steven`. Cambios hechos en el editor y guardados tal cual.

| Elemento | Cambio |
|---|---|
| `Prefabs/Rooms/MainMenu_Room.prefab` | 🔄 El grupo `Bed` (la cama que sirve de botón **Salir**) se ha vuelto a crear, con identificadores internos nuevos, y sigue enlazado a Salir |
| `Scenes/MainMenu.unity` | 🔄 Guarda la sala con la cama nueva. ⏳ Quedan seis ajustes de la escena que apuntan al `Bed` anterior; no hacen nada, pero conviene quitarlos |
| `Scenes/Boot.unity` | 🔄 Unity guarda el campo `tutorialScene` del `Bootstrapper` con su valor por defecto (`Tutorial`). No cambia nada en el juego |
| `Art/Characters/Chibi/chibi_unity_suave.fbx` | ➕ Nueva versión del modelo del Chibi. Aún no la usa ningún prefab ni escena |

**Validación:** solo revisión del diff; no se ha probado en Play.

---

---

## Steven Silva · jueves 3 de diciembre de 2026

**Niño: un solo modelo, `nino_unity_mejorado_anims`**

> Todo en `feature/steven`. Modelo nuevo hecho en Blender (texturas pintadas en vez de colores planos) con las cinco animaciones dentro.

### Arte y prefabs

| Elemento | Cambio |
|---|---|
| `nino_unity_mejorado_anims.fbx` | ➕ Único modelo del niño. Import: rig **Humanoid** (venía como Generic), avatar propio y los clips con los ajustes que pide la cinemática (Sitting_Unity, Idle y Walk en bucle con Bake Into Pose de rotación, Y y XZ; OpenDoor_Unity sin bucle, con rotación e Y; Run como estaba) |
| `Prefabs/Characters/Nino.prefab` | 🔄 Su modelo pasa de `nino_unity.fbx` al FBX nuevo. Tienen el mismo esqueleto (56 huesos con los mismos nombres) y los mismos identificadores internos, así que se ha cambiado solo el FBX de origen: los ajustes del prefab (controller, sin root motion) y los de las escenas siguen valiendo. Afecta a todas las escenas con el niño: **Map, Tutorial, Sandbox_Map y la cinemática del menú principal** (que lo crea desde este prefab) |
| Materiales del niño | ➕ `Art/Characters/Nino/Materials/` con `M_Nino`, `M_Pelo` y `M_Mochila` (URP Lit, suavidad 0,15 como los de antes) y las texturas de `Texturas/`. El FBX trae los materiales sin textura; se enlazan desde su import (*remap*) |
| `Nino_MainMenu.controller` | 🔄 Usa los clips del FBX nuevo (Idle, Walk, Run, Sitting_Unity, OpenDoor_Unity) |
| Compresión de las animaciones | 🔄 En el import del FBX, de *Keyframe Reduction* con error 0,5 a **Optimal con error 0,1** (rotación, posición y escala): quita menos fotogramas clave y evita temblores en manos y pies |
| Duración de los clips | ✅ El FBX se ha vuelto a exportar a **30 fps**, como venían de Mixamo: los clips duran lo mismo que antes (Idle 2,40 s, Walk 0,67 s, Run 0,47 s, Sitting_Unity 2,70 s, OpenDoor_Unity 5,40 s). Una primera exportación a 24 fps los dejaba un 25 % más lentos y desajustaba la cinemática (la puerta se abre a un tiempo fijo) |
| Borrados | 🗑 `nino_unity.fbx`, `nino_unity_mixamo_anims.fbx`, `nino_unity_mejorado.fbx` (versión sin animaciones) y `Prefabs/Characters/nino_unity_mixamo_anims.prefab` (no lo usaba nada) |

### Arquitectura del código

| Pieza | Capa | Qué hace |
|---|---|---|
| `MainMenuRoomSetup` | Editor | 🔄 Las animaciones del niño las toma de `nino_unity_mejorado_anims.fbx` |

### Validación

- Recompilado en Unity sin errores ni avisos.
- Map, Tutorial y Sandbox_Map: el niño usa el avatar y los materiales nuevos, sin prefabs perdidos, scripts perdidos ni referencias rotas. MainMenu: `NewRunCinematic` apunta a `Nino.prefab` y a `Nino_MainMenu`, y el controller no tiene clips perdidos.
- En Play, desde Boot: en el menú el niño aparece sentado en la cama con el modelo, las texturas y la animación nuevos.
- Tras reexportar a 30 fps: el import conserva el rig Humanoid, los materiales y los ajustes de los clips; las cuatro escenas siguen sin nada perdido.

### Pendiente

- ⏳ No se ha visto la cinemática de nueva partida entera (levantarse, andar, abrir la puerta) para no empezar una partida nueva. El jugador de Map y del tutorial tampoco se ha probado andando con el modelo nuevo.
- ⏳ El jugador de las salas sigue usando `Chibi.controller`, con las animaciones del FBX del Chibi (Idle, Walk y Run).

---

---

## Steven Silva · jueves 3 de diciembre de 2026

**Tutorial: el jugador es el niño en vez del Chibi**

> Todo en `feature/steven`.

### Escena del tutorial

| Elemento | Cambio |
|---|---|
| Jugador | 🔄 En `Scenes/Tutorial.unity`, la instancia de `Chibi.prefab` pasa a ser `Nino.prefab` (el mismo jugador que en Map y Sandbox_Map), en la misma posición y orden. Lleva los mismos ajustes que en Map: andar 3, correr 6, radio del collider 0,2 y centro Y 0,76. Conserva `LastSafeGround` (que el Chibi tenía añadido) y `RoomNavigator.player` apunta al niño |
| Ajuste del collider del Chibi (entrada del 2/12) | 🔄 Desaparece con el Chibi: el niño usa sus propios valores, los de Map |

### Validación

- Probado en Play: el niño aparece en la primera sala, apoyado en el suelo (Y = 0, igual que el suelo), con su Animator (controller Chibi, avatar del niño) y acepta el movimiento tras la intro.
- Diff de la escena: solo cambian el prefab de origen y los ajustes de arriba.

### Pendiente

- ⏳ `Prefabs/Characters/Chibi.prefab` ya no lo usa ninguna escena. Se puede borrar o guardar como alternativa.
- ⏳ No se ha jugado el tutorial entero con el niño (duelo, pedestal del rey, puertas de luz).

---

---

## Steven Silva · miércoles 2 de diciembre de 2026

**Pasillos sin profundidad, y Créditos y Salir en el menú principal**

> Todo en `feature/steven`. El prefab y la escena los monta la herramienta nueva *Balatruc › Menú › Montar créditos (persiana) y salir (cama)*, que se puede repetir.

### 10.4 Modo de control y asignación de entradas

- 🐛 **Pasillos:** el personaje podía ir en profundidad (W/S en los pasillos este/oeste, o en diagonal), algo raro en una vista casi lateral. Ahora solo anda a lo largo del pasillo, sobre la línea de los puntos de aparición. En los pasillos este/oeste W/S no hacen nada; en los norte/sur siguen recorriendo el pasillo como antes. Si algo lo empuja de lado, vuelve a la línea, y al llegar a una sala se mueve libre otra vez. La velocidad a lo largo del pasillo no cambia (W+D va a la misma velocidad en X que antes).

### 10.1 Diagrama de navegación entre pantallas

| Objeto de la habitación | Acción |
|---|---|
| Persiana (`shutter_lowpoly`) | ➕ **Créditos**: panel con el equipo, el proyecto académico (EVI, Máster Universitario en Ingeniería Informática, ETSINF · UPV, curso 2026/2027) y los recursos de terceros (CraftCards de Ace Horizon Studios, animaciones de Mixamo, Unity). Datos sacados del GDD. Se cierra con «Cerrar» o Esc |
| Cama | ➕ **Salir**: pide confirmación («¿Quieres salir del juego?», Salir / Cancelar). Cancelar vuelve al menú; Salir cierra el juego (en el editor, para el modo Play) |
| Portátil, temporizador | ✅ Iniciar partida y Opciones, sin cambios |
| Armario («Crear mazo») | ⏳ Sigue sin acción |

### Arquitectura del código y assets

| Pieza | Capa | Qué hace |
|---|---|---|
| `ChibiController` | Game (`Map/`) | 🔄 `LockToLine(z, teclasVerticales)` / `UnlockLine()` sustituyen a `SetVerticalKeysAlongX`: con la línea fijada, la entrada se reduce a X y se corrige cualquier deriva en Z |
| `CorridorNavigator` | Game (`Map/`) | 🔄 Fija la línea al entrar en el pasillo (Z del punto de aparición) y la suelta al salir |
| `ObjectParts` | Game (`Presentation/Vfx/`) | ➕ Agrupa objetos que no se pueden emparentar. La cama son 7 piezas sueltas del FBX (`bed`, `mattress`, `blanket` y 4 cojines) y el prefab es una variante del modelo, así que Unity no deja moverlas bajo otro padre. El grupo `Bed` las enlaza **sin moverlas**: la cinemática (sus puntos cuelgan de `NewRunCinematic`, no de la cama) y la luz horneada no cambian |
| `ObjectOutline` | Game (`Presentation/Vfx/`) | 🔄 También dibuja las piezas de `ObjectParts` |
| `InteractableObject` / `RoomRaycaster` | Game (`MainMenu/`) | 🔄 Un interactuable con piezas las resalta todas y acepta el clic en cualquiera (`InteractableObject.Under`) |
| `CreditsPanel` | Game (`MainMenu/`) | ➕ Panel de créditos hecho por código con los colores del sistema de diseño, encima de todo (`UiLayers.Dialog`) |
| `MainMenuController` | Game (`MainMenu/`) | 🔄 `OpenCredits()` y `QuitGame()` (con `ConfirmDialog` y `Bootstrapper.Quit`); estados `Credits` y `Quitting` |
| `MainMenuCreditsExitSetup` | Editor | ➕ Monta la persiana y el grupo `Bed` en `MainMenu_Room.prefab` (MeshCollider en cada pieza, contorno copiado del portátil) y enlaza los On Click en `MainMenu.unity`. *Montar habitación nueva y cinemática en MainMenu* lo llama también, así que rehacer la habitación no lo pierde |
| Tabla `UI` (Localization) | — | ➕ 11 textos (ids 10172–10182) en es, en y ca-valencia: `menu.item.credits`, `menu.item.exit`, `menu.exit.prompt`, `menu.exit.confirm` y `credits.*` |

### Validación

- Recompilado en Unity sin errores ni avisos.
- **Pasillos**, probado en el editor moviendo el personaje con su `CharacterController`: fuera del pasillo, W sigue yendo en profundidad; en un pasillo este/oeste, W y S no lo mueven, D avanza 2,36 en X y W+D 1,78 en X sin nada en Z; en los norte/sur, W y S recorren el pasillo en el sentido del mapa; rozando un obstáculo no se sale de la línea; al soltar la línea vuelve a moverse libre.
- **Menú**, probado en Play: rayos desde la cámara sobre las 7 piezas de la cama dan siempre «Salir» y sobre la persiana «Créditos»; al pasar el ratón por la cama se aclaran y contornean las 7 piezas a la vez. El panel de créditos se abre y se cierra y vuelve al menú. Salir → Cancelar vuelve al menú; Salir → Salir para el modo Play.
- Diff de la escena: solo los dos On Click y los textos nuevos del controlador. El prefab conserva los tres interactuables y contornos de antes y suma la persiana y `Bed`.

### Pendiente

- ⏳ No se ha probado con un clic real del ratón ni con el teclado (Esc/Intro) en los diálogos nuevos; sí llamando a sus métodos en Play. Tampoco se ha visto la cinemática de nueva partida entera tras el cambio, aunque no toca nada de lo que usa.
- ⏳ Créditos: falta saber quién hizo los modelos de la habitación, las ilustraciones de las cartas y los fondos para nombrarlos. Los textos se editan en la tabla `UI` (`credits.*`).
- ⏳ El FBX de la habitación se va a rehacer en Blender. La herramienta busca las piezas por nombre (`MainMenuCreditsExitSetup.BedParts` y `ShutterName`): si cambian, hay que actualizarlos y volver a pasarla. Si la cama pasa a ser un solo objeto en el FBX, el grupo `Bed` con `ObjectParts` ya no hace falta.

---

---

## Steven Silva · miércoles 2 de diciembre de 2026

**Tutorial: el personaje ya no se ve flotando**

> Todo en `feature/steven`. Ajuste hecho a mano en el editor.

### Escena del tutorial

| Elemento | Cambio |
|---|---|
| Collider del Chibi (`CharacterController`) | 🔄 En `Scenes/Tutorial.unity`, la instancia del prefab `Chibi` cambia *Height* de 1,288 a **1,25** y *Center Y* de 0,664 a **0,72**. La base de la cápsula sube de 0,02 a 0,095 sobre los pies, así que el personaje se apoya unos 7,5 cm más abajo y los pies tocan el suelo. *Radius* (0,283) y *Skin Width* (0,08) no cambian |

### Pendiente

- ⏳ El cambio está solo en la escena del tutorial; el prefab `Prefabs/Characters/Chibi.prefab` sigue con los valores antiguos. Las escenas que ponga *Balatruc › Mapa › Preparar escena abierta* usan el prefab tal cual. Si el ajuste vale para todas, conviene pasarlo al prefab.

---

---

## Steven Silva · miércoles 2 de diciembre de 2026

**Opciones › Controles: todas las teclas del juego y para qué sirve cada una**

> Todo en `feature/steven`. Primer paso para poder reasignar las teclas: de momento solo se leen.

### 10.4 Modo de control y asignación de entradas

| Elemento | Cambio |
|---|---|
| Lista de controles | ➕ Debajo de «Zoom con la rueda», en tres columnas: para qué sirve, **teclado y ratón** y **mando** («—» si no tiene). Por secciones: **Exploración** (moverse, correr, interactuar, usar el objeto activo, mapa, mazo, pausa y zoom), **Diálogos y ventanas** (aceptar; cancelar y cerrar), **Menú principal** (elegir un objeto, girar la cámara y zoom) y **Pruebas**, con las teclas de depuración del HUD, el tutorial y el sandbox del mapa. La sección de pruebas solo se ve en el editor y en *development build* |
| Nombres de las teclas | ➕ En el idioma elegido: «WASD / Flechas», «Mayús», «E / Intro», «Rueda del ratón». En el mando se usan los nombres de Xbox (Y, RT) y «Stick izquierdo». Los textos largos se encogen para caber |
| Mando | ⏳ Solo moverse, correr, interactuar y usar el objeto tienen botón. El mapa, la pausa y los diálogos aún no se pueden usar con mando |

### Arquitectura del código

| Pieza | Capa | Qué hace |
|---|---|---|
| `GameControls` | Game (`Run/`) | ➕ El catálogo de todas las teclas: sección, texto y de dónde sale la tecla. Las que tienen **acción** (`Player/Move`, `Sprint`, `Interact`, `UseItem`) se leen del asset de input con sus cambios (`effectivePath`): cuando se puedan reasignar, el texto se actualizará solo. Las **fijas** (M, Tab, Esc, E / Intro de los diálogos, el ratón del menú y las de pruebas) están escritas en el código; cada una lleva en un comentario el fichero que la lee. `Describe` da el texto de cada columna |
| `OptionsPanel` | Game (`MainMenu/`) | 🔄 La pestaña Controles monta la lista desde `GameControls` (filas buscadas por nombre, así que valen también para un prefab) y la refresca con el idioma. `Row` se apoya ahora en `GetRow` |
| Tabla `UI` (Localization) | — | ➕ 41 textos `controls.*` (ids 10131–10171) en es, en y ca-valencia: secciones, columnas, cada control y los nombres de las teclas |

### Validación

- Recompilado en Unity sin errores. Las 41 claves existen en los tres idiomas.
- Comprobado en el editor que cada fila da la tecla del asset: Moverse = WASD / Flechas · Stick izquierdo; Correr = Mayús · Pulsar el stick izquierdo; Interactuar = E · Y; Usar el objeto = Q · RT.
- Pestaña renderizada en el editor (arriba y abajo del scroll): columnas alineadas y textos dentro de sus huecos. **Sin probar en Play.**

### Pendiente (para poder reasignar las teclas)

- ⏳ Pasar las teclas fijas a acciones del asset (un mapa *UI* o *Player*): M, Tab, Esc, E / Intro de los diálogos y el ratón del menú. Así también tendrán botón en el mando.
- ⏳ Borrar del asset las acciones de la plantilla que no se usan (Attack, Look, Jump, Crouch, Previous y Next): Attack tiene Intro, la misma tecla que «Aceptar», y al reasignar parecería una tecla repetida.
- ⏳ La reasignación en sí: un botón por tecla con `PerformInteractiveRebinding`, guardar los cambios (`SaveBindingOverridesAsJson`) en PlayerPrefs y «Restablecer».

---

---

## Steven Silva · miércoles 2 de diciembre de 2026

**Objetos como en *The Binding of Isaac*: pasivos, activos con barra de carga e instantáneos**

> Todo en `feature/steven`. **Sustituye a los usos de los activables** de la entrada siguiente (más antigua): ahora los activos se recargan. Guía actualizada: `Docs/Objetos_Guia.md`.

### 9.2 Coleccionables

| Elemento | Cambio |
|---|---|
| Tipos de objeto | 🔄 Tres tipos (`Kind`). **Pasivo**: se queda toda la expedición y se ve bajo el activo. **Activo**: va al recuadro y solo cabe uno. **Instantáneo** (➕): se aplica al cogerlo y desaparece, no sale en el HUD y puede repetirse, como las monedas de Isaac. Los assets guardados conservan su valor: «al conseguirlo» pasa a pasivo y «activable» a activo |
| Barra de carga | ➕ Cada activo define en el inspector las partes de su barra (`Charges`, 1–12). **Llega con la barra llena**, se usa solo llena y al usarlo se vacía. Lo que sobra al llenarla se pierde |
| Recarga | ➕ **Ganando duelos**: un rival normal llena 1 parte y el guardián o el jefe 2. En el tutorial funciona igual. Los eventos y los cofres no cargan. **Con 1 parte**, cada objeto elige recargarse con victorias o **con el tiempo** (`Recharge Seconds`, 30 s por defecto). El tiempo solo cuenta mientras se explora: no cuenta en pausa, con un diálogo o las opciones abiertos, ni en un duelo. Ganar un duelo también llena una barra de tiempo |
| Un solo uso | ➕ Casilla «Se gasta al usarlo» (`Single Use`): sin barra; al usarlo, el objeto deja el recuadro y se pierde en la expedición |
| Usos | 🔄 Se quitan `Uses` y el «×N» del HUD: lo sustituye la barra |
| Usar sin carga | ➕ Q sin carga: el recuadro tiembla y no pasa nada más (quieto con «Reducir animaciones») |
| Lo que sale en las pools | 🔄 No sale nada que ya tengas (ni el activo ni un pasivo) ni lo perdido en la expedición. Lo que viste en la tienda y no compraste puede volver a salir. Los instantáneos salen siempre. Responde al pendiente de la entrada anterior |
| Efectos de los pasivos | ✅ Se aplican al conseguirlos. ⏳ Los permanentes (como «+1 de vida») llegarán con el sistema que los lea |
| Objetos de ahora | 🔄 **Lentes de la verdad**: activo, barra de 2 partes, se recarga con victorias (provisional). **Bolsa de garbanzos**: instantáneo (+10) |

### 10.2 Interfaz en pantalla (HUD/OSD) — Exploración

| Elemento | Cambio |
|---|---|
| Barra de carga | ➕ Vertical, a la izquierda del recuadro del activo, con un hueco por parte, y se llena de abajo arriba. La de tiempo se llena poco a poco. Llena, la barra y el marco se vuelven de color oro (#F9AC13) y laten; con «Reducir animaciones», quietos. Los activos de un solo uso no tienen barra |
| Pasivos | 🔄 Se ven bajo el activo solo si está activado «Mostrar objetos pasivos», y con su opacidad |
| Tecla de usar | 🔄 La acción `Player/UseItem` del Input System: **Q** y el **gatillo derecho** del mando (antes, solo Q). La pista del recuadro muestra la tecla asignada |

### 10.2 Interfaz en pantalla (HUD/OSD) — Opciones › Accesibilidad

| Elemento | Cambio |
|---|---|
| Objetos | ➕ Nueva cabecera «Objetos» con «Mostrar objetos pasivos» (desactivado por defecto) y «Opacidad de los pasivos» (30–100 %, 70 % por defecto). La opacidad solo se puede cambiar si se muestran los pasivos. Se aplican al momento |

### Arquitectura del código

| Pieza | Capa | Qué hace |
|---|---|---|
| `ActiveCharge`, `RechargeMode` | Core (`Core/Items/`) | ➕ Las cuentas de la barra, sin Unity: llena, sumar victorias (perdiendo lo que sobra), recargar por tiempo y cuánto se ve lleno. Tests en `ActiveChargeTests` |
| `ItemKind` | Data | ➕ `Passive`, `Active` e `Instant`, con los mismos números que el antiguo `ItemActivation` (borrado) |
| `ItemDefinition` | Data | 🔄 `kind` (antes `activation`, con `FormerlySerializedAs`), `singleUse`, `charges`, `recharge` y `rechargeSeconds`. Se quita `uses` |
| `ItemDefinitionEditor` | Editor | 🔄 Solo enseña los campos del tipo elegido, con una nota explicativa |
| `RunState` | Game (`Run/`) | 🔄 `activeItemCharge` (partes y segundos) sustituye a `activeItemUsesLeft`. `itemIds` solo guarda los pasivos. Las partidas guardadas antes cargan con la barra vacía |
| `RunInventory` | Game (`Run/`) | 🔄 `Passives` (antes `Items`), `Owns`, el nuevo `CanAppear`, `UseActive` devuelve `NoItem` / `NotCharged` / `Used`, `AddVictoryCharge`, `Tick`, `ActiveParts`, `ActiveFill` y `ActiveReady`. Los instantáneos no se guardan |
| `ActiveItemCharger` | Game (`Map/`) | ➕ Recarga con `DuelEvents.Won` (guardián o jefe = 2) y con el tiempo de exploración. Lo monta `ExplorationHud` |
| `ItemPickup.Offer` | Game (`Map/`) | 🐛 Corregido: si no se le pasaba `onDone`, no daba nada (`onDone?.Invoke(Give(...))` no llega a llamar a `Give` cuando `onDone` es null). Por eso la tecla I no daba objetos |
| `ExplorationHud` | Game (`Map/`) | 🔄 Usa la acción `Player/UseItem` (si falta, la Q). No deja usar el activo con el personaje bloqueado. Teclas de prueba sin Mayús, porque Mayús es correr (`Player/Sprint`) y, corriendo, I quitaba los objetos en vez de darlos. **I** da objetos, primero los que se ven en el HUD; **O** los quita (antes Mayús+I); **V** simula una victoria y **B** una contra el guardián o el jefe |
| `ItemsHudView` | Game (`Map/`) | 🔄 Barra de carga, brillo cuando está llena, temblor al usarlo sin carga, y pasivos con `CanvasGroup` según los ajustes |
| `GameplaySettings` | Game (`Run/`) | ➕ `ShowPassiveItems` y `PassiveItemsOpacity` (PlayerPrefs) |
| `OptionsPanel` | Game (`MainMenu/`) | ➕ Cabecera y dos filas en Accesibilidad, creadas por código como las demás |
| `InputSystem_Actions.inputactions` | Settings | ➕ Acción `UseItem` en el mapa *Player*: `<Keyboard>/q` (Keyboard&Mouse) y `<Gamepad>/rightTrigger` (Gamepad) |
| Tabla `UI` (Localization) | — | ➕ `options.items.label`, `options.items.passives` y `options.items.opacity` en es, en y ca-valencia |
| `Docs/Objetos_Guia.md` | — | 🔄 Reescrita: tipos, barra de carga, pools, opciones, teclas de prueba y dónde está cada cosa |

### Validación

- Recompilado en Unity sin errores. Los 12 tests de `ActiveChargeTests` y `WeightedPickerTests` pasan (lanzados en el editor por reflexión).
- Los assets conservan sus valores al renombrar el campo: las Lentes siguen como activo y la Bolsa pasa a instantáneo.
- Probado en el editor con objetos creados en memoria:
  - Lentes llenas al cogerlas; tras usarlas, vacías y Q devuelve «sin carga».
  - Rival normal 1/2; guardián 2/2, y lo que sobra se pierde.
  - Barra de tiempo de 10 s: al 40 % a los 4 s y llena a los 10 s; ganar un duelo también la llena.
  - 4 partes: no carga por tiempo aunque se elija; jefe + normal = 3/4.
  - Un solo uso: se pierde al usarlo.
  - Pasivo guardado; Bolsa dos veces = 20 garbanzos.
  - Pools: lo que se tiene y lo perdido no salen; los instantáneos sí.
  - La carga se guarda en el JSON de la partida y vuelve al cargarla.
- HUD renderizado en el editor: recuadro vacío sin barra; Lentes llenas en oro; 4 partes con 3 llenas; barra de tiempo al 65 %; pasivos de derecha a izquierda.
- Teclas de prueba (en el editor): I da las Lentes y después la Bolsa (+10 garbanzos cada vez); O las quita; `Offer` sin `onDone` ya da el objeto.
- **Sin probar en Play:** el gatillo del mando, el temblor, el latido y las opciones nuevas en el panel.

### Pendiente

- ⏳ Los efectos permanentes de los pasivos.
- ⏳ La funcionalidad de las Lentes (revelar salas secretas) y ajustar sus partes.
- ⏳ La baraja de la run, para poder dar cartas.
- ⏳ Los nombres de objetos y cartas aún no pasan por Localization.

---

---

## Steven Silva · miércoles 2 de diciembre de 2026

**Cambiar el objeto activo (con confirmación) y cartas en las pools**

> Todo en `feature/steven`. Las Lentes de la verdad ya tienen icono (`lenses-of-truth`).

### 9.2 Coleccionables

| Elemento | Cambio |
|---|---|
| Cambiar el objeto activo | ➕ Si ya llevas un activable y consigues otro, sale un diálogo: «¿Cambiar {anterior} por {nuevo}? Perderás {anterior} durante el resto de la expedición.» (*Cambiar* / *Cancelar*). Al cambiarlo, el anterior **se pierde en la run y ya no vuelve a salir en ninguna pool**. Si cancelas, te quedas el que tenías y no coges el nuevo |
| Lo que sale en las pools | 🔄 Tampoco sale el activo que ya llevas |
| Usos de los activables | ➕ Cada objeto activable define en el inspector cuántas veces se puede usar (`Uses`, 1 por defecto; 0 = sin límite; el campo solo sale si es activable). Cada Q gasta uno; con el último, el objeto deja el recuadro y **se pierde en la expedición** (no vuelve a salir en las pools). El HUD muestra los que quedan («×2») arriba a la izquierda del recuadro. Las Lentes de la verdad tienen 1 (provisional) |
| Cartas en las pools | ➕ Las pools admiten objetos y cartas. ⏳ Al conseguir una carta solo se avisa en la consola: aún no hay baraja de la run |

### Arquitectura del código

| Pieza | Capa | Qué hace |
|---|---|---|
| `LootDefinition` | Data | ➕ Base común de lo que sale en una pool: id, nombre, descripción, icono, rareza y precio. Los ids son únicos entre objetos y cartas |
| `ItemDefinition`, `CardDefinition` | Data | 🔄 Heredan de `LootDefinition` (los campos comunes se han movido ahí con el mismo nombre: los assets no cambian). `CardDefinition` sigue con sus campos propios por hacer |
| `LootTable` | Data | 🔄 Las entradas apuntan a `LootDefinition` (`loot`, antes `item`, con `FormerlySerializedAs`). `Roll` devuelve `LootDefinition` |
| `RunState.lostLootIds` | Game (`Run/`) | ➕ Ids de lo perdido en la run. Las partidas guardadas antes cargan con la lista vacía |
| `RunInventory` | Game (`Run/`) | 🔄 `CanAppear` (filtro para `LootTable.Roll`: ni lo perdido ni el activo que se lleva), `WouldReplace` (qué activo se perdería) y `Give(LootDefinition)`, que pierde el activo anterior. Mayús+I también olvida los perdidos |
| `ItemPickup.Offer` | Game (`Map/`) | ➕ Lo que deben usar la tienda, los cofres y los eventos para dar algo: pregunta con `ConfirmDialog` si hay que cambiar el activo y bloquea los controles mientras tanto |
| Tabla `UI` (Localization) | — | ➕ `hud.item.swap` y `hud.item.swap.yes` en es, en y ca-valencia |
| `ContentValidator` | Editor | 🔄 Ids únicos entre objetos y cartas; las pools avisan de entradas sin objeto ni carta |
| Tecla I (pruebas) | Game (`Map/`) | 🔄 Se salta lo que no puede salir y pasa por la confirmación |
| `ItemDefinition.Uses`, `RunState.activeItemUsesLeft`, `RunInventory.UseActive` / `ActiveUsesLeft` | Data / Game | ➕ Usos por objeto y los que quedan en la partida |
| `ItemDefinitionEditor` | Editor | ➕ Inspector de los objetos: esconde `Uses` si no es activable |
| `Docs/Objetos_Guia.md` | — | ➕ Guía: crear un objeto, ponerlo en una pool, comprobarlo y crear un tipo de efecto, con dónde está cada cosa |

### Validación

- Recompilado en Unity sin errores. *Validar contenido*: solo el aviso esperado de `Pool_SalaSecreta` vacía (las pools siguen leyendo sus objetos tras renombrar el campo).
- Los textos nuevos salen en los tres idiomas, y las Lentes conservan id, icono y efecto.
- Probado en el editor con un segundo activable creado en memoria: al cambiar, las Lentes pasan a perdidas y `Pool_Tienda` ya no ofrece nada; tras Mayús+I vuelve a ofrecerlas.
- Usos probados en el editor: con 2 usos, tras el segundo el recuadro queda libre y las Lentes pasan a perdidas; con 0 (sin límite) no se gastan.
- **Sin probar en Play:** el diálogo (solo hay un activable en el juego, así que hace falta crear otro para verlo).

### Pendiente

- ⏳ La baraja de la run, para poder dar cartas.
- ⏳ ¿Los objetos no activables que ya tienes pueden volver a salir? Ahora sí (la Bolsa de garbanzos tiene sentido repetida, otros quizá no).
- ⏳ Los nombres de objetos y cartas aún no pasan por Localization.

---

---

## Steven Silva · miércoles 2 de diciembre de 2026

**Objetos en el HUD: recuadro del objeto activo y lista de objetos conseguidos**

> Todo en `feature/steven`. Para probar los objetos de la entrada de abajo en una partida.

### 10.2 Interfaz en pantalla (HUD/OSD) — Exploración

| Elemento | Cambio |
|---|---|
| Objeto activo (arriba a la derecha) | ➕ Recuadro de 88 px con esquinas redondeadas (`radius.m` 12 px, borde crema `stroke.m` 3 px). **Vacío:** solo el marco, al 40 %, y el interior transparente. **Con objeto:** marco opaco, fondo tinta al 55 %, el icono del objeto (o sus iniciales mientras no tenga icono: *Lentes de la verdad* → «LV») y la tecla «Q» en la esquina. **Q** o un clic lo usan, y el recuadro da un pequeño salto |
| Objetos conseguidos (debajo, 16 px más abajo) | ➕ Sin marco ni fondo: los iconos (o iniciales) de los objetos no activables, en filas de 4 de derecha a izquierda |
| Escala de la interfaz | 🔄 El grupo nuevo crece desde su esquina, como los demás |
| Teclas de prueba | ➕ Solo en el editor y en *development build*: **I** da el siguiente objeto del catálogo y **Mayús+I** los quita todos |

### Arquitectura del código

| Pieza | Capa | Qué hace |
|---|---|---|
| `RunState` | Game (`Run/`) | ➕ `chickpeas` (bolsa de garbanzos), `activeItemId` y `itemIds`. Las partidas guardadas antes cargan con el inventario vacío (`SaveSystem` lo completa; no cambia `FormatVersion`) |
| `RunInventory` (`RunManager.Items`) | Game (`Run/`) | ➕ `Give(objeto)`: los activables ocupan el único hueco (el nuevo sustituye al anterior) y el resto se añaden a la lista y aplican sus efectos. `UseActive()` aplica los efectos del activo (no se gasta). Guarda la run tras conseguir un objeto. Es el `IItemContext`: suma a la bolsa y, para las Lentes, de momento solo deja un aviso en la consola |
| `ItemCatalog` | Data | ➕ Todos los objetos, en `Resources/ItemCatalog.asset`, para pasar del id guardado al `ItemDefinition` |
| `ItemCatalogUpdater` | Editor | ➕ Crea y mantiene el catálogo solo, al recompilar y al crear, mover o borrar assets. A mano: *Balatruc › Objetos › Actualizar catálogo* |
| `ItemsHudView` | Game (`Map/`) | ➕ La vista (la monta `ExplorationHud`). Se rehace solo cuando cambia el inventario |
| `RoundedSprite` | Game (`Presentation/Hud/`) | ➕ Sprites de rectángulo redondeado (relleno o solo contorno) generados en memoria para `Image` *Sliced*: no hace falta ningún asset |
| `ExplorationHud` | Game (`Map/`) | 🔄 Grupo de arriba a la derecha, tecla Q y teclas de prueba |

### Validación

- `Balatruc.Core`, `Balatruc.Data`, `Balatruc.Game` y `Balatruc.Editor` compilan sin errores con el Roslyn de Unity. Unity estaba en Play: falta que recompile al salir de Play y verlo.
- **Sin probar:** el aspecto del recuadro y la lista, Q, el salto al usarlo, las teclas I y Mayús+I, y que se cree `Resources/ItemCatalog.asset`.

### Pendiente

- ⏳ Iconos de los objetos.
- ✅ Qué pasa al coger otro activo y los usos: resuelto en la entrada de arriba. ⏳ ¿Recarga de usos (por sala, por piso)?
- ⏳ La bolsa de garbanzos aún no sale en el HUD.

---

---

## Steven Silva · miércoles 2 de diciembre de 2026

**Objetos y pools de objetos (tienda, sala secreta, eventos, recompensas)**

> Todo en `feature/steven`. Solo datos y editor: nada del juego usa todavía los objetos (no hay tienda, inventario ni bolsa de garbanzos en `RunState`).

### 9.2 Coleccionables

| Elemento | Cambio |
|---|---|
| Objetos | ➕ Cada objeto es un asset (`Content/Items/Item_*`) con nombre, descripción, icono, rareza (común, rara o especial, GDD 9.3), precio base, **cuándo se aplica** (al conseguirlo o *activable*: va al inventario y el jugador decide cuándo usarlo) y una lista de efectos |
| Pools | ➕ Cada sitio que da objetos tiene su pool (`Content/LootTables/Pool_*`): `Pool_Tienda`, `Pool_SalaSecreta` (vacía), `Pool_Eventos` y `Pool_Recompensas`. Una pool es una lista de objetos con peso (peso 2 = sale el doble que 1; 0 = no sale) y un multiplicador de precio. Un objeto puede estar en varias pools sin duplicarlo. Las ofertas no repiten objeto y salen de la semilla de la run, así que al recargar se ve lo mismo |
| **Lentes de la verdad** | ➕ `Item_LentesDeLaVerdad`, en `Pool_Tienda`. Activable, rara, 20 garbanzos (provisional). Efecto *Revelar salas secretas*: ⏳ **sin funcionalidad todavía** (la sala secreta y su puerta oculta ya existen en el mapa; falta decidir qué revelan las lentes) |
| Bolsa de garbanzos | ➕ `Item_BolsaDeGarbanzos`, ejemplo de objeto que se aplica al conseguirlo: +10 garbanzos (*Dar garbanzos*). En `Pool_Eventos` y `Pool_Recompensas` |

### Arquitectura del código

| Pieza | Capa | Qué hace |
|---|---|---|
| `Rarity`, `WeightedPicker` | Core (`Common/`) | ➕ Rareza compartida por cartas y objetos. Sorteo por pesos sin repetir, con `SeededRng` (sin Unity, con tests) |
| `ItemDefinition` | Data | 🔄 Era un *TODO*. Datos del objeto y `[SerializeReference] List<IItemEffect>`; `Apply(contexto)` aplica todos los efectos. Menú *Crear › Balatruc › Objetos › Objeto* |
| `LootTable` | Data | 🔄 Era un *TODO*. La pool: `Roll(rng, cuántos, filtro)` devuelve objetos distintos (el filtro sirve para quitar los que ya tiene el jugador) y `PriceOf(objeto)` aplica el multiplicador. Menú *Crear › Balatruc › Objetos › Pool de objetos* |
| `IItemEffect`, `ItemActivation` | Data (`Items/`) | ➕ Contrato de los efectos y cuándo se aplican. Un efecto nuevo es una clase `[Serializable]` que implementa `IItemEffect`; sale sola en el desplegable |
| `GrantChickpeasEffect`, `RevealSecretRoomsEffect` | Data (`Items/Effects/`) | ➕ Los dos efectos de ejemplo |
| `IItemContext` | Data (`Items/`) | ➕ Lo que un efecto puede tocar de la partida (sumar garbanzos, revelar salas secretas). ⏳ Lo implementará Game; así los efectos no dependen de escenas y se pueden probar con un contexto falso |
| `SubclassPickerAttribute`, `TypeLabelAttribute` | Data (`Attributes/`) | ➕ Marcan un campo `[SerializeReference]` para elegir su clase en el inspector y el nombre que sale en la lista |
| `SubclassPickerDrawer` | Editor | ➕ El desplegable de efectos del inspector, con los parámetros del efecto elegido debajo |
| `ContentValidator` (*Balatruc › Validar contenido*) | Editor | 🔄 Era un *TODO*. Avisa de objetos sin id, con id repetido, sin nombre, sin efectos o con un efecto vacío, y de pools vacías, con entradas sin objeto, objetos repetidos o peso 0. Las cartas siguen pendientes |
| `WeightedPickerTests` | Tests (EditMode) | ➕ Sin repetidos, pesos 0 o negativos nunca salen, determinista y respeta la proporción (9:1) |

### Validación

- `Balatruc.Core`, `Balatruc.Data`, `Balatruc.Editor` y `Balatruc.Tests.EditMode` compilan sin errores con el Roslyn de Unity (fuera del editor; Unity estaba cerrado).
- La lógica de `WeightedPickerTests`, ejecutada fuera de Unity con el runtime .NET de Unity, pasa (peso 9 contra 1: 1815 de 2000).
- Los assets de objetos y pools se han escrito a mano. **Sin probar en Unity:** que se importen bien, el desplegable de efectos en el inspector, *Validar contenido* (avisará de que `Pool_SalaSecreta` está vacía) y los tests en el Test Runner.

### Pendiente

- ⏳ Implementar `IItemContext` en Game cuando existan la bolsa de garbanzos y el inventario en `RunState` (guardar los `id` de los objetos, no referencias).
- ⏳ La tienda, los cofres y los eventos que usan las pools, con la semilla de botín de cada sala (`SeedService.Create(RngSystem.Loot, ...)`).
- ⏳ Salas secretas y la funcionalidad de las Lentes de la verdad: ¿todo el piso o solo lo cercano? ¿Cuántos usos?
- ⏳ Precios y rarezas son provisionales. Nombre y descripción aún no pasan por Localization.

---

---

## Steven Silva · lunes 30 de noviembre de 2026

**Niebla: el fundido con el suelo ya no depende de lo cenital que sea la cámara**

> Todo en `feature/steven`. Se ve al volver a Unity (shader, material y prefab; no hace falta regenerar el sueño). **Falta compilarlo en Unity y verlo en Play.**

### Qué estaba mal

`NieblaDepthFade` medía la distancia entre la niebla y lo que hay detrás **a lo largo de la mirada**. En una capa tumbada a *h* metros del suelo esa distancia es *h* / sen(inclinación): pensado para una cámara a ras de suelo. Con las cámaras desde arriba del juego, y `_DepthFade` = 1,5 m, las capas bajas casi desaparecían sobre el suelo y fuera de la isla (sin suelo debajo) la niebla se veía mucho más densa que encima:

| Capa de `VFX_Niebla` | Antes, cámara del sueño (35°) | Antes, cámara del mapa (20°) | Ahora (cualquier cámara) |
|---|---|---|---|
| `Fog_Low` (0,15 m) | 17 % | 29 % | 60 % |
| `Fog_Mid` (0,5 m) | 58 % | 97 % | 100 % |
| `Fog_High` (0,9 m) | 100 % | 100 % | 100 % |

### Cambios

| Pieza | Cambio |
|---|---|
| `Art/VFX/Niebla/Shaders/NieblaDepthFade.hlsl` | 🔄 La distancia se mide en perpendicular al plano (la normal sale de la matriz del objeto). Vale para ortográfica y perspectiva, capas tumbadas y de pie. El Shader Graph no cambia |
| `M_Niebla_Sueno`, `M_Niebla_Colegio` | 🔄 `_DepthFade` 1,5 → 0,25 m, por debajo de la capa más baja |
| `M_Niebla_Pasillo` | ✅ `_DepthFade` sin cambios (1,5 m): las capas van de pie y la cámara las ve casi de frente, así que medía casi lo mismo. 🔄 Más homogénea (se veía como una lámpara de lava): `_Contrast` (0,15, 0,55) → (−1,2, 1,8), `_NoiseScale` 0,3 → 0,15, `_Density` 0,7 → 0,6 y `_Speed` (0,5, 0,05) → (0,25, 0,03) |
| Prefab `VFX_Niebla` (`FogLayers` › *Densidad ×*) | 🔄 2 → 1,25, para que la niebla de las islas no gane densidad en conjunto (la capa baja ahora se ve) |
| `Niebla_Guia.md` | 🔄 Fila de `_DepthFade` |

### Validación

- **Sin probar:** compilar el shader en Unity y verlo en Play. Revisar que la isla y el vacío de alrededor tengan ahora una densidad parecida y el corte de la niebla al cruzar al jugador.

---

---

## Steven Silva · lunes 30 de noviembre de 2026

**Nubes del sueño (tutorial) con las texturas de Blender en lugar de las esferas provisionales**

> Todo en `feature/steven`. Para verlas hay que ejecutar *Balatruc > Tutorial > Crear o actualizar el sueño*. Primera versión vista en Play: gustaban, pero apenas se veían, y se han subido, agrandado y aclarado. **Falta ver esta segunda versión.**

### 9.1 Elementos del escenario — Tutorial «El sueño del Truc»

| Elemento | Cambio |
|---|---|
| Nubes alrededor de las islas | 🔄 Eran 8 esferas lavanda opacas por debajo del suelo, casi tapadas por la isla. Ahora son 70 nubes (se cambia en `DreamCloudSettings`) **lejanas y pequeñas** (2,5–6 m de ancho, la mitad volteadas), azuladas y algo transparentes (alfa 0,6–0,9), solo en el vacío que la isla deja en pantalla, entre 25 y 60 m por detrás y por debajo de ella, como un mar de nubes visto desde lo alto. Se colocan en coordenadas de la cámara de sala (35°) para que no caigan detrás de la isla. Son planos sin sombra que en juego miran siempre a la cámara y suben y bajan despacio (`DreamFloat`) |
| Mar de nubes bajo los pasillos | ➕ Con la cámara casi lateral se veía el vacío infinito bajo el puente. Ahora hay tres filas de nubes solapadas delante del puente y por debajo del suelo (`CloudSea`), cada una más baja y más oscura, y detrás una franja de bruma (`M_Dream_CloudSea`, degradado de transparente a azul lavanda) que tapa los huecos. Las nubes suben y bajan 10–20 cm |
| Disimular el mar de nubes (sin post-procesado) | ➕ **Bruma delantera**: degradado delante de las filas, transparente desde 1 m bajo el puente y opaco 4 m más abajo (opacidad 0,85): deja ver las cimas y hunde el resto. ➕ **Filas hondas desenfocadas**: las dos de abajo usan copias de las nubes a 128 px (`Textures/CloudsBlur`, `M_Dream_CloudBlur_01…06`), que estiradas se ven borrosas (la cámara ortográfica no desenfoca por distancia). ➕ **Deriva**: cada fila se desliza despacio (0,12 m/s la primera), en sentido contrario a la de encima, y da la vuelta al salir del mar. ➕ **Paralaje de primer plano**: al andar, el mar se desplaza un 12 % más que el puente (`ParallaxLayer` admite ahora factores negativos). Todo se ajusta en `DreamCloudSettings` › *Pasillos: disimular el mar de nubes* (menos el tamaño del desenfoque, 128 px, en la herramienta). Las nubes lejanas de las salas también pueden usar las desenfocadas (`Room Blurred`) |
| Nubes del fondo de los pasillos (capa `Layer_Mid`) | 🔄 8 por pasillo (antes 6 esferas), de 9–15 m de ancho, con el mismo paralaje. Centro entre −3,5 y 1 m de altura, en el horizonte detrás del suelo (con la cámara casi lateral, a 1–6 m se iban a lo alto de la pantalla) |
| Color de las nubes | ➕ Por turnos: lavanda clara, lavanda rosada y lavanda azulada (paleta del sueño, Design System §3.7), un 15–20 % por encima de 1 porque las texturas son grises y quedaban apagadas. Se cambia por nube en el inspector (`DreamCloud` › *Tint*, selector HDR; el alfa la hace más transparente) |

### Arquitectura del código y assets

| Pieza | Capa | Qué hace |
|---|---|---|
| `Art/Environment/Dream/Textures/Clouds/T_Dream_Cloud_01…06.png` | — | ➕ Las seis nubes renderizadas en Blender (PNG con transparencia, 1024 px de ancho). El constructor las importa con *Alpha Is Transparency*, mipmaps y *Clamp* |
| `M_Dream_Cloud_01…06.mat` | — | ➕ Un material URP Unlit transparente y blanco por textura (los crea el constructor). Un PNG nuevo en la carpeta da otra nube más |
| `DreamCloudSettings` (asset `Art/Environment/Dream/DreamCloudSettings.asset`) | Game (`Tutorial/`) | ➕ Ajustes compartidos de las nubes, en el inspector y también en Play (se recolocan al momento y el cambio se queda): **cuántas por isla** (`Room Count`, 70 por defecto), **cuántas por cada 10 m de pasillo** en el mar de nubes (`Corridor Sea Per 10m`, por fila) y en el fondo (`Corridor Background Per 10m`), tamaños, profundidad, colores y semilla. La herramienta del sueño solo rellena los materiales: no pisa lo ajustado |
| `DreamCloudField` | Game (`Tutorial/`) | ➕ En cada isla (`Decor/Clouds`), en el mar de cada pasillo (`CloudSea`) y en su capa de fondo (`Layer_Mid`): crea las nubes al activarse según `DreamCloudSettings`. No se guardan en los prefabs (en el editor son `DontSave`) |
| `DreamCloud` | Game (`Tutorial/`) | ➕ Tiñe la nube con un `MaterialPropertyBlock` (se ve también sin Play) y, en juego, copia el giro de la cámara principal para quedar de frente (las cámaras del mapa son ortográficas) |
| `TutorialDreamBuilder` | Editor | 🔄 Ya no crea las nubes: pone `DreamCloudField` en islas y pasillos, crea `DreamCloudSettings` si falta (con los colores de la paleta) y le pasa los materiales. `CloudMaterials()` prepara texturas y materiales; la bruma del mar de nubes sigue siendo un plano fijo. Ya no usa `M_Dream_Cloud` ni `M_Dream_CloudDark` |

### Validación

- `Balatruc.Game` y `Balatruc.Editor` compilan sin errores con el Roslyn de Unity (fuera del editor).
- Primera versión ejecutada en Unity y vista en Play en la isla del Sueño.
- **Sin probar:** la segunda versión (más nubes, más altas y más claras), los pasillos y si alguna nube de los lados tapa el suelo cuando la cámara sigue al jugador hasta el borde.

### Pendiente

- ⏳ Ver cómo quedan y ajustar tamaños, número y colores.
- ⏳ `M_Dream_Cloud.mat` y `M_Dream_CloudDark.mat` quedan sin usar: borrarlos si las nubes nuevas se quedan.
- ⏳ Ideas de la nota de Blender sin hacer: deriva lenta de las nubes y bloom en el postprocesado.

---

---

## Steven Silva · lunes 30 de noviembre de 2026

**Contorno de color en los objetos con los que se interactúa en el menú, y opción para quitarlo en Accesibilidad**

> Todo en `feature/steven`. Compila en Unity sin errores y el shader y el prefab se importan bien. **Falta verlo en Play**: no se ha comprobado a ojo.

### 9.1 Elementos del escenario

| Elemento | Tratamiento en el menú |
|---|---|
| Portátil («Iniciar partida»), «Opciones» y «Crear mazo» | ➕ Contorno de color alrededor de la silueta (dorado `#FFD459`, 2,5 px a 1080p). Con el ratón encima pasa a blanco y 4 px, además del aclarado de siempre. Se ve aunque otro objeto tape parte del objeto |
| Contorno durante la intro, Opciones y la cinemática | ➕ Oculto: solo aparece mientras el menú se puede usar (`RoomRaycaster` activo) |

### 10.2 Interfaz en pantalla (HUD/OSD) — Opciones › Accesibilidad

- ➕ **Resaltar objetos interactuables** (Sí/No, activado por defecto), debajo de *Reducir animaciones*. Con «No» desaparece el contorno al momento, también el del ratón encima (el aclarado del objeto se mantiene). Se guarda en PlayerPrefs (`GameplaySettings.HighlightInteractables`). Textos en la tabla `UI`: clave `options.accessibility.highlight` en es, en y ca-ES-valencia.

### Arquitectura del código

| Pieza | Capa | Qué hace |
|---|---|---|
| `ObjectOutline` | Game (`Presentation/Vfx/`) | ➕ Componente reutilizable. En el inspector: color en reposo y al resaltar (selector de color), grosor de cada uno (0,5–10 px a 1080p, escala con la resolución), «Show When Idle» (si se apaga, solo se ve al resaltar) e «Include Children». En código: `Highlighted`, `Visible`, `Color`, `Width`… `[ExecuteAlways]`: se ve en la escena sin Play |
| `ObjectOutlinePass` | Game (`Presentation/Vfx/`) | ➕ Pase de Render Graph antes del postprocesado: pinta las siluetas en una máscara (color + grosor) y luego un pase a pantalla completa dibuja el borde. Lo añade `ObjectOutline` a cada cámara (Game y Scene, no las Overlay) solo si hay algún contorno visible: **no se ha tocado `UniversalRenderer.asset`** |
| `Art/Shaders/ObjectOutline.shader` | — | ➕ `Hidden/Balatruc/ObjectOutline`, pasadas `Mask` y `Composite` |
| `InteractableObject` | Game (`MainMenu/`) | 🔄 El hover pone `ObjectOutline.Highlighted`; `SetOutlineVisible(bool)` nuevo |
| `GameplaySettings` / `OptionsPanel` | Game (`Run/`, `MainMenu/`) | ➕ `HighlightInteractables` y su fila `highlightRow` en Accesibilidad (se crea sola en el prefab `UI_OptionsPanel`). `ObjectOutline` lo respeta si tiene marcado `Follow Accessibility Option` |
| `RoomRaycaster` | Game (`MainMenu/`) | 🔄 Oculta los contornos al desactivarse y los enseña al activarse (casilla `Outlines Only While Active`, activada) |
| `MainMenuRoomSetup` | Editor | 🔄 Al rehacer el prefab, añade `ObjectOutline` a cada objeto interactuable |
| Prefab `MainMenu_Room` | — | 🔄 `ObjectOutline` en los tres objetos con `InteractableObject` |
| `Balatruc.Game.asmdef` | — | 🔄 Referencia `Unity.RenderPipelines.Core.Runtime` y `Unity.RenderPipelines.Universal.Runtime` |

### Validación

- Unity recompila `Balatruc.Game` y `Balatruc.Editor` sin errores (Editor.log) e importa el shader y el prefab. También compilado aparte con el Roslyn de Unity.
- Los `.meta` de `ObjectOutline.cs`, `ObjectOutlinePass.cs` y `ObjectOutline.shader` se escribieron a mano porque el prefab los referencia por GUID; Unity los ha aceptado.
- **Sin probar:** verlo en Play (colores, grosor, hover, ocultarse en la cinemática, la opción de Accesibilidad) y en una build.

### Pendiente

- ⏳ Comprobar en Play desde Boot y elegir los colores definitivos de cada objeto.
- ⏳ El shader recorre un círculo del grosor máximo por píxel: con grosores altos (8–10 px) en 4K puede costar; si se nota, bajar el grosor o pasar a un algoritmo separable.
- ⏳ Usarlo también en los `Interactable` del mapa (cofre, salida…) si convence.

### Otros documentos afectados

- `ARCHITECTURE.md`: párrafo «Contorno de los objetos usables».

---

---

## Steven Silva · jueves 12 de noviembre de 2026

**Cinemática de «Nueva expedición»: el niño ya está sentado en la cama, la pared crece desde el suelo y el fondo funde a negro**

> Todo en `feature/steven`. Montado con *Balatruc > Menú > Montar habitación nueva y cinemática en MainMenu* y probado en Play abriendo MainMenu sin Boot. **La luz de MainMenu sigue sin hornear** y falta probar el arranque completo desde Boot.

### 8. Personajes

- 🔄 **El niño está en el menú desde que carga**, sentado en la cama (`BedSeatPoint`, clip `Sitting_Unity` en bucle). No tiene colliders ni cuelga de la habitación: no tapa los clics del portátil ni cambia el centro de la órbita.
- ➕ Animaciones propias (`nino_unity_mixamo_anims.fbx`) con el controller `Nino_MainMenu`: Sentado → Idle/Andar → Abrir puerta → Andar. **No hay clip de levantarse:** es una mezcla de 0,6 s de Sentado a Idle mientras baja de la cama con un saltito.
- ⏳ La mano del niño llega a unos 0,6 u de altura y el tirador está a 2 u: la apertura va sincronizada en tiempo, pero la mano no toca el tirador.

### 9.1 Elementos del escenario

| Elemento | Tratamiento en el menú |
|---|---|
| Pared de la puerta y pasillo | 🔄 Ya no aparecen de golpe: la pared, con el marco y la hoja, **crece desde el suelo** (0,75 s, con un pequeño rebote) y el pasillo la sigue 0,3 s después. Se escalan en Y con el pivote en el suelo, así que nada asoma por debajo |
| Cielo de las ventanas | ➕ Un plano azul sin iluminación detrás de cada ventana (`WindowSky`), del color del fondo. Solo tiene una cara y va pegado a la pared por fuera: no se ve desde la órbita del menú (±60° y zoom al máximo) |

### 10.1 Diagrama de navegación entre pantallas

- 🔄 Secuencia (unos 10 s): la cámara va hacia la puerta (2,2 s) mientras **el fondo funde de azul a negro al ritmo del blend** y el niño se levanta → crecen la pared y el pasillo → el niño anda hasta la puerta, la abre (la hoja empieza a girar 0,8 s después del trigger) y sale por el pasillo → empieza la run.
- ✅ Con *Reducir animaciones* se salta entera: el niño sigue sentado y se pasa a la partida. Sin Boot, al acabar se vuelve al menú con el fondo azul y el niño otra vez sentado.

### Arquitectura del código

| Pieza | Capa | Qué hace |
|---|---|---|
| `NewRunCinematic` | Game (`MainMenu/`) | 🔄 Crea al niño al cargar y lo sienta en `BedSeatPoint`; `StandUp`, fundido del fondo con `CinemachineBrain.ActiveBlend.BlendWeight`, giro hacia `DoorPoint` antes del trigger y `ResetToMenu` que lo vuelve a sentar y devuelve el fondo. Campos nuevos: `bedSeatPoint`, `standPoint` (antes `spawnPoint`), `seatedParameter`, tiempos de levantarse y `cinematicBackground` |
| `MainMenuRoomParts` | Game (`MainMenu/`) | 🔄 Grupos `doorWall` y `corridor` (antes `doorSide`) y `RiseDoorSide()`, con duración, curva y retraso del pasillo en el Inspector |
| `MainMenuRoomSetup` | Editor | 🔄 Además: import de los clips (bucle en `Sitting_Unity`, `Idle` y `Walk`; rotación y altura dentro de la pose), controller `Nino_MainMenu`, `BedSeatPoint`, `WindowSky`, `LightProbes_Room` y puesta al día del prefab |
| Prefab `MainMenu_Room` | — | 🔄 `Wall_Front_R`, `Door_Frame` (y sus bisagras) y `Corridor_*` **dejan de ser Batching Static** para poder escalarse. Siguen con Contribute GI |

### Validación

- Compila sin errores. En Play (MainMenu sin Boot): niño sentado al cargar, secuencia completa, vuelta al menú, salto con *Reducir animaciones* y consola sin errores. Capturas desde ±60° de órbita con zoom 0 y 5 para comprobar el cielo de las ventanas.
- **Sin probar:** el flujo desde Boot hasta `StartRun()` y la órbita con el ratón.

### Pendiente

- ⏳ **Hornear la luz de MainMenu.** `LightProbes_Room` (45 sondas en habitación y pasillo) no hace nada hasta entonces; hoy al niño lo ilumina la luz directa y la ambiental, y en el pasillo se queda oscuro.
- ⏳ Clip de levantarse («stand up») si la mezcla desde Sentado no convence.
- ⏳ `OpenDoor_Unity` dura 5,4 s y a partir de 2,7 s cruza la puerta andando (0,55 m): solo se usan los primeros 2,4 s y se sale del estado al echar a andar.
- ⏳ Afinar a ojo `BedSeatPoint`, `StandPoint`, `DoorPoint` y la curva de aparición de la pared.

### Assets añadidos sin usar todavía

| Archivo | Qué es | Estado |
|---|---|---|
| `Art/Environment/MainMenuRoom/MainMenu_Door.fbx` | Modelo de la puerta de la habitación por separado (LFS, 21 MB) | ➕ Importado. Ningún prefab ni escena lo usa: la puerta del menú sigue saliendo de `MainMenu_Room.fbx` |
| `Prefabs/Characters/nino_unity_mixamo_anims.prefab` | Prefab del niño con las animaciones de Mixamo y el controller `Chibi` | ➕ Creado. Ningún prefab, escena ni script lo usa: el menú sigue cargando `Nino.prefab` (`MainMenuRoomSetup`) |
| Materiales `M_Dream_*` (9) | Unity reescribe `_Color` con otra precisión decimal (p. ej. `0.9843137` → `0.98431367`) | 🔄 Sin cambio visible |

Sin validación propia: no se ha abierto ninguna escena que los use.

### Otros documentos afectados

- `ARCHITECTURE.md`: arranque de una run y lista de herramientas.

---

---

## Steven Silva · miércoles 11 de noviembre de 2026

**Habitación nueva del menú (paredes delanteras, puerta y pasillo) y cinemática al empezar una expedición nueva**

> Todo en `feature/steven`. Compilado y montado en Unity 6000.3.24f1 con *Balatruc > Menú > Montar habitación nueva y cinemática en MainMenu*, y probado en Play abriendo MainMenu sin Boot. **Falta volver a hornear la luz de MainMenu** (los lightmaps son de la habitación vieja) y probar el arranque completo desde Boot.

### 9.1 Elementos del escenario

| Elemento | Tratamiento en el menú |
|---|---|
| Habitación | 🔄 El menú usa el modelo nuevo `MainMenu_Room.fbx` (prefab `Prefabs/Rooms/MainMenu_Room`). Los muebles son los mismos y están en el mismo sitio; el portátil enseña el logo de Balatruc |
| Paredes delanteras, puerta y pasillo | ➕ `Wall_Front_L`, `Wall_Front_R`, `Door_*` y `Corridor_*` vienen en el modelo, pero **el menú los oculta al cargar**: la habitación se sigue viendo como una casa de muñecas. Solo aparecen en la cinemática |
| Puerta | ➕ En la pared de la derecha mirando al escritorio (la del armario). La hoja (`Door_Leaf`) gira sobre las bisagras, que están en el lado del armario: **+90° en Y abre hacia dentro** sin tocar ningún mueble |
| Haz de luz | 🔄 `ray_lowpoly` pasa a llamarse `LightShaft`; se ve igual que antes. `Light_Reference_Sun` es un objeto vacío con la dirección del sol del modelo (no se ve) |

### 10.1 Diagrama de navegación entre pantallas

- ➕ **Cinemática de «Nueva expedición»** (unos 8 s). Solo en las rutas que acaban en `Bootstrapper.StartRun()`: sin partida guardada y con el tutorial hecho, «Nueva expedición» en el diálogo del portátil y «Nueva expedición» cuando la partida guardada no se puede cargar. Ni *Continuar* ni el tutorial la tienen. `StartRun()` se llama **al terminar**.
- Secuencia: la cámara gira hasta quedar de frente a la pared del escritorio (2,2 s) → aparecen la pared de la puerta y el pasillo → aparece el niño junto a la cama y anda hasta la puerta → la hoja se abre (1,1 s) → el niño cruza la puerta y se aleja por el pasillo → empieza la run.
- Mientras dura no hay clics, etiquetas ni órbita de la cámara, y cuenta como secuencia que no se puede interrumpir (`UiLayers`).
- ➕ **Reducir animaciones** (Opciones > Accesibilidad): con la opción activada, la cinemática se salta y la run empieza al momento.
- ✅ Abrir MainMenu sin Boot sigue funcionando: la cinemática se reproduce (sirve para probarla) y después se vuelve al menú, o se carga *Fallback Scene* si está rellena.

### 10.3 Perspectiva de cámara

- 🔄 El menú usa **Cinemachine 3.1.7**: `CinemachineBrain` en la Main Camera, `CM_Menu` (misma pose que antes; lleva la órbita y el zoom) y `CM_Door` (vista de la cinemática). El blend es el *Default Blend* del brain (Ease In Out, 2,2 s).
- El encuadre de la puerta se cambia moviendo `CM_Door`. Referencia: `Assets/Docs/assets/mainmenu-camara-puerta.webp` (vista de la izquierda).

### 11.3 Plug-ins y herramientas utilizados

- ➕ Paquete `com.unity.cinemachine` 3.1.7. `Balatruc.Game` y `Balatruc.Editor` referencian `Unity.Cinemachine`.

### Arquitectura del código

| Pieza | Capa | Qué hace |
|---|---|---|
| `NewRunCinematic` | Game (`MainMenu/`) | ➕ La cinemática: prioridad de las cámaras, pared de la puerta, niño (prefab `Nino` como marioneta, sin `ChibiController` ni `CharacterController`), giro de la hoja y aviso al acabar. Cámaras, puntos del recorrido, tiempos, Animator Controller y parámetros (`Speed`, trigger de abrir la puerta) se cambian en el Inspector |
| `MainMenuRoomParts` | Game (`MainMenu/`) | ➕ En la raíz del prefab: oculta al cargar las paredes delanteras, la puerta y el pasillo, y gira la hoja. Menú ⋮ > *Mostrar todo* para hornear |
| `MainMenuController` | Game | 🔄 Las expediciones nuevas pasan por `NewRunCinematic` (`StartNewRun`). `StartGame()` y `OpenOptions()` no cambian de nombre |
| `CameraOrbit` | Game | 🔄 Va en `CM_Menu` (mueve la CinemachineCamera, no la Main Camera). Sigue valiendo en una Camera sin Cinemachine |
| `MainMenuRoomSetup` | Editor | ➕ *Balatruc > Menú > Montar habitación nueva y cinemática en MainMenu*: ajusta el import del FBX y sus materiales, crea el prefab copiando del viejo los objetos interactuables, sustituye la habitación en la escena, reengancha las referencias y crea las cámaras y la cinemática. Se puede repetir sin duplicar nada |
| Materiales `M_Wall_Front`, `M_Corridor`, `M_Corridor_Light`, `M_Laptop_Screen` | — (`Art/Environment/MainMenuRoom/Materials`) | ➕ Paredes nuevas y pasillo (copia de `room_material` con el atlas `wall_front_*`), luz emisiva del fondo del pasillo (GI horneada) y pantalla del portátil |

### Validación

- Compila sin errores ni avisos nuevos. En Play (MainMenu sin Boot): la secuencia completa, la vuelta al menú, el salto con *Reducir animaciones* y que las piezas ocultas no se ven al cargar. La vista del menú es la de antes (comparada con una captura previa).
- El montaje se ejecutó dos veces: la segunda no cambió ni la escena ni el prefab.
- **Sin probar:** el flujo completo desde Boot (clic en el portátil → cinemática → `StartRun()` → Map), para no tocar la partida guardada, y la órbita con el ratón.

### Pendiente

- ⏳ **Volver a hornear la luz de MainMenu.** Decidir antes si se hornea con las paredes delanteras a la vista (*Mostrar todo*) o sin ellas, y poner *Global Illumination* de la Directional Light y de `M_Corridor_Light` como se quiera.
- ⏳ La habitación quedó girada a 225° en Y (antes 222,25°): la Directional Light estaba alineada con el haz a 222,25°. Volver a usar *Alinear luz con el rayo* antes de hornear, o devolver el giro.
- ⏳ El niño se queda a oscuras en el pasillo: hacen falta Light Probes (o una luz) para que la luz del fondo le llegue.
- ⏳ Animaciones propias (abrir la puerta, andar): asignar el Animator Controller en `NewRunCinematic` y, si tiene animación de abrir, el nombre del trigger. Hoy usa el blend tree «Walking» de `Chibi.controller`.
- ⏳ Afinar el encuadre de `CM_Door`, los puntos `Spawn`, `DoorPoint` y `Exit_*` y los tiempos.
- ⏳ `Prefabs/Rooms/MainMenuRoom.prefab` y `MainMenuRoom.fbx` (los viejos) ya no se usan en ninguna escena. Siguen en el proyecto porque el montaje los necesita para rehacer el prefab nuevo.

### Otros documentos afectados

- `ARCHITECTURE.md`: arranque de una run y lista de herramientas.

---

---

## Steven Silva · domingo 8 de noviembre de 2026

**Niebla estilizada en el sueño, zoom opcional con la rueda del ratón, Opciones por pestañas (con Gráficos), límites al abrir Opciones y arreglo del haz de luz de las puertas**

> Todo en `feature/steven`, **aún sin commit**. Para ver la niebla y el haz corregido hay que volver a ejecutar *Balatruc > Tutorial > Crear o actualizar el sueño*. El zoom y las pestañas no necesitan nada. **Sin compilar aquí** (no hay SDK de C# en el entorno de trabajo): pendiente de validar en Unity.

### 9.1 Elementos del escenario

| Elemento | Tratamiento en el sueño |
|---|---|
| Puertas | 🔄 El haz de luz son dos planos en cruz. El segundo medía lo mismo que la puerta (3 m) y en las puertas Este y Oeste, y en las salidas de los pasillos, **asomaba en horizontal fuera del marco**. Ahora solo ocupa el grosor del marco (0,36 m) |
| Niebla | ➕ Cada isla lleva tres capas tumbadas (0,15, 0,5 y 0,9 m) y cada pasillo **tres capas de pie**: una baja delante del suelo y dos entre las capas de fondo. En el pasillo van de pie porque la cámara va casi lateral (5°) y una capa tumbada no se vería. Cubre un **10 % más** que la isla o el pasillo |

### 10.1 Diagrama de navegación entre pantallas

- 🔄 **Opciones va por encima de todo**, también de la pausa (Esc), los diálogos y los fundidos (`OptionsPanel.SortingOrder` = 30000). Desde la pausa ya no se oculta el menú: queda debajo y el fondo oscuro de Opciones recoge los clics.
- 🔄 **Opciones por pestañas**, cada una con scroll vertical por si crece:

| Pestaña | Opciones |
|---|---|
| General | Idioma · Ver el tutorial |
| ➕ Gráficos | Modo de pantalla (completa, ventana sin bordes, ventana) · Resolución · VSync · Límite de FPS (sin límite, 30, 60, 120, 144; solo sin VSync) · Calidad (los 6 niveles del proyecto) · Niebla (sí/no) · Densidad de la niebla (0,25–1,5×) |
| Jugabilidad | Modo de mapa (con su descripción) · Brújula · Semilla |
| Sonido | Vacía por ahora («Aún no hay opciones en este apartado») |
| Controles | Zoom con la rueda |
| Accesibilidad | Escala de la interfaz · ➕ Reducir animaciones (por ahora deja quieta la niebla) · Opacidad y escala del mapa (M) |

- ➕ **Cambiar el modo de pantalla o la resolución pide confirmación:** «¿Mantener esta pantalla?». Si no se confirma en 10 s, o se pulsa *Revertir* o Esc, vuelve a la anterior. En el editor la pantalla no cambia (manda la ventana de Game).
- ⏳ **Calidad:** el selector ya existe, pero los 6 niveles usan el mismo URP Asset, así que todavía no cambian la imagen. Opciones lo avisa con una nota.
- ➕ **Límites al abrir Opciones:** solo desde el menú y la pausa, así que hereda sus reglas (ni en un fundido, ni con un diálogo abierto, ni mientras se carga una escena). Además, ni la pausa ni Opciones se abren durante una **secuencia que no se puede interrumpir** (hoy, el despertar del tutorial). Solo puede haber un panel de Opciones abierto. Mientras está abierto, el juego sigue congelado y no actúan ni la tecla P del tutorial ni la cámara de la habitación del menú. Con un diálogo de Opciones abierto, Esc cierra el diálogo y no Opciones.
- ➕ **Los diálogos que se abren desde Opciones van por encima de Opciones.**

- ✅ Se recuerda la última pestaña abierta durante la sesión. Un prefab `UI_OptionsPanel` antiguo se convierte solo al abrirse.
- 🔄 En el menú principal, la rueda ya no aleja la cámara de la habitación si el ratón está sobre la interfaz (scroll de Opciones).

### 10.3 Perspectiva de cámara

- ➕ **Zoom con la rueda del ratón** (`CameraZoom`): acerca o aleja la cámara de salas y pasillos sumando al Size que calcula cada una. Size entre **3 y 6,5 como máximo**, en pasos de 0,4 y con suavizado.
- ✅ Vale para el tutorial y las expediciones normales, en los dos modos de mapa. Con el juego en pausa no hace nada.
- 🔄 `CorridorCamera` limita el seguimiento con el ancho que se ve de verdad: al acercarse, el jugador ya no se sale de pantalla en los extremos del pasillo.

### 10.4 Modo de control y asignación de entradas

| Acción | Teclado y ratón |
|---|---|
| ➕ Acercar o alejar la cámara | Rueda del ratón, solo con la opción **«Zoom con la rueda»** activada (Opciones, **desactivada por defecto**). Desactivada, la cámara usa su Size de siempre |

### 11.5 Experiencia de juego global — Dirección artística

| Elemento | Estado |
|---|---|
| ➕ Shader `SG_Niebla` (`Art/VFX/Niebla/`) | Planos transparentes con dos capas de ruido en movimiento, bordes suaves y fundido con la geometría por profundidad, válido con cámara ortográfica. El ruido va en el plano del quad (`NieblaPlaneCoords`), así sirve tumbado y de pie. Requiere *Depth Texture* en `Settings/UniversalRP` (activada) |
| ➕ Materiales por zona | `M_Niebla_Sueno` y `M_Niebla_Pasillo` en lavanda `#CFB7DB` (el pasillo, más denso: en azul noche no se distinguía del cielo) y `M_Niebla_Colegio` en arena `#E7C284`, de las paletas del Design System §3.7 |
| ➕ Coste | Bajo: solo está activa la sala o el pasillo actual, así que ponerla en todo el mapa cuesta lo mismo que en una sala. Lo que cuenta es cuántas capas transparentes cubren la pantalla (hoy, 3) |

### Localización

- ➕ 31 claves nuevas en la tabla `UI` (`options.zoom`, `options.tab.*`, `options.empty`, `options.gfx.*` y `options.accessibility.motion`), en castellano, inglés y valenciano.

### Arquitectura del código

| Pieza | Capa | Qué hace |
|---|---|---|
| `FogLayers` | Game (`Presentation/Vfx/`) | Varía velocidad, tamaño del ruido y densidad por capa con `MaterialPropertyBlock`: basta un material por zona. Encima, densidad, velocidad y color propio para toda la niebla del objeto |
| `FogLayersEditor` | Editor | ➕ Inspector de la niebla: ajustes de toda la niebla, una ficha por capa (encendida, altura, velocidad, tamaño del ruido y densidad), añadir o quitar capas, el material dentro del inspector y *Restablecer*. Todo con Deshacer |
| Prefab `VFX_Niebla` | — (`Prefabs/VFX/`) | Las tres capas de niebla de las salas, con `FogLayers` |
| `CameraZoom` | Game (`Map/`) | Zoom con la rueda. Lo añaden solos `RoomCamera` y `CorridorCamera` a la cámara |
| `RoomCamera`, `CorridorCamera` | Game | 🔄 Pasan su Size por `CameraZoom.Resolve` |
| `GameplaySettings.WheelZoom`, `OptionsPanel` | Game | ➕ Opción «Zoom con la rueda» (PlayerPrefs), con su fila Sí/No |
| `OptionsPanel` | Game | 🔄 Pestañas, páginas con `ScrollRect` y filas con `LayoutElement` (`Layout`, `ShowTab`); por encima de todo |
| `PauseMenu` | Game | 🔄 Deja la pausa visible debajo de Opciones; no se abre durante una secuencia |
| `UiLayers` | Game (`Presentation/Hud/`) | ➕ Orden de las capas de interfaz, Opciones abierto y secuencias que no se pueden interrumpir (`BeginSequence` / `EndSequence`) |
| `DisplayOptions` | Game (`Run/`) | ➕ Ajustes de Gráficos en PlayerPrefs; se aplican al arrancar |
| `ConfirmDialog` | Game | 🔄 Por encima de Opciones si se abre desde ella; `CloseCurrent` para la cuenta atrás |
| `TutorialWakeView` | Game | 🔄 El despertar es una secuencia: ni pausa ni Opciones |
| `FogLayers` | Game | 🔄 Aplica Niebla, Densidad y Reducir animaciones en juego |
| `GameplaySettings.ReduceMotion` | Game | ➕ Opción «Reducir animaciones» |
| `CameraOrbit` | Game | 🔄 Ignora la rueda con el ratón sobre la interfaz |
| `TutorialDreamBuilder` | Editor | 🔄 Pone la niebla en islas y pasillos (`FogCoverage` = 1,1) y corrige el haz de las puertas |

### Pendiente

- ⏳ Surco del personaje en la niebla: planificado en el documento [Balatruc · Surco del personaje en la niebla](https://claude.ai/artifact/3LU84njcyjYPd3QeUsnsLd) (unas 19–26 h, en 6 fases).
- ⏳ Contenido de la pestaña Sonido (volúmenes de música, efectos y voces, Design System §10).
- ⏳ Un URP Asset por nivel de calidad (sombras, anti-aliasing, escala de render) para que el selector de Calidad cambie la imagen.
- ⏳ Para Ivan y Enrique: marcar la resolución de una baza con `UiLayers.BeginSequence()` / `EndSequence()` en la `AnimationQueue`, para que no se abra la pausa a mitad.
- ⏳ Que «Reducir animaciones» afecte también al atrezo flotante (`DreamFloat`), a las sacudidas y a las partículas.
- ⏳ Poner la niebla en el mapa normal: que `MapBuilder` meta `VFX_Niebla` con `M_Niebla_Colegio` en cada sala.
- ⏳ Que la opción «Reducir animaciones» (Design System §9), cuando exista, ponga la velocidad de la niebla a 0.

### Documentación

- ➕ `Assets/Docs/Niebla_Guia.md`: guía para el equipo con dónde se ajusta la niebla (materiales, inspector de `FogLayers`, herramienta del sueño y opciones del jugador) y cómo ponerla en otro sitio.
- ➕ `.claude/skills/change-documentation/SKILL.md`: skill del proyecto para Claude Code que obliga a registrar cada cambio en un `.md` (este changelog) antes de hacer commit.

### Otros documentos afectados

| Documento | Apartado | Cambio necesario |
|---|---|---|
| GDD | 10.4 | Añadir la rueda del ratón a la tabla de controles |
| GDD | 10.1 | Opciones por pestañas (General, Gráficos, Jugabilidad, Sonido, Controles, Accesibilidad) y sus límites de apertura |
| Design System | §5 Forma y profundidad / §9 Movimiento | Añadir la niebla como recurso de ambiente y su comportamiento con «Reducir animaciones» |

---

---

## Steven Silva · sábado 7 de noviembre de 2026

**Tutorial «El sueño del Truc»: piso fijo para los dos modos de mapa, plano onírico con bordes invisibles, puertas de luz, guion provisional y flujo menú → tutorial → expedición**

> Todo en `feature/steven`, **aún sin commit**. La escena, los prefabs y los materiales no van en el repositorio todavía: se generan con *Balatruc > Tutorial > Crear o actualizar el sueño* (hay que ejecutarlo una vez en Unity). Los duelos, el Rey y el acompañante son **provisionales** (diálogos) hasta tener la mesa de Truc.

### 2.2 Fases y tareas — Creación de mazmorras

| Tarea del GDD | Estado |
|---|---|
| Creación de piso como conjunto de mapas | ➕ **Piso fijo del tutorial** (`TutorialLayout`): no usa el generador ni la semilla |
| Creación de movimiento en entorno 3D | ➕ Cámara de sala con **seguimiento** opcional y red contra caídas al **último punto seguro** |
| Creación de los tipos de "salas" | ➕ Contenido del tutorial: carta, duelo de sala, corona (Rey) y avión de papel (acompañante). 🔴 Siguen faltando duelo, cofre, tienda y evento del juego normal |

### 6.1 Prólogo

- 🔄 El sueño **se adapta al modo de mapa** de las opciones: el mismo piso se juega sala a sala o con pasillos.
- ✅ Al despertar aparece la **carta de la abuela** con el texto propuesto del GDD y se empieza la expedición real. Nada de lo conseguido en el sueño pasa a la run (`RunState.tutorial`, sin guardado).

### 7.2 Nivel 1: El sueño del Truc 🔄

El GDD describe tres salas. Para enseñar a usar las puertas y que funcione en los dos modos, el piso tiene **cuatro**, en línea y con puertas en las dos orientaciones (Este y Norte):

| Sala (id) | Tipo | Sala a sala | Salas y pasillos |
|---|---|---|---|
| 0 · El sueño | Start | Moverse, leer la carta que brilla (E) | Igual |
| 1 · Primer duelo | Combat | Duelo guiado en la sala | El duelo se juega **en el pasillo** 0→1; la sala queda como sala de paso (mesa vacía) |
| 2 · La corona | Chest | Elegir y equipar un Rey | Igual |
| 3 · Práctica | Boss | Coger el avión de papel (amiga estratega) y jugar el duelo de práctica | Igual; el pasillo 2→3 es **más largo**, sin duelo y sin obstáculos |

- **Puertas hacia delante cerradas** hasta resolver la sala (leer la carta, ganar el duelo, elegir Rey). Las de vuelta, siempre abiertas.
- **Las derrotas no penalizan** (GDD 7.2): el duelo se repite. En el pasillo, el jugador vuelve a la entrada.
- **Obligatorio la primera vez, con opción de saltarlo** (primer aviso y menú de pausa). En Opciones, *Ver el tutorial* lo vuelve a activar.

### 9.1 Elementos del escenario

| Elemento | Tratamiento en el sueño |
|---|---|
| Suelo | Islas flotantes con forma de **naipe gigante**: cara crema, canto oro viejo y contorno tinta |
| Paredes | ➕ **Invisibles**: solo colliders. Un **velo lavanda** aparece al acercarse al borde (`BoundaryHint`) |
| Puertas | ➕ **Marco con un haz de luz blanca tenue solo en la parte de abajo** (`DoorBeam`). Una puerta cerrada no tiene luz y frena como el borde |
| Atrezo | Naipes, nubes y garbanzos flotando (`DreamFloat`), motas de luz oro y crema |
| Pasillos | Naipes en fila como suelo, **sin obstáculos** (cortaban el paso al entrar desde una sala); naipes de pie solo de decorado, detrás del borde, y fondo con paralaje (naipes, nubes y una luna oro viejo) |

Paleta del Design System §3.7 (sueño): noche `#2E3560`, azul noche `#516796`, lavanda `#CFB7DB` y oro viejo `#C6A363`, con tinta, crema y oro del núcleo. El cielo es un degradado detrás de la cámara.

### 10.1 Diagrama de navegación entre pantallas

- 🔄 **Menú → portátil →** si el tutorial no está hecho, **Tutorial**; al despertar o saltarlo, **expedición nueva** (Map). Si hay partida guardada, se sigue preguntando *Continuar / Nueva expedición* como antes, sin pasar por el tutorial.
- En el tutorial, la pausa solo ofrece *Continuar, Opciones y Saltar tutorial* (no se guarda ni se regenera).

### 10.2 Interfaz en pantalla (HUD/OSD)

- ➕ **Aviso del tutorial** (`TutorialHintView`): banda tinta con texto crema y filete oro, encima del aviso de interacción.
- 🔄 En el tutorial, el HUD muestra *El sueño del Truc* en lugar de la semilla y el piso.
- 🔄 Los diálogos **crecen en alto** con textos largos en vez de cortarlos (Design System §4.3).

### 10.3 Perspectiva de cámara

- ➕ En el tutorial, la cámara de sala va a **35°** (más cenital que los 20° del juego), con 18 m de ancho visible y **sigue al jugador** sin salirse de la isla. En los pasillos se mantiene `CorridorCamera` (5°). El juego normal no cambia.

### Localización

- ➕ 35 claves nuevas en la tabla `UI` (`tutorial.*` y `options.tutorial`), en castellano, inglés y valenciano.

### Arquitectura del código

| Pieza | Capa | Qué hace |
|---|---|---|
| `TutorialLayout` | Core | Piso fijo del tutorial. Con tests (`TutorialLayoutTests`, 6) |
| `RoomCatalog.FixedRoom`, `CorridorCatalog.FixedCorridor` | Data | Forma y contenido fijos por id (pisos hechos a mano). Vacíos en los catálogos normales |
| `RunManager.StartTutorial`, `RunState.tutorial` | Game | Run del tutorial: un piso, sin guardado ni «Crear otro mapa» |
| `TutorialDirector` y `Tutorial/*` | Game | Guion, puertas, avisos, saltar y despertar |
| `DuelEvents` | Game | Aviso de duelo ganado o perdido (sala o pasillo) |
| `CorridorDuel` | Game | 🔄 Derrota opcional y repetible (solo si se le dan textos de derrota) |
| `RoomCamera` | Game | 🔄 Seguimiento opcional; `Release` al pasar a un pasillo |
| `LastSafeGround` | Game | Último punto firme del jugador para la red contra caídas |
| `TutorialDreamBuilder` | Editor | *Balatruc > Tutorial > Crear o actualizar el sueño* |

`MapGenerator` no se ha tocado: los pisos generados son los mismos.

### Pendiente

- ⏳ Ejecutar *Balatruc > Tutorial > Crear o actualizar el sueño* y revisar el aspecto en Unity (materiales transparentes de URP, haz de luz, velos).
- ⏳ Conectar los duelos del tutorial con la mesa de Truc (Ivan y Enrique): duelo guiado con manos preparadas (GDD 5.3).
- ⏳ Reyes y acompañante reales: hoy son texto y estado del guion.
- ⏳ Actualizar el GDD 7.2 con las cuatro salas y la tabla por modo.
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
| ✅ Verificación en Unity | Probado y funciona: Sandbox_Map y el recorrido Boot → MainMenu → Map, con los dos modos de mapa, puertas, pasillos, cambio de piso, pausa, minimapa y guardar/continuar |

### Pendiente

La fase de creación de mazmorras **no está cerrada**: falta el comportamiento de duelo, cofre, tienda y evento, y el duelo del pasillo aún se resuelve con un diálogo provisional. Tareas por prioridad:

| # | Tarea | Qué hay que hacer | Depende de |
|---|---|---|---|
| ✅ 1 | Comprobarlo en Unity | **Hecho.** Sandbox_Map y Boot → MainMenu → Map: los dos modos, puertas, pasillos, cambio de piso, pausa, minimapa y guardar/continuar | — |
| 2 | Cerrar las interacciones del mapa | Decidir cómo se descubre la sala secreta (y desde dónde, abriendo puertas a las salas pegadas) y que siga descubierta al guardar y cargar. Revisar que cada sala pase bien a `visited` y `resolved`, también al volver atrás | La forma de descubrir el secreto la decidimos nosotros o el equipo |
| 3 | Preparar los tipos de sala | Flujo de **cofre, evento y tienda**: entrar, interactuar, mostrar opciones, registrar que se resolvió y conservar ese estado | Acordar con Ivan y Enrique qué datos representan recompensa, mazo y garbanzos antes de los efectos definitivos |
| 4 | Contrato mapa ↔ combate | Definir qué entrega el mapa al iniciar un duelo y qué recibe: victoria, derrota, recompensa y sala resuelta. Preparar el punto de entrada con un resultado provisional para probar el mapa | Coordinación con Ivan y Enrique; el contrato se puede diseñar ya |
| 5 | Poner al día la documentación | Pasar al GDD las decisiones tomadas: 7.1 (regla de adyacencia, guardián, una puerta en entrada y salida), 9.1, 10.1, 10.3 y el color del guardián en el Design System §3.5. Corregir en este changelog las entradas que dicen «aún sin commit» (24/10 y 26/10) | — |

**Para la integración con el otro grupo (no hacerlo por nuestra cuenta):** el duelo real de Truc (sustituir el diálogo de `CorridorDuel` por la mesa y la derrota), las apuestas, la economía definitiva y las recompensas que modifican cartas. Implementarlo nosotros obligaría a rehacer trabajo.

**Otras tareas:**

| Tarea | Notas |
|---|---|
| Ajustar el greybox del pasillo | Largo, ancho visible de la cámara y factores de paralaje son provisionales |
| Submenú de colores del mapa | Los colores ya son editables por código (`MinimapView.SetColor`); falta la UI en Opciones y guardarlos |
| Mazo de la expedición (TAB) | El botón y la tecla existen; falta el panel del mazo |
| Fin de la run | Al vencer al jefe o perder, borrar la partida guardada y liquidar los garbanzos (GDD 5.8) |
| Recuento de «ramas» en la consola | Con ciclos sale más alto de lo real: redefinirlo |
| Tests en el Test Runner | Pasar los 34 tests de EditMode en Unity (`SaveRoundTripTests` solo corre allí) |
| PR de `feature/steven` | Commits hechos y subidos; falta abrir la PR |

**Criterio para dar la fase por terminada:** una expedición se puede recorrer de principio a fin en Unity, las salas conservan su estado al volver y al cargar una partida, no hay errores de escena, y lo que espera al combate tiene una interfaz acordada.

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
| ➕ Sala secreta | Existe en el generador, pero no hay forma de descubrirla | Qué ofrece y cómo se descubre |
| ➕ Tutorial fijo | — | Cómo encaja con el mapa generado |
| ➕ Tamaño de los pisos | El GDD propone un colegio de 2 pisos de 5 salas; el asset de generación está en 6–8 salas | Cuál se queda, como decisión consciente y escrita en el GDD |

Conviene resolver estas decisiones entre los cuatro antes de pulir demasiado.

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
