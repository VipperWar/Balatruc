using System;
using System.Collections.Generic;

namespace Balatruc.Core.Map
{
    /// <summary>
    /// Un piso: lista de salas y sus conexiones. Cada conexión es una puerta Norte/Sur/Este/Oeste
    /// entre dos celdas pegadas. Se serializa con JsonUtility dentro de RunState.
    /// </summary>
    [Serializable]
    public sealed class FloorMap
    {
        public int floorIndex;
        public int entranceId;
        public int exitId;

        /// <summary>true si el generador falló y se usó el mapa seguro predefinido.</summary>
        public bool usedFallback;

        /// <summary>Semilla para lo visual (qué forma de sala se elige), para que recargar dé el mismo escenario.</summary>
        public int visualSeed;

        public List<RoomNode> rooms = new List<RoomNode>();

        public RoomNode Get(int id) => rooms[id];

        public void Connect(int a, int b)
        {
            if (!rooms[a].connections.Contains(b)) rooms[a].connections.Add(b);
            if (!rooms[b].connections.Contains(a)) rooms[b].connections.Add(a);
        }

        /// <summary>Sala a la que se llega cruzando la puerta `direction` de la sala `id`. false si esa puerta no existe.</summary>
        public bool TryGetNeighbor(int id, Direction direction, out int neighbor)
        {
            var target = Get(id).pos.Step(direction);
            foreach (int other in Get(id).connections)
            {
                if (Get(other).pos == target)
                {
                    neighbor = other;
                    return true;
                }
            }
            neighbor = -1;
            return false;
        }

        /// <summary>La puerta de `fromId` hacia `toId` está oculta (entrada a la sala secreta).</summary>
        public bool IsHiddenDoor(int fromId, int toId) => Get(toId).secret && !Get(fromId).secret;
    }
}
