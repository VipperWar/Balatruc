# Guía del acabado visual de Balatruc

Dónde se ajusta cada cosa: luz, sombras, antialiasing, oclusión (SSAO), postprocesado y niveles de calidad.

## Lo primero: quién manda

| Se ajusta en | Qué | ¿Lo pisa el menú? |
|---|---|---|
| **El script** (`Code/Editor/Rendering/`) | Luz, ambiente, color del vacío, sombras, MSAA, SSAO y niveles de calidad | Sí. Cambia el valor en el script y ejecuta el menú; lo que toques en el asset o en la escena se pierde al repetirlo |
| **Los perfiles `PP_*`** (`Assets/_Balatruc/Settings/Rendering/`) | Bloom, viñeta, temperatura, saturación, contraste, exposición y tintes | No. Se ajustan en el inspector; el menú solo añade los efectos que falten |

El menú es **Balatruc > Rendering > Configurar escenas de mapa**. Deja listos los assets y las escenas `Map`, `Sandbox_Map` y `Tutorial_PruebaModelos`. Se puede repetir: si todo está como debe, no cambia nada. Hay que ejecutarlo fuera de Play.

## Quiero cambiar…

| Quiero cambiar… | Dónde |
|---|---|
| La dirección de la luz, el ambiente o el color de fuera de las salas | `RenderingSetup.cs`: `School` (colegio) y `Dream` (sueño) |
| El color o la intensidad de la luz principal | La luz direccional de cada escena. El menú no los toca |
| El contraluz de los pasillos | `RenderingSetup.cs`: `RimIntensity` y el color `Rim` de cada sector |
| Hasta dónde llegan las sombras | Salas: `RoomShadowDistance` en `School` y `Dream`. Pasillos: `ShadowDistanceController`, en la cámara |
| Resolución y suavizado de las sombras, o el MSAA | `RenderingSetup.Levels.cs`: tabla `Levels` y `High` |
| La fuerza o el radio del SSAO | `RenderingSetup.Quality.cs`: `ConfigureSsaoRenderer` |
| FXAA o SMAA de cada nivel | `GraphicsQualityApplier.Apply` |
| Los colores del colegio o del sueño | `PP_Sector_School` o `PP_Sector_Dream` |
| El aspecto del pasillo con rival pendiente | `PP_State_Duel` |
| Lo que comparten todos los espacios | `PP_Base` |
| Cuánto tarda el paso de un aspecto a otro | `PostProcessDirector`: `SpaceFade`, `DuelFade` y `ReducedFade` (con *Reducir animaciones*) |
| El paisaje tras las ventanas de un aula nueva | *Balatruc > Rendering > Ajustar paisajes de las ventanas* |

Para volver al valor de partida de un efecto, quítalo del perfil y repite el menú.

## Niveles de calidad

El jugador elige en *Opciones > Gráficos*. El nivel cambia al momento y se recuerda.

| | Baja | Media | Alta |
|---|---|---|---|
| URP Asset | `UniversalRP_Low` | `UniversalRP_Medium` | `UniversalRP` |
| MSAA | no | 2x | 4x |
| Antialiasing de cámara | FXAA | SMAA medio | SMAA alto |
| Sombras | 1024, duras | 2048, suaves | 4096, suaves |
| SSAO | no | media resolución | completo |

Las cámaras guardan el **número** de su renderer, no su nombre. Por eso la lista de renderers tiene que llevar el mismo orden en los tres URP Assets. Si añades uno, añádelo a `UniversalRP` y repite el menú: lo copia a los otros dos.

## Reglas que no se rompen

