# Checklist de arte del colegio de Balatruc

## Entrega de produccion Blender (rama `feature/Enrique-blender`)

Se han modelado en **Blender 5.3.1**, exportado a **FBX individuales (escala en metros, UVs y pivotes de apoyo/bisagra)** y verificado mediante reimportacion automatica de QA las **191 piezas pendientes** del catalogo (192/192 completadas junto a `12_Pared_Ciega`). La comprobacion visual dentro del editor de Unity queda pendiente al abrir el proyecto.

| Seccion | Archivo editable (`Blender_Source/Colegio/`) | Carpeta FBX (`Assets/_Balatruc/Art/Environment/Colegio/`) | Piezas FBX |
|---|---|---|---:|
| Aula: Envolvente, carpinteria, luz y vistas exteriores | `01_Aula_Envolvente.blend` | `01_Aula_Envolvente/` | 25 |
| Aula: Mobiliario, almacenaje y entrada | `02_Aula_Mobiliario.blend` | `02_Aula_Mobiliario/` | 18 |
| Aula: Frente de clase, pared y material cotidiano | `03_Aula_ParedYMaterial.blend` | `03_Aula_ParedYMaterial/` | 21 |
| Especialidad: Biologia y rincon de naturaleza | `04_Biologia.blend` | `04_Especialidades/Biologia/` | 10 |
| Especialidad: Laboratorio escolar | `04_Laboratorio.blend` | `04_Especialidades/Laboratorio/` | 10 |
| Especialidad: Artes plasticas y taller | `04_Artes.blend` | `04_Especialidades/Artes/` | 9 |
| Especialidad: Matematicas, fisica y tecnologia | `04_MatematicasFisicaTec.blend` | `04_Especialidades/MatematicasFisicaTec/` | 8 |
| Especialidad: Lengua, geografia, historia y lectura | `04_LenguaGeoHistoria.blend` | `04_Especialidades/LenguaGeoHistoria/` | 8 |
| Especialidad: Musica y movimiento | `04_MusicaMovimiento.blend` | `04_Especialidades/MusicaMovimiento/` | 6 |
| Pasillo interior | `05_Pasillo_Interior.blend` | `05_Pasillo_Interior/` | 21 |
| Pasillo exterior | `06_Pasillo_Exterior.blend` | `06_Pasillo_Exterior/` | 20 |
| Patio o recreo | `07_Patio_Recreo.blend` | `07_Patio_Recreo/` | 22 |
| Piezas de juego del colegio y kiosco de intercambio | `08_PiezasJuego_Kiosco.blend` | `08_PiezasJuego_Kiosco/` | 13 |
| **Total entrega nueva** | **13 archivos `.blend`** | **13 carpetas + `Materials/` (59 URP/Lit) + `Textures/` (18 PNG)** | **191** |


Catálogo de producción para montar aulas distintas con una biblioteca común. Cada casilla representa una pieza o familia que se puede encargar y revisar por separado. Marcarla cuando exista el modelo o la ilustración reutilizable y se haya comprobado en el encuadre previsto. Las especialidades son opciones para vestir salas, no nuevos tipos de sala jugable comprometidos.

## Guía de incorporación para el equipo y sus asistentes de IA

Balatruc es un juego de Truc donde un niño recorre el colegio. El trabajo actual consiste en ampliar la biblioteca modular de arte para que el equipo pueda componer muchas aulas en Unity. El tutorial del sueño está en pausa. Antes de empezar una pieza, identifica la casilla, el patrón de sala o pasillo, la cámara que la verá y el modelo existente que sirve de escala.

### Referente y ejemplos visuales

![Vista general del aula toon de Tombolaso](assets/arte-colegio/referente.jpg)

