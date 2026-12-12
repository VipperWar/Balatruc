# Balatruc · ToDo

Tareas pendientes que aún no se han empezado. Al terminar una, se marca `[x]` y se apunta en el changelog que toque.

---

## HUD de exploración

> Notas sobre una captura del tutorial «El sueño del Truc» (3/12/2026).

- [ ] **Botones de teclas más transparentes.** Bajar la opacidad de los botones ESC, TAB y M para que no molesten. Están en `Code/Map/ExplorationHud.cs`. Se podría añadir una opción de opacidad en Opciones, igual que la del minimapa (`GameplaySettings.MinimapOpacity`).
- [ ] **Esquinas redondeadas en el minimapa.** El recuadro de arriba (Entrada · Combate · Tesoro) tiene las esquinas rectas. Está en `Code/Map/MinimapView.cs`.
- [ ] **Mismos colores en el minimapa y la casilla del objeto.** El recuadro del minimapa debe usar los mismos colores que la casilla del objeto activo (tecla Q, borde dorado), que está en `Code/Map/ItemsHudView.cs`. Usar los colores del sistema de diseño (`DesignSystem_Balatruc.md`).
- [ ] **Poder ocultar o cerrar el cuadro de texto del tutorial.** Es el cuadro de abajo (por ejemplo «Se ha abierto una puerta de luz…»), que se muestra con `TutorialDirector.Show`. Si se cierra, hay que decidir si vuelve a salir con la pista siguiente. Añadir la tecla a la lista de controles (`Run/GameControls.cs`).
