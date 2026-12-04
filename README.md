# Balatruc

Roguelike de cartas 1 contra 1 en el que cada combate es una partida de Truc valencià, con la estética y el ritmo de Balatro. Un personaje chibi recorre un mapa de salas generado por semilla; los cofres mejoran las cartas y cada run es distinta.

- **Motor:** Unity 6000.3.24f1, URP 3D.
- **Repositorio:** trabajamos en ramas `feature/<nombre>` y se integran en `main` con Pull Request.

## Documentación

| Documento | Para qué sirve |
|---|---|
| [ARCHITECTURE.md](ARCHITECTURE.md) | Capas de código, escenas, dónde va cada cosa, qué está hecho y qué es esqueleto, problemas conocidos. **Léelo antes de empezar.** |
| [CARTAS_ESPECIALES.md](CARTAS_ESPECIALES.md) | Resumen del diseño e implementación de las cartas especiales y arquetipos (GDD §9.3). |
| [CHANGELOG_Enrique_CartasEspeciales](Assets/Docs/CHANGELOG_Enrique_CartasEspeciales.md) | Registro de cambios detallado de la rama `feature/Enrique-cartas`. |

### Assets de terceros

| Documento | Para qué sirve |
|---|---|
| [CraftCards — README](Assets/Ace%20Horizon%20Studios/CraftCards/README.md) | Primeros pasos con el framework de cartas y escenas de ejemplo |
| [CraftCards — CHANGELOG](Assets/Ace%20Horizon%20Studios/CraftCards/CHANGELOG.md) | Cambios entre versiones del asset |
| [CraftCards — Manual (PDF)](Assets/Ace%20Horizon%20Studios/CraftCards/_Documentation/CraftCards_Manual.pdf) | Manual completo del framework |

## Empezar

1. Clona el repo (necesitas [Git LFS](https://git-lfs.com/): los modelos, texturas y lightmaps van por LFS).
2. Abre el proyecto con Unity 6000.3.24f1.
3. Sigue la sección *Cómo empezar a trabajar* de [ARCHITECTURE.md](ARCHITECTURE.md).
