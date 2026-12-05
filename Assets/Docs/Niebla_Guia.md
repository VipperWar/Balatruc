# Balatruc · Dónde se ajusta la niebla

> Guía rápida para Daniel (y quien toque la niebla). Escrita por Steven Silva el domingo 8 de noviembre de 2026.
> Cambios y motivos en `CHANGELOG_GDD_Mazmorras.md` (entrada del 8/11). Estructura del código en `ARCHITECTURE.md`.

La niebla son **planos transparentes** (quads) con el shader `SG_Niebla`. Cada sitio donde hay niebla tiene un objeto con el componente **`FogLayers`**, y cada hijo con el material de la niebla es una **capa**. Hay tres niveles de ajuste, de más general a más concreto:

| Qué quieres cambiar | Dónde | Afecta a |
|---|---|---|
| Color, densidad base, velocidad, tamaño del ruido, contraste, bordes, fundido | **Material** en `Assets/_Balatruc/Art/VFX/Niebla/Materials/` | Toda la niebla que usa ese material |
| Densidad, velocidad o color de un objeto concreto; cada capa por separado | **Inspector de `FogLayers`** en el objeto de niebla | Solo ese objeto |
| Cuánto cubre la niebla y las capas de los pasillos | `Assets/_Balatruc/Code/Editor/TutorialDreamBuilder.cs` | El sueño, al regenerarlo |

Los cambios en el material y en `FogLayers` se ven al momento. Para verla moverse en la vista *Scene*, activa **Always Refresh** en el menú de efectos de esa vista.

---

## 1. Materiales (`Art/VFX/Niebla/Materials/`)

| Material | Dónde se usa | Color |
|---|---|---|
| `M_Niebla_Sueno` | Islas del tutorial (prefab `VFX_Niebla`) | Lavanda `#CFB7DB` |
| `M_Niebla_Pasillo` | Pasillos del tutorial | Lavanda, más densa |
| `M_Niebla_Colegio` | Reservado para el colegio (aún no se usa) | Arena `#E7C284` |

Propiedades del shader:

| Propiedad | Qué hace | Consejo |
|---|---|---|
| `_Color` | Color de la niebla. La **A** es su transparencia | Usa colores del Design System §3.7 |
| `_Density` | Opacidad general | 0,4–0,8 suele ir bien |
| `_NoiseScale` | Tamaño de las manchas («manchas por metro») | Más alto = manchas más pequeñas. 0,3 ≈ manchas de 3 m |
| `_Speed` (X, Y) | Velocidad del movimiento en m/s, en cada eje del plano | 0,2–0,5. (0, 0) = quieta |
| `_Contrast` (X, Y) | Límites del *smoothstep* del ruido | Bajar X = más superficie cubierta y menos huecos. Subir Y = bordes más suaves. Cuanto más separados, más uniforme: (0,15, 0,6) da jirones con huecos (el de las islas); (−1,2, 1,8), un velo casi liso (el de los pasillos) |
| `_DepthFade` | Distancia (m) en la que la niebla se funde con lo que toca, medida **en perpendicular al plano** (da igual cómo de cenital sea la cámara) | Cuanto más alto respecto a la capa más baja, más se apaga esa capa sobre el suelo: con 0,25 m, la capa a 0,08 m se ve al 32 % (buscado: es un velo a ras de suelo). Si se ve un corte duro donde la niebla cruza al jugador o a un objeto, súbelo un poco. Salas: 0,25; pasillos (capas de pie): 1,5 |
| `_EdgeSoftness` | Cuánto se desvanece hacia los bordes del quad (0–0,5) | Solo para que no se vea el corte del plano: 0,06 en las islas. Si es alto (0,25), la niebla desaparece en el cuarto exterior de la isla y anula `_CenterDensity` |
| `_CenterDensity` | Densidad que queda en el centro del quad (0–1). La niebla se aclara hacia el centro y se queda espesa junto a los bordes | 1 = igual en todo el plano (pasillos). Islas: 0,35, para que el centro, por donde se anda, se vea despejado |
| `_CenterStart` | Distancia al borde (en UV, 0–0,5) donde empieza a aclararse; llega a `_CenterDensity` 0,2 más adentro | Islas: 0,12. Más bajo = centro despejado más grande |

El shader está en `Art/VFX/Niebla/Shaders/SG_Niebla.shadergraph`, con sus funciones en `NieblaDepthFade.hlsl`. **Necesita *Depth Texture* activada** en `Assets/Settings/UniversalRP.asset` (ya lo está). Si la niebla deja de fundirse con el suelo, es lo primero que hay que mirar.

---

## 2. Inspector de `FogLayers`

