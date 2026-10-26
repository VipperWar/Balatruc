using System;

namespace Balatruc.Core.Map
{
    /// <summary>
    /// Regla de reparto de un tipo de sala variable: mínimo, máximo, pesos del sorteo y colocación.
    /// </summary>
    [Serializable]
    public struct RoomRule
    {
        public RoomType type;

        /// <summary>Se coloca siempre, antes del sorteo.</summary>
        public int min;

        /// <summary>Nunca se supera. -1 = sin límite.</summary>
        public int max;

        /// <summary>Peso en el sorteo mientras no hay ninguna sala de este tipo.</summary>
        public int weight;

        /// <summary>Peso en el sorteo cuando ya hay al menos una (para que «la 2ª sea rara»).</summary>
        public int repeatWeight;

        /// <summary>Si es mayor que 0, en pisos con menos salas el máximo baja a 1.</summary>
        public int fullMaxFromRooms;

        /// <summary>A partir de la 2ª, solo existe como sala secreta (nunca sale en el sorteo normal).</summary>
        public bool extraCopiesAreSecret;

        /// <summary>Se coloca en un callejón sin salida si hay alguno libre (tienda y tesoro, como en Isaac).</summary>
        public bool preferDeadEnd;

        /// <summary>Si está activo, la probabilidad de que el piso tenga al menos una es exactamente presenceChance.</summary>
        public bool controlPresence;

        /// <summary>Probabilidad de presencia (0–1) cuando controlPresence está activo.</summary>
        public float presenceChance;

        public RoomRule(RoomType type, int min, int max, int weight, int repeatWeight)
        {
            this.type = type;
            this.min = min;
            this.max = max;
            this.weight = weight;
            this.repeatWeight = repeatWeight;
            fullMaxFromRooms = 0;
            extraCopiesAreSecret = false;
            preferDeadEnd = false;
            controlPresence = false;
            presenceChance = 0f;
        }

        /// <summary>Máximo efectivo para un piso de `roomCount` salas (-1 = sin límite).</summary>
        public int MaxFor(int roomCount)
        {
            if (fullMaxFromRooms > 0 && roomCount < fullMaxFromRooms)
                return max < 0 ? 1 : Math.Min(max, 1);
            return max;
        }

        public bool IsFull(int count, int roomCount)
        {
            int limit = MaxFor(roomCount);
            return limit >= 0 && count >= limit;
        }
    }
}
