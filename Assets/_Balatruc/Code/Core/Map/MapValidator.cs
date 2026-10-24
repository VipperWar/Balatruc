using System.Collections.Generic;
using System.Linq;

namespace Balatruc.Core.Map
{
    /// <summary>
    /// Reglas que todo piso debe cumplir (GDD 7.1 y MapGenerationSettings). Lo usan el generador y los tests.
    /// </summary>
    public static class MapValidator
    {
        public static bool IsValid(FloorMap map, MapGenerationSettings settings, out string reason)
        {
            int count = map.rooms.Count;

            if (count < settings.minRooms) { reason = $"Menos de {settings.minRooms} salas"; return false; }
            if (count > settings.maxRooms) { reason = $"Más de {settings.maxRooms} salas"; return false; }

            if (map.rooms.Select(r => r.pos).Distinct().Count() != count)
            { reason = "Dos salas en la misma celda"; return false; }

            foreach (var room in map.rooms)
                foreach (int other in room.connections)
                    if (!DirectionExtensions.TryBetween(room.pos, map.Get(other).pos, out _))
                    { reason = $"Conexión {room.id}–{other} no ortogonal (no se puede hacer puerta)"; return false; }

            if (Reachable(map, map.entranceId).Count != count)
            { reason = "Hay salas aisladas"; return false; }

            if (map.Get(map.entranceId).type != RoomType.Start)
            { reason = "La primera sala no es la entrada"; return false; }

            var exitType = map.Get(map.exitId).type;
            if (exitType != RoomType.Exit && exitType != RoomType.Boss)
            { reason = "La última sala no es salida ni jefe"; return false; }

            if (!MandatoryRooms(map).Any(id => map.Get(id).type == RoomType.Combat))
            { reason = "Se puede llegar a la salida sin pasar por un duelo"; return false; }

            foreach (var rule in settings.rules)
            {
                int n = map.rooms.Count(r => r.type == rule.type);
                if (n < rule.min) { reason = $"{rule.type}: {n} < mínimo {rule.min}"; return false; }
                int limit = rule.MaxFor(count);
                if (limit >= 0 && n > limit) { reason = $"{rule.type}: {n} > máximo {limit}"; return false; }
            }

            foreach (var room in map.rooms.Where(r => r.secret))
                if (room.type != RoomType.Event || !IsSecretSlot(map, room.id, settings.secretMinNeighbors))
                { reason = "Sala secreta mal colocada (debe ser un evento en un callejón rodeado de salas)"; return false; }

            if (map.rooms.Any(r => r.secret) && !map.rooms.Any(r => r.type == RoomType.Event && !r.secret))
            { reason = "Hay sala secreta (2º evento) pero no 1er evento"; return false; }

            foreach (var room in map.rooms.Where(r => r.type == RoomType.Shop))
                if (room.connections.Any(c => map.Get(c).type == RoomType.Shop))
                { reason = "Tiendas consecutivas"; return false; }

            reason = null;
            return true;
        }

        /// <summary>Callejones sin salida: salas con una sola conexión (sin contar entrada ni salida).</summary>
        public static List<int> DeadEnds(FloorMap map) =>
            map.rooms
                .Where(r => r.id != map.entranceId && r.id != map.exitId && r.connections.Count == 1)
                .Select(r => r.id)
                .ToList();

        /// <summary>
        /// Hueco apto para sala secreta: callejón sin salida con al menos `minNeighbors` salas pegadas
        /// (Norte/Sur/Este/Oeste), contando la que le da acceso.
        /// </summary>
        public static bool IsSecretSlot(FloorMap map, int id, int minNeighbors)
        {
            var room = map.Get(id);
            if (room.id == map.entranceId || room.id == map.exitId || room.connections.Count != 1) return false;

            var occupied = new HashSet<GridPos>(map.rooms.Select(r => r.pos));
            int neighbors = DirectionExtensions.All.Count(d => occupied.Contains(room.pos.Step(d)));
            return neighbors >= minNeighbors;
        }

        /// <summary>Salas intermedias por las que pasa TODO camino de la entrada a la salida.</summary>
        public static List<int> MandatoryRooms(FloorMap map) =>
            map.rooms
                .Where(r => r.id != map.entranceId && r.id != map.exitId)
                .Where(r => !Reachable(map, map.entranceId, excluded: r.id).Contains(map.exitId))
                .Select(r => r.id)
                .ToList();

        /// <summary>Recorrido en anchura desde una sala; opcionalmente ignora una (para saber si es obligatoria).</summary>
        public static HashSet<int> Reachable(FloorMap map, int from, int excluded = -1)
        {
            var seen = new HashSet<int> { from };
            var queue = new Queue<int>();
            queue.Enqueue(from);

            while (queue.Count > 0)
            {
                foreach (int next in map.Get(queue.Dequeue()).connections)
                {
                    if (next == excluded || !seen.Add(next)) continue;
                    queue.Enqueue(next);
                }
            }
            return seen;
        }
    }
}
