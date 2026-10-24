using System.Collections.Generic;

namespace Balatruc.Core.Map
{
    /// <summary>
    /// Utilidades de Direction: desplazamiento en la cuadrícula, dirección opuesta y dirección entre celdas.
    /// </summary>
    public static class DirectionExtensions
    {
        public static readonly IReadOnlyList<Direction> All =
            new[] { Direction.North, Direction.South, Direction.East, Direction.West };

        /// <summary>Desplazamiento en la cuadrícula al cruzar una puerta en esta dirección.</summary>
        public static GridPos Offset(this Direction direction)
        {
            switch (direction)
            {
                case Direction.North: return new GridPos(0, 1);
                case Direction.South: return new GridPos(0, -1);
                case Direction.East:  return new GridPos(1, 0);
                default:              return new GridPos(-1, 0);
            }
        }

        public static Direction Opposite(this Direction direction)
        {
            switch (direction)
            {
                case Direction.North: return Direction.South;
                case Direction.South: return Direction.North;
                case Direction.East:  return Direction.West;
                default:              return Direction.East;
            }
        }

        /// <summary>Dirección para ir de una celda a otra pegada. false si no son vecinas ortogonales.</summary>
        public static bool TryBetween(GridPos from, GridPos to, out Direction direction)
        {
            foreach (var candidate in All)
            {
                if (from.Step(candidate) == to)
                {
                    direction = candidate;
                    return true;
                }
            }
            direction = Direction.North;
            return false;
        }
    }
}
