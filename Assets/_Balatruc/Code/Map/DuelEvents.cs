using System;
using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Avisos de los duelos provisionales del mapa (de sala y de pasillo), para quien tenga que reaccionar sin
    /// conocer el componente concreto: el guion del tutorial, y más adelante el HUD o los logros.
    /// El id es el de la SALA que se disputa (RoomNode.id), juegue el duelo en la sala o en el pasillo.
    /// </summary>
    public static class DuelEvents
    {
        /// <summary>Duelo ganado: la sala ya está resuelta.</summary>
        public static event Action<int> Won;

        /// <summary>Duelo perdido (solo si el duelo admite derrota, como en el tutorial): se puede repetir.</summary>
        public static event Action<int> Lost;

        /// <summary>Duelo pasado sin jugar (el rival ha huido por un objeto): la sala ya está resuelta, sin premio.</summary>
        public static event Action<int> Skipped;

        public static void RaiseWon(int roomId) => Won?.Invoke(roomId);
        public static void RaiseLost(int roomId) => Lost?.Invoke(roomId);
        public static void RaiseSkipped(int roomId) => Skipped?.Invoke(roomId);

        // Enter Play Mode sin domain reload: los estáticos sobreviven entre Play y Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Won = null;
            Lost = null;
            Skipped = null;
        }
    }
}
