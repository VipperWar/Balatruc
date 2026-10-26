// Prueba por consola del generador de pisos de Balatruc (el mismo código de Core que usa el juego).
//
//   dotnet run                          → expedición de 2 pisos con semilla aleatoria
//   dotnet run -- --semilla 42          → misma semilla que en el juego (SeedService, RngSystem.Map)
//   dotnet run -- --pisos 4             → nº de pisos de la expedición
//   dotnet run -- --lineas              → pinta también las puertas ( - | ) entre salas
//   dotnet run -- --validar 20000       → genera 20 000 expediciones y saca estadísticas por piso
//   dotnet run -- --type sala           → modo sala-sala (por defecto): puerta → sala vecina, duelos en salas
//   dotnet run -- --type pasillo        → modo sala-pasillo-sala: cada conexión es un pasillo, duelos en pasillos
//   dotnet run -- --ciclos 0.5          → probabilidad de unir salas pegadas de ramas distintas (por defecto 0: sin ciclos)
//   dotnet run -- --max-ciclos 2        → máximo de uniones por piso (por defecto 1)
//   dotnet run -- --adyacencia          → regla de adyacencia: sala con 3 o más vecinas abre puerta a todas
//                                         (salvo entrada, salida, jefe, tesoro, tienda y sala secreta: una sola puerta)
//   dotnet run -- --adyacencia-combate  → igual, pero solo abren puertas las salas de combate
//   dotnet run -- --callejones 2        → callejones garantizados en pisos pequeños (por defecto 1)
//   dotnet run -- --guardian            → guardián del piso [G]: combate asegurado en la antesala de la salida
//                                         (solo en pisos sin jefe)
//   dotnet run -- --duelo-sala          → modo pasillo: el duelo pertenece a la sala; lo puede lanzar cualquier
//                                         pasillo que entre en ella y se juega en el primero que se cruce
//   dotnet run -- --mapa-seguro         → fuerza el mapa seguro (fallback) en todos los pisos, para revisarlo
//
// Las salas son las mismas en los dos modos (misma semilla → mismo piso); --type solo cambia cómo se leen las conexiones.
//
// Leyenda:  [E] entrada · [S] salida · [J] jefe · [C] combate · [G] guardián · [TS] tesoro · [EV] evento · [T] tienda · {EV} sala secreta
// Pasillos: [·] sala de paso · --C-- / C pasillo con duelo · ----- / | pasillo vacío · ..... / : pasillo oculto
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Balatruc.Core.Common;
using Balatruc.Core.Map;

static class Program
{
    const int CellWidth = 4;   // "[TS]" ocupa 4: así todas las columnas quedan alineadas
    const char Filler = 'x';
    const int MapSystem = 0;   // RngSystem.Map en Balatruc.Run

    /// <summary>--duelo-sala: el duelo pertenece a la sala (propuesta 3).</summary>
    static bool roomDuels;

    static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        int seed     = ReadInt(args, "--semilla", Guid.NewGuid().GetHashCode());
        int floors   = ReadInt(args, "--pisos", 2);
        int validate = ReadInt(args, "--validar", 0);
        bool lines   = args.Contains("--lineas");
        if (!TryReadMode(args, out var mode)) return 2;

        var settings = new MapGenerationSettings();
        settings.loopChance = ReadFloat(args, "--ciclos", settings.loopChance);
        settings.maxLoops = ReadInt(args, "--max-ciclos", settings.maxLoops);
        if (args.Contains("--adyacencia") || args.Contains("--adyacencia-combate")) settings.linkMinNeighbors = 3;
        settings.linkOnlyFromCombat = args.Contains("--adyacencia-combate");
        settings.deadEndsMin = ReadInt(args, "--callejones", settings.deadEndsMin);
        settings.guardianRoom = args.Contains("--guardian");
        if (args.Contains("--mapa-seguro")) settings.maxAttempts = 0;
        roomDuels = args.Contains("--duelo-sala");
        var generator = new MapGenerator(settings);
        FloorMap Generate(int s, int floor) =>
            generator.Generate(new SeededRng(SeededRng.Derive(s, MapSystem, floor)), floor, floor == floors - 1);

