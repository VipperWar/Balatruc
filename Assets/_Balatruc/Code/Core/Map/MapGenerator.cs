using System;
using System.Collections.Generic;
using System.Linq;
using Balatruc.Core.Common;

namespace Balatruc.Core.Map
{
    /// <summary>
    /// Genera el layout de un piso (estilo Isaac) a partir de un SeededRng. Nunca usa UnityEngine.Random.
    ///
    /// Pasos:
    ///   1. Tamaño según el piso (crece al bajar, con tope).
    ///   2. Topología: ruta principal recta (fila 0) + callejones sin salida de 1–2 salas y, a veces, sala secreta.
    ///      Todas las conexiones son ortogonales: cada una es una puerta Norte/Sur/Este/Oeste.
    ///   3. Tipos: entrada y salida fijas → un duelo en la ruta obligatoria → mínimos (tienda/tesoro en callejones)
    ///      → resto por sorteo ponderado respetando máximos y pesos de repetición.
    ///   4. Validación; si falla se reintenta y, al final, se usa un mapa seguro.
    /// </summary>
    public sealed class MapGenerator
    {
        private enum BranchShape { DeadEnd, LongDeadEnd, Secret }

        private readonly MapGenerationSettings settings;

        public MapGenerator(MapGenerationSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>Misma secuencia del rng → mismo piso. Los reintentos consumen el mismo rng, así que también son deterministas.</summary>
        public FloorMap Generate(SeededRng rng, int floorIndex, bool isFinalFloor)
        {
            for (int attempt = 0; attempt < settings.maxAttempts; attempt++)
            {
                int roomCount = settings.RoomCountFor(floorIndex, rng);
                var map = BuildLayout(roomCount, rng);
                if (map == null || !AssignTypes(map, isFinalFloor, rng)) continue;

                if (MapValidator.IsValid(map, settings, out _))
                {
                    map.floorIndex = floorIndex;
                    map.visualSeed = rng.Next(int.MaxValue);
                    return map;
                }
            }

            var fallback = FallbackMap(isFinalFloor);
            fallback.floorIndex = floorIndex;
            fallback.visualSeed = rng.Next(int.MaxValue);
            fallback.usedFallback = true;
            return fallback;
        }

        // ---------------------------------------------------------------- Topología

        /// <returns>null si no se han podido encajar las ramas (se reintenta).</returns>
        private FloorMap BuildLayout(int n, SeededRng rng)
        {
            // Cuántas ramas y de qué forma.
            int possible = Math.Max(1, n / settings.roomsPerBranch);
            var shapes = new List<BranchShape>();
            for (int i = 0; i < possible; i++)
            {
                if (!rng.Chance(settings.branchChance)) continue;
                shapes.Add(n >= 8 && rng.Chance(settings.longBranchChance) ? BranchShape.LongDeadEnd : BranchShape.DeadEnd);
            }

            // Callejones garantizados (para que tienda y tesoro tengan dónde ir).
            for (int missing = settings.DeadEndsFor(n) - shapes.Count; missing > 0; missing--)
                shapes.Add(BranchShape.DeadEnd);

            // Sala secreta: rama propia de 1 sala, encajada entre otras salas (se coloca la última).
            if (n >= settings.secretMinRooms && rng.Chance(settings.secretChance))
                shapes.Add(BranchShape.Secret);

            // La ruta principal no puede quedar demasiado corta: al menos la mitad del piso y 4 salas.
            // Se recorta en este orden: callejones largos → sala secreta → callejones.
            int minRoute = Math.Max(4, (n + 1) / 2);
            while (shapes.Count > 0 && n - shapes.Sum(Size) < minRoute)
            {
                int longOne = shapes.IndexOf(BranchShape.LongDeadEnd);
                int secret = shapes.IndexOf(BranchShape.Secret);
                if (longOne >= 0) shapes[longOne] = BranchShape.DeadEnd;
                else if (secret >= 0) shapes.RemoveAt(secret);
                else shapes.RemoveAt(shapes.Count - 1);
            }

            int routeLength = n - shapes.Sum(Size); // incluye entrada y salida

            // Ruta principal en la fila 0. Ids: 0..L-2 ruta, n-1 salida, L-1..n-2 ramas.
            var map = new FloorMap { entranceId = 0, exitId = n - 1 };
            for (int i = 0; i < n; i++) map.rooms.Add(new RoomNode { id = i });

            var route = Enumerable.Range(0, routeLength - 1).Append(n - 1).ToList();
            var occupied = new Dictionary<GridPos, int>();
            for (int j = 0; j < route.Count; j++)
            {
                Place(map, occupied, route[j], new GridPos(j, 0));
                if (j > 0) map.Connect(route[j - 1], route[j]);
            }

            // Encajar cada rama: primero las largas (más difíciles); la secreta, la última,
            // porque necesita que ya existan salas alrededor.
            int nextId = routeLength - 1;
            foreach (var shape in shapes.OrderBy(s => s == BranchShape.Secret).ThenByDescending(Size))
            {
                bool placed;
                if (shape == BranchShape.Secret)
                {
                    // Si no hay hueco rodeado de salas, la sala pasa a ser un callejón normal.
                    placed = TryPlaceSecret(map, occupied, route, nextId, rng) ||
                             TryPlaceDeadEnd(map, occupied, route, nextId, longBranch: false, rng);
                }
                else
                {
                    placed = TryPlaceDeadEnd(map, occupied, route, nextId, shape == BranchShape.LongDeadEnd, rng);
                }

                if (!placed) return null;
                nextId += Size(shape);
            }
            return map;
        }

        private static int Size(BranchShape shape) => shape == BranchShape.LongDeadEnd ? 2 : 1;

        private static void Place(FloorMap map, Dictionary<GridPos, int> occupied, int id, GridPos pos)
        {
            map.Get(id).pos = pos;
            occupied[pos] = id;
        }

        /// <summary>Callejón colgando de una sala interior de la ruta (vertical, o en L si es largo).</summary>
        private static bool TryPlaceDeadEnd(FloorMap map, Dictionary<GridPos, int> occupied, List<int> route,
                                            int id, bool longBranch, SeededRng rng)
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                int j = rng.Next(1, route.Count - 1);          // nunca cuelga de la entrada ni de la salida
                int side = rng.Next(2) == 0 ? 1 : -1;
                var first = new GridPos(j, side);
                if (occupied.ContainsKey(first)) continue;

                if (!longBranch)
                {
                    Place(map, occupied, id, first);
                    map.Connect(route[j], id);
                    return true;
                }

                // Segunda sala: más al fondo (vertical) o hacia un lado (horizontal).
                var options = new[] { new GridPos(j, 2 * side), new GridPos(j + 1, side), new GridPos(j - 1, side) }
                    .Where(p => !occupied.ContainsKey(p) && p.x >= 0 && p.x < route.Count)
                    .ToList();
                if (options.Count == 0) continue;

                Place(map, occupied, id, first);
                Place(map, occupied, id + 1, rng.Pick(options));
                map.Connect(route[j], id);
                map.Connect(id, id + 1);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Sala secreta: celda libre junto a la ruta con al menos secretMinNeighbors salas pegadas.
        /// Se conecta SOLO a la sala de la ruta que tiene al lado, así que es un callejón escondido.
        /// </summary>
        private bool TryPlaceSecret(FloorMap map, Dictionary<GridPos, int> occupied, List<int> route, int id, SeededRng rng)
        {
            var slots = new List<GridPos>();
            for (int j = 1; j < route.Count - 1; j++)
            {
                foreach (int side in new[] { 1, -1 })
                {
                    var pos = new GridPos(j, side);
                    if (occupied.ContainsKey(pos)) continue;
                    int neighbors = DirectionExtensions.All.Count(d => occupied.ContainsKey(pos.Step(d)));
                    if (neighbors >= settings.secretMinNeighbors) slots.Add(pos);
                }
            }
            if (slots.Count == 0) return false;

            var chosen = rng.Pick(slots);
            Place(map, occupied, id, chosen);
            map.Connect(route[chosen.x], id);
            map.Get(id).secret = true;
            return true;
        }

        // ---------------------------------------------------------------- Tipos de sala

        /// <returns>false si las reglas no caben en el número de salas (se reintenta).</returns>
        private bool AssignTypes(FloorMap map, bool isFinalFloor, SeededRng rng)
        {
            map.Get(map.entranceId).type = RoomType.Start;
            map.Get(map.exitId).type = isFinalFloor ? RoomType.Boss : RoomType.Exit;

            var pending = map.rooms
                .Where(r => r.id != map.entranceId && r.id != map.exitId)
                .Select(r => r.id)
                .ToList();
            var deadEnds = new HashSet<int>(MapValidator.DeadEnds(map));
            var counts = settings.rules.ToDictionary(r => r.type, _ => 0);

            void Assign(int id, RoomType type)
            {
                map.Get(id).type = type;
                pending.Remove(id);
                counts[type]++;
            }

            int PickSlot(bool preferDeadEnd)
            {
                if (preferDeadEnd)
                {
                    var free = pending.Where(deadEnds.Contains).ToList();
                    if (free.Count > 0) return rng.Pick(free);
                }
                return rng.Pick(pending);
            }

            // Sala secreta (si la topología creó una): es el 2º evento, así que también hace falta el 1º.
            int minEvents = 0;
            foreach (var room in map.rooms.Where(r => r.secret).ToList())
            {
                Assign(room.id, RoomType.Event);
                minEvents = 2;
            }

            // Garantía GDD 7.1: un duelo en la ruta obligatoria (cuenta para el mínimo de duelos).
            var mandatory = MapValidator.MandatoryRooms(map).Where(pending.Contains).ToList();
            if (mandatory.Count == 0) return false;
            Assign(rng.Pick(mandatory), RoomType.Combat);

            // Presencia controlada: se tira el dado UNA vez por piso.
            //   acierto → su mínimo pasa a ser al menos 1 · fallo → «mala suerte»: no habrá ninguna.
            var effectiveMin = settings.rules.ToDictionary(r => r.type, r => r.min);
            if (minEvents > 0 && effectiveMin.ContainsKey(RoomType.Event))
                effectiveMin[RoomType.Event] = Math.Max(effectiveMin[RoomType.Event], minEvents);

            var excluded = new HashSet<RoomType>();
            foreach (var rule in settings.rules.Where(r => r.controlPresence))
            {
                if (rng.Chance(rule.presenceChance)) effectiveMin[rule.type] = Math.Max(rule.min, 1);
                else if (rule.min == 0) excluded.Add(rule.type);
            }

            // Mínimos. Primero los que quieren callejón, para que el resto no se los quite.
            foreach (var rule in settings.rules.OrderByDescending(r => r.preferDeadEnd))
            {
                while (counts[rule.type] < effectiveMin[rule.type])
                {
                    if (pending.Count == 0) return false;
                    Assign(PickSlot(rule.preferDeadEnd), rule.type);
                }
            }

            // Huecos libres: sorteo ponderado, en orden aleatorio para no favorecer ninguna posición.
            var remaining = pending.ToList();
            rng.Shuffle(remaining);
            foreach (int id in remaining)
            {
                var type = Draw(counts, excluded, map.rooms.Count, rng);
                if (type == null) return false;
                Assign(id, type.Value);
            }
            return true;
        }

        private RoomType? Draw(Dictionary<RoomType, int> counts, HashSet<RoomType> excluded, int roomCount, SeededRng rng)
        {
            var candidates = settings.rules
                .Where(r => !r.IsFull(counts[r.type], roomCount) && !excluded.Contains(r.type))
                .Where(r => !(r.extraCopiesAreSecret && counts[r.type] >= 1)) // las copias secretas solo las crea la topología
                .Select(r => (r.type, weight: counts[r.type] == 0 ? r.weight : r.repeatWeight))
                .Where(c => c.weight > 0)
                .ToList();

            if (candidates.Count == 0) return null;

            int roll = rng.Next(candidates.Sum(c => c.weight));
            foreach (var c in candidates)
            {
                if (roll < c.weight) return c.type;
                roll -= c.weight;
            }
            return candidates[candidates.Count - 1].type;
        }

        // ---------------------------------------------------------------- Mapa seguro

        /// <summary>Mapa lineal predefinido que cumple las reglas por defecto.</summary>
        private static FloorMap FallbackMap(bool isFinalFloor)
        {
            var types = new[]
            {
                RoomType.Start, RoomType.Combat, RoomType.Shop, RoomType.Combat, RoomType.Chest,
                isFinalFloor ? RoomType.Boss : RoomType.Exit
            };

            var map = new FloorMap { entranceId = 0, exitId = types.Length - 1 };
            for (int i = 0; i < types.Length; i++)
            {
                map.rooms.Add(new RoomNode { id = i, type = types[i], pos = new GridPos(i, 0) });
                if (i > 0) map.Connect(i - 1, i);
            }
            return map;
        }
    }
}
