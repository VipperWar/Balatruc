using System.Collections.Generic;
using Balatruc.Data;
using UnityEngine;

namespace Balatruc.Run
{
    /// <summary>
    /// Duelos pendientes junto al jugador (IDuelEncounter): el rival del pasillo en el que está o el jefe de la sala.
    /// Los encuentros se apuntan al activarse (solo está activo el pasillo o la sala en la que está el jugador) y se
    /// borran al desactivarse. Es lo que da IItemContext.CurrentEncounter, para que los objetos no busquen nada en la
    /// escena.
    /// </summary>
    public static class DuelEncounters
    {
        private static readonly List<IDuelEncounter> Active = new List<IDuelEncounter>();

        // Enter Play Mode sin domain reload: los estáticos sobreviven entre Play y Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();

        /// <summary>El último encuentro apuntado que sigue pendiente, o null.</summary>
        public static IDuelEncounter Current
        {
            get
            {
                for (int i = Active.Count - 1; i >= 0; i--)
                {
                    var encounter = Active[i];
                    if (encounter == null || (encounter is Object unityObject && unityObject == null))
                    {
                        Active.RemoveAt(i); // destruido sin desapuntarse
                        continue;
                    }
                    if (encounter.IsPending) return encounter;
                }
                return null;
            }
        }

        public static void Enter(IDuelEncounter encounter)
        {
            if (encounter == null) return;
            Active.Remove(encounter);
            Active.Add(encounter);
        }

        public static void Leave(IDuelEncounter encounter) => Active.Remove(encounter);
    }
}
