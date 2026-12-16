# Balatruc · Game Design Document

![Portada de Balatruc](assets/portada.jpg)

> Roguelike de cartas 1 contra 1 basado en el Truc valenciano, con estética inspirada en Balatro.

| | |
|---|---|
| **Asignatura** | Entretenimiento y Videojuegos (EVI) |
| **Titulación** | Máster Universitario en Ingeniería Informática |
| **Centro** | ETSINF · Universitat Politècnica de València |
| **Curso** | 2026/2027 |
| **Integrantes** | Enrique Castrillo Casado · Steven Jose Silva Gomez · Ivan Crespo Gadea · Daniel Carracedo Rodríguez |
| **Versión** | 1.1 · 20/10/2026 |

## Control de versiones

| Versión | Fecha | Estado | Cambios |
|---|---|---|---|
| 1.1 | 20/10/2026 | Entrega prevista | Incorporará las decisiones iniciales al proyecto |

## Índice

- [1. Presentación del proyecto](#1-presentación-del-proyecto)
  - [1.1 Título](#11-título)
  - [1.2 Concepto](#12-concepto)
- [2. Planificación del desarrollo](#2-planificación-del-desarrollo)
  - [2.1 Equipo de trabajo](#21-equipo-de-trabajo)
  - [2.2 Fases y tareas](#22-fases-y-tareas)
  - [2.3 Diagrama de Gantt](#23-diagrama-de-gantt)
- [3. Análisis competitivo](#3-análisis-competitivo)
  - [3.1 Referentes e inspiración](#31-referentes-e-inspiración)
  - [3.2 Competencia actual en el mercado](#32-competencia-actual-en-el-mercado)
- [4. Información general del videojuego](#4-información-general-del-videojuego)
  - [4.1 Género](#41-género)
  - [4.2 Plataformas de lanzamiento](#42-plataformas-de-lanzamiento)
  - [4.3 Público objetivo](#43-público-objetivo)
  - [4.4 Clasificación PEGI](#44-clasificación-pegi)
  - [4.5 Qué lo hace único y emocionante](#45-qué-lo-hace-único-y-emocionante)
- [5. Jugabilidad y mecánicas](#5-jugabilidad-y-mecánicas)
  - [5.1 Bucle principal de juego](#51-bucle-principal-de-juego)
  - [5.2 Acciones y habilidades del personaje principal](#52-acciones-y-habilidades-del-personaje-principal)
  - [5.3 Comportamiento de los NPC](#53-comportamiento-de-los-npc)
  - [5.4 Interacciones entre elementos, colisiones y físicas](#54-interacciones-entre-elementos-colisiones-y-físicas)
  - [5.5 Reglas de referencia para el duelo](#55-reglas-de-referencia-para-el-duelo)
- [6. Historia y saber popular (lore)](#6-historia-y-saber-popular-lore)
  - [6.1 Prólogo](#61-prólogo)
  - [6.2 Desarrollo durante el juego](#62-desarrollo-durante-el-juego)
  - [6.3 Epílogo](#63-epílogo)
- [7. Diseño de niveles](#7-diseño-de-niveles)
  - [7.1 Estructura general y relación entre niveles](#71-estructura-general-y-relación-entre-niveles)
  - [7.2 Nivel 1: El sueño del Truc](#72-nivel-1-el-sueño-del-truc)
  - [7.3 Nivel 2: El colegio](#73-nivel-2-el-colegio)
  - [7.4 Sectores de ampliación](#74-sectores-de-ampliación)
- [8. Descripción de personajes](#8-descripción-de-personajes)
  - [8.1 Protagonista: El niño](#81-protagonista-el-niño)
  - [8.2 Antagonista: El campeón del recreo](#82-antagonista-el-campeón-del-recreo)
  - [8.3 Personajes secundarios y NPC](#83-personajes-secundarios-y-npc)
  - [8.4 Cinemáticas y diálogos](#84-cinemáticas-y-diálogos)
- [9. Elementos y recursos](#9-elementos-y-recursos)
  - [9.1 Elementos del escenario](#91-elementos-del-escenario)
  - [9.2 Coleccionables](#92-coleccionables)
  - [9.3 Cartas arquetipo y rarezas](#93-cartas-arquetipo-y-rarezas)
  - [9.4 Reyes y acompañantes](#94-reyes-y-acompañantes)
  - [9.5 Garbanzos, economía y progresión](#95-garbanzos-economía-y-progresión)
  - [9.6 Restricciones y compatibilidades](#96-restricciones-y-compatibilidades)
- [10. Interacción y navegación](#10-interacción-y-navegación)
  - [10.1 Diagrama de navegación entre pantallas](#101-diagrama-de-navegación-entre-pantallas)
  - [10.2 Interfaz en pantalla (HUD/OSD)](#102-interfaz-en-pantalla-hudosd)
  - [10.3 Perspectiva de cámara](#103-perspectiva-de-cámara)
  - [10.4 Modo de control y asignación de entradas](#104-modo-de-control-y-asignación-de-entradas)
- [11. Otras consideraciones](#11-otras-consideraciones)
  - [11.1 Multijugador y soporte en línea](#111-multijugador-y-soporte-en-línea)
  - [11.2 Aspectos experimentales, controles avanzados y realidad virtual o aumentada](#112-aspectos-experimentales-controles-avanzados-y-realidad-virtual-o-aumentada)
  - [11.3 Plug-ins y herramientas utilizados](#113-plug-ins-y-herramientas-utilizados)
  - [11.4 Complejidad general y nivel de acabado](#114-complejidad-general-y-nivel-de-acabado)
  - [11.5 Experiencia de juego global](#115-experiencia-de-juego-global)
- [Anexo A. Decisiones pendientes de validación](#anexo-a-decisiones-pendientes-de-validación)
- [Anexo B. Fuentes y trazabilidad](#anexo-b-fuentes-y-trazabilidad)

## 1. Presentación del proyecto

### 1.1 Título

![Logo de Balatruc](assets/logo-balatruc.png)

### 1.2 Concepto

Balatruc es un roguelike de cartas en el que un niño recorre lugares cotidianos de su ciudad buscando personas con las que jugar al Truc. Aulas, patios, calles, parques y otros espacios se convierten, a través de su imaginación, en escenarios de una aventura fantástica.

La exploración conecta salas y caminos en mapas generados de forma semi-aleatoria. El jugador se desplaza sobre un escenario 3D, con avance lateral y profundidad. Cuando comienza un encuentro, el movimiento deja paso a un duelo de cartas por turnos contra una IA. Ganar duelos, elegir rutas y aprovechar encuentros permite mejorar la estrategia hasta alcanzar al jefe del sector.

El Truc 1 contra 1 constituye la base. Cada duelista intenta alcanzar 15 garbanzos mediante bazas y apuestas. Las cartas temáticas, los Reyes pasivos y las intervenciones de acompañantes abren combinaciones nuevas sobre esa base. La colección y los desbloqueos entre expediciones permiten descubrir más opciones sin eliminar el aprendizaje del juego.

![Concept art: el niño juega al Truc mientras la ciudad se transforma en aventura](assets/concept-portada.jpg)

## 2. Planificación del desarrollo

### 2.1 Equipo de trabajo

| Integrante | Rol principal | Partes del videojuego que realiza |
|---|---|---|
| **Steven Jose Silva Gomez** | Desarrollador | Creación de mazmorras, Creación de la IA, Pulir elementos finales |
| **Ivan Crespo Gadea** | Desarrollador | Creación lógica partida Truc, Creaciones mecánicas especiales, Aplicación de estándares visuales |
| **Enrique Castrillo Casado** | Desarrollador | Creación lógica partida Truc, Creaciones mecánicas especiales, Aplicación de estándares visuales |
| **Daniel Carracedo Rodríguez** | Desarrollador | Creación de mazmorras, Creación de la IA, Pulir elementos finales |

### 2.2 Fases y tareas

| Fase | Tareas | Responsable(s) | Duración estimada |
|---|---|---|---|
| **Creación lógica partida Truc** | • Creación del sistema de puntajes en los duelos (Garbanzos)<br>• Juego de las cartas en el duelo<br>• Sistema de Envit<br>• Sistema de apuesta (Truco, Retruco, Cuatreval). | **Ivan, Enrique** | 2 semanas<br>aprox |
| **Creación de mazmorras** | • Creación de mapa único procedural<br>• Creación de movimiento en entorno 3D con jugabilidad 3D<br>• Creación de piso como conjunto de mapas.<br>• Creación de los tipos de “salas” (Combate, evento, tienda recompensa) | **Steven, Daniel** | 2 semanas<br>aprox |
| **Creaciones mecánicas especiales** | • Creación de reyes<br>• Modificaciones de cartas base<br>• Creación de cartas nuevas en función de arquetipos (Deportes, Juego de mesa, Anime, Criaturas)<br>• Uso de acompañantes | **Ivan, Enrique** | 2 semanas<br>aprox |
| **Creación de la IA** | • IA rival más sofisticada (uso de las cartas especiales, uso de tácticas del Truc etc.) | **Steven, Daniel** | 2 semanas<br>aprox |
| **Aplicación de estándares visuales** | • Creación de sistema de diseño para consistencia visual<br>• Creación de sistema de idiomas<br>• Creación de entorno visual de las “salas” y “pasillos” | **Ivan, Enrique** | 2 semanas<br>aprox |
| **Pulir elementos finales** | • Acabado visual<br>• Balanceo general de las mecánicas de juego | **Steven, Daniel** | 2 semanas<br>aprox |

### 2.3 Diagrama de Gantt

![Diagrama de Gantt](assets/diagrama-gantt.png)

## 3. Análisis competitivo

### 3.1 Referentes e inspiración

#### Balatro

![Balatro](assets/ref-balatro.jpg)

**Tipo:** Videojuego  
**Qué tomamos de él:**  
- Puntuación objetivo para ganar
- Mejoras de las cartas del mazo
- Los reyes como si fuesen los jokers.

#### The Binding of Isaac

![The Binding of Isaac](assets/ref-binding-of-isaac.jpg)

**Tipo:** Videojuego  
**Qué tomamos de él:**  
- Mecánicas de pisos
- Boses

#### Darkest Dungeon

![Darkest Dungeon](assets/ref-darkest-dungeon.jpg)

**Tipo:** Videojuego  
**Qué tomamos de él:**  
- Movimiento en la mazmorra
- Generación procedural de mapas

#### Slay The Spire

![Slay the Spire](assets/ref-slay-the-spire.jpg)

**Tipo:** Videojuego  
**Qué tomamos de él:**  
Mecánica principal de mazos de cartas

#### Beat em up con profundidad

![Beat em up con profundidad](assets/ref-beat-em-up.jpg)

**Tipo:** Videojuego  
**Qué tomamos de él:**  
Desplazamiento lateral con libertad sobre el suelo del escenario

#### Cultura Manga/animes

![Cultura manga/anime](assets/ref-manga-anime.jpg)

**Tipo:** Cultura  
**Qué tomamos de él:**  
Referencia al entretenimiento japones.

#### Pokemon, Invizimals, Cromos Panini de futbol ...

![Cartas coleccionables de la infancia](assets/ref-cromos.png)

**Tipo:** Cartas coleccionables de la infancia  
**Qué tomamos de él:**  
La idea de que los niños se inventan como realmente jugar a los juegos sin hacer mucho caso a las normas oficiales.

### 3.2 Competencia actual en el mercado

| Videojuego | Plataformas | Puntos fuertes | En qué nos diferenciamos |
|---|---|---|---|
| Balatro | PC, consolas y móvil | Extremadamente adictivo, muy original visualmente | Juego basado en partidas en lugar de buscar altas puntuaciones |
| Slay The Spire | PC, consolas y móvil | Construcción de mazos y roguelike | Nuestra construcción de los mazos va por posibles arquetipos y no cartas generalistas |
| Truc | Baraja de cartas | Super accesible, tradicional y clásico | Videojuego, mucho más caótico |

## 4. Información general del videojuego

### 4.1 Género

Roguelike de cartas y estrategia por turnos con exploración 3D, para un jugador. Se utiliza «roguelike» por la progresión persistente entre intentos.

### 4.2 Plataformas de lanzamiento

PC es la plataforma inicial. Propuesta de validación: una compilación principal para Windows.

Móviles, consolas y controles táctiles quedan fuera del alcance inicial. Un posible port exigiría adaptar exploración, interfaz, lectura de cartas y rendimiento.

### 4.3 Público objetivo

Personas interesadas en estrategia, construcción de mazos y partidas rejugables, así como jugadores de Truc que quieran una reinterpretación digital. La estética infantil expresa la mirada del protagonista; no determina por sí sola la edad recomendada. El tutorial debe permitir entrar sin conocer el Truc, mientras que el farol y las combinaciones deben conservar interés para jugadores experimentados.

### 4.4 Clasificación PEGI

| Clasificación PEGI | 12 |
|---|---|
| **Descriptores de contenido** | Lenguaje soez<br>Juegos de azar |
| **Justificación** | El lenguaje soez puede aparecer en caso de que algún personaje pueda decir alguna palabra malsonante.<br>En cuanto a los juegos de azar, existe algo de rng en cuanto al gacha interno no monetizable y aparecen algunos elementos de juegos de azar como cartas del póker, etc. |

### 4.5 Qué lo hace único y emocionante

El jugador no intenta únicamente obtener una mano fuerte: debe decidir si acepta un envit, si un rival está faroleando o si conviene reservar una intervención. A la vez, descubre que unas cartas que parecían pertenecer a juegos incompatibles pueden tener efectos que se potencien entre ellos. La ciudad aporta contexto a esas combinaciones: los deportistas aparecen en el patio, las criaturas en el parque y los juegos de mesa en el centro joven.

La progresión emocional va de «entiendo las reglas» a «he encontrado mi manera de jugar». La derrota debe producir ganas de probar otra estrategia y no la sensación de haber perdido horas de trabajo obligatorio.

## 5. Jugabilidad y mecánicas

### 5.1 Bucle principal de juego

> **Base del proyecto.** Preparar la expedición, recorrer salas, resolver duelos o eventos, obtener mejoras y afrontar un jefe. Perder un duelo termina la run. Tras la expedición, el jugador usa los recursos obtenidos para ampliar su colección y vuelve a intentarlo.

El bucle corto de un duelo alterna reparto, decisión sobre apuestas, bazas y puntuación hasta que alguien llega a 15. El bucle de exploración alterna movimiento breve y encuentros significativos. El bucle persistente permite desbloquear posibilidades para expediciones posteriores.

![Bucle principal de juego](assets/diagrama-bucle-principal.png)

<sub>Figura [1]. Bucle principal de juego.</sub>

No todas las salas tienen combates o cofre: el orden real lo marca el mapa generado.

### 5.2 Acciones y habilidades del personaje principal

| Acción / habilidad | Descripción | Condiciones, coste o límites |
|---|---|---|
| Caminar y explorar | Recorrer los espacios conectados. | Durante exploración; límites físicos del escenario. |
| Interactuar | Hablar, abrir un cofre, comprar o atravesar un acceso. | Proximidad y confirmación; una interacción activa cada vez. |
| Consultar mapa y mazo | Planificar ruta y revisar sinergias. | Disponible fuera de secuencias de resolución. |
| Jugar carta | Comprometer una carta de la mano a la baza. | Turno propio y acción legal; no se recupera tras confirmar. |
| Cantar o responder apuesta | Subir el valor de la mano o aceptar el riesgo. | Ventana reglamentaria; la interfaz muestra todas las consecuencias. |
| Irse al mazo | Conceder la mano actual. | No termina por sí solo el duelo; concede los tantos correspondientes. |
| Usar acompañante | Activar su intervención concreta. | Carga disponible y ventana válida de la habilidad. |
| Elegir recompensa o mejora | Modificar la estrategia durante la run. | Fuera del duelo y respetando capacidad de equipo. |

### 5.3 Comportamiento de los NPC

#### Reacciones a las acciones del jugador

Los rivales invitan a jugar cuando el protagonista se acerca y confirman el comienzo del encuentro. Durante el duelo reaccionan a las cartas, apuestas y resultados con gestos y frases breves. La derrota genera una reacción deportiva o cómica, acorde con su personalidad; no requiere violencia. Los comerciantes explican coste y efecto antes de confirmar una compra.

#### Reacciones entre NPC

Los acompañantes pueden comentar un encuentro o reconocer a un rival. Estas interacciones son guionizadas y no exigen una simulación social. Los personajes ambientales no pueden bloquear accesos ni interferir en el turno del jugador.

#### Reacciones a eventos del entorno

Un jefe aparece cuando se cumplen las condiciones del recorrido; un cofre abierto cambia de estado; un rival derrotado deja de iniciar duelos recompensados. Los cambios se conservan al volver a una sala.

#### IA

Se combinan fuerza de la mano, estado de las bazas, tantos restantes, apuesta vigente y cartas públicas. La IA conoce sus propias cartas y las reglas, pero no consulta cartas ocultas del jugador ni futuros sorteos. En el tutorial se emplean manos y respuestas guiadas.

![Comportamiento e IA de los NPC](assets/diagrama-ia-npc.png)

### 5.4 Interacciones entre elementos, colisiones y físicas

El protagonista se mueve por el mundo con colisión contra paredes, mesas y elementos de límites

Las puertas y zonas de interacción emplean volúmenes de detección. Entrar en ellos muestra la acción disponible; el duelo comienza con confirmación o mediante un evento anunciado. Al cambiar de escena se bloquean entradas duplicadas y se conserva la posición de regreso. Los NPC pueden usar colisionadores sencillos o posiciones fijas para no atascar al jugador.

Las cartas se resuelven mediante datos y reglas, no mediante colisiones físicas. Una animación de carta no puede cambiar el resultado ni generar dos efectos por repetirse. El orden lógico termina antes de habilitar la siguiente acción.

### 5.5 Reglas de referencia para el duelo

Los documentos no especifican una variante completa de Truc. Las reglas siguientes constituyen una adaptación de trabajo que el equipo deberá contrastar con la variante que quiera representar; no se presentan como reglamento universal del Truc valenciano.

Cada duelista comienza con cero tantos. Se reparten tres cartas y se alterna quién es mano entre repartos. La persona que es mano abre la primera baza; quien gana una baza abre la siguiente. Se juega una carta por turno. Gana la mano quien obtiene dos bazas, quien vence según las reglas de empate o quien cumpla el requisito de alguna carta especial en juego. La mano sin subida vale un garbanzo.

**Jerarquía base.** De mayor a menor: as de espadas, as de bastos, siete de espadas, siete de oros, treses, sietes de copas y bastos, seises, cincos y cuatros. Las cartas del mismo grupo empatan.

**Mazos.** Cada duelista dispone de su propia baraja de 22 posiciones para permitir personalización asimétrica. Una carta obtenida puede sustituir a cualquier carta anterior. No se añaden copias ilimitadas de una misma carta. Tras cada mano se reúnen y barajan todas las cartas del duelista, incluidas las no jugadas; así no aparece un agotamiento no definido del mazo. Tener barajas separadas es una adaptación de Balatruc y permite que existan cartas diferentes en ambos lados.

**Empates.** Si la primera baza empata, decide la primera baza posterior no empatada. Si alguien gana la primera y empata la segunda, gana la mano. Si los ganadores de las dos primeras son distintos y la tercera empata, vence quien ganó la primera. Si empatan las tres, gana quien era mano. Tras una baza empatada vuelve a salir quien la abrió. Estos casos deben probarse antes de añadir modificadores.

| Canto de la mano | Valor aceptado | Si se rechaza esa subida |
|---|---|---|
| **Sin canto** | 1 | Irse al mazo concede 1. |
| **Truc** | 2 | Se concede 1 al proponente. |
| **Retruco** | 3 | Se conceden 2 al proponente. |
| **Cuatre val** | 4 | Se conceden 3 al proponente. |

La subida se solicita antes de jugar la carta del propio turno. Se puede aceptar, rechazar o proponer el siguiente escalón como respuesta, alternando quién tiene derecho a subir. No se puede saltar desde una mano sin apuesta directamente a cuatro ni subir repetidamente sin dar respuesta al rival. Irse al mazo concede el último valor aceptado, con mínimo uno; rechazar una subida concede el escalón previo. Al aceptar el máximo, solo queda continuar o conceder.

**Envit.** Es una apuesta separada sobre las tres cartas del reparto inicial y se resuelve antes de la primera carta de la mano. Con dos o más cartas del mismo palo, se suman los dos valores mayores y se añaden 20; si no hay pareja de palo, cuenta el valor individual mayor. Se usan los valores numéricos 1, 3, 4, 5, 6 y 7 de la base propuesta. En igualdad gana quien es mano. El resultado puede otorgar la victoria del duelo antes de jugar bazas.

Para el envit se usa una forma similar a trucar: aceptado vale dos tantos; rechazado vale uno para quien lo canta. Después se puede subir como 'Torne' que funciona como 'Retruque'. Se elimina del juego clásico la 'Falta' al considerarse que vuelve el juego muy caótico, ya que con la norma original ganar una falta acabaría la partida.

**Orden de resolución.** Validar acción, registrar coste o consumo, aplicar efectos previos a comparar, comparar fuerza, resolver efectos posteriores, cerrar baza o mano y adjudicar tantos. Los pasivos que coincidan se ordenan por prioridad declarada y después por orden de equipamiento; entre duelistas, primero quien sea mano. Un efecto no se dispara recursivamente a sí mismo. Las condiciones especiales de victoria se comprueban después de cada acción resuelta; si coincidieran dos, prevalece quien fuera mano, regla excepcional a validar.

Los tantos de ambos jugadores son independientes. Alcanzar 15 termina inmediatamente el duelo; se limita el marcador visual a 15. Las reglas particulares de un jefe o una carta deben aparecer antes de que afecten a una decisión. No se permite que una descripción vaga como «aumenta la fuerza» sustituya un valor concreto.

## 6. Historia y saber popular (lore)

### 6.1 Prólogo

El protagonista aparece dormido. Entramos en un sueño donde las mesas parecen arenas de torneo y las cartas cobran una importancia desmesurada. Este espacio introduce el tutorial de tres salas: un duelo guiado, una recompensa y un jefe de práctica.

Al despertar recibe una carta de su abuela junto con su primer mazo real. El sueño sirve como anticipo de posibilidades; sus cartas y recursos no se trasladan a la colección. El regalo de la abuela conecta el Truc con una relación afectiva. No se presupone que la abuela haya fallecido, porque los documentos no lo establecen.

> Propuesta de texto: «Estas cartas han pasado por muchas manos. Ahora les toca conocer las tuyas. Cuídalas, aprende de quien se siente contigo y recuerda que siempre queda otra partida». El niño sale dispuesto a jugar con todo el mundo, empezando por el colegio.

### 6.2 Desarrollo durante el juego

El niño descubre personas con aficiones diferentes. En el aula encuentra coleccionistas; en el patio, aficionados a los deportes; en el centro joven, jugadores que mezclan juegos de mesa; en el parque, niños fascinados por las criaturas. El río y las calles amplían posteriormente el recorrido urbano.

La fantasía nace de cómo interpreta lo cotidiano: un campeón del recreo se vuelve un gran rival y un rincón del parque parece una selva. Los conflictos no se basan en destruir enemigos. Ganar permite conocer nuevas formas de jugar y perder forma parte de salir de nuevo al día siguiente.

El equipo contempla personas de entornos sociales diversos, incluidas personas sin hogar y personajes conflictivos. Su función debe definirse por personalidad y situación, sin convertir automáticamente una condición social en un tipo de enemigo. Esos encuentros son ampliaciones narrativas y no exigen contenido adulto en el colegio de la demo.

### 6.3 Epílogo

La visión general no necesita un final definitivo: el niño sigue queriendo jugar. Cada expedición sí tiene un cierre claro. Tras vencer al jefe del colegio, el protagonista reconoce a su rival como compañero y recibe una invitación a descubrir otros lugares.

En la demo aparece un resumen de la expedición, los garbanzos conservados y los nuevos descubrimientos. Se permite iniciar otra run. Tras una derrota, una frase breve invita a probar otra combinación; el cierre mantiene el tono de juego infantil.

## 7. Diseño de niveles

### 7.1 Estructura general y relación entre niveles

> **Base del proyecto.** Cada piso contiene un mapa con cuatro, cinco o más salas. Los sectores son unidades de ambientación: colegio, centro joven, parque y otros lugares de la ciudad. «Piso» es una división del recorrido, no necesariamente una planta arquitectónica; permite usar la misma estructura en un parque o en el río.

Los documentos previos proponían cinco o seis pisos por sector y un minijefe por piso. La explicación actual sitúa un jefe tras varios pisos.

> **Propuesta de alcance:** el colegio de la demo contiene dos pisos de cinco salas, incluido el jefe en el último; la estructura de cinco o seis pisos y los minijefes quedan como ampliación. Esta reducción requiere aceptación del equipo.

Se propone un grafo conectado con entrada, ruta principal y como máximo una bifurcación por piso. La primera sala sirve de entrada y la quinta de salida o jefe. Las tres restantes se asignan mediante pesos y restricciones. Los caminos se recorren físicamente en 3D; el mapa resume conexiones y salas conocidas.

| Tipo de sala variable | Peso inicial propuesto | Función |
|---|---|---|
| **Duelo normal** | 45 | Obtener recursos y poner a prueba el mazo. |
| **Evento** | 20 | Elegir entre resultados y encontrar acompañantes. |
| **Tesoro** | 20 | Elegir una recompensa sin duelo. |
| **Tienda** | 15 | Gastar bolsa para mejorar la expedición. |

Los pesos solo gobiernan las salas variables. Antes de sortear se garantiza un duelo en la ruta obligatoria de cada piso y una recompensa accesible antes del jefe. No se permiten salas aisladas, tiendas consecutivas ni acceso al jefe saltándose el duelo obligatorio. El tutorial utiliza un mapa fijo. La semilla y las selecciones se conservan, de modo que recargar no cambia el contenido.

Los rivales derrotados y los cofres abiertos no se reinician al volver atrás. Las salidas de piso son de un solo sentido y piden confirmación si quedan salas sin visitar. El generador valida conectividad y acceso al final antes de iniciar la expedición; si falla, usa un mapa seguro predefinido.

![Estructura de niveles](assets/diagrama-topologia-salas.png)

<sub>Figura [2]. Estructura de niveles.</sub>

### 7.2 Nivel 1: El sueño del Truc

El primer nivel funciona como tutorial y tiene lugar durante un sueño del protagonista. Su objetivo es enseñar progresivamente las mecánicas principales antes de comenzar la aventura.

El recorrido será fijo y estará compuesto por tres salas.

**Sala 1: Primer duelo**

El jugador aprende a jugar cartas, comparar su fuerza, resolver bazas y comprender el marcador de garbanzos. El enfrentamiento comienza de forma guiada y posteriormente permite tomar decisiones.

**Sala 2: Recompensas**

Se introduce el sistema de recompensas y la posibilidad de mejorar el mazo. El jugador aprende a seleccionar y equipar un Rey, así como consultar sus efectos.

**Sala 3: Duelo de práctica**

Se presenta un rival que utiliza mecánicas algo más avanzadas. El jugador aprende a utilizar un acompañante y a combinar sus habilidades con las cartas.

Durante este nivel se proporcionarán indicaciones visuales y explicaciones breves de las reglas. Las derrotas permitirán repetir el encuentro sin penalizaciones.

Al completar el tutorial el protagonista despertará y recibirá de su abuela su primer mazo real de Truc.

![Concept art del nivel 1: El sueño del Truc](assets/nivel-sueno-del-truc.png)

### 7.3 Nivel 2: El colegio

Primer sector jugable de la demo. El objetivo es superar los dos pisos propuestos y ganar al Campeón del Recreo. El primero se centra en aulas y pasillos, con rivales de hábitos sencillos; el segundo conduce al patio, introduce más apuestas y culmina en el jefe.

Los retos consisten en elegir ruta, aprovechar recompensas limitadas y decidir cuánto gastar antes del jefe. El primer encuentro favorece la lectura de bazas; más adelante aparecen cartas con un efecto explícito y perfiles de apuesta distintos. La derrota termina la expedición y lleva al resumen.

Aparecen el coleccionista del aula, la amiga estratega, el intercambiador y el Campeón del Recreo. El colegio conecta narrativamente con las futuras calles y el centro joven. Sus mesas, bancos y líneas del suelo comunican rutas transitables, puntos de interacción y límites sin depender solo de iconos.

> **Jefe propuesto.** El Campeón del Recreo usa una baraja deportiva y el Rey del Patio descrito en 5.7. Su regla se muestra antes de aceptar el duelo. Juega a 15 como cualquier rival; su dificultad procede de la combinación y de una IA más agresiva, no de cambiar el objetivo sin avisar. Derrotarlo completa la demo y garantiza un desbloqueo de colección elegido.

![Concept art del nivel 2: El colegio](assets/nivel-colegio.png)

### 7.4 Sectores de ampliación

| Sector | Objetivo y reto propuesto | Personajes y relación narrativa |
|---|---|---|
| **Calles del barrio** | Aprender rutas con eventos y comerciantes; elegir qué desvío compensa. | Vecinos y jugadores de paso; une colegio, parque y centro joven. |
| **Centro joven** | Enfrentarse a estrategias de información y combinaciones de anime y juegos de mesa. | Organizador de partidas y coleccionistas; amplía el círculo social. |
| **Parque** | Resolver sinergias de criaturas y eventos de observación. | Exploradores y aficionados a los bichos; convierte el entorno en fantasía natural. |
| **Río** | Afrontar encuentros mixtos que reutilicen lo aprendido. | Grupos de ocio y paseantes; recorrido abierto fuera del entorno escolar. |

Estos sectores definen dirección creativa, no contenido comprometido para EVI. Su orden, jefes y número de pisos se concretarán después de evaluar el colegio.

![Concept art de los sectores de ampliación](assets/sectores-ampliacion.png)

## 8. Descripción de personajes

### 8.1 Protagonista: El niño

![Hoja de personaje: el niño](assets/personaje-nino.png)

| Rol | Protagonista |
|---|---|
| **Descripción física** | Silueta pequeña, ropa cómoda, mochila y un estuche de cartas visible. Colores cálidos y animaciones expresivas ayudan a reconocerlo desde la cámara de exploración |
| **Descripción psicológica y personalidad** | Es curioso, humilde, extrovertido e ingenuo respecto al mundo adulto. Su falta de experiencia explica que se acerque a personas muy diferentes sin anticipar sus prejuicios. Quiere jugar con mucha gente y mejorar; ser «el mejor» funciona como aspiración infantil, no como necesidad de humillar a los demás |
| **Historia** | Su historia parte del vínculo con su abuela y del descubrimiento de que cada grupo adapta los juegos a sus gustos |
| **Relaciones y alianzas** | Establece alianzas con acompañantes |
| **Atributos** | Sus atributos jugables son mazo, Reyes, acompañante y recursos. El marcador de 0 a 15 pertenece a cada duelo |

### 8.2 Antagonista: El campeón del recreo

![Hoja de personaje: el Campeón del Recreo](assets/personaje-campeon-recreo.png)

| Rol | Antagonista |
|---|---|
| **Descripción física** | Visualmente se propone ropa deportiva, postura abierta y un estuche bien ordenado |
| **Descripción psicológica y personalidad** | Es un alumno seguro de sí mismo que organiza las partidas del patio y disfruta de su reputación. Su conflicto con el protagonista nace de la competitividad. Su orgullo permite reacciones exageradas y cómicas. Al perder admite que ha encontrado a alguien con quien volver a jugar |
| **Historia** | Su historia se cuenta mediante frases breves antes y después del duelo |
| **Relaciones y alianzas** | Conoce a los demás jugadores del colegio y actúa como referencia para ellos. No se considera un villano absoluto ni un enemigo físico |
| **Atributos** | Sus atributos son el mazo deportivo, el Rey del Patio y el perfil agresivo de IA |

### 8.3 Personajes secundarios y NPC

| Personaje | Rol | Descripción breve | Dónde aparece |
|---|---|---|---|
| Abuela | Vínculo narrativo | Cariñosa; entrega el mazo y representa el origen compartido del juego. | Carta del prólogo. |
| Amiga estratega | Acompañante | Observadora; interviene mediante el cambio limitado de carta. | Tutorial y evento del colegio. |
| Coleccionista del aula | Rival | Entusiasta de las combinaciones; muestra un efecto nuevo sin ocultarlo. | Primer piso. |
| Intercambiador | Comerciante | Práctico y expresivo; ofrece mejoras con coste visible. | Sala de tienda. |
| Alumnado del colegio | Ambiente y rivales | Personalidades prudentes o atrevidas; distintas reacciones ante apuestas. | Aulas y patio. |

Los nombres son denominaciones funcionales. No se compromete doblaje ni historias largas individuales en el MVP.

### 8.4 Cinemáticas y diálogos

Los textos pueden avanzarse con confirmación. No se usa avance automático para información reglamentaria.

| Momento o disparador | Tipo | Contenido resumido |
|---|---|---|
| Primera partida | Breve escena con cámara y texto | Niño dormido y transición al sueño. |
| Acción nueva del tutorial | Diálogo y señal visual | Explicación corta junto al elemento que debe usarse. |
| Fin del sueño | Transición y carta legible | Despertar, mensaje de la abuela y entrega del mazo real. |
| Entrada en duelo | Una o dos frases | El rival muestra su personalidad y, si procede, anuncia su regla. |
| Victoria ante el jefe | Reacción y conversación corta | Reconocimiento del rival y sugerencia de otros lugares donde jugar. |
| Derrota | Mensaje breve | Cierre de la expedición con invitación a otro intento. |

## 9. Elementos y recursos

### 9.1 Elementos del escenario

| Elemento | Tipo | Descripción y función |
|---|---|---|
| Mesas, bancos y pizarras | Decoración y límites | Identificar aula o patio; colisión solo cuando delimita el camino. |
| Puertas y pasillos | Acceso | Conectar salas y cargar el contenido conservando el estado. Durante el fundido se detiene el movimiento. Si el jugador vuelve al umbral antes de que se habilite el cruce, puede regresar manteniendo la dirección de salida. Si suelta el control, se queda en el lado actual. |
| Mesa de duelo | Punto de encuentro | Confirmar el desafío y realizar la transición de cámara. |
| Caja de cromos o estuche | Tesoro | Elegir una recompensa y marcar el contenedor como abierto. |
| Puesto de intercambio | Tienda | Mostrar inventario, precio y resultado de cada compra. |
| Personaje con señal de conversación | Evento | Abrir opciones de diálogo y resolver una sola consecuencia. |
| Salida del piso | Transición | Mostrar aviso y pasar al siguiente mapa sin retorno. |

Las rutas y objetos interactivos deben distinguirse mediante forma, iluminación e icono. Los decorados no utilizables no deben compartir exactamente la misma señal que un cofre o una puerta funcional.

### 9.2 Coleccionables

| Elemento | Cómo se obtiene | Efecto / uso |
|---|---|---|
| Carta | Recompensa, compra o desbloqueo | Reemplaza una posición compatible; la versión temporal dura la run. |
| Rey | Recompensa o tienda | Pasivo equipado; se diferencia entre desbloqueo de colección y posesión en la run. |
| Acompañante | Evento o reclutamiento | Intervención limitada durante duelos. |
| Mejora temporal | Recompensa o tienda | Refuerza una carta elegida durante la expedición. |
| Garbanzos de bolsa | Victoria, tesoro o evento | Compra durante la run y liquidación al terminar. |
| Entrada de compendio | Primer descubrimiento | Registro permanente de carta, rival o sector conocido. |

### 9.3 Cartas arquetipo y rarezas

Hay comunes, raras y especiales, con familias de criaturas, deportes, juegos de mesa y tgc/anime. Rareza, familia, palo, fuerza y valor de envit son propiedades distintas. Una carta de criaturas puede pertenecer a cualquier palo; la familia no reemplaza automáticamente al palo del Truc.

| Rareza | Contenido procedente del equipo | Criterio de implementación |
|---|---|---|
| **Común** | Cuatros, cincos y seises. | Sin efecto individual; pueden activar sinergias por su familia. |
| **Rara** | Ases y sietes especiales, treses y otros sietes enumerados. | Efectos moderados. |
| **Especial** | Cartas que no existen en el Truc clásico, son las más raras y poderosas. | Modificadores excepcionales. |

### 9.4 Reyes y acompañantes

En este sistema, los Reyes funcionan como habilidades pasivas, permitiendo al jugador iniciar con uno y equipar hasta un máximo de dos distintos durante la expedición, donde cada uno declara claramente la frecuencia y el alcance de su efecto. La gestión del equipamiento se realiza exclusivamente fuera de los duelos; al adquirir nuevas opciones, el jugador puede sustituir las actuales, aunque el juego exigirá una confirmación previa si dicho cambio supone la pérdida de alguna mejora temporal anterior.

Por su parte, los acompañantes son intervenciones activas limitadas a uno por equipamiento. Aunque pueden solicitarse a voluntad, su efecto (como, por ejemplo, alterar la mano de bazas) requiere confirmación antes de consumirse y solo se ejecuta en ventanas válidas: no es posible revertir una baza ya resuelta ni interrumpir animaciones en curso, y la interfaz siempre explicará el motivo si no se puede activar.

### 9.5 Garbanzos, economía y progresión

> **Base del proyecto.** Los garbanzos puntúan el duelo y tienen utilidad dentro de la run.

> **Propuesta:** distinguir el marcador del duelo, la bolsa provisional de expedición, aunque los dos se representen con el mismo objeto.

El marcador empieza en cero en cada duelo y no se puede gastar dentro de este. Tras ganar se añaden 15 o más garbanzos a la bolsa de expedición; los puntos de un duelo perdido no generan ingreso en la moneda persistente. Cofres y eventos pueden añadir o retirar garbanzos. Mediante una mecánica de guardado de monedas, se puede durante la partida el traspaso de unidades de garbanzo a la moneda persistente.

La tienda consume bolsa provisional y no puede crear deuda. Al vencer al jefe final se pierde todos los garbanzos de la partida; al perder o abandonar se pierden todos los garbanzos.

Fuera de la expedición, se propone un desbloqueo de Reyes, cartas o modificadores/efectos por garbanzos mediante un gacha. Desbloquear una carta permite encontrarla o seleccionarla conforme a las reglas del mazo, pero no entrega todas las mejoras temporales de una run anterior.

### 9.6 Restricciones y compatibilidades

La baraja mantiene 22 posiciones en la propuesta inicial. En la mejora de cartas o modificación de efectos, antes de sustituir una carta se muestra qué se retira y si pierde una mejora temporal. El jugador puede rechazar recompensas. Las cartas iniciales retiradas durante una run no borran su entrada permanente para futuras partidas.

El uso de acompañantes en un duelo, lo desactiva hasta el siguiente duelo o lo elimina completamente dependiendo de la naturaleza de ese acompañante, es decir, si es de varios usos o de uno solo. Los modificadores/efectos de las cartas que afectan a una baza desaparecen al cerrarla y comenzar la siguiente ronda. Los modificadores/efectos que afectan a una mano o duelo declaran ese alcance en su texto.

Se permite combinar familia, criaturas, deportes, juegos de mesa y anime.

## 10. Interacción y navegación

### 10.1 Diagrama de navegación entre pantallas

El menú principal permite nueva expedición, continuar si existe una partida suspendida, colección, opciones y créditos. Nueva expedición abre preparación y luego exploración. Las salas abren duelo, evento, tienda o recompensa y regresan al mapa al cerrarse. El fin de la run conduce al resumen y después a la colección o al menú.

![Diagrama de navegación](assets/diagrama-navegacion.png)

<sub>Figura [3]. Diagrama de navegación.</sub>

Desde pausa se puede continuar, abrir opciones, guardar y salir, o abandonar. Guardar y salir conserva el intento; abandonar lo liquida conforme a 5.8 y exige confirmación. Propuesta de guardado: al terminar cada sala, tras compras o elecciones y en turnos estables del duelo; no durante animaciones. Continuar restaura reparto y azar, sin conceder de nuevo recompensas.

### 10.2 Interfaz en pantalla (HUD/OSD)

![Boceto del HUD de duelo](assets/hud-boceto.png)

<sub>Figura [4]. Interfaz en pantalla durante la partida.</sub>

| Elemento de interfaz | Información que muestra | Posición en pantalla |
|---|---|---|
| Marcadores | Garbanzos propios y rivales sobre 15. | Parte media, separados por jugador. |
| Rival y mano oculta | Identidad y número de cartas restantes. | Superior central. |
| Mesa de bazas | Cartas jugadas, ganador de cada baza y jugador mano. | Centro. |
| Mano propia | Valor, palo, familia, rareza y efecto al inspeccionar. | Inferior central. |
| Acciones de apuesta | Canto disponible, aceptar, rechazar y cantidad en juego. | Lateral derecho. |
| Reyes y acompañante | Pasivos equipados, carga y ventana de uso. | Lateral izquierdo. |
| Registro | Últimos efectos y motivo del resultado. | Panel desplegable. |

En exploración se muestran sector, piso, minimapa, bolsa provisional y una indicación de interacción cercana. El saldo persistente aparece en colección y resumen. El HUD de duelo no debe hacer creer que gastar bolsa cambia los tantos.

Se propone tamaño de texto configurable, símbolos además de color para rareza y palos, opción de reducir animaciones y volúmenes separados. Los textos explican «si rechazas, el rival gana 2» en lugar de presentar solo un botón ambiguo. La carta seleccionada se amplía antes de confirmar.

### 10.3 Perspectiva de cámara

Cámara de tercera persona oblicua con seguimiento lateral y encuadre suficientemente elevado para leer la profundidad del suelo. El personaje puede moverse en dos ejes del escenario tridimensional. El encuadre tiene límites por sala y evita que un obstáculo oculte al protagonista. El jugador no necesita manejar una cámara libre.

En la prueba de aula 03, la cámara sigue al niño en perspectiva. Al llegar al perímetro, el encuadre se detiene tomando como referencias la coronación del muro norte, el borde sur del suelo y los lados próximos de la sala. El pasillo utiliza su propia cámara.

El patrón de pasillo interior del colegio utiliza un escenario de 24 × 5 m y desplazamiento horizontal entre dos puertas laterales. El fondo reúne taquillas, ventanas y zonas de descanso. El prefab de prueba conserva los puntos de aparición y encuentro del pasillo gris. Queda validar el encuadre con el personaje en partida.

**Recreo y edificios del colegio.** En Sandbox_Map el patio se prueba como sala de evento. La primera llegada fija la fachada en el lado de procedencia para todo el piso. Las demás conexiones visibles reciben portillos con senderos de tierra sobre el césped. Cada sendero aparece solo mientras su portillo esté activo. Los lados sin vecino y las salidas ocultas mantienen murete y vallado hasta que corresponda abrirlos. La cámara mantiene visible el límite sur del patio porque la rejilla permite ver al personaje. La fachada próxima da al pasillo interior de procedencia. Desde el portillo norte se ve un sendero de tierra clara entre vegetación que continúa fuera del encuadre. Así queda abierta la distancia hasta la siguiente aula. Las cuatro variantes de fachada llevan tejas y faroles. El prefab `Corridor_Pasillo_Exterior_02` representa un trayecto lateral de 24 m entre el portillo del patio y la puerta simple del aula. Al llegar por primera vez desde un aula, se conserva el pasillo interior que llega a la fachada. Los portillos conectados al resto del mapa usan el pasillo exterior. El portillo queda en el extremo del patio, incluso si hay que invertir el paisaje. Si dos portillos se conectan entre sí, aparecen vallas y portillos en ambos extremos. La orientación se conserva al volver y al reconstruir el piso.

Al generar cada pasillo del colegio, las flechas identifican el entorno de las salas conectadas a izquierda y derecha, independientemente del encuentro y del sentido de recorrido. Si se desconoce el destino aparece una flecha sin texto. Las aulas genéricas reciben un número por planta que se mantiene en todos sus accesos. Una placa específica tiene prioridad sobre la numeración. Solo las puertas que conducen al patio llevan señal de salida encima.

Durante el duelo, la cámara se aproxima a una mesa y adopta un encuadre estable. Las cartas y el HUD priorizan legibilidad sobre realismo. Al finalizar, la cámara regresa al punto de exploración. No se cambia el modo de control hasta que termina la transición.

### 10.4 Modo de control y asignación de entradas

> **Propuesta de controles.** Teclado y ratón para el MVP. Las entradas de mando se dejan diseñadas para una ampliación, sin considerarlas implementadas. Pantalla táctil no aplica a esta entrega.

Las apuestas no se asignan a teclas que puedan activarse accidentalmente al moverse. En toda pantalla se identifica el elemento seleccionado y se ofrece una forma consistente de volver.

| Acción | Teclado y ratón | Mando | Pantalla táctil |
|---|---|---|---|
| Moverse | WASD o flechas | Palanca izquierda. | Moverse |
| Interactuar o confirmar | E en mundo; clic en interfaz | Botón inferior. | Interactuar o confirmar |
| Seleccionar carta | Clic sobre carta; segundo clic en Jugar | Cruceta y confirmación. | Seleccionar carta |
| Inspeccionar carta | Cursor sobre carta o clic derecho | Botón superior. | Inspeccionar carta |
| Apostar o responder | Botones de interfaz con texto | Navegación por botones de interfaz. | Apostar o responder |
| Usar acompañante | Botón de habilidad con confirmación | Botón de habilidad seleccionado. | Usar acompañante |
| Abrir mapa | M | Botón de vista. | Abrir mapa |
| Consultar mazo | Tab | Panel accesible desde pausa. | Consultar mazo |
| Pausar o volver | Esc | Botón de menú. | Pausar o volver |

## 11. Otras consideraciones

### 11.1 Multijugador y soporte en línea

La entrega se diseña para un jugador contra IA y funcionamiento local. El cooperativo 2 contra 2 del pitch es una ampliación posterior. No se incluyen cuentas, emparejamiento, servidores, clasificación en línea ni sincronización de colecciones.

### 11.2 Aspectos experimentales, controles avanzados y realidad virtual o aumentada

No se contempla realidad virtual, aumentada ni periféricos especiales. El experimento principal es mantener la identidad del Truc mientras las cartas y los Reyes modifican sus decisiones. Se probará primero si la combinación produce elecciones interesantes y después cuánto contenido conviene añadir.

La exploración 3D se validará por su aportación a la aventura: si caminar entre salas no ofrece ambientación, elección o interacción, habrá que acortar distancias. La cámara y los controles no deben exigir más atención que el sistema de cartas.

### 11.3 Plug-ins y herramientas utilizados

| Herramienta / plug-in | Para qué se usa | Cómo se adaptó |
|---|---|---|
| Unity y C# | Escenas, interacción 3D y lógica del videojuego. | Fijar la misma versión del editor y dependencias para todo el equipo. |
| Git y GitHub | Control de versiones y coordinación. | Reglas de ramas, revisión e identificación de versiones de entrega. |
| Sistema de UI de Unity y TextMeshPro | Menús, textos y HUD. | Escalado de interfaz y tipografía legible; comprobar configuración del proyecto. |
| CraftCards | Candidato para presentación y manejo visual de cartas. | Confirmar versión, licencia e integración; no asumir que contiene reglas de Truc. |
| ScriptableObjects de Unity | Propuesta de fichas de cartas, Reyes, NPC y salas. | Separar datos de diseño del estado mutable de cada expedición. |
| Herramientas de audio y modelado disponibles | Preparación de recursos propios o adaptados. | Registrar herramienta, autoría y licencia cuando se seleccione cada recurso. |

### 11.4 Complejidad general y nivel de acabado

La mayor complejidad está en la interacción de reglas, el farol de la IA y la coherencia del estado al cambiar de sala o guardar. El alcance de arte 3D se controla con módulos reutilizables de colegio, pocos personajes y animaciones expresivas sencillas. Posibles riesgos y complejidades:

| Riesgo | Señal que lo detecta | Respuesta |
|---|---|---|
| Duelo poco interesante | Jugadores eligen siempre la carta mayor. | Revisar apuesta, información y efectos antes de producir más cartas. |
| Run demasiado larga | Abandono por repetición antes del jefe. | Reducir encuentros obligatorios o pisos, preservando duelos a 15. |
| Reglas contradictorias | Resultados que nadie puede explicar. | Prioridades explícitas y casos de prueba reproducibles. |
| Exceso de contenido | Sistemas centrales sin terminar al añadir sectores. | Congelar ampliaciones hasta completar el colegio. |
| Progresión obligatoria | Mazo inicial incapaz de ganar en pruebas. | Ajustar jefe y desbloqueos para mantener opciones iniciales viables. |
| Pérdida o duplicación de estado | Recargar concede recursos dos veces. | Guardar transacciones de recompensa y liquidación con identificador único. |

**Criterios de aceptación.** La demo debe poder iniciarse, completarse o perderse sin bloqueo; el tutorial debe explicar apuestas y marcador; cada combinación debe producir el mismo resultado al repetir el mismo estado; los mapas deben tener salida alcanzable; guardar y continuar debe conservar cartas, tantos y recursos; las compras deben descontar exactamente una vez.

**Plan de pruebas.** Casos deterministas para empates, rechazos, victoria por envit, efectos simultáneos, acompañantes y liquidación. Registrar errores de comprensión y percepción de justicia de la IA.

### 11.5 Experiencia de juego global

La primera experiencia debe ser cálida y comprensible: un niño recibe unas cartas y descubre posibilidades al jugar. La segunda capa es estratégica: cada rival, recompensa y apuesta obliga a reconsiderar lo que parecía una mano sencilla. La tercera es creativa: el jugador encuentra combinaciones propias y desea compartirlas.

> **Dirección artística propuesta.** Entornos 3D estilizados, proporciones ligeramente exageradas, colores vivos y materiales simples. La fantasía se expresa en animaciones de cartas, coronas imaginadas y reacciones; los espacios siguen siendo reconocibles como lugares de una ciudad. Cada sector tiene una paleta y objetos distintivos sin perder coherencia.

> **Dirección sonora propuesta.** Ambiente de colegio, pasos y cartas sobre la mesa; música ligera en exploración y ritmo más marcado durante duelos. Una subida de apuesta usa una señal breve y diferenciada. Los efectos importantes tienen equivalente visual. Se priorizan textos sobre doblaje para mantener viable el alcance.

El éxito del diseño se medirá por si las personas entienden por qué ganan o pierden, quieren probar otra combinación y recuerdan la aventura como un juego de Truc con personalidad propia.

## Anexo A. Decisiones pendientes de validación

El borrador cubre todos los apartados de la plantilla. Las decisiones siguientes requieren revisión porque los materiales contienen alternativas o no aportan datos suficientes. Las propuestas del cuerpo del GDD permiten discutir soluciones concretas.

| Decisión | Propuesta realizada | Qué debe validar el grupo |
|---|---|---|
| Variante exacta de Truc | Adaptación descrita en 5.5. | Baraja, empates, mano y ventanas de apuestas. |
| Número de raras | El listado suma 10. | Corregir el 8 original o eliminar dos cartas expresamente. |
| Construcción del mazo | Dos barajas de 22 posiciones; sustituciones compatibles. | Si se acepta esta adaptación frente a baraja compartida. |
| Jefes y pisos | Dos pisos en demo y jefe final. | Reducción respecto a cinco o seis pisos y minijefes de las notas. |
| Garbanzos persistentes | Bolsa separada y liquidación 100 % o 50 %. | Conversión, derrota, precios y desbloqueos. |
| Reyes y acompañantes | Dos pasivos y un acompañante; ventanas explícitas. | Capacidades, cargas y ejemplos de efectos. |
| Progresión permanente | Desbloqueo elegido antes de gacha o mejoras numéricas. | Sistema definitivo y equilibrio inicial. |
| Cartas arriesgadas | Fuera del MVP. | Si se retoma, propiedad, pérdida y coste de recuperación. |
| Especial de cinco piezas | Cinco cartas físicas y registro por duelo. | Funcionamiento, identidad propia y prioridad de implementación. |
| Producción | Reparto y doce semanas propuestos. | Responsables reales, disponibilidad y fecha final docente. |
| Público y PEGI | Objetivo provisional 12, sin clasificación otorgada. | Tratamiento de apuestas y contenidos finales. |
| Competencias | Matriz provisional. | Denominaciones y evidencias requeridas en la guía vigente. |

## Anexo B. Fuentes y trazabilidad

**Material del equipo.** Truc\_Los\_Reyes\_Pitch.pptx y explicación del equipo del 06/10/2026. Se han usado los archivos completos.

La explicación actual determina protagonista, movimiento 3D, salas ponderadas, duelos a 15, Reyes pasivos y acompañantes. La limitación fija tutorial y colegio. El documento de tipos determina familias y rarezas. Las reglas operativas, nombres funcionales, economía, capacidades, reducción de pisos y ejemplos de contenido están señalados como propuestas en sus apartados.

**Fuentes públicas consultadas.** Sirven para contextualizar referentes y requisitos generales; no validan las decisiones originales de diseño de Balatruc.

- [F1] Balatro, sitio oficial. <https://www.playbalatro.com/>
- [F2] Mega Crit, ficha oficial de Slay the Spire. <https://www.megacrit.com/press-kits/slay-the-spire/>
- [F3] Red Hook Studios, Darkest Dungeon. <https://www.darkestdungeon.com/darkest-dungeon/>
- [F4] UPV, Entretenimiento y videojuegos
- [F5] PEGI, explicación de etiquetas y descriptores. <https://pegi.info/what-do-the-labels-mean>
