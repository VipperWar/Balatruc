using Balatruc.Core.Map;

namespace Balatruc.Data
{
    /// <summary>
    /// Un duelo pendiente junto al jugador: el rival del pasillo en el que está o el jefe de la sala.
    /// Lo da IItemContext.CurrentEncounter (null si no hay ninguno), para que los objetos actúen sobre él sin buscar
    /// nada en la escena. Lo implementan CorridorDuel y FloorExit.
    /// </summary>
    public interface IDuelEncounter
    {
        DuelKind Kind { get; }

        /// <summary>El duelo sigue pendiente: ni ganado ni pasado. Si no, deja de ser el encuentro actual.</summary>
        bool IsPending { get; }

        /// <summary>Se puede pasar sin jugar (Skip): rivales normales fuera del tutorial.</summary>
        bool CanBeSkipped { get; }

        /// <summary>
        /// El rival se va y se pasa sin jugar: el duelo queda despejado, sin recompensa ni carga del activo
        /// (RunEventKind.DuelSkipped). No hace nada si !CanBeSkipped.
        /// </summary>
        void Skip();

        /// <summary>
        /// Ventaja guardada para cuando se juegue este duelo: tantos de salida de cada lado. Se acumula y se guarda
        /// con la partida hasta que se juegue (RunState.duelBoons).
        /// </summary>
        void AddStartScore(int player, int rival);
    }
}
