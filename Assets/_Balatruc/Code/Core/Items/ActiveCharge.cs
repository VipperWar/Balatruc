using System;

namespace Balatruc.Core.Items
{
    /// <summary>Cómo se recarga la barra de un objeto activo.</summary>
    public enum RechargeMode
    {
        /// <summary>Ganando duelos: 1 parte contra un rival normal, 2 contra el guardián o el jefe.</summary>
        Victories,

        /// <summary>Con el tiempo de exploración (solo barras de 1 parte). Ganar un duelo también la llena.</summary>
        Time
    }

    /// <summary>
    /// Barra de carga de un objeto activo, como en The Binding of Isaac: tiene de 1 a N partes, solo se puede usar
    /// llena y al usarlo se vacía. Lo que sobra al llenarla se pierde. Sin Unity, para poder probarlo (ActiveChargeTests).
    /// </summary>
    [Serializable]
    public struct ActiveCharge
    {
        /// <summary>Partes de la barra de un objeto activo como máximo (las de Isaac llegan a 12).</summary>
        public const int MaxParts = 12;

        /// <summary>Partes que da ganar un duelo.</summary>
        public static int ForVictory(bool guardianOrBoss) => guardianOrBoss ? 2 : 1;

        /// <summary>Partes llenas (0..parts).</summary>
        public int charge;

        /// <summary>Segundos acumulados hacia la siguiente parte (solo con recarga por tiempo).</summary>
        public float timer;

        public static ActiveCharge Full(int parts) => new ActiveCharge { charge = ClampParts(parts) };

        public bool IsFull(int parts) => charge >= ClampParts(parts);

        /// <summary>Suma partes sin pasarse del máximo (lo que sobra se pierde). Llena, el tiempo vuelve a 0.</summary>
        public ActiveCharge Add(int amount, int parts)
        {
            int max = ClampParts(parts);
            var next = this;
            next.charge = Math.Max(0, Math.Min(max, charge + amount));
            if (next.charge >= max) next.timer = 0f;
            return next;
        }

        /// <summary>Avanza la recarga por tiempo: cada <paramref name="secondsPerPart"/> segundos, una parte.</summary>
        public ActiveCharge Tick(float seconds, float secondsPerPart, int parts)
        {
            int max = ClampParts(parts);
            if (charge >= max || secondsPerPart <= 0f || seconds <= 0f) return this;

            var next = this;
            next.timer += seconds;
            while (next.timer >= secondsPerPart && next.charge < max)
            {
                next.timer -= secondsPerPart;
                next.charge++;
            }
            if (next.charge >= max) next.timer = 0f;
            return next;
        }

        /// <summary>Al usarlo: la barra se vacía.</summary>
        public static ActiveCharge Empty => default;

        /// <summary>
        /// Lo lleno de la barra (0–1) para dibujarla. Con recarga por tiempo cuenta también la parte que se está llenando.
        /// </summary>
        public float Fill(int parts, float secondsPerPart, bool byTime)
        {
            int max = ClampParts(parts);
            float filled = charge;
            if (byTime && charge < max && secondsPerPart > 0f) filled += Math.Min(1f, timer / secondsPerPart);
            return Math.Max(0f, Math.Min(1f, filled / max));
        }

        public static int ClampParts(int parts) => Math.Max(1, Math.Min(MaxParts, parts));
    }
}
