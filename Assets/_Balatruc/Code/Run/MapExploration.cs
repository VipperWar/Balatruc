using UnityEngine;

namespace Balatruc.Run
{
    /// <summary>El piso que se está explorando, visto desde los objetos (lo cumple MapBuilder).</summary>
    public interface IExplorationMap
    {
        /// <summary>
        /// Salas secretas aún sin conocer con entrada directa desde la sala en la que está el jugador. 0 si está en un
        /// pasillo, cambiando de sala o no hay piso.
        /// </summary>
        int ConcealedSecretsNextToPlayer { get; }

        /// <summary>Descubre esas salas: su puerta se abre, salen en el mapa y se guarda. Devuelve cuántas.</summary>
        int RevealSecretsNextToPlayer();
    }

    /// <summary>
    /// El piso en exploración (IExplorationMap), para IItemContext. MapBuilder se apunta al activarse y se borra al
    /// desactivarse. Sin piso (duelo suelto, menú), Current es null.
    /// </summary>
    public static class MapExploration
    {
        private static IExplorationMap current;

        // Enter Play Mode sin domain reload: los estáticos sobreviven entre Play y Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => current = null;

        public static IExplorationMap Current
        {
            get
            {
                if (current is Object unityObject && unityObject == null) current = null; // destruido sin borrarse
                return current;
            }
        }

        public static void Begin(IExplorationMap map) => current = map;

        public static void End(IExplorationMap map)
        {
            if (current == map) current = null;
        }
    }
}
