using System;
using System.Collections.Generic;
using System.Linq;
using Balatruc.Core.Common;

namespace Balatruc.Core.Map
{
    /// <summary>
    /// Pasillos de un FloorMap ya generado: uno por conexión, y en ellos los duelos del piso
    /// (modelo «solo pasillos de duelo»: ya no hay salas de duelo; la única sala con duelo es la del jefe).
    ///
    /// No modifica el mapa. Los duelos salen de un rng derivado del propio piso (visualSeed, piso y DuelSalt), así que
    /// el mismo FloorMap da siempre los mismos pasillos con los mismos duelos: en el generador, al empezar la run,
    /// en la consola y en los tests. La run los guarda (RunState.currentCorridors) con su estado.
    ///
    /// Reglas de los duelos (MapGenerationSettings):
    ///   · Cuántos: duelsByFloor (2 en el piso 1 y 3 en el 2 por defecto).
    ///   · Uno obligatorio (GDD 7.1): con guardianRoom, en los pisos sin jefe, el guardián en el pasillo que entra en la
    ///     salida (obligatorio porque la salida tiene una sola puerta); si no, un pasillo obligatorio al azar.
    ///   · Con treasureDuel, uno en el pasillo que entra en la sala del tesoro: el tesoro siempre se gana.
    ///   · El resto, en pasillos al azar. Pueden guardar la tienda.
    ///   · Nunca en el pasillo oculto de la sala secreta ni (salvo el guardián) en el que entra en la salida o el jefe.
    /// </summary>
    public static class CorridorPlanner
    {
        /// <summary>Sal del rng de los duelos ("DUEL").</summary>
        public const int DuelSalt = 0x4455454C;

        /// <summary>Pasillos del piso con sus duelos.</summary>
        public static List<CorridorNode> Plan(FloorMap map, MapGenerationSettings settings) =>
            Plan(map, settings, out _);

        /// <summary>Pasillos del piso con sus duelos. problem = null si caben todos los duelos.</summary>
        public static List<CorridorNode> Plan(FloorMap map, MapGenerationSettings settings, out string problem)
        {
            problem = null;
            var corridors = Corridors(map);
            int wanted = settings.DuelsFor(map.floorIndex);
            var rng = new SeededRng(SeededRng.Derive(map.visualSeed, DuelSalt, map.floorIndex));

            var intoExit = corridors.FirstOrDefault(c => c.toId == map.exitId);
            var candidates = corridors.Where(c => !c.hidden && c != intoExit).ToList();
            int placed = 0;

            void Mark(CorridorNode c)
            {
                c.encounter = CorridorEncounter.Combat;
                candidates.Remove(c);
                placed++;
            }

            // 1. Duelo asegurado: el guardián o un pasillo obligatorio al azar.
            bool bossFloor = map.Get(map.exitId).type == RoomType.Boss;
            if (settings.guardianRoom && !bossFloor && intoExit != null)
            {
                Mark(intoExit);
                intoExit.guardian = true;
            }
            else
            {
                var mandatory = candidates.Where(c => IsMandatory(map, c)).ToList();
                if (mandatory.Count == 0) { problem = "No hay ningún pasillo obligatorio para el duelo asegurado"; return corridors; }
                Mark(rng.Pick(mandatory));
            }

            // 2. El tesoro siempre se gana: duelo en el pasillo que entra en él (si no lo tiene ya).
            if (settings.treasureDuel)
                foreach (var chest in map.rooms.Where(r => r.type == RoomType.Chest))
                {
                    var intoChest = TreasureCorridor(corridors, chest.id);
                    if (intoChest != null && intoChest.encounter != CorridorEncounter.Combat) Mark(intoChest);
                }

            // 3. El resto, al azar (orden barajado para no favorecer ninguna posición).
            rng.Shuffle(candidates);
            foreach (var c in candidates.ToList())
            {
                if (placed >= wanted) break;
                Mark(c);
            }
            if (placed < wanted) problem = $"Solo caben {placed} de {wanted} duelos";
            if (placed > wanted) problem = $"Hacen falta {placed} duelos y solo hay {wanted} (guardián y tesoro)";
            return corridors;
        }

        /// <summary>Pasillo por el que se entra en la sala del tesoro (viniendo de la entrada). null si no lo hay.</summary>
        public static CorridorNode TreasureCorridor(IReadOnlyList<CorridorNode> corridors, int chestId)
        {
            foreach (var c in corridors)
                if (c.toId == chestId && !c.hidden) return c;
            return null;
        }