*Toon Classroom School Scenario*, de Tombolaso. La imagen es la miniatura oficial de Sketchfab. Consultar el visor para comparar el aula desde varios ángulos. El equipo toma como inspiración la relación entre mobiliario, ventanales y exterior ilustrado. Los diseños y dibujos de Balatruc son propios. [Visor del referente](https://sketchfab.com/3d-models/toon-classroom-school-scenario-73b766c8762b49a181a40e88236336a9)

| Trabajo de Balatruc | Decisión que sirve de referencia |
|---|---|
| ![Esquina escolar](assets/arte-colegio/esquina.png) | Suelo de 4 × 4 m, pared crema y salvia, carpintería azul. Usar las piezas para vestir el pasillo interior. |
| ![Pasillo lateral](assets/arte-colegio/pasillo.png) | Pared ciega y ventanal comparten rodapié y línea de pintura. La lectura principal es lateral. |
| ![Patio ilustrado](assets/arte-colegio/patio.png) | Cielo y tejados, pista con arbolado y hojas cercanas ocupan planos distintos. El patio jugable tendrá suelo y accesos propios. |
| ![Cuadernos y lápices](assets/arte-colegio/cuadernos.png) | Tres portadas y tres lápices con pivotes independientes. Las asignaturas se reconocen por silueta, color y un motivo grande. |
| ![Libros de texto](assets/arte-colegio/libros.png) | Cuatro libros con títulos también en el lomo. El más alto mide 26,3 cm y sirve para dimensionar nuevas baldas. |
| ![Estuche](assets/arte-colegio/estuche.png) | El lápiz más largo mide 17,8 cm. El parche «Club del Pati» se corrigió en las UV para mantener el ancho de las letras al curvarse. |
| ![Caja de baraja](assets/arte-colegio/baraja.png) | Solapa y dos cartas asomando con poses independientes. Papel crema, impresión teja y azul tinta. |

### Cómo reproducir el puesto de Blender y Codex

El puesto original usa Blender 5.2.3 LTS en Windows. El servidor de la comunidad inspeccionado se identifica como `mcp-for-blender` 2.5.0. Codex inicia el servidor Python y este se comunica con el complemento activo dentro de Blender. Las skills aportan las instrucciones y scripts de trabajo. Los editables se guardan en una carpeta por modelo bajo `Proyectos/Personal/Blender`; el conector, su perfil y Python viven en la carpeta hermana `BlenderMCP`. En otro equipo se elige una raíz propia fuera de `Assets`. [Repositorio del MCP](https://github.com/ahujasid/blender-mcp)

1. Preparar una carpeta `BlenderMCP`. Desde ella, con Python 3.10 o posterior, crear el entorno con `py -m venv .venv` e instalar la versión de referencia con `.\.venv\Scripts\python.exe -m pip install mcp-for-blender==2.5.0`. La fuente de esa misma versión contiene `addon.py`. Instalar ese complemento desde las preferencias de Blender y activarlo. Conviene conservar servidor y complemento de la misma revisión.
2. En la instalación original, `Abrir Blender MCP.cmd` abre Blender con un perfil dedicado y ejecuta `iniciar_blender.py`. Este activa el complemento, fija el puerto 9876, desactiva conexiones remotas y telemetría y activa Poly Haven al cargar la escena. En una instalación manual, abrir el panel del complemento, habilitar Poly Haven y arrancar la conexión local. El puente permite ejecutar Python en Blender; trabajar sobre una copia cuando se edite un modelo anterior.
3. En la configuración TOML de Codex, añadir el bloque siguiente sustituyendo la ruta por la real. Reiniciar la sesión de Codex para que descubra el servidor. Abrir Blender con el complemento activo y pedir a la IA que lea el nombre y los objetos de la escena. Si la lectura falla, revisar primero el proceso de Blender, el panel de conexión y que ambos extremos usen el puerto 9876.

```toml
[mcp_servers.blender]
command = 'C:\ruta\BlenderMCP\.venv\Scripts\mcp-for-blender.exe'

[mcp_servers.blender.env]
BLENDER_HOST = "127.0.0.1"
BLENDER_PORT = "9876"
BLENDER_MCP_SAFE_MODE = "1"
DISABLE_TELEMETRY = "true"
```

4. Instalar todas las Blender Skills. El puesto de referencia tiene 28 carpetas `blender-*` en `~/.codex/skills`. Para reproducir esta disposición, clonar el repositorio y copiar cada carpeta `skills/blender-*` completa al directorio de skills del usuario, incluidos `scripts` y `references`. Abrir una sesión nueva y comprobar que la IA encuentra `blender-core`, `blender-export-pipelines` y `blender-asset-qa`. [Repositorio de Blender Skills](https://github.com/EL4CTEO/blender-skills)
5. Repetir la primera prueba del equipo en un archivo de ensayo. Pedir al MCP un material de madera de Poly Haven, aplicarlo a un cubo con UV, cambiar la escala del mapeado y confirmar en vista de material que cambia el tamaño de las vetas. El original se guardó como `Cubo Poly Haven.blend`. Para el pupitre se usó roble como base, con una veta simplificada a lo largo del tablero y bisel de 8 mm.

### Entrega de una pieza nueva

Empezar por `blender-core`. Para muebles, consultar `blender-hardsurface-modeling`; para paredes y piezas repetibles, `blender-environment-kits`. Usar `blender-stylized-npr` para el acabado y `blender-retopology-uv` cuando un dibujo, una veta o un texto deban conservar su orientación. Se ha trabajado tanto con el MCP en Blender abierto como con Blender en segundo plano para lotes de FBX y renders.

Guardar el editable, los FBX independientes y la carpeta `Texturas` juntos. El estante conserva nueve accesorios recolocables; la silla con mochila tiene su propia variante. Mantener la escala en metros, el origen de apoyo o bisagra y las rutas de imágenes relativas. Aplicar `blender-asset-qa` y `blender-export-pipelines`. Reimportar los FBX en una escena vacía, revisar las texturas y mostrar al equipo una vista del resultado. Registrar por separado la comprobación en Unity.

**Ante un modelo gris en Unity.** En el pupitre Toon había un material URP/Lit asignado, pero su `Base Map` estaba vacío. Se vinculó el atlas `T_Pupitre_Aula_02_Toon.png`. En el pupitre Taller se preparó la textura de roble y se asignaron materiales URP distintos al tablero y al bastidor azul porque las rampas del shader de Blender requerían una conversión. Ambos modelos se comprobaron en el editor. Estos materiales están en `Assets/_Balatruc/Art/Environment/Colegio/Pupitres`. Los renders de la galería corresponden al trabajo en Blender.

**Primer encargo para otra IA.** «Lee esta guía y la casilla que te indique. Usa la referencia visual y el mobiliario existente para proponer las dimensiones. Crea la pieza en una carpeta propia, conserva las partes que debamos mover en Unity y entrega el editable, los FBX, sus texturas y una vista del FBX reimportado. Indica qué has podido comprobar en Unity».


## Punto de partida

| Patrón visual | Composición para la cámara del juego |
|---|---|
| Pasillo interior | Recorrido lateral con decorado 3D. Colocar las puertas en los extremos y alternar paredes ciegas y ventanas al fondo. Dejar libre el recorrido horizontal del niño. |
| Pasillo exterior | Camino lateral de recreo. Proponer un murete bajo, una valla y arbolado a distintas profundidades, compartiendo colores y motivos con la sala de patio. |
| Sala interior de aula | Espacio jugable con profundidad y cámara elevada. Tomar el aula toon de referencia para distribuir el frente docente, los ventanales y las filas o islas de pupitres. Biología, laboratorio, artes y música son variantes de esta familia. |
| Sala exterior de patio | Espacio abierto con profundidad y accesos de sala. Usar la pista como superficie transitable, con bancos, árboles y canasta en el perímetro. La ilustración vista por el ventanal sirve como referencia visual. |

### Biblioteca disponible en el proyecto

Los FBX del colegio se encuentran en [Environment/Colegio](../_Balatruc/Art/Environment/Colegio). El pupitre está en [Pupitres](../_Balatruc/Art/Environment/Colegio/Pupitres), las sillas infantiles en [Sillas](../_Balatruc/Art/Environment/Colegio/Sillas) y la primera pizarra en [Pizarras](../_Balatruc/Art/Environment/Colegio/Pizarras). Los editables se conservan en `Personal/Blender`.

**Prefabs del 12 de diciembre de 2026.** Para montar una escena, usar [Environment/Colegio](../_Balatruc/Prefabs/Environment/Colegio) y elegir Arquitectura, MaterialEscolar, Mobiliario, Pared o Pizarras. Los cofres se encuentran en [Compartido/Cofres](../_Balatruc/Prefabs/Environment/Compartido/Cofres). La mesa familiar, las cartas, las islas y los marcos del sueño están en [Dream](../_Balatruc/Prefabs/Environment/Dream). Al reorganizar recursos desde Unity, conservar los GUID y revisar las rutas escritas directamente en los scripts de editor.

En [Rooms/Colegio](../_Balatruc/Prefabs/Rooms/Colegio), las aulas 01 y 02 miden 10 × 8 m. El prefab `Room_Aula_Basica_03` amplía el FBX a 20 × 12 m en Unity. Tiene dos grupos de 12 puestos, cuatro filas a 2,16 m entre centros, mobiliario a escala uniforme 1,1 y 58 colisiones de mobiliario. El perchero y la librería ocupan la pared norte. Los objetos pequeños sobre las mesas comparten la colisión del mueble. Los volúmenes de bloqueo de mesas, sillas y papelera llegan a 1,12 m para evitar que la cápsula del niño trepe por el borde. Al mover un mueble, desplazar también su caja en `Mobiliario_24`. El reloj está centrado sobre el acceso norte y el calendario va a la derecha de la pizarra.

El catálogo de prueba usa el prefab 03. Cada conexión abierta muestra la hoja girada 88° hacia dentro y la placa hacia el exterior. La colisión de la hoja está en `Hoja_Bisagra` y gira con ella. Una conexión cerrada u oculta se cubre con pared ciega. La cámara sigue al niño en perspectiva con el suelo y la altura del muro norte como referencias. Comprobar la circulación entre sillas y el regreso desde los pasillos tras modificar la distribución.

**Importación del 10 de diciembre de 2026.** Unity 6000.3.24f1 importó 72 FBX nuevos y 68 imágenes nuevas. Se crearon 125 materiales URP/Lit externos y se verificaron los 349 remapeos y las 1769 asignaciones de material en los renderizadores. Estos FBX ya tienen sus materiales extraídos y vinculados. Las imágenes idénticas se comparten por referencia, incluidas las que ya tenía el proyecto. Para cambiar el aspecto de una sola variante, duplicar su material antes de editarlo.

| Familia disponible | Qué usar al montar una variante |
|---|---|
| Aula básica | [Aula_Basica_03](../_Balatruc/Art/Environment/Colegio/Aula_Basica_03) contiene dos islas de nueve pupitres y cuatro reservas cardinales. Las versiones 01 y 02 conservan las composiciones anteriores. |
| Arquitectura | `Esquina_Aula_01/Piezas_FBX` contiene suelo, pared, marco, puerta, placa, ventana, alféizar y planos del patio. En las reservas de la sala encajan `Modulo_Puerta_Aula_01` y `Modulo_Pared_Ciega_Aula_2m`. |
| Ventanas | [Fondos_Ventana_Aula_02](../_Balatruc/Art/Environment/Colegio/Fondos_Ventana_Aula_02) contiene las vistas revisadas de cancha, huerto y barrio. Cada FBX lleva tres planos. La serie anterior sigue disponible para reproducir el aula 02. La pista jugable del recreo sigue pendiente. |
| Puestos y almacenamiento | Pupitre Toon, silla infantil con o sin mochila, mesa y silla docente, estante bajo con carpetas y cajas, librería alta y perchero. La librería tiene un FBX vacío y cinco libros individuales. El perchero tiene cinco anclajes y tres prendas independientes. |
| Paredes y frente de clase | Corcho con papeles, calendario con hoja intercambiable, reloj con agujas independientes y pizarra con fecha, ejercicio, borrador y tres tizas. |
| Objetos sueltos | Caja de baraja, tres cuadernos, tres lápices, estuche, cuatro libros de texto, cinco hojas cuadriculadas y papelera con bola de papel separada. |

Las casillas marcadas identifican piezas disponibles para composición. La revisión de escala, circulación, apertura de puertas y transparencia desde la cámara de juego se registra por separado tras probar la sala en Play Mode.

**Procedencia.** El GDD sitúa coleccionistas en el aula y distingue la mesa de duelo, el contenedor de recompensa, el puesto de intercambio, el evento de conversación y la salida de piso. El kiosco es la forma que propone el equipo para el puesto. Su toldo, sus materiales y las piezas de exposición que se describen abajo son propuestas de arte. La guía de objetos expresa los precios en garbanzos. [GDD, apartados 7.3 y 9.1](GDD_Balatruc.md) · [Guía de objetos](Objetos_Guia.md)

## Criterios para modelar la colección

- **Escala y cámara.** Usar el pupitre, la silla y el niño como referencias. Ensayar primero las siluetas desde la cámara oblicua de exploración y después desde la cámara de mesa si el objeto va a verse durante un duelo. Un mueble alto funciona mejor al fondo o en el lateral que entre el niño y la cámara.
- **Color y superficie.** Partir del azul de la estructura del pupitre, la madera de veta larga y el crema del papel. Reservar un acento por familia, como teja, mostaza o salvia. Pintar las manchas de luz y desgaste en masas grandes. Conservar el contraste fuerte para el punto de interés de la sala. [Paleta y señales del colegio](DesignSystem_Balatruc.md)
- **Piezas que encajan.** Medir el vano y las conexiones de la sala de prueba antes de fijar medidas del kit. Hacer coincidir suelo, pared y carpintería en una misma retícula. Situar el pivote de los objetos de sobremesa en la base, el de las hojas móviles en la bisagra y el de los módulos de pared en un extremo común.
- **Gráfica y variantes.** Dar volumen al canto y a los pliegues que cambian la silueta. Resolver tinta, costuras, horarios y dibujos con imágenes intercambiables. Probar cualquier palabra corta en el FBX tanto de frente como en oblicuo, especialmente sobre tela curva. La inscripción debe caber con margen.
- **Montaje.** Entregar accesorios recolocables separados de su soporte. Para variantes que solo cambian la impresión basta una textura alternativa. En el caso de paredes y fondos compartidos interesa poder apagar el tramo delantero o el techo para proteger la vista del jugador.
- **Señales jugables.** Reservar las flechas de ruta, la línea roja de límite y la carta de interacción para sus usos documentados. Colocar los dibujos escolares con un lenguaje distinto. Separar visualmente los objetos de premio de la papelería que decora los pupitres. [GDD, apartados 9.1 y 10.3](GDD_Balatruc.md)
- **Referencia visual.** Tomar del referente la economía de formas que comenta el equipo y la idea del exterior pintado por capas. Diseñar ilustraciones, objetos y distribución propios, ligados a los materiales ya presentes en Balatruc. [Toon Classroom School Scenario](https://sketchfab.com/3d-models/toon-classroom-school-scenario-73b766c8762b49a181a40e88236336a9)

## Orden sugerido

1. Abrir la composición `Aula_Basica_03` en una escena de prueba. Probar una salida abierta y otra cerrada mediante el catálogo de prueba y recorrer con el niño los pasos entre los pupitres.
2. Probar el perchero junto a la entrada y la librería alta contra una pared lateral o trasera. Comparar desde la cámara del juego cuánto ocultan al niño y a los puntos de interacción.
3. Probar el kiosco y la mesa de duelo con la cámara y el espacio de interacción. Elegir después una primera especialidad para validar cuánto cambia el aula con tres o cuatro piezas.
4. Escoger del resto del catálogo según las salas que vayan entrando en el nivel. Las recetas del final permiten reutilizar el mismo conjunto sin repetir su composición.


## Aula

Esta sección reúne el kit arquitectónico común y las variantes de aula. Las secciones de pasillo y patio remiten a estas casillas cuando se aprovecha una pieza existente.

### Envolvente y carpintería

- [x] **Paño de linóleo del aula.** Disponible en `01_Suelo.fbx`.
- [x] **Baldosa de reparación.** Preparar una variante del linóleo arena para romper la repetición junto a la entrada.
- [x] **Suelo de taller o laboratorio.** Usar la misma dimensión exterior del suelo común, con losetas gris verdoso y juntas más anchas. Concentrar las pequeñas marcas bajo mesas de trabajo para que el pasillo conserve una lectura limpia.
- [x] **Panel ciego de acceso de 2 m.** Cierra las reservas cardinales de la sala con el mismo perfil que el módulo de puerta.
- [x] **Tramo de pared ciega.** Módulo de 4 m con yeso crema, franja salvia y rodapié. El FBX independiente `12_Pared_Ciega` enlaza con la pared de ventana. Encaje comprobado en Blender desde una vista lateral. La prueba en el pasillo de Unity queda pendiente.
- [x] **Esquina interior y remate exterior.** Hacer coincidir las dos franjas de pintura al doblar la esquina. Redondear el canto expuesto con el mismo bisel del mobiliario y comprobar que el encuentro no deja ver el exterior.
- [x] **Rodapié y terminal.** Perfil bajo y oscuro con una cara superior que recoja luz. Incluir tramo recto, encuentro en esquina y terminación junto al marco de puerta para evitar cortes en mitad de un vano.
- [x] **Techo modular.** Reutilizar los tramos marfil de 4 × 5 m y las placas de 2 × 1 m de `Techo_Pasillo_01`.
- [x] **Pilar o resalte de pared.** Una pilastra estrecha con la pintura inferior alineada a la pared sirve para rematar dos paños o señalar el rincón del profesor. Darle sección suficiente para que la luz dibuje un canto reconocible.
- [x] **Vano y marco de puerta.** El módulo de 2 m reúne el paño y el cerco. Se coloca en cualquiera de las cuatro reservas del aula.
- [x] **Hoja de puerta del aula.** La hoja cerrada gira desde `Hoja_Bisagra`. Pendiente comprobar el barrido con el personaje en Unity.
- [x] **Manilla y placa.** Palanca corta en azul oscuro o latón mate, con roseta de dos tornillos pintados. Montar las dos caras sobre la hoja para que se vea completa tanto desde el aula como desde el pasillo.
- [x] **Umbral de puerta.** Una tira de madera o metal enrasada une dos pavimentos. Dejar visible el cambio de suelo y ajustar el ancho al marco para que el personaje atraviese la junta sin escalón.
- [x] **Placa de aula.** La cartela del pasillo está disponible como `05_Placa_Aula.fbx` y forma parte del módulo con puerta.
- [x] **Ventanal del kit escolar.** Vano, carpintería y alféizar independientes en el kit del pasillo.
- [x] **Variantes de ventanal sencillo y doble.** Dividir en vano sencillo y doble, con travesaño grueso y junquillos discretos. Compartir altura de alféizar y permitir concatenar módulos para iluminar una pared larga sin repetir una ventana idéntica.
- [x] **Hoja de ventana practicable.** Fabricar una hoja con pestillo visible, bisagra lateral y variantes cerrada o ligeramente abierta. Mantener el cristal muy poco saturado para distinguir el perfil y conservar la vista del patio.
- [x] **Alféizar.** Repisa independiente `08_Alfeizar.fbx` del kit de ventana.
- [x] **Estor enrollable.** Tubo superior, tela con caída plana y listón inferior que marque el peso. Preparar dos longitudes sobre el mismo soporte para alternar ventanas soleadas y sombreadas.
- [x] **Cortina recogida.** Dos o tres pliegues de tela gruesa sujetos por una cinta teja. Dejar la barra aparte y prever una pieza para cada lado, útil en música, lectura o un aula más antigua.

### Luz, instalaciones y vistas exteriores

- [x] **Luminaria lineal de techo.** `ENV_Fluorescente_Doble_01` tiene carcasa crema y tubos emisivos. La iluminación de la escena se ajusta aparte.
- [x] **Lámpara suspendida de taller.** Campana esmaltada grande con interior crema y cable de longitud ajustable. Colocarla sobre la mesa compartida de artes, alta suficiente para que la pantalla no tape a los alumnos.
- [x] **Interruptor y enchufe.** Dos placas de la misma familia de plástico marfil, una con tecla grande y otra con dos tomas simplificadas. Distribuirlas junto a puerta y mesa docente a alturas diferenciadas.
- [x] **Radiador bajo ventana.** Reutilizar `ENV_Radiador_Pasillo_01` con soportes de pared, tuberías y válvula. En el pasillo el pivote queda a 0,50 m del suelo.
- [x] **Rejilla de ventilación.** Marco cuadrado con cinco lamas anchas y fondo oscuro. Integrarla alta en una pared ciega, con una versión alargada que pueda aparecer sobre un armario.
- [x] **Altavoz de avisos.** Caja pequeña con esquinas redondeadas, tela frontal en dos tonos y soporte inclinado. Situarlo sobre la puerta y agrupar la rejilla en manchas para evitar vibración a distancia.
- [x] **Fondo exterior lejano.** Las vistas de cancha, huerto y barrio incluyen un plano lejano con suelo y entorno.
- [x] **Fondo exterior intermedio.** Cada vista tiene un plano intermedio con el motivo principal, alineado con el terreno.
- [x] **Capa exterior próxima.** El primer plano de cada vista se puede colocar o desactivar por separado.

### Mobiliario, almacenaje y entrada

- [x] **Perchero mural.** Listón de roble con cinco ganchos. Usar `Perchero_solo` para componer la fila o el conjunto vestido como ejemplo.
- [x] **Prendas independientes del perchero.** Parka salvia, chubasquero ocre y abrigo marino con pivote en la presilla.
- [x] **Abrigo infantil con capucha.** Construir hombros elevados por el gancho, mangas caídas de distinta longitud y dos pliegues grandes bajo la capucha. Usar acolchado en bandas anchas y variantes teja y azul noche.
- [x] **Chaqueta fina colgada.** Darle cuerpo más estrecho que al abrigo y un bolsillo grande descentrado. Preparar una manga doblada y otra suelta para variar la fila sin cambiar siempre el color.
- [x] **Bufanda y gorro.** Crear dos accesorios independientes, con una lazada que pueda abrazar el gancho y un gorro de borde vuelto. Un par de bandas de color en la textura bastan para sugerir punto.
- [x] **Banco de cambio.** Asiento de listones con bastidor metálico azul a la altura de un niño. Ajustar el largo al perchero y reservar hueco inferior para zapatos o una bolsa.
- [x] **Casillero abierto.** Una cuadrícula poco profunda con huecos individuales y tiradores de etiqueta intercambiables. Hacer que en un hueco quepa la mochila existente y conservar varios vacíos al componer la entrada.
- [x] **Librería alta.** Mueble de cuatro niveles y 1,83 m de alto. El conjunto lleva 38 ejemplares independientes de cinco títulos y tiene versión vacía.
- [x] **Sujetalibros.** Pareja de escuadras de chapa doblada con silueta triangular y pintura mostaza. Separar las dos manos para contener desde tres ejemplares hasta una balda casi llena.
- [x] **Expositor frontal de lectura.** Mueble bajo escalonado con dos canales donde las portadas miren hacia la cámara. Dar al labio la altura justa para sujetar los libros sin tapar sus ilustraciones.
- [x] **Armario de puertas altas.** Volumen alto bicolor con tiradores grandes y zócalo retranqueado. Separar puertas y baldas para reutilizar la carcasa en un aula normal, el taller o la sala de material.
- [x] **Mesa docente.** Mesa con faldón frontal y cajonera lateral. Disponible en `Mesa_Profesor_Aula_01`.
- [x] **Silla docente.** Respaldo alto y asiento verde salvia a escala de la mesa docente.
- [x] **Mesa de grupo.** Mesa rectangular que permita reunir cuatro sillas existentes, con travesaño que deje sitio a las rodillas. Una composición en isla cambia el ritmo del aula conservando los mismos accesorios.
- [x] **Carrito auxiliar.** Dos bandejas con reborde, asa curva y cuatro ruedas de goma grandes. Entregarlo vacío para que hoy lleve material de arte y en otra sala sirva para instrumentos de ciencias.
- [x] **Archivador de cajones.** Cuerpo de chapa baja con dos frentes apilados, uñero y portaetiquetas. Dejar un cajón ligeramente saliente como variante que se pueda orientar fuera de la zona de paso.
- [x] **Biombo de exposición.** Tres paneles plegables con pies anchos y bisagras visibles. Alternar caras de fieltro y láminas impresas para separar un rincón de lectura sin cerrar toda la visión de la sala.
- [x] **Papelera de aula.** Papelera y bola de papel en dos FBX para situarlas juntas o por separado.
- [x] **Contenedores de reciclaje.** Compartir la carcasa y diferenciar tapas por abertura circular o ranura y por pictograma, además del color. Colocarlos en pareja junto a la puerta o al fregadero de artes.

### Frente de clase, pared y material cotidiano

- [x] **Calendario mural.** Calendario de pared con hoja del mes independiente.
- [x] **Póster didáctico.** Lámina vertical de papel mate con una ilustración dominante y un título corto. Preparar un diseño de estaciones, otro del sistema solar y otro de mezcla de colores para la misma malla.
- [x] **Cuadro enmarcado.** Marco sencillo de madera, paspartú claro e ilustración propia del barrio o el patio. Una segunda lámina de paisaje permite vestir el rincón de lectura con otra atmósfera.
- [x] **Reloj analógico.** Reloj de pared con agujas separadas para ajustar la hora.
- [x] **Horario semanal.** Tabla de cinco columnas con bloques de color y una leyenda breve. Colgarlo junto a la entrada o sujetarlo al corcho existente, con margen suficiente para que la cuadrícula no tiemble a distancia.
- [x] **Mapa escolar enrollable.** Lienzo con masas de tierra y agua en tres tonos, listón inferior y tirador central. Modelar barra y papel por separado para colgarlo sobre la pizarra en una variante de geografía.
- [x] **Guirnalda de trabajos.** Cordón ligeramente vencido con pinzas gruesas y cuatro puntos para colgar dibujos individuales. Cambiar orden, orientación y número de hojas para que dos aulas parezcan de grupos distintos.
- [x] **Borrador de pizarra y tizas.** Borrador y tizas azul, blanca y ocre en FBX individuales dentro de `Pizarra_Clase_02`.
- [x] **Plantilla de escritura en pizarra.** Fecha y ejercicio sencillo disponibles como piezas independientes.
- [x] **Regla y escuadra de pared.** Siluetas de madera miel con agujero para colgar, graduaciones agrupadas y cantos azul oscuro. Darles pivotes independientes para apoyarlas en la pizarra o guardarlas en el armario.
- [x] **Hoja cuadriculada suelta.** Dos intensidades de cuadrícula en hojas individuales. Una versión doblada puede añadirse más adelante.
- [x] **Hoja con dibujo infantil.** Tres hojas sueltas con dibujos de árbol, casa y recreo.
- [x] **Pila de fichas corregidas.** Bloque fino con cantos escalonados, primera hoja separada y dos marcas de lápiz de color. Girar ligeramente la cubierta permite usar la misma pila en mesa docente o bandeja.
- [x] **Bandejas de entrega.** Dos bandejas apilables de plástico, abiertas por delante con esquinas levantadas. Dejar un hueco de mano visible y colocar las fichas como contenido independiente.
- [x] **Registro del profesor.** Carpeta abierta con anillas, cuadrícula de asistencia y separadores de color. La página puede mostrar iniciales inventadas y casillas, suficiente para reconocer el uso desde la mesa.
- [x] **Portalápices.** Vaso de sección hexagonal o bote reutilizado con faja de papel pintada. Dimensionar la boca con los lápices existentes y dejar libre el interior para cambiar su número e inclinación.
- [x] **Sacapuntas de sobremesa.** Carcasa redondeada de metal, manivela lateral y depósito ahumado pintado en dos tonos. Preparar el pivote en la base para fijarlo al borde de la mesa docente.
- [x] **Goma y regla corta.** Goma gastada con funda de cartón a dos tintas y regla con marcas cada centímetro. Son piezas independientes para equilibrar la composición de una ficha sin llenar todo el tablero.
- [x] **Tijeras escolares y pegamento.** Mangos de tijera redondos, puntas romas y bote de pegamento con tapón nervado. Exagerar un poco los aros y la tapa para reconocer ambos objetos al lado del estuche.
- [x] **Carpeta de gomas.** Cartón mate con dos esquinas sujetas por elástico y un lomo delgado. Se puede dejar plana bajo fichas o de canto en el casillero, diferenciándola de los archivadores del estante.
- [x] **Cantimplora y fiambrera.** Botella corta con tapón roscado y caja con dos cierres grandes, ambas del tamaño de la mochila. Separarlas para sugerir recreo en algunos pupitres sin convertirlo en el tema de toda el aula.

### Biología y rincón de naturaleza

- [x] **Mesa de observación.** Encimera clara con bandeja central extraíble y dos puestos enfrentados. Dejar el frente despejado para que el microscopio y las muestras sean visibles por encima de las sillas.
- [x] **Microscopio escolar.** Construir una base pesada, un brazo curvo y un tubo ocular inclinado que formen una silueta clara. Pintar objetivos en tres bandas de color y separar la caja de portaobjetos.
- [x] **Lupa con soporte.** Aro ancho con mango oscuro y pie opcional para sobremesa. Representar la lente con un brillo pintado sencillo que conserve el contorno incluso sobre una hoja clara.
- [x] **Herbario prensado.** Carpeta abierta con una hoja de árbol de gran tamaño, dos tiras de papel y etiqueta manuscrita corta. Preparar tres especies de siluetas distintas para alternarlas en mesa y pared.
- [x] **Semillero de clase.** Bandeja de seis celdas, tierra en pequeños montículos y plantones de dos alturas. Separar las plantas de la bandeja para montar estados recién sembrado, brotado y crecido.
- [x] **Maceta de observación.** Tiesto de barro con plato, una planta de hojas anchas y una varilla de medir. Usar una segunda silueta de helecho para variar ventanas y rincones sin multiplicar materiales.
- [x] **Maqueta de una célula.** Media esfera seccionada sobre base baja, núcleo grande y unos pocos orgánulos con colores distinguibles. Hacerla legible como maqueta pintada a mano con el título en la peana.
- [x] **Torso anatómico escolar.** Busto compacto sobre poste de madera con órganos simplificados por masas de color. Cuidar la silueta de hombros y base para que desde la puerta se lea como material didáctico.
- [x] **Caja de minerales.** Bandeja de madera con seis alojamientos crema y piedras de perfiles facetados diferentes. Mantener las muestras separadas para enseñar una fuera de la caja junto al cuaderno de observación.
- [x] **Terrario de observación.** Recipiente bajo con marco fino, tapa ventilada y sección de tierra, roca y rama. Priorizar el contenido pintado y reservar los reflejos para las esquinas del cristal.

### Laboratorio escolar

- [x] **Banco de laboratorio.** Encimera oscura con borde claro y módulos bajos resistentes. Resolver un tramo seco y otro con hueco de pila, de modo que el mismo banco sirva para dos prácticas distintas.
- [x] **Taburete de prácticas.** Asiento circular en madera miel, estructura tubular azul y aro reposapiés. Ajustar la altura al banco y probar que varias unidades recogidas debajo no saturen el plano inferior.
- [x] **Pila y grifo de laboratorio.** Cubeta profunda de porcelana con desagüe pintado y cuello de grifo alto. Situar el pivote del conjunto en el borde de encastre para colocarlo en el módulo húmedo.
- [x] **Gradilla de tubos.** Soporte de dos niveles con perforaciones grandes y base maciza. Entregar tubos vacíos y con nivel de color como accesorios individuales, reconocibles por el borde superior.
- [x] **Matraces y vasos de medida.** Preparar tres siluetas, cónica, redonda y cilíndrica, con pocas marcas grandes. Pintar nivel y reflejo como bandas simples para evitar que varios recipientes juntos se confundan.
- [x] **Balanza escolar.** Base ancha y dos platillos colgantes en un brazo horizontal, con pesas grandes agrupadas aparte. Su silueta simétrica funciona al fondo de la sala y admite una versión ligeramente inclinada.
- [x] **Gafas y bandeja de prácticas.** Montura azulada de una pieza con cinta gruesa, apoyada sobre bandeja blanca de esquinas curvas. Separar ambas para que unas gafas puedan quedar olvidadas en un taburete.
- [x] **Modelo molecular.** Esferas de tres colores unidas por varillas cortas y gruesas en una composición asimétrica. Apoyarlo sobre peana discreta para reconocerlo junto a matraces sin confundirlo con fichas de juego.
- [x] **Carrito de material limpio.** Reutilizar el carrito común con una cesta perforada y un escurridor de varillas redondeadas. Crear solo los insertos específicos y comprobar que las piezas quedan dentro del borde.
- [x] **Delantal de laboratorio.** Bata clara con bolsillos amplios y puños azulados, colgada por la nuca del perchero común. Resolver el volumen con pocos pliegues y evitar blancos tan luminosos como la señal de interacción.

### Artes plásticas y taller

- [x] **Caballete infantil.** Trípode de madera con repisa regulable y pinza superior grande. Preparar lienzo aparte para montar versiones vacía, con boceto y terminada en el mismo rincón.
- [x] **Lienzo en proceso.** Cartón entelado con una naturaleza muerta dibujada a grandes manchas y zonas de preparación visibles. Reutilizar la composición como trabajo terminado cambiando la imagen del frente.
- [x] **Paleta de pintura.** Tabla oval de canto biselado con agujero para el pulgar y cinco manchas de témpera en relieve bajo. Preparar una versión limpia para el armario y otra usada para la mesa.
- [x] **Pinceles de clase.** Crear brocha plana, pincel redondo y pincel fino con mangos de diferente largo. Engrosar la unión metálica y reunirlos en el portalápices existente cuando hagan falta como grupo.
- [x] **Tarros de témpera.** Tarros bajos con tapa de rosca, etiqueta ancha y una gota seca cerca del borde. Compartir la forma entre colores y dejar una tapa suelta junto a la paleta.
- [x] **Tendedero de secado.** Bastidor estrecho de bandejas horizontales con separación visible entre niveles. Reutilizar los dibujos sueltos y dejar algunas baldas vacías para que se entienda cómo se introduce cada hoja.
- [x] **Rollos de papel continuo.** Cilindros crema y kraft con núcleo oscuro visible y una punta desenrollada. Hacer un rollo tumbado y un soporte sencillo para varios en vertical junto al armario.
- [x] **Busto o jarra para dibujo.** Forma de yeso mate en crema, con asa curva o perfil facial muy simplificado. Montarla sobre un cubo de exposición para que el aula parezca preparada para una clase de observación.
- [x] **Barro y tabla de modelado.** Tabla de madera manchada con una pequeña vasija irregular y una pieza a medio hacer. Mantener las tres piezas separadas para repartir fases del ejercicio entre las mesas.

### Matemáticas, física y tecnología

- [x] **Ábaco de sobremesa.** Bastidor de madera con varillas anchas y cuentas grandes en dos colores. Agrupar cuentas en posiciones desiguales para que se lea una operación incluso sin números impresos.
- [x] **Sólidos geométricos.** Prisma, esfera, cono y pirámide de madera pintada con la misma escala de base. Permitir colocarlos individualmente en mesa o reunirlos sobre una bandeja con sus siluetas dibujadas.
- [x] **Geoplano.** Tablilla cuadrada con una matriz de clavijas bajas y gomas de colores formando dos polígonos. Preparar la goma como variante gráfica y limitar el contraste de la retícula.
- [x] **Péndulo didáctico.** Soporte en U, cuerda gruesa y esfera mostaza sobre base estable. Alinear el pivote de la cuerda con el eje superior para dejarlo vertical o ligeramente desplazado.
- [x] **Juego de engranajes.** Tres ruedas dentadas grandes de colores sobre panel de madera con manivela visible. Modelar dientes anchos y diferenciar tamaños para que la relación se entienda desde lejos.
- [x] **Circuito escolar de demostración.** Tablero con símbolos grandes, bombilla de cúpula y cables trazados en curvas de color. Dar volumen solo a los componentes principales y una marca dibujada que una visualmente el recorrido.
- [x] **Ordenador de aula.** Monitor de marco grueso, teclado compacto y ratón con cable corto. Separar las tres piezas y usar una pantalla con gráfica propia de alto contraste para un puesto docente o de tecnología.
- [x] **Proyector y pantalla.** Proyector compacto sobre soporte de techo y pantalla enrollable con contrapeso. Entregarlos separados para que el aula pueda estar en exposición, con la pantalla bajada, o en trabajo de mesa.

### Lengua, geografía, historia y lectura

- [x] **Globo terráqueo.** Esfera de continentes simplificados, aro inclinado y base pesada. Usar azul desaturado y tierra en dos tonos para leerlo sobre la librería y permitir girar el globo independientemente.
- [x] **Maqueta de relieve.** Base rectangular con capas escalonadas de cartón para montaña, río y llanura. Cambiar la orientación al colocarla y reservar una esquina libre para una leyenda de tres muestras.
- [x] **Línea del tiempo.** Tira horizontal modular con tres hitos ilustrados y fechas grandes en tarjetas separadas. Colocarla sobre la pared del fondo o dividirla entre dos paneles de exposición.
- [x] **Réplica de cerámica histórica.** Pequeña vasija pintada sobre peana con cartela crema. Construir el asa y el cuello como rasgos de silueta y reutilizar el lenguaje gráfico del libro de Historia.
- [x] **Atril de lectura.** Dos tablillas inclinadas y labio frontal que sujete el libro abierto. Hacer una versión de sobremesa y usar la madera de la librería para que ambas piezas parezcan del mismo rincón.
- [x] **Libro de lectura abierto.** Modelar dos bloques de páginas curvadas unidos en el lomo. Preparar una doble página con cuento ilustrado y otra con poema breve, legibles como composiciones aunque la cámara no alcance la letra pequeña.
- [x] **Tarjetas de palabras.** Rectángulos de cartulina crema con palabra grande y pequeño dibujo propio. Dejar tres o cuatro grupos que formen frases distintas y se puedan repartir sobre una mesa de trabajo en equipo.
- [x] **Cojín de lectura.** Almohadón plano de esquinas hundidas y costura perimetral en contraste suave. Variar forma cuadrada o redonda y colocarlos bajo la librería junto a una alfombra de borde ancho.

### Música y otras aulas posibles

- [x] **Atril de partituras.** Bandeja inclinada con ranuras grandes sobre mástil de tres patas. Dar a la partitura su propia gráfica y reservar altura para que el alumno sentado pueda verla.
- [x] **Xilófono escolar.** Caja de madera con láminas de colores y dos baquetas de cabeza redonda separadas. Dibujar solo las notas principales para reconocer el instrumento a la distancia de exploración.
- [x] **Pandero y maracas.** Aro de madera con parche cálido y pocas chapas metálicas, más un par de maracas de mango corto. Funcionan encima del estante y en una cesta de instrumentos.
- [x] **Teclado de clase.** Carcasa gris azulada, teclas en grupos reconocibles y soporte en X separado. Componerlo junto a la pared lateral con una silla común y una partitura intercambiable.
- [x] **Cesta de material de movimiento.** Contenedor abierto con pelota blanda, conos bajos y cuerda enrollada como piezas separadas. Sirve de transición entre aula y patio o para un patrón de psicomotricidad.
- [x] **Estación de construcción.** Bandeja con bloques geométricos de madera y un pequeño puente montado como muestra. Reutilizar piezas sueltas de tres colores para crear puestos distintos de trabajo cooperativo.

## Pasillo interior

**Integración del 14 de diciembre de 2026.** [Corridor_Pasillo_Interior_02](../_Balatruc/Prefabs/Rooms/Colegio/Corridor_Pasillo_Interior_02.prefab) mide 24 × 5 m. El lote incluye 55 FBX con sus 55 prefabs de entorno, 54 texturas y 54 materiales URP externos. La arquitectura reutiliza materiales del colegio. Se verificaron 126 remapeos y tres vistas del prefab en el editor. El catálogo activo sigue sin cambios.

- [x] **Arquitectura de 24 m.** Seis tramos de techo, dos ventanales con fondos por capas, puertas en los extremos y dos disparadores de salida.
- [x] **Mobiliario.** Banco, fuente de agua, cinco módulos de taquillas y dos radiadores. Conservar espacio para personajes junto al corcho y los bancos.
- [x] **Material escolar.** Ocho mochilas independientes en cuatro colores y dos posturas. La composición utiliza dos.
- [x] **Pared.** Tres carteles, tres dibujos, extintor con soporte y señal, placas de aula, flechas y salidas. En Unity, `CorridorSignage` coloca las flechas, las placas numeradas de aula y la salida solo sobre puertas hacia el patio. Al crear un prefab de sala, elegir `Sign Destination` en `RoomController` y asignar `Corridor Plate` solo si tiene una placa propia.
- [x] **Prueba jugable.** Seleccionar el prefab en un catálogo de prueba, recorrerlo en ambos sentidos y comprobar encuadre, colisiones, encuentro y regreso a sala con el personaje.

El niño cruza la pantalla de lado. Componer el fondo como una secuencia reconocible desde ambos sentidos: una puerta, un grupo de piezas bajas y un hito alto. Dejar despejados los extremos del recorrido. Reutilizar del aula el linóleo, el rodapié, la pared ciega de 4 m, el ventanal con patio por capas, los cercos, las placas, el radiador y el altavoz. La esquina exportada sirve para ensayar esos encuentros.

### Arquitectura y orientación

- [x] **Hueco de vestíbulo.** Retranquear un paño entre dos pilares del kit para crear un pequeño rellano lateral. Continuar el rodapié por dentro y dejar el suelo al mismo nivel. Reutilizable como antesala de biblioteca.
- [x] **Doble puerta acristalada.** Dos hojas con mirillas altas y barra horizontal de metal azul. Dar a cada hoja su bisagra y reutilizar las proporciones de la puerta sencilla. Sirve también entre el vestíbulo y el patio.
- [x] **Cantonera de protección.** Perfil vertical con esquinas romas y dos bandas de pintura al tono del friso. Encajarlo sobre pilares expuestos sin ensanchar el recorrido. Reutilizable en esquinas de taller.
- [x] **Pasamanos mural.** Tramo recto de madera con soportes oscuros y terminal curvado hacia la pared. Diseñar tramo central y dos extremos para prolongarlo sin duplicar soportes en las juntas.
- [x] **Ventana de conserjería.** Hueco a la altura de un mostrador, con repisa corta y cristal corredero. Colocar una bandeja detrás para sugerir actividad. Puede cerrar un lateral del vestíbulo o del acceso al recreo.
- [x] **Directorio de planta.** Tablero estrecho con dos o tres destinos y pictogramas grandes sobre bandas crema. Orientar el frente a la cámara lateral y cambiar las tarjetas por planta. Reservar las flechas de juego para las rutas reales.
- [x] **Plano escolar de pared.** Dibujar una planta simplificada con bloques por zona y una leyenda breve. Montarla en un marco con cuatro separadores. Una lámina alternativa puede mostrar el plan de distribución del patio.

### Guardar, esperar y exponer

- [x] **Taquillas metálicas.** Usar `Taquillas_Pasillo_01` y `Taquillas_Pasillo_02`. Cada módulo de 1,20 m tiene seis hojas con pivote independiente. La numeración va del 01 al 30.
- [x] **Vitrina mural.** Caja poco profunda con dos baldas y marco de madera miel. Representar el cristal con un reflejo discreto que deje ver los trofeos. Vacía también sirve para minerales o trabajos de artes.
- [x] **Copa y placa de torneo.** Copa ancha de dos asas y placa rectangular sobre peanas independientes. Exagerar la silueta y emplear latón mate. Usarlas en la vitrina o en una mesa del torneo del recreo.
- [x] **Tablero de anuncios del centro.** Componer dos corchos existentes bajo una cabecera común. Crear solo la cabecera y un juego de avisos de excursión, comedor y torneo, con tamaños distintos. El mismo conjunto viste la entrada principal.
- [x] **Buzón escolar.** Caja de chapa azul con ranura crema, tapa inclinada y sobre dibujado en la cara frontal. Apoyarla contra pared a la altura del niño. Cambiar la placa permite usarla para sugerencias de biblioteca.
- [x] **Cesta de objetos perdidos.** Cajón calado bajo un cartel pequeño. Aprovechar la bufanda y el gorro de la colección, dejando parte del interior vacío. Colocarlo al pie de las taquillas o junto a conserjería.
- [x] **Paragüero y paraguas plegado.** Recipiente alto de base pesada con bandeja interior y paraguas de mango curvo independiente. La silueta estrecha funciona al lado de una puerta y bajo el porche exterior.
- [x] **Panel de fotografías de grupo.** Marco corrido con huecos para tres láminas ilustradas de personajes ficticios. Usar masas de color y una fecha grande por lámina. Cambiar el contenido para formar una galería de promociones.
- [x] **Periódico escolar de pared.** Dos páginas grandes sujetas a un carril con pinzas. Dibujar una sola noticia principal y una viñeta en cada edición. El carril también sirve en lengua para exponer relatos.

### Servicios y pequeños hitos

- [x] **Timbre de cambio de clase.** Campana de disco teja y martillo corto sobre placa crema. Situarla alta junto a una puerta, con perfil reconocible de lado. Puede reaparecer bajo el alero del patio.
- [x] **Aplique de pasillo.** Pantalla opalina de media luna con base metálica y reborde azul. Repetirla a intervalos entre vanos para dar ritmo al paseo. La misma pieza cabe en el rellano de biblioteca.
- [x] **Armario de limpieza.** Puerta estrecha con celosía inferior y pictograma de cepillo. Usar la carpintería común y añadir el frente específico. Encaja en una pausa entre taquillas o cerca del laboratorio.
- [x] **Carro de limpieza.** Cubo doble, prensa y mango de fregona recogido en vertical. Hacer del carro una pieza móvil para colocarlo en el retranqueo del vestíbulo sin tapar la silueta del niño.
- [x] **Alfombra de entrada.** Felpudo bajo de fibra tostada con borde oscuro y estrías anchas. Dar al canto un bisel mínimo y colocarlo enrasado junto a la doble puerta. Reutilizable en la salida cubierta al patio.

## Pasillo exterior

Es un recorrido lateral al aire libre. Mantener el suelo transitable en primer término, el cerramiento detrás del niño y la fachada o vegetación a mayor distancia. Reutilizar el banco de patio, el toldo cuando haya tienda y los motivos pintados del ventanal como guía cromática. Los siguientes módulos exteriores sirven también para cerrar el perímetro de la sala de recreo.

### Pavimento y límites

- [x] **Losas de paseo.** Paño de 4 × 4 m de `Patio_Base_01`, con juntas y variación de tono. Reutilizable en el pasillo exterior. Importado en Unity.
- [x] **Bordillo y pieza curva.** Perfil de piedra crema con canto gastado y remate de cuarto de vuelta. Separar recta, curva y terminal para definir parterres o distinguir la zona de paso del recreo.
- [x] **Canaleta de lluvia.** Banda estrecha de rejilla con ranuras agrupadas en la textura. Encajarla entre pavimento y fachada, al mismo nivel del suelo. La versión corta recibe una bajante o remata la fuente.
- [x] **Murete de ladrillo.** `Muretes_Patio_01` incluye tramos de 0,5, 1, 2 y 4 m, esquina a 90° y pilar de remate. Albardilla crema a 0,80 m y pilar a 0,92 m. Reutilizable en pasillo exterior y patio. FBX y texturas preparados en Blender, importados en Unity.
- [x] **Valla metálica azul grisácea.** `Valla_Patio_01` incluye paneles de 0,5, 0,75, 1, 2 y 4 m y postes independientes para murete y pilar. La cuadrícula está modelada en 3D. Siete FBX verificados en Blender, importados en Unity.
- [x] **Portillo peatonal.** Hoja de barrotes con cierre grande y pivote en el poste. Igualar altura y espaciado a la valla. Colocar abierto en un acceso jugable o cerrado cuando delimite el jardín.
- [x] **Valla de barrotes.** Bastidor de metal azul grisáceo con barras de grosor legible en cámara lateral. Compartir postes entre tramos. Encajar tanto sobre el murete como a ras de suelo en el patio.
- [x] **Portillo peatonal de doble hoja.** `Portillo_Patio_01` incluye el conjunto y cuatro FBX por piezas. Hojas de barrotes con pivotes independientes, tirador mostaza y soportes fijos sobre los pilares y postes de la valla. Giro comprobado en Blender. Importado en Unity.
- [x] **Junta entre interior y paseo.** Banda plana que reciba el linóleo a un lado y las losas al otro. Probarla junto al cerco doble para hacer visible el cambio de ambiente sin escalón en el recorrido.

### Fachada y porche

- [x] **Fachada exterior del colegio.** `Fachada_Patio_01` incluye paños ciegos de 1, 2 y 4 m, ventanales de 2 y 4 m con reflejos pintados, acceso de 2 m, hoja con bisagra y cornisas. Conjuntos montados de 4, 16 y 24 m. Verificada en Blender e importada en Unity.
- [x] **Marquesina de entrada.** Cubierta nervada teja de 2,72 m con dos soportes azules. Se coloca sobre la puerta y se puede retirar por separado.
- [x] **Marquesina de paso cubierto.** Cubierta de poca pendiente, frente esmaltado y cara inferior clara. Modularla por crujías para alternar paseo cubierto y descubierto. Reutilizable como zona de espera del recreo.
- [x] **Columna de porche.** Pilar fino sobre dado de piedra con chapa de unión superior. Alinear con la junta de la marquesina y situar la fila detrás del recorrido para conservar visible al personaje.
- [x] **Bajante y codo.** Tubo de pared con dos abrazaderas grandes y salida orientable a la canaleta. Darle el tono de la fachada con una sombra fría para que se lea sin competir con las entradas.
- [x] **Farol de pared exterior.** Pieza independiente de la fachada con visera, difusor crema y soporte azul. Se puede reutilizar en el almacén. La iluminación se configura aparte en Unity.
- [x] **Placa cerámica del colegio.** Componer cuatro azulejos con un motivo propio del centro, por ejemplo una corona de papel. Compartir marco y variar la ilustración para la fachada de acceso y el porche del patio.

### Vegetación y mobiliario de paso

- [x] **Jardinera de obra.** Recipiente rectangular de ladrillo con coronación y tierra hundida. Ajustar el largo al murete y dejar las plantas independientes. Puede separar zona tranquila y pista de recreo.
- [x] **Seto modular.** Tramo de tres alturas y remates izquierdo y derecho en `Vegetacion_Patio_01`. Para reproducir la prueba, separar los centros de los tramos 1,85 m y colocar los remates a 1,28 m del tramo más próximo.
- [x] **Arbustos y plantas bajas.** Arbusto oliva, arbusto verde limón, agave, hierba y helecho en FBX independientes. Alternar alturas a lo largo del camino y en los alcorques.
- [x] **Flores pequeñas.** Margarita, botón de oro, amapola y lavanda independientes. Agrupar por especie delante del seto y dejar huecos entre grupos.
- [x] **Árbol de sombra.** Copas ancha y alta con tronco bifurcado en `Arboles_Bancos_Patio_01`. Girar los ejemplares para variar su silueta y dejar los accesos despejados.
- [x] **Alcorque.** Versión baja de 1,64 m de lado y elevada de ladrillo de 3,10 × 2 m. La mata, el árbol y el banco se pueden colocar por separado.
- [x] **Aparcabicis.** Tres arcos robustos de tubo pintado sobre dos travesaños. Separar el módulo de las bicicletas para alternar ocupación. Ubicarlo tras el portillo o bajo el porche del recreo.
- [x] **Bicicleta infantil aparcada.** Marco de color mostaza, ruedas de radios simplificados y guardabarros ancho. Apoyarla en el aparcabicis con un leve giro de manillar. Una variante de color basta para una segunda plaza.
- [x] **Papelera exterior de listones.** Disponible en `06_Pasillo_Exterior/20_Papelera_Exterior.fbx`. El patio básico reutiliza `ENV_Papelera_Aula_01` junto al banco con escala 1,35 en Blender.

## Patio o recreo

**Continuidad del campus.** La primera entrada fija la fachada. Los portillos hacia otras aulas dan a caminos exteriores. Desde el patio el sendero norte continúa entre vegetación fuera de la vista. Reservar la fachada de destino para el final del pasillo exterior. El patio de 24 × 16 m está conectado al mapa de pruebas.

- [x] **Composición Patio_Basico_24x16_01.** Fachada oeste, portillos norte, este y sur con cierres alternativos, pista, juegos de tiza, bancos, fuente, papelera y arbolado. El fondo combina vegetación por capas y un perímetro rectangular de baldosas. Revisar la escala con el niño en `Recorrido_Patio.blend`.
- [x] **Importación visual del patio.** En `Art/Environment/Colegio/Patio` quedan los módulos y el montaje final. Usar `Prefabs/Rooms/Colegio/Room_Patio_Basico_24x16_01` con los cuatro cierres desactivados de partida y el portillo sur visible. Las piezas independientes están en `Prefabs/Environment/Colegio/Patio`. No añadir los montajes intermedios de Blender.
- [x] **Integración jugable del patio.** Cuatro entradas, fachada según procedencia, colisiones y cierres con murete y valla. En `Sandbox_Map` usar `RoomCatalog_Patio_Test` y la semilla 1234. La primera sala de evento queda al este del aula inicial.
- [x] **Terreno_Modular_4m_01.** Tres céspedes y cuatro tramos de tierra de 4 × 4 m con FBX, materiales y prefabs. Los caminos de entrada, recto e irregular acompañan a los portillos. La curva de 90° queda disponible para otros recorridos.
- [x] **Encuadre panorámico del patio.** Verificar los extremos de la sala y los senderos con la cámara normal y alejada en 16:9, 16:7 y 32:9. Revisar la vegetación, las líneas de la pista y los juegos de tiza.
- [x] **Pasillo exterior 02.** Importados el recorrido de 24 m, los árboles mediterráneos, cipreses, rocas, vegetación silvestre, faroles, tejas y cinco fondos. El prefab de Rooms incluye suelo, salidas, puntos de aparición y encuentro.
- [x] **Fachadas del patio 02.** Conjuntos de 16 y 24 m y actualización de las cuatro orientaciones del patio jugable. La cubierta sur se oculta junto con la fachada.
- [x] **Selección del pasillo exterior.** La primera entrada fija la fachada. Los portillos usan el camino exterior orientado según cada conexión. Comprobados los cuatro puntos cardinales en edición y las transiciones de ida y vuelta en Play Mode con la semilla 1234.

- [x] **Fondo norte por capas.** En el estudio previo `Fondos_Patio_01` de Blender, pradera, sendero de 15,25 m, flores, matorral, arboleda y bosque en FBX independientes con pivote común en el portillo. Los márgenes tienen composiciones distintas y claros de hierba. El fotograma 135 de `Patio_Camara_Salas.blend` muestra el encuadre elegido. En Unity usar las capas recortadas del patio final, sin el bosque distante.
- [ ] **Validar la cámara del patio en Unity.** Mantener la cámara habitual de sala con límite de 3,05 m. Revisar que el camino continúe fuera del encuadre, la interfaz y el disparador de transición.

Es una sala con movimiento en profundidad y accesos de sala. Diseñar la pista como superficie transitable y repartir los objetos altos por el perímetro. Reutilizar del pasillo exterior losas, murete, valla, portillo, árbol, jardinera y papelera. El banco y el kiosco tienen sus casillas en «Piezas de juego del colegio». La canasta pintada tras el ventanal da la referencia de color para su equivalente tridimensional.

### Pista y deporte

- [x] **Suelo de pista deportiva.** `Pista_Teja_10m` en Blender, pavimento liso de 10 × 10 m independiente de las marcas.
- [x] **Líneas deportivas.** `Marcas_Baloncesto_10m`, lámina intercambiable de media pista en crema y ocre.
- [x] **Canasta escolar 3D.** `Canasta_Escolar` con poste acodado, tablero crema y red de rombos. Aro a 2,75 m.
- [x] **Balón de baloncesto.** `Balon_Baloncesto` independiente de 24,4 cm de diámetro.
- [x] **Pelotas de patio.** Preparar un balón de fútbol de paneles grandes y otro de baloncesto con canales oscuros. Mantenerlos independientes para colocarlos en pista, junto a la portería o dentro del contenedor.
- [x] **Portería de recreo.** Marco tubular bicolor con profundidad suficiente para leer la boca desde arriba. Preparar la red como pieza independiente de trama ancha. Puede montarse sola contra un muro o por parejas.
- [x] **Baúl de material deportivo.** Arcón exterior con ventilación, bisagras grandes y tapa que pueda quedar abierta. Dimensionar la boca con el balón. El mismo baúl puede vestir el porche de entrada al recreo.
- [x] **Red baja de juegos.** Dos postes con base y cinta superior de un color desaturado. Usar una malla amplia y modular el ancho para una zona de minivóley. Situarla al fondo del campo cuando pudiera ocultar al niño.
- [x] **Grada baja.** Dos alturas de banco corrido con patas de obra y remates redondeados. Preparar un bloque que se pueda repetir sin duplicar el apoyo central. Probar la altura con el personaje junto al primer escalón.
- [x] **Marcador manual.** Soporte compacto con dos juegos de tarjetas abatibles y números gruesos. Cambiar cifras por textura y orientar la cara al campo. Reutilizable como atrezo de torneo junto al kiosco.

### Juego libre y reunión

- [x] **Rayuela pintada.** Diez números en tiza pastel y piedra independiente en `Juegos_Patio_01`. Reservar 2 × 4 m lejos del eje de las salidas.
- [x] **Tres en raya.** Cuadrícula de 2 × 2 m y marcas X y O separadas. Duplicar las marcas a intervalos de 60 cm para cambiar la partida.
- [x] **Circuito de chapas.** Recorrido de tiza de 4 × 2 m con línea de meta y dos chapas independientes. Los tres juegos son decorativos, sin lógica de minijuego.
- [x] **Mesa de pimpón.** Tablero verde mate con borde crema, estructura pesada y red rígida. Separar palas y pelota para alternar estado libre o preparado. Mantener un claro alrededor que explique cómo se juega.
- [x] **Mesa de merienda.** Tablero de listones anchos con dos bancos laterales sobre bastidor común. Probar la altura con el niño sentado y dejar superficie para reutilizar fiambreras y cantimploras del aula.
- [x] **Rincón de cromos.** Manta corta doblada en un extremo y bandeja plana para apoyar el álbum existente. Situar el conjunto bajo un árbol o en un banco. Reservar la señal de interacción al encuentro que la use.
- [x] **Pizarra mural de patio.** Panel mate con marco resistente a la intemperie y bandeja corta para tizas. Reutilizar las tizas del aula con dibujos grandes de recreo. Montarla en la cara interior del murete alto o la fachada.
- [x] **Cajón de arena.** Marco bajo de traviesas con cantos redondeados, arena más clara que la pista y montículos suaves. Compartir el lenguaje de madera de los bancos. Dejar un lado abierto visualmente hacia la cámara.
- [x] **Cubo y pala de arena.** Cubo troncocónico con asa abatida y pala de hoja ancha, ambos de plástico mate. Colocarlos como piezas sueltas para repartir un juego entre cajón, banco y armario.

### Sombra, agua y mantenimiento

- [x] **Fuente de beber.** `Fuente_Patio_01` tiene pedestal azul, cubeta ovalada con pendiente hacia el desagüe, pulsador y distintivo de gota. La rejilla corta `Rejilla_Fuente` se coloca por separado delante de la base. Probada en Blender junto a la zona de sombra. Importado en Unity.
- [x] **Vela de sombra.** Lona triangular con ligera caída entre tres anclajes y bordes tensos. Dejar los postes independientes y probar la proyección desde la cámara antes de cubrir la zona de bancos.
- [x] **Parterre de huerto escolar.** Bancal bajo con hileras de tierra y tablillas para nombres. Reutilizar plantas del semillero de biología a varias alturas. Formar una esquina tranquila del recreo junto a la valla.
- [x] **Caseta de material.** Volumen compacto con cubierta a una pendiente, doble hoja y pequeño alero. Reutilizar la paleta de la fachada y dimensionar la entrada para el baúl deportivo. Funciona como cierre de fondo.
- [x] **Armario de riego.** Caja exterior baja con puerta acanalada y carrete de manguera independiente. Emplear curvas grandes en la manguera para que se lea desde lejos. También viste un tramo de paseo junto al huerto.
- [x] **Mural de patio.** Ilustración horizontal original dividida en paneles alineables sobre el muro. Elegir un motivo grande, como juegos del recreo pintados por el alumnado. Alternar panel liso e ilustrado para encajar en distintas longitudes.

## Piezas de juego del colegio y kiosco de intercambio

- [x] **Kiosco del recreo.** Propuesta del equipo para la tienda. Empezar por una caseta compacta con ventanilla grande a la altura de los ojos del niño, mostrador bajo de madera miel y paneles pintados azul petróleo. Probar la silueta desde la entrada de la sala y reservar espacio delante para acercarse y comprar.
- [x] **Toldo y rótulo del kiosco.** Marquesina con dos o tres franjas crema y teja, faldón corto y cartel fijo «Intercambio» sobre fondo liso. Separar toldo y rótulo para ensayar una versión de puesto interior que conserve la misma identidad.
- [x] **Expositor de mercancía.** Bandeja inclinada con ranuras anchas colocada sobre el mostrador. Dejar las posiciones de oferta vacías en la malla base para que el contenido de cada visita se presente según el inventario real.
- [x] **Portaprecios del puesto.** Soporte reutilizable con una placa crema orientada hacia el jugador y un pequeño símbolo de garbanzo. Reservar el número para el precio vigente de la tienda y verificar la lectura junto al producto.
- [x] **Trastienda y contraventana.** Pequeñas baldas con cajas de reserva detrás de la ventanilla y una contraventana abatible. Modular la altura para que el personaje del intercambiador y el frente de compra sigan dominando el plano.
- [x] **Mesa de duelo escolar.** Partir de la madera y patas del pupitre, reservando una superficie amplia para los dos lados de juego. Validar encuadre de cartas y HUD en primer plano antes de añadir cantos, marcas de uso o accesorios.
- [x] **Caja de cromos de recompensa.** Contenedor escolar con tapa propia y dos siluetas claras, cerrada y abierta. Distinguirlo del estuche de lápices cotidiano mediante forma e insignia de premio, y dimensionar el interior para enseñar la recompensa.
- [x] **Álbum del coleccionista.** Carpeta abierta con bolsillos de cromos, algunos ocupados y otros vacíos. Usar ilustraciones secundarias y reservar la presentación de una carta jugable para su punto de interacción real.
- [x] **Rincón de conversación.** Disponer un banco o dos sillas formando una L junto al corcho y dejar un claro para el personaje. Diseñar la composición de modo que quede sitio sobre su cabeza para la señal de conversación del evento.
- [x] **Salida de piso del colegio.** Vestir el acceso de transición con una carpintería escolar reconocible y una placa situada por encima del protagonista. Probar la señal de salida y el aviso previstos por el juego antes de decorar los laterales.
- [x] **Banco del patio.** Listones de madera y apoyos azules. Versión con respaldo y brazos de 2,12 m y versión corta de 1,52 m sin respaldo. Sirven para delimitar el paseo del recreo y como fondo del encuentro con el Campeón.
- [x] **Marcas de ruta y límite.** Preparar gráficos de suelo cortos y repetibles siguiendo las señales del colegio. Ensayar giros y encuentros junto a puertas sobre los dos pavimentos, con prioridad de lectura sobre el moteado decorativo.
- [x] **Bolsa de garbanzos.** Representación opcional del objeto citado en la guía. Una bolsita baja con boca doblada y dos o tres granos visibles comunica mejor su contenido que un saco genérico. Coordinar su presentación con el objeto recogible existente.

## Recetas de composición para probar en Unity

| Patrón | Qué lo identifica al entrar | Cómo reutilizar las piezas y conservar el paso |
|---|---|---|
| Aula común antes del recreo | Fila de abrigos junto a la puerta y calendario al fondo | Orientar dos filas al encerado. Dejar un pupitre con estuche, otro con una ficha y varios despejados. Reservar el lateral del perchero para circular. |
| Biología junto a la ventana | Siluetas de hojas recortadas contra la luz y microscopio de perfil | Agrupar dos mesas junto al semillero. En la pared opuesta bastan el corcho existente y una hoja de herbario. |
| Laboratorio en plena práctica | Bancos oscuros, gradillas y taburetes recogidos | Alternar un puesto preparado y otro limpio. La pila va al fondo y el pasillo entre bancos queda libre para ver al niño. |
| Taller de artes | Un caballete de cara a la entrada y dibujos colgados secándose | Girar los pupitres en isla, poner témperas en el centro y dejar que un solo lienzo sea el foco de color. |
| Lectura o lengua | Librería de lomos al fondo y una portada de frente en un atril bajo | Colocar cojines en una esquina y abrir un libro sobre la mesa compartida. Orientar el mueble alto contra pared. |
| Geografía e historia | Globo y mapa desplegado por encima de mesas conocidas | Cambiar el contenido de una sola mesa entre relieve y cerámica. Guardar el otro objeto en el estante, lejos de la ruta principal. |
| Música | Semicírculo de sillas alrededor de un atril, con un teclado al lateral | Retirar algunos pupitres del patrón y apoyar instrumentos pequeños en el estante existente. La entrada queda abierta hacia el centro. |
| Aula de coleccionistas | Álbum abierto en una mesa lateral y superficie de duelo despejada | Situar el corcho con dibujos detrás del rival y las cartas de interacción únicamente en el encuentro. Mantener limpia la vista al acercarse la cámara. |
| Tienda de recreo | Toldo bicolor y ventanilla visibles desde el acceso | Poner el kiosco contra la pared de fondo o en el borde del patio. Dejar despejado el frente de compra y colocar el banco y la mercancía decorativa en los laterales. |

**Prueba de sala interior.** Usar la forma de sala de Unity y situar la pizarra en el fondo, los pupitres en profundidad y un rincón de estantes en un lateral. Revisar la lectura desde la cámara elevada con el niño junto a cada acceso. Probar los tramos del pasillo por separado con su cámara lateral.
