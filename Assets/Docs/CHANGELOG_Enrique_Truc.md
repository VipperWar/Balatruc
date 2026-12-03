# Balatruc · Implementación inicial de bazas del Truc

**Responsable:** Enrique Castrillo Casado  
**Rama:** `partida`  
**Fecha:** 8 de noviembre de 2026

## Objetivo

Completar una primera pieza de la lógica de la partida de Truc: comparar dos cartas durante una baza y detectar cuándo se produce una parda.

Esta implementación prepara el núcleo que utilizará `TrucHand` junto con `BetState`, el envit y el marcador.

## Cambios realizados

### Tabla de fuerza de cartas

Se ha implementado `TrickPowerTable` en `Code/Core/Cards/TrickPowerTable.cs`.

La jerarquía base utilizada es:

1. As de espadas.
2. As de bastos.
3. Siete de espadas.
4. Siete de oros.
5. Treses.
6. Sietes de copas y bastos.
7. Seises.
8. Cincos.
9. Cuatros.

Las cartas del mismo grupo tienen la misma fuerza. Por ejemplo, todos los treses empatan entre sí.

La clase expone:

- `GetPower(CardModel card)`: devuelve la fuerza numérica de una carta.
- `Compare(CardModel left, CardModel right)`: devuelve un valor menor que cero, cero o mayor que cero según la comparación.

También se validan las cartas nulas y los números que no pertenecen a la baraja de Truc utilizada por Balatruc.

### Resolución de una baza

Se ha implementado `TrickResolver` en `Code/Core/Truc/TrickResolver.cs`.

El método `Resolve` recibe las dos cartas jugadas y el lado de cada jugador. Devuelve un `TrickResult` con:

- `Winner`: jugador ganador o `-1` si hay empate.
- `IsTie`: indica si la baza es parda.

Los lados válidos son los definidos por `ScoreBoard`:

- `ScoreBoard.Player` (`0`).
- `ScoreBoard.Opponent` (`1`).

Un lado diferente produce `ArgumentOutOfRangeException`.

## Tests añadidos

Se han sustituido los tests que estaban marcados como `Inconclusive` por pruebas reales:

- Verificación de las cartas bravas principales.
- Comparación entre grupos de cartas.
- Empate entre treses.
- Empate entre sietes de copas y bastos.
- Empate entre seises.
- Resolución del ganador de una baza.
- Detección de una parda.
- Rechazo de lados de jugador inválidos.

Archivos modificados:

- `Code/Core/Cards/TrickPowerTable.cs`
- `Code/Core/Truc/TrickResolver.cs`
- `Code/Tests/EditMode/TrickPowerTableTests.cs`
- `Code/Tests/EditMode/TrickResolverTests.cs`

## Límites actuales

Esta tarea resuelve únicamente una baza de dos cartas. Todavía no implementa:

- La máquina de estados completa de una mano.
- El reparto de tres cartas.
- El orden de turnos.
- La resolución de las tres bazas.
- Las reglas de empate entre varias bazas.
- La puntuación final de la mano.
- La conexión con la escena `Combat`.

## Implementación de `TrucHand`

Se ha implementado la máquina de estados de una mano en `Code/Core/Truc/TrucHand.cs`.

La mano recibe tres cartas iniciales por jugador y coordina:

- Turno inicial y alternancia de turnos.
- Cálculo del envit de ambos jugadores.
- Apuestas de Truc, aceptación, rechazo, subida y abandono.
- Juego de cartas hasta tres bazas.
- Resolución de bazas mediante `TrickResolver`.
- Repetición del turno de salida después de una parda.
- Victoria inmediata al conseguir dos bazas.
- Resolución de la mano después de tres bazas.
- Asignación de tantos según la apuesta aceptada o la decisión de rechazo/abandono.

La acción se aplica mediante `TryApply(PlayerAction action)`, manteniendo las reglas fuera de Unity y permitiendo que la futura interfaz y la IA utilicen los mismos comandos.

Se ha añadido `TrucHandTests.cs` con pruebas para:

- Victoria por dos bazas.
- Retorno del turno tras una parda.
- Rechazo de Truc y asignación de un tanto.
- Cálculo y comparación del envit inicial.

## Siguiente paso

Completar la integración de `TrucHand` con la baraja y la escena de combate:

1. Implementar `DeckFactory` para crear y barajar las barajas.
2. Sustituir las manos recibidas manualmente por el reparto de una run.
3. Integrar `TrucHand` con `CombatController`.
4. Conectar las acciones con los botones y las cartas visuales.
5. Añadir la apuesta separada de envit (`Envit`/`Torne`).

