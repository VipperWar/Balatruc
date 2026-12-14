using Balatruc.Core.Map;

namespace Balatruc.Data
{
    /// <summary>Lo que pasa en la expedición y pueden escuchar los objetos (IItemTriggeredEffect).</summary>
    public enum RunEventKind
    {
        /// <summary>Va a empezar un duelo: los objetos pueden cambiar su preparación (RunEvent.Preparation).</summary>
        DuelStarting,

        /// <summary>Duelo ganado (ya se han dado la recompensa y la carga del activo).</summary>
        DuelWon,

        /// <summary>Duelo perdido.</summary>
        DuelLost,

        /// <summary>Se ha pasado un duelo sin jugarlo (el rival ha huido): sin recompensa ni carga.</summary>
        DuelSkipped,

        /// <summary>Se sale del piso por la salida, antes de generar el siguiente.</summary>
        FloorLeft
    }

    /// <summary>
    /// Un suceso de la expedición. Lo reparte RunInventory a los efectos de los objetos que se llevan (activo,
    /// acompañante y pasivos) que implementan IItemTriggeredEffect.
    /// </summary>
    public readonly struct RunEvent
    {
        public RunEvent(RunEventKind kind, DuelKind duel = DuelKind.Normal, int floorIndex = 0, DuelPreparation preparation = null)
        {
            Kind = kind;
            Duel = duel;
            FloorIndex = floorIndex;
            Preparation = preparation;
        }

        public RunEventKind Kind { get; }

        /// <summary>Tipo de duelo (en los sucesos de duelo).</summary>
        public DuelKind Duel { get; }

        /// <summary>Piso (0 = el primero) en el que pasa: en FloorLeft, el que se deja.</summary>
        public int FloorIndex { get; }

        /// <summary>Solo en DuelStarting: lo que se puede cambiar del duelo antes de empezar.</summary>
        public DuelPreparation Preparation { get; }

        public bool IsDuel => Kind != RunEventKind.FloorLeft;

        public static RunEvent DuelStarting(DuelPreparation preparation, int floorIndex) =>
            new RunEvent(RunEventKind.DuelStarting, preparation.Kind, floorIndex, preparation);
    }
}