Está en la raíz de `Assets/_Balatruc/Prefabs/VFX/VFX_Niebla.prefab` (salas) y en el objeto `VFX_Niebla_Pasillo` de cada pasillo del sueño.

- **Toda la niebla:** *Densidad ×*, *Velocidad ×* (0 = quieta) y *Color propio* (cambia el color solo aquí, sin tocar el material).
- **Capas:** una ficha por capa, con:
  - casilla para encenderla o apagarla;
  - *Altura (Y)*;
  - *Velocidad ×* (negativo = sentido contrario);
  - *Tamaño del ruido ×*;
  - *Densidad ×*.

  Que las capas tengan velocidades y tamaños distintos es lo que evita que se vean todas iguales.
- **Añadir capa / Quitar la última:** solo con el prefab abierto (doble clic en `VFX_Niebla`).
- **Material** (plegable): el material dentro del inspector. Cuidado: cambia todos los objetos que lo usan.
- **Restablecer:** vuelve a los valores por defecto. Todo admite Ctrl+Z.

Código: `Code/Presentation/Vfx/FogLayers.cs` (componente) y `Code/Editor/FogLayersEditor.cs` (inspector).

---

## 3. El sueño (tutorial): cobertura y pasillos

La herramienta *Balatruc > Tutorial > Crear o actualizar el sueño* coloca la niebla.

| Dónde | Qué pone |
|---|---|
| Cada isla | Una instancia de `VFX_Niebla` (tres capas tumbadas a 0,08, 0,25 y 0,45 m), escalada a la isla. Las capas no deben pasar de medio metro: el niño mide 1,25 m y, con capas a 0,5 y 0,9 m, quedaba gris y lavado |
| Cada pasillo | `VFX_Niebla_Pasillo`: tres capas **de pie** (`Fog_Front`, `Fog_Near`, `Fog_Far`) con `M_Niebla_Pasillo`. Van de pie porque la cámara del pasillo va casi lateral (5°) |

En `TutorialDreamBuilder.cs`:
- **`FogCoverage`** (al principio del archivo): cuánto cubre la niebla respecto a la isla o al pasillo. 1 = justo, 1,1 = un 10 % más.
- **`AddCorridorFog`**: posición, tamaño y multiplicadores de las capas del pasillo.

> ⚠️ **Los pasillos se regeneran.** Lo que ajustes a mano en `VFX_Niebla_Pasillo` se pierde al volver a ejecutar la herramienta: cámbialo en `AddCorridorFog`. En las salas no pasa: ajusta el prefab `VFX_Niebla`, que la herramienta no toca.

Antes de ejecutar la herramienta, deja la selección vacía (clic en un hueco del *Project*). Si no, el Inspector da errores rojos al sobrescribirse lo que tiene seleccionado. Son inofensivos.

---

## 4. Opciones del jugador

En juego (no en el editor), la niebla obedece a Opciones:

| Opción | Pestaña | Código | Por defecto |
|---|---|---|---|
| Niebla (Sí/No) | Gráficos | `DisplayOptions.FogEnabled` | Sí |
| Densidad de la niebla (0,25–1,5×) | Gráficos | `DisplayOptions.FogDensity` | 1× |
| Reducir animaciones (deja la niebla quieta) | Accesibilidad | `GameplaySettings.ReduceMotion` | No |

Los límites y los valores por defecto están en `Code/Run/DisplayOptions.cs` y `Code/Run/GameplaySettings.cs`. Se guardan en PlayerPrefs: si al probar algo no cambia, revisa que no lo tengas apagado en Opciones.

---

## 5. Poner niebla en otro sitio

1. Arrastra `Prefabs/VFX/VFX_Niebla.prefab` dentro de la sala o del prefab de contenido, con su raíz en el centro del suelo.
2. Ajusta su escala X/Z al tamaño de la sala. Las capas miden 22 × 14 m a escala 1.
3. Cambia el material de las capas si quieres otro color, por ejemplo `M_Niebla_Colegio`, o usa *Color propio* en `FogLayers`.
4. Para un espacio con cámara casi lateral (pasillos), usa capas **de pie** (rotación X = 0) entre las capas de fondo, como en `AddCorridorFog`.

**Rendimiento:** solo está activa la sala o el pasillo actual, así que poner niebla en todas las salas no cuesta más que en una. Lo que cuenta es cuántas capas transparentes cubren la pantalla a la vez: no pases de 4–5.

## 6. Pendiente

- Surco del personaje en la niebla: planificado en [Balatruc · Surco del personaje en la niebla](https://claude.ai/artifact/3LU84njcyjYPd3QeUsnsLd).
- Niebla en el mapa normal (colegio): que `MapBuilder` meta `VFX_Niebla` con `M_Niebla_Colegio` en cada sala.