        if (validate > 0) return Validate(settings, Generate, validate, floors, mode);

        Console.WriteLine($"Semilla de la run: {seed}   ·   modo: {ModeName(mode)}" +
                          (settings.loopChance > 0f ? $"   ·   ciclos: {settings.loopChance:0.##} (máx. {settings.maxLoops})" : "") +
                          (settings.linkMinNeighbors > 0 ? $"   ·   adyacencia ≥{settings.linkMinNeighbors}{(settings.linkOnlyFromCombat ? " (solo combate)" : "")}" : "") +
                          (settings.guardianRoom ? "   ·   guardián" : "") +
                          (roomDuels && mode == MapLayoutMode.RoomCorridorRoom ? "   ·   duelo de sala" : ""));
        Console.WriteLine("Leyenda: [E] entrada · [S] salida · [J] jefe · [C] combate · [G] guardián · [TS] tesoro · [EV] evento · [T] tienda · {EV} sala secreta");
        if (mode == MapLayoutMode.RoomCorridorRoom)
            Console.WriteLine(roomDuels
                ? "Pasillos: [·] sala de paso · --C-- / C puede lanzar el duelo de la sala de combate · ----- / | vacío · ..... / : oculto"
                : "Pasillos: [·] sala de paso · --C-- / C con duelo · ----- / | vacío · ..... / : oculto");

