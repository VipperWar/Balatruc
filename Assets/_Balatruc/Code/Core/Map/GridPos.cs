using System;

namespace Balatruc.Core.Map
{
    /// <summary>
    /// Celda de la cuadrícula del mapa. x = avance lateral (Este +), y = profundidad (Norte +).
    /// Equivale a Vector2Int, pero Core no puede usar UnityEngine.
    /// </summary>
    [Serializable]
    public struct GridPos : IEquatable<GridPos>
    {
        public int x;
        public int y;

        public GridPos(int x, int y)
        {
            this.x = x;
            this.y = y;
        }

        public GridPos Step(Direction direction) => this + direction.Offset();

        public static GridPos operator +(GridPos a, GridPos b) => new GridPos(a.x + b.x, a.y + b.y);
        public static bool operator ==(GridPos a, GridPos b) => a.x == b.x && a.y == b.y;
        public static bool operator !=(GridPos a, GridPos b) => !(a == b);

        public bool Equals(GridPos other) => this == other;
        public override bool Equals(object obj) => obj is GridPos other && this == other;
        public override int GetHashCode() => unchecked((x * 397) ^ y);
        public override string ToString() => $"({x}, {y})";
    }
}
