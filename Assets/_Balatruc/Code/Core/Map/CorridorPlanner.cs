using System.Collections.Generic;
using System.Linq;

namespace Balatruc.Core.Map
{
    /// <summary>
    /// Capa de pasillos (modo RoomCorridorRoom) sobre un FloorMap ya generado.
    ///
    /// No usa rng ni modifica el mapa: es una lectura determinista del FloorMap. Así el modo sala-sala
    /// sigue generando exactamente los mismos pisos y las dos versiones comparten semilla y salas.
    ///
    /// Dos formas de repartir los duelos (roomDuels):
    ///   · false (por ahora la del juego): el duelo va en UN pasillo, el de llegada desde la entrada.
    ///   · true (propuesta 3): el duelo pertenece a la sala de combate. Todo pasillo que entra en ella lo puede
    ///     lanzar (encounter = Combat) y se juega en el primero que se cruce; al ganarlo se resuelve la sala
    ///     (RoomNode.resolved) y los demás quedan libres. DuelRoom dice qué sala se disputa al cruzar.
    ///
    /// Reglas (provisionales, pendientes de validar con el equipo):
    ///   · Un pasillo por conexión, orientado desde la sala más cercana a la entrada.
    ///   · El duelo de cada sala de combate pasa al pasillo por el que se llega a ella desde la entrada
    ///     (el de su sala «padre» en un recorrido en anchura; un ciclo no añade duelos); la sala queda
    ///     como sala de paso (IsTransitRoom). Así se mantienen el número de duelos y la garantía
    ///     del GDD 7.1 (un duelo en la ruta obligatoria).
    ///   · El pasillo de la sala secreta está oculto y nunca tiene duelo.
    /// </summary>
    public static class CorridorPlanner
    {
        public static List<CorridorNode> Plan(FloorMap map) => Plan(map, roomDuels: false);

        public static List<CorridorNode> Plan(FloorMap map, bool roomDuels)
        {
            var depth = Depths(map, out var parent);
            var corridors = new List<CorridorNode>();

            // Orden estable: por profundidad de la sala de destino y luego por id.
            var edges = map.rooms
                .SelectMany(r => r.connections.Where(c => c > r.id).Select(c => (a: r.id, b: c)))
                .Select(e => depth[e.a] <= depth[e.b] ? (from: e.a, to: e.b) : (from: e.b, to: e.a))
                .OrderBy(e => depth[e.to]).ThenBy(e => e.to).ThenBy(e => e.from)
                .ToList();

            foreach (var (from, to) in edges)
            {
                DirectionExtensions.TryBetween(map.Get(from).pos, map.Get(to).pos, out var direction);
                corridors.Add(new CorridorNode
                {
                    id = corridors.Count,
                    fromId = from,
                    toId = to,
                    direction = direction,
                    hidden = map.IsHiddenDoor(from, to),
                    encounter = HasDuel(map, from, to, parent, roomDuels) ? CorridorEncounter.Combat : CorridorEncounter.None
                });
            }
            return corridors;
        }

        private static bool HasDuel(FloorMap map, int from, int to, Dictionary<int, int> parent, bool roomDuels)
        {
            if (map.IsHiddenDoor(from, to)) return false;
            if (!roomDuels) return map.Get(to).type == RoomType.Combat && parent[to] == from;
            return map.Get(to).type == RoomType.Combat || map.Get(from).type == RoomType.Combat;
        }

        /// <summary>
        /// Duelo de sala (roomDuels): sala de combate que se disputa al cruzar el pasillo entrando por `enteringFrom`,
        /// o -1 si no hay (la de destino no es de combate o ya está resuelta).
        /// </summary>
        public static int DuelRoom(FloorMap map, CorridorNode corridor, int enteringFrom)
        {
            int target = corridor.Other(enteringFrom);
            if (target < 0) return -1;
            var room = map.Get(target);
            return room.type == RoomType.Combat && !room.resolved ? target : -1;
        }

        /// <summary>En modo pasillos, la sala no tiene contenido propio: su duelo está en el pasillo.</summary>
        public static bool IsTransitRoom(RoomNode room) => room.type == RoomType.Combat;

        /// <summary>Pasillo que une dos salas. null si no están conectadas.</summary>
        public static CorridorNode Find(IReadOnlyList<CorridorNode> corridors, int a, int b)
        {
            foreach (var c in corridors)
                if (c.Connects(a, b)) return c;
            return null;
        }

        /// <summary>Todo camino de la entrada a la salida pasa por este pasillo.</summary>
        public static bool IsMandatory(FloorMap map, CorridorNode corridor)
        {
            var seen = new HashSet<int> { map.entranceId };
            var queue = new Queue<int>();
            queue.Enqueue(map.entranceId);
            while (queue.Count > 0)
            {
                int room = queue.Dequeue();
                foreach (int next in map.Get(room).connections)
                {
                    if (corridor.Connects(room, next) || !seen.Add(next)) continue;
                    queue.Enqueue(next);
                }
            }
            return !seen.Contains(map.exitId);
        }

        /// <summary>Distancia en conexiones desde la entrada y sala desde la que se llega antes (recorrido en anchura).</summary>
        private static Dictionary<int, int> Depths(FloorMap map, out Dictionary<int, int> parent)
        {
            var depth = new Dictionary<int, int> { [map.entranceId] = 0 };
            parent = new Dictionary<int, int> { [map.entranceId] = -1 };
            var queue = new Queue<int>();
            queue.Enqueue(map.entranceId);
            while (queue.Count > 0)
            {
                int room = queue.Dequeue();
                foreach (int next in map.Get(room).connections)
                {
                    if (depth.ContainsKey(next)) continue;
                    depth[next] = depth[room] + 1;
                    parent[next] = room;
                    queue.Enqueue(next);
                }
            }
            // Salas aisladas (mapa inválido): al final, para no romper el orden.
            foreach (var r in map.rooms)
            {
                if (depth.ContainsKey(r.id)) continue;
                depth[r.id] = int.MaxValue;
                parent[r.id] = -1;
            }
            return depth;
        }
    }
}
