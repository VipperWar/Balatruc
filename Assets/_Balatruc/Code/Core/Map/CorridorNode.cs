using System;

namespace Balatruc.Core.Map
{
    /// <summary>
    /// Pasillo entre dos salas pegadas (modo RoomCorridorRoom). Hay uno por cada conexión del FloorMap.
    /// fromId es la sala más cercana a la entrada, así que «ir hacia delante» es de fromId a toId.
    /// Solo datos: se puede guardar con JsonUtility.
    /// </summary>
    [Serializable]
    public sealed class CorridorNode
    {
        public int id;
        public int fromId;
        public int toId;

        /// <summary>Puerta de fromId por la que se entra al pasillo (hacia toId).</summary>
        public Direction direction;

        /// <summary>Lleva a la sala secreta: su puerta está oculta desde fromId.</summary>
        public bool hidden;

        public CorridorEncounter encounter;

        // Estado de la expedición: un pasillo despejado no vuelve a tener duelo.
        public bool visited;
        public bool resolved;

        public bool Connects(int a, int b) => (fromId == a && toId == b) || (fromId == b && toId == a);

        /// <summary>La sala del otro extremo. -1 si `roomId` no es ninguno de los dos.</summary>
        public int Other(int roomId) => roomId == fromId ? toId : roomId == toId ? fromId : -1;
    }
}
