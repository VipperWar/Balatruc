using System;
using Balatruc.Core.Map;
using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// El trigger activa el acceso o su cierre. Dentro del acceso, solo la primera
    /// conexión de llegada lleva fachada. Los otros caminos conservan el portillo.
    /// </summary>
    [RequireComponent(typeof(RoomController))]
    public sealed class PlaygroundLayout : MonoBehaviour
    {
        [Serializable]
        private struct Side
        {
            public Direction direction;
            public GameObject fence;
            public GameObject gate;
            public GameObject building;
        }

        [SerializeField] private Side[] sides = Array.Empty<Side>();

        internal void Arrange(RoomController room, FloorMap map, Direction? arrival)
        {
            var node = room.Node;
            // Guardamos el vecino, no el último sentido de la marcha. El id 0 es válido.
            if (node.playgroundEntryNeighbor < 0 && arrival.HasValue &&
                room.Door(arrival.Value).State == DoorState.Open &&
                map.TryGetNeighbor(node.id, arrival.Value, out int from))
                node.playgroundEntryNeighbor = from;

            foreach (var side in sides)
            {
                bool facade = map.TryGetNeighbor(node.id, side.direction, out int neighbor)
                    && neighbor == node.playgroundEntryNeighbor
                    && room.Door(side.direction).State == DoorState.Open;
                side.fence.SetActive(!facade);
                side.gate.SetActive(!facade);
                side.building.SetActive(facade);

                // El marco del colegio deja 1 m de paso. Al rozar una jamba desde
                // el patio no debe dispararse la zona de 2 m del portillo doble.
                if (room.Door(side.direction).TryGetComponent<BoxCollider>(out var zone))
                {
                    var size = zone.size;
                    size.x = facade ? 0.8f : 1.94f;
                    zone.size = size;
                }
            }
        }
    }
}
