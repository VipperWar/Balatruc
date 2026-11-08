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

## Siguiente paso

Implementar `TrucHand` para coordinar:

1. Reparto.
2. Envit.
3. Apuestas mediante `BetState`.
4. Juego de cartas.
5. Resolución de bazas mediante `TrickResolver`.
6. Victoria de la mano y asignación de tantos.