        for (int floor = 0; floor < floors; floor++)
        {
            var map = Generate(seed, floor);
            bool last = floor == floors - 1;

            Console.WriteLine();
            if (mode == MapLayoutMode.RoomCorridorRoom)
            {
                var corridors = CorridorPlanner.Plan(map, roomDuels);
                Console.WriteLine($"── Piso {floor + 1}{(last ? " (jefe)" : "")} · {map.rooms.Count} salas · " +
                                  $"{corridors.Count} pasillos ({corridors.Count(c => c.encounter == CorridorEncounter.Combat)} con duelo) · " +
                                  $"{Branches(map)} rama(s){LoopsText(map)}{(map.usedFallback ? "  ⚠ MAPA SEGURO" : "")}");
                Console.WriteLine(DrawWithCorridors(map, corridors));
                Console.WriteLine("Pasillos: " + CorridorList(map, corridors));
            }
            else
            {
                Console.WriteLine($"── Piso {floor + 1}{(last ? " (jefe)" : "")} · {map.rooms.Count} salas · " +
                                  $"{Branches(map)} rama(s){LoopsText(map)}{(map.usedFallback ? "  ⚠ MAPA SEGURO" : "")}");
                Console.WriteLine(lines || Loops(map) > 0 ? DrawWithDoors(map) : Draw(map));
                if (!lines) Console.WriteLine("Conexiones: " + Connections(map));
            }

            bool ok = MapValidator.IsValid(map, settings, out var reason);
            Console.WriteLine(ok ? "Validación: OK" : $"Validación: FALLA → {reason}");
        }
        return 0;
    }

    // ------------------------------------------------------------------ Dibujo

    static string Draw(FloorMap m)
    {
        int minX = m.rooms.Min(r => r.pos.x), maxX = m.rooms.Max(r => r.pos.x);
        int minY = m.rooms.Min(r => r.pos.y), maxY = m.rooms.Max(r => r.pos.y);
        var byCell = m.rooms.ToDictionary(r => r.pos);

        var sb = new StringBuilder();
        for (int y = maxY; y >= minY; y--)   // y positivo arriba (fondo), negativo abajo (primer plano)
        {
            sb.Append(Filler);
            for (int x = minX; x <= maxX; x++)
            {
                string cell = byCell.TryGetValue(new GridPos(x, y), out var r) ? Tag(r) : "";
                sb.Append(cell.PadRight(CellWidth, Filler));
            }
            sb.Append(Filler, 3);
            sb.AppendLine();
        }
        return sb.ToString().TrimEnd();
    }

    /// <summary>Cuadrícula a doble resolución: filas de salas intercaladas con filas de puertas verticales.</summary>
    static string DrawWithDoors(FloorMap m)
    {
        const int step = CellWidth + 1;
        int minX = m.rooms.Min(r => r.pos.x), maxX = m.rooms.Max(r => r.pos.x);
        int minY = m.rooms.Min(r => r.pos.y), maxY = m.rooms.Max(r => r.pos.y);
        int width = (maxX - minX + 1) * step, height = (maxY - minY) * 2 + 1;

        var g = new char[height, width];
        for (int r = 0; r < height; r++) for (int c = 0; c < width; c++) g[r, c] = ' ';

        int Row(int y) => (maxY - y) * 2;
        int Col(int x) => (x - minX) * step;

        foreach (var room in m.rooms)
        {
            string t = Tag(room);
            for (int i = 0; i < t.Length; i++) g[Row(room.pos.y), Col(room.pos.x) + i] = t[i];
        }

        foreach (var room in m.rooms)
            foreach (var other in room.connections.Where(c => c > room.id).Select(m.Get))
            {
                var (a, b) = room.pos.x <= other.pos.x ? (room, other) : (other, room);
                int dx = b.pos.x - a.pos.x, dy = b.pos.y - a.pos.y;

                if (dy == 0 && dx == 1)
                {
                    int r = Row(a.pos.y);
                    for (int c = Col(a.pos.x) + Label(a.type).Length + 2; c < Col(b.pos.x); c++) g[r, c] = '-';
                }
                else if (dx == 0 && Math.Abs(dy) == 1)
                {
                    g[Math.Min(Row(a.pos.y), Row(b.pos.y)) + 1, Col(a.pos.x) + 1] = m.IsHiddenDoor(room.id, other.id) || m.IsHiddenDoor(other.id, room.id) ? ':' : '|';
                }
            }

        var sb = new StringBuilder();
        for (int r = 0; r < height; r++)
        {
            var line = new StringBuilder();
            for (int c = 0; c < width; c++) line.Append(g[r, c]);
            sb.AppendLine("  " + line.ToString().TrimEnd());
        }
        return sb.ToString().TrimEnd();
    }

    /// <summary>
    /// Modo pasillos: como DrawWithDoors, pero con hueco para el pasillo entre salas
    /// (5 columnas en horizontal, 3 filas en vertical) y marcando los que tienen duelo.
    /// </summary>
    static string DrawWithCorridors(FloorMap m, List<CorridorNode> corridors)
    {
        const int gapX = 5, gapY = 3;
        const int stepX = CellWidth + gapX, stepY = gapY + 1;
        int minX = m.rooms.Min(r => r.pos.x), maxX = m.rooms.Max(r => r.pos.x);
        int minY = m.rooms.Min(r => r.pos.y), maxY = m.rooms.Max(r => r.pos.y);
        int width = (maxX - minX + 1) * stepX, height = (maxY - minY) * stepY + 1;

        var g = new char[height, width];
        for (int r = 0; r < height; r++) for (int c = 0; c < width; c++) g[r, c] = ' ';

        int Row(int y) => (maxY - y) * stepY;
        int Col(int x) => (x - minX) * stepX;

        foreach (var room in m.rooms)
        {
            string t = CorridorTag(room);
            for (int i = 0; i < t.Length; i++) g[Row(room.pos.y), Col(room.pos.x) + i] = t[i];
        }

        foreach (var c in corridors)
        {
            var a = m.Get(c.fromId).pos;
            var b = m.Get(c.toId).pos;
            bool combat = c.encounter == CorridorEncounter.Combat;

            if (a.y == b.y)
            {
                var left = a.x < b.x ? m.Get(c.fromId) : m.Get(c.toId);
                int row = Row(a.y), start = Col(left.pos.x) + CorridorTag(left).Length, end = Col(left.pos.x) + stepX;
                for (int col = start; col < end; col++)
                    g[row, col] = c.hidden ? '.' : combat && col == (start + end) / 2 ? 'C' : '-';
            }
            else
            {
                int col = Col(a.x) + 1, top = Math.Min(Row(a.y), Row(b.y)) + 1;
                for (int i = 0; i < gapY; i++)
                    g[top + i, col] = c.hidden ? ':' : combat && i == gapY / 2 ? 'C' : '|';
            }
        }

        var sb = new StringBuilder();
        for (int r = 0; r < height; r++)
        {
            var line = new StringBuilder();
            for (int c = 0; c < width; c++) line.Append(g[r, c]);
            sb.AppendLine("  " + line.ToString().TrimEnd());
        }
        return sb.ToString().TrimEnd();
    }

    /// <summary>En modo pasillos, una sala de combate es una sala de paso: su duelo está en el pasillo.</summary>
    static string CorridorTag(RoomNode r) => r.guardian ? Tag(r) : CorridorPlanner.IsTransitRoom(r) ? (r.secret ? "{·}" : "[·]") : Tag(r);

    static string CorridorList(FloorMap m, List<CorridorNode> corridors) => string.Join("  ",
        corridors.Select(c => $"{Short(m.Get(c.fromId))}{c.fromId}→{Short(m.Get(c.toId))}{c.toId}" +
                              (c.encounter == CorridorEncounter.Combat ? "(duelo)" : c.hidden ? "(oculto)" : "")));

    /// <summary>Ciclos del piso: conexiones de más respecto a un árbol (salas − 1).</summary>
    static int Loops(FloorMap m) => m.rooms.Sum(r => r.connections.Count) / 2 - (m.rooms.Count - 1);

    static string LoopsText(FloorMap m) => Loops(m) > 0 ? $" · {Loops(m)} ciclo(s)" : "";

    static string ModeName(MapLayoutMode mode) => mode == MapLayoutMode.RoomCorridorRoom ? "sala-pasillo-sala" : "sala-sala";

    /// <summary>--type sala | pasillo (también se aceptan plurales). Sin --type, sala.</summary>
    static bool TryReadMode(string[] a, out MapLayoutMode mode)
    {
        mode = MapLayoutMode.RoomToRoom;
        int i = Array.IndexOf(a, "--type");
        if (i < 0) return true;

        string value = i + 1 < a.Length ? a[i + 1].ToLowerInvariant() : "";
        switch (value)
        {
            case "sala": case "salas":
                mode = MapLayoutMode.RoomToRoom; return true;
            case "pasillo": case "pasillos":
                mode = MapLayoutMode.RoomCorridorRoom; return true;
            default:
                Console.Error.WriteLine($"--type: valor no válido «{value}». Usa --type sala o --type pasillo.");
                return false;
        }
    }

    static string Tag(RoomNode r) => r.guardian ? "[G]" : r.secret ? $"{{{Label(r.type)}}}" : $"[{Label(r.type)}]";

    static string Label(RoomType t) => t switch
    {
        RoomType.Start  => "E",
        RoomType.Exit   => "S",
        RoomType.Boss   => "J",
        RoomType.Combat => "C",
        RoomType.Chest  => "TS",
        RoomType.Event  => "EV",
        RoomType.Shop   => "T",
        _ => "?"
    };

    static string Connections(FloorMap m) => string.Join("  ",
        m.rooms.SelectMany(r => r.connections.Where(c => c > r.id)
            .Select(c => $"{Short(r)}{r.id}–{Short(m.Get(c))}{c}")));

    static string Short(RoomNode r) => r.guardian ? "G" : Label(r.type);

    /// <summary>Nº de ramas: salas fuera de la fila 0 conectadas directamente a la ruta.</summary>
    static int Branches(FloorMap m) =>
        m.rooms.Count(r => r.pos.y != 0 && r.connections.Any(c => m.Get(c).pos.y == 0));

    // ------------------------------------------------------------------ Validación masiva

    class Stats
    {
        public int failures, fallbacks, secrets;
        public Dictionary<int, int> sizes = new(), branches = new();
        public Dictionary<RoomType, Dictionary<int, int>> histogram = new();
        public int shops, shopsInDeadEnd, chests, chestsInDeadEnd;
        public Dictionary<int, int> corridors = new(), combatCorridors = new(), loops = new();
        public int corridorFailures, guardians;
        public Dictionary<int, int> minDuels = new();
    }

    static int Validate(MapGenerationSettings settings, Func<int, int, FloorMap> generate, int n, int floors, MapLayoutMode mode)
    {
        var stats = Enumerable.Range(0, floors).Select(_ => new Stats()).ToArray();
        int nonDeterministic = 0;

        for (int s = 0; s < n; s++)
            for (int f = 0; f < floors; f++)
            {
                var st = stats[f];
                var m = generate(s, f);

                if (!MapValidator.IsValid(m, settings, out var reason))
                {
                    st.failures++;
                    if (st.failures <= 3) Console.WriteLine($"Piso {f + 1}, semilla {s}: {reason}\n{DrawWithDoors(m)}\n");
                }
                if (m.usedFallback) st.fallbacks++;
                if (m.rooms.Any(r => r.secret)) st.secrets++;

                Add(st.sizes, m.rooms.Count);
                Add(st.branches, Branches(m));
                Add(st.loops, Loops(m));
                if (m.rooms.Any(r => r.guardian)) st.guardians++;
                Add(st.minDuels, MinDuels(m));
                foreach (var rule in settings.rules)
                {
                    if (!st.histogram.TryGetValue(rule.type, out var h)) st.histogram[rule.type] = h = new();
                    Add(h, m.rooms.Count(r => r.type == rule.type));
                }

                var deadEnds = new HashSet<int>(MapValidator.DeadEnds(m));
                foreach (var r in m.rooms)
                {
                    if (r.type == RoomType.Shop)  { st.shops++;  if (deadEnds.Contains(r.id)) st.shopsInDeadEnd++; }
                    if (r.type == RoomType.Chest) { st.chests++; if (deadEnds.Contains(r.id)) st.chestsInDeadEnd++; }
                }

                if (s < 200 && Signature(m) != Signature(generate(s, f))) nonDeterministic++;

                if (mode == MapLayoutMode.RoomCorridorRoom)
                {
                    var corridors = CorridorPlanner.Plan(m, roomDuels);
                    Add(st.corridors, corridors.Count);
                    Add(st.combatCorridors, corridors.Count(c => c.encounter == CorridorEncounter.Combat));
                    var problem = CheckCorridors(m, corridors);
                    if (problem != null)
                    {
                        st.corridorFailures++;
                        if (st.corridorFailures <= 3) Console.WriteLine($"Piso {f + 1}, semilla {s}: {problem}\n{DrawWithCorridors(m, corridors)}\n");
                    }
                }
            }

        Console.WriteLine($"Modo: {ModeName(mode)}");
        Console.WriteLine($"Expediciones: {n} × {floors} pisos   ·   no deterministas: {nonDeterministic}");
        for (int f = 0; f < floors; f++)
        {
            var st = stats[f];
            Console.WriteLine();
            Console.WriteLine($"── Piso {f + 1}{(f == floors - 1 ? " (jefe)" : "")}   inválidos: {st.failures}   mapas seguros: {st.fallbacks}");
            Console.WriteLine($"  Salas      {Hist(st.sizes, n)}");
            Console.WriteLine($"  Ramas      {Hist(st.branches, n)}");
            if (settings.loopChance > 0f || settings.linkMinNeighbors > 0) Console.WriteLine($"  Ciclos     {Hist(st.loops, n)}");
            foreach (var (type, h) in st.histogram)
                Console.WriteLine($"  {type,-10} {Hist(h, n)}");
            Console.WriteLine($"  En callejón: tienda {Pct(st.shopsInDeadEnd, st.shops)}   tesoro {Pct(st.chestsInDeadEnd, st.chests)}");
            Console.WriteLine($"  Secreta    {Pct(st.secrets, n)} de los pisos");
            if (settings.guardianRoom) Console.WriteLine($"  Guardián   {Pct(st.guardians, n)} de los pisos");
            Console.WriteLine($"  Duelos en el camino más corto  {Hist(st.minDuels, n)}");
            if (mode == MapLayoutMode.RoomCorridorRoom)
            {
                Console.WriteLine($"  Pasillos   {Hist(st.corridors, n)}");
                Console.WriteLine($"  Con duelo  {Hist(st.combatCorridors, n)}");
                Console.WriteLine($"  Pasillos inválidos: {st.corridorFailures}");
            }
        }

        return stats.Sum(s => s.failures + s.corridorFailures) + nonDeterministic == 0 ? 0 : 1;
    }

    /// <summary>Mínimo de salas de combate que hay que cruzar para ir de la entrada a la salida (0–1 BFS).</summary>
    static int MinDuels(FloorMap m)
    {
        var cost = m.rooms.ToDictionary(r => r.id, _ => int.MaxValue);
        var deque = new LinkedList<int>();
        cost[m.entranceId] = 0;
        deque.AddFirst(m.entranceId);
        while (deque.Count > 0)
        {
            int room = deque.First.Value; deque.RemoveFirst();
            foreach (int next in m.Get(room).connections)
            {
                int w = m.Get(next).type == RoomType.Combat ? 1 : 0;
                if (cost[room] + w >= cost[next]) continue;
                cost[next] = cost[room] + w;
                if (w == 0) deque.AddFirst(next); else deque.AddLast(next);
            }
        }
        return cost[m.exitId];
    }

    /// <summary>Reglas de la capa de pasillos. null si todo está bien.</summary>
    static string CheckCorridors(FloorMap m, List<CorridorNode> corridors)
    {
        int edges = m.rooms.Sum(r => r.connections.Count) / 2;
        if (corridors.Count != edges) return $"{corridors.Count} pasillos para {edges} conexiones";
        if (corridors.Select(c => (Math.Min(c.fromId, c.toId), Math.Max(c.fromId, c.toId))).Distinct().Count() != corridors.Count)
            return "Pasillo duplicado";

        if (corridors.Any(c => c.hidden && c.encounter == CorridorEncounter.Combat)) return "Duelo en un pasillo oculto";

        if (roomDuels)
        {
            // El duelo es de la sala: basta con que todo camino cruce una sala de combate (igual que sala a sala).
            int touching = corridors.Count(c => !c.hidden &&
                (m.Get(c.fromId).type == RoomType.Combat || m.Get(c.toId).type == RoomType.Combat));
            if (corridors.Count(c => c.encounter == CorridorEncounter.Combat) != touching)
                return "Algún pasillo que entra en una sala de combate no puede lanzar su duelo";
            if (!MapValidator.EveryPathCrossesCombat(m)) return "Se puede llegar a la salida sin pasar por un duelo";
            return null;
        }

        int combatRooms = m.rooms.Count(r => r.type == RoomType.Combat);
        int combat = corridors.Count(c => c.encounter == CorridorEncounter.Combat);
        if (combat != combatRooms) return $"{combat} pasillos con duelo para {combatRooms} salas de combate";
        if (!corridors.Any(c => c.encounter == CorridorEncounter.Combat && CorridorPlanner.IsMandatory(m, c)))
            return "Se puede llegar a la salida sin pasar por un pasillo con duelo";
        return null;
    }

    static void Add(Dictionary<int, int> h, int k) => h[k] = h.GetValueOrDefault(k) + 1;
    static string Hist(Dictionary<int, int> h, int n) =>
        string.Join("   ", h.OrderBy(k => k.Key).Select(k => $"{k.Key} → {100.0 * k.Value / n,5:F1} %"));
    static string Pct(int a, int b) => b == 0 ? "—" : $"{100.0 * a / b:F1} %";

    static string Signature(FloorMap m) => string.Join("|", m.rooms.Select(r =>
        $"{r.id}:{r.type}:{r.pos}:{r.secret}:{string.Join(",", r.connections.OrderBy(c => c))}"));

    static float ReadFloat(string[] a, string name, float fallback)
    {
        int i = Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length &&
               float.TryParse(a[i + 1].Replace(',', '.'), System.Globalization.NumberStyles.Float,
                              System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : fallback;
    }

    static int ReadInt(string[] a, string name, int fallback)
    {
        int i = Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out var v) ? v : fallback;
    }
}