- **Tonemapping Neutral**, nunca ACES: ACES cambia los colores del Design System. Lo comprueba `PostProcessProfilesTests`.
- **La interfaz y las cartas de la partida, sin postprocesado.** Solo lo lleva la cámara de mapa; la partida, el mazo y el menú no. El crema tiene que salir `#FBEBC9`.
- **Sin** desenfoque de movimiento, profundidad de campo, aberración cromática, distorsión de lente ni grano.
- **Sin TAA**: con cámaras casi quietas, MSAA y SMAA dan mejor imagen y no dejan estela.
- **Un shader opaco propio** necesita los pases `DepthOnly` y `DepthNormals`. Sin ellos, la niebla y el SSAO no lo ven.

## Añadir un sector

1. Crea el valor en `PostProcessSector` y su `Look` en `RenderingSetup.cs`.
2. Añade su perfil en `RenderingSetup.PostProcess.cs` (`ConfigureProfiles` y `ConfigurePostProcess`) y su Volume en `PostProcessDirector`.
3. Añade la escena en `ForEachMapScene` y ejecuta el menú.

## Medir el rendimiento

Objetivo: 60 fps a 1080p, con un máximo orientativo de **4 ms de GPU** entre sombras, SSAO, antialiasing y postprocesado.

1. Haz una build con **Development Build** marcado. La medición no existe en las builds normales.
2. Ejecuta `Balatruc.exe -rendering-benchmark`. Recorre la primera sala, una de evento y un pasillo de cada una, en `Map` y en el tutorial, y se cierra sola en un par de minutos. No guarda partida ni ajustes.
3. Abre `rendering-benchmark.txt` (y las capturas de cada sitio, para ver qué se ha medido) en `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Balatruc`.

Lo que cuesta el acabado es **High** menos **sin nada**. Lo que cuesta un efecto es **High** menos la fila sin él. El antialiasing y el postprocesado no se pueden separar del todo: sin postprocesado, URP no aplica el SMAA.

### Resultados del 16/12/2026

RTX 5070 Ti, i9-14900K, Direct3D 12, 1920 × 1080. Milisegundos de GPU, mediana de 400 fotogramas.

| Espacio | Baja | Media | Alta | Alta sin efectos | Coste del acabado en Alta |
|---|---|---|---|---|---|
| Aula | 0,32 | 0,60 | 0,70 | 0,17 | 0,53 |
| Pasillo interior | 0,33 | 0,60 | 0,83 | 0,16 | 0,67 |
| Patio | 0,29 | 0,56 | 0,71 | 0,15 | 0,56 |
| Sueño, sala | 0,38 | 0,62 | 0,72 | 0,24 | 0,48 |
| Sueño, pasillo | 0,38 | 0,60 | 0,63 | 0,24 | 0,39 |

El aula, el patio y el pasillo se midieron en una build con los catálogos `RoomCatalog_Patio_Test` y `CorridorCatalog_School_Test` puestos en `Map`, que entonces usaba los greybox y ahora usa esos dos. El camino exterior del patio no está medido.

Lo más caro es el SSAO (0,2–0,4 ms), y es lo primero que conviene bajar en un equipo flojo. La memoria máxima fue de 1,1 GB de RAM y 0,7 GB de gráfica.

### Requisitos estimados

**Son una estimación, no una prueba.** Salen de multiplicar lo medido por la diferencia de potencia entre gráficas. Faltan la partida de cartas y un equipo modesto de verdad.

| | Mínimo (720p, Baja, 60 fps) | Recomendado (1080p, Alta, 60 fps) |
|---|---|---|
| Sistema | Windows 10 21H1, 64 bits | Windows 10 u 11, 64 bits |
| Procesador | Doble núcleo de 2017 o posterior (i3-8130U) | Cuatro núcleos (i5-8400, Ryzen 5 2600) |
| RAM | 4 GB | 8 GB |
| Gráfica | Integrada, tipo Intel UHD 620 | GTX 1650 o equivalente, 4 GB |
| DirectX | 11 (sin probar) | 12 |
| Disco | 1 GB | 1 GB |

Para ver un fotograma por dentro: *Window > Analysis > Profiler* (módulo GPU) y *Frame Debugger*, conectados a la build de desarrollo.