        /// <summary>
        /// Pasillos sin duelos: uno por conexión, orientado desde la sala más cercana a la entrada (fromId) y con ids
        /// estables (por profundidad de la sala de destino y luego por id). El pasillo de la sala secreta, oculto.
        /// </summary>
        public static List<CorridorNode> Corridors(FloorMap map)
        {
            var depth = Depths(map);
            var corridors = new List<CorridorNode>();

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
                    encounter = CorridorEncounter.None
                });
            }
            return corridors;
        }

        /// <summary>
        /// Reglas de los duelos de un piso (las comprueba MapValidator). null si las cumple.
        /// </summary>
        public static string Check(FloorMap map, IReadOnlyList<CorridorNode> corridors, MapGenerationSettings settings)
        {
            int edges = map.rooms.Sum(r => r.connections.Count) / 2;
            if (corridors.Count != edges) return $"{corridors.Count} pasillos para {edges} conexiones";

            var duels = corridors.Where(c => c.encounter == CorridorEncounter.Combat).ToList();
            if (duels.Count != settings.DuelsFor(map.floorIndex))
                return $"{duels.Count} duelos, se esperaban {settings.DuelsFor(map.floorIndex)}";
            if (duels.Any(c => c.hidden)) return "Duelo en un pasillo oculto";
            if (duels.Any(c => c.toId == map.exitId && !c.guardian)) return "Duelo en el pasillo de la salida sin ser el guardián";
            if (!duels.Any(c => IsMandatory(map, c))) return "Se puede llegar a la salida sin pasar por un pasillo con duelo";

            if (settings.treasureDuel)
                foreach (var chest in map.rooms.Where(r => r.type == RoomType.Chest))
                    if (TreasureCorridor(corridors, chest.id)?.encounter != CorridorEncounter.Combat)
                        return "El pasillo del tesoro no tiene duelo";

            var guardians = corridors.Where(c => c.guardian).ToList();
            bool bossFloor = map.Get(map.exitId).type == RoomType.Boss;
            if (settings.guardianRoom && !bossFloor)
            {
                if (guardians.Count != 1 || guardians[0].toId != map.exitId || guardians[0].encounter != CorridorEncounter.Combat)
                    return "El guardián no está en el pasillo de la salida";
            }
            else if (guardians.Count > 0) return bossFloor ? "Hay guardián en el piso del jefe" : "Hay guardián sin guardianRoom";
            return null;
        }

        /// <summary>El pasillo tiene un duelo sin ganar: corta el paso hasta ganarlo.</summary>
        public static bool HasPendingDuel(CorridorNode corridor) =>
            corridor != null && corridor.encounter == CorridorEncounter.Combat && !corridor.resolved;

        /// <summary>
        /// Sala sin contenido propio con pasillos: la sala de combate del tutorial (su duelo está en el pasillo que
        /// lleva a ella, y la sala muestra transitContent). Los pisos generados ya no tienen salas de combate.
        /// </summary>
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

        /// <summary>Mínimo de duelos que hay que ganar para ir de la entrada a la salida (sin contar el del jefe).</summary>
        public static int MinDuelsToExit(FloorMap map, IReadOnlyList<CorridorNode> corridors)
        {
            var cost = map.rooms.ToDictionary(r => r.id, _ => int.MaxValue);
            var deque = new LinkedList<int>();
            cost[map.entranceId] = 0;
            deque.AddFirst(map.entranceId);
            while (deque.Count > 0)
            {
                int room = deque.First.Value;
                deque.RemoveFirst();
                foreach (var c in corridors)
                {
                    int next = c.Other(room);
                    if (next < 0) continue;
                    int w = c.encounter == CorridorEncounter.Combat ? 1 : 0;
                    if (cost[room] + w >= cost[next]) continue;
                    cost[next] = cost[room] + w;
                    if (w == 0) deque.AddFirst(next); else deque.AddLast(next);
                }
            }
            return cost[map.exitId];
        }

        /// <summary>Distancia en conexiones desde la entrada (recorrido en anchura). Salas aisladas: al final.</summary>
        private static Dictionary<int, int> Depths(FloorMap map)
        {
            var depth = new Dictionary<int, int> { [map.entranceId] = 0 };
            var queue = new Queue<int>();
            queue.Enqueue(map.entranceId);
            while (queue.Count > 0)
            {
                int room = queue.Dequeue();
                foreach (int next in map.Get(room).connections)
                {
                    if (depth.ContainsKey(next)) continue;
                    depth[next] = depth[room] + 1;
                    queue.Enqueue(next);
                }
            }
            foreach (var r in map.rooms)
                if (!depth.ContainsKey(r.id)) depth[r.id] = int.MaxValue;
            return depth;
        }
    }
}
