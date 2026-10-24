using System;
using Balatruc.Core.Common;

namespace Balatruc.Run
{
    /// <summary>
    /// Crea un SeededRng por sistema (mapa, botín, barajado) a partir de la semilla de la run.
    /// Cada sistema e índice (p. ej., cada piso) tiene su propia secuencia, así que generar el piso 2
    /// no depende de cuántos números haya gastado el botín del piso 1.
    /// </summary>
    public sealed class SeedService
    {
        public int RunSeed { get; }

        public SeedService(int runSeed)
        {
            RunSeed = runSeed;
        }

        /// <summary>Rng del sistema indicado. Para el mapa, index = número de piso.</summary>
        public SeededRng Create(RngSystem system, int index = 0) =>
            new SeededRng(SeededRng.Derive(RunSeed, (int)system, index));

        /// <summary>Semilla nueva para empezar una run (no reproducible, como debe ser).</summary>
        public static int NewRunSeed() => Guid.NewGuid().GetHashCode();
    }
}
