// Prueba por consola del generador de pisos de Balatruc: el mismo código de Core/Map que usa el juego.
// Cada conexión entre dos salas es un pasillo, y los duelos van en los pasillos (CorridorPlanner); la única sala con
// duelo es la del jefe. Los valores por defecto de MapGenerationSettings son los del juego (MapGenerationConfig.asset).
//
//   dotnet run                          → expedición de 2 pisos con semilla aleatoria
//   dotnet run -- --semilla 1234        → misma semilla que en el juego (la 1234 es la del sandbox, Sandbox_Map)
//   dotnet run -- --pisos 4             → nº de pisos de la expedición (en el juego, 2)
//   dotnet run -- --validar 20000       → genera 20 000 expediciones y saca estadísticas por piso
//   dotnet run -- --tutorial            → piso fijo del tutorial (TutorialLayout)
//   dotnet run -- --duelos 3,4          → duelos de cada piso (el último se repite en los siguientes)
//   dotnet run -- --peso-eventos 40     → peso de los eventos en el sorteo
//   dotnet run -- --peso-vacias 10      → peso de las salas vacías en el sorteo
//   dotnet run -- --sin-guardian        → sin guardián (el duelo asegurado va en un pasillo obligatorio al azar)
//   dotnet run -- --sin-secreta         → sin sala secreta obligatoria (vuelve a secretChance)
//   dotnet run -- --adyacencia 3        → regla de adyacencia: sala con N o más vecinas abre puerta a todas (0 = no)
//   dotnet run -- --ciclos 0.5          → probabilidad de unir salas pegadas de ramas distintas (0 = no)
//   dotnet run -- --max-ciclos 2        → máximo de uniones por piso (por defecto 1)
//   dotnet run -- --mapa-seguro         → fuerza el mapa seguro (fallback) en todos los pisos, para revisarlo
//   dotnet run -- --salas 8,2,10        → tamaño: salas base, salas más por piso y máximo (por defecto 6,1,7)
//
// Compilar sin SDK de .NET: ver README.md (sh Tools/MapConsole/build.sh ...).
//
// Salas:    [E] entrada · [S] salida · [J] jefe (duelo en la sala) · [·] vacía · [TS] tesoro · [EV] evento
//           [T] tienda · {EV} sala secreta · [C] sala de paso tras un duelo (solo en el tutorial)
// Pasillos: --C-- / C con duelo · --G-- / G guardián · ----- / | vacío · ..... / : oculto
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Balatruc.Core.Common;
using Balatruc.Core.Map;

static class Program
{
    const int CellWidth = 4;   // "[TS]" ocupa 4: así todas las columnas quedan alineadas
    const int MapSystem = 0;   // RngSystem.Map en Balatruc.Run

    static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        int seed     = ReadInt(args, "--semilla", Guid.NewGuid().GetHashCode());
        int floors   = ReadInt(args, "--pisos", 2);
        int validate = ReadInt(args, "--validar", 0);

        if (args.Contains("--tutorial")) return ShowTutorial();

        var settings = new MapGenerationSettings();
        settings.duelsByFloor = ReadInts(args, "--duelos", settings.duelsByFloor);
        SetWeight(settings, RoomType.Event, ReadInt(args, "--peso-eventos", -1));
        SetWeight(settings, RoomType.Empty, ReadInt(args, "--peso-vacias", -1));
        if (args.Contains("--sin-guardian")) settings.guardianRoom = false;
        if (args.Contains("--sin-secreta")) settings.requireSecret = false;
        settings.linkMinNeighbors = ReadInt(args, "--adyacencia", settings.linkMinNeighbors);
        settings.loopChance = ReadFloat(args, "--ciclos", settings.loopChance);
        settings.maxLoops = ReadInt(args, "--max-ciclos", settings.maxLoops);
        if (args.Contains("--mapa-seguro")) settings.maxAttempts = 0;
        var size = ReadInts(args, "--salas", null);
        if (size != null && size.Length == 3)
        {
            settings.baseRooms = size[0];
            settings.roomsPerFloor = size[1];
            settings.maxRooms = size[2];
        }

        var generator = new MapGenerator(settings);
        FloorMap Generate(int s, int floor) =>
            generator.Generate(new SeededRng(SeededRng.Derive(s, MapSystem, floor)), floor, floor == floors - 1);

        if (validate > 0) return Validate(settings, Generate, validate, floors);

        Console.WriteLine($"Semilla de la run: {seed}   ·   {SettingsText(settings)}");
        Console.WriteLine("Salas: [E] entrada · [S] salida · [J] jefe (duelo en la sala) · [·] vacía · [TS] tesoro · [EV] evento · [T] tienda · {EV} secreta");
        Console.WriteLine("Pasillos: --C-- / C con duelo · --G-- / G guardián · ----- / | vacío · ..... / : oculto");

        for (int floor = 0; floor < floors; floor++)
        {
            var map = Generate(seed, floor);
            var corridors = CorridorPlanner.Plan(map, settings);
            bool last = floor == floors - 1;

            Console.WriteLine();
            Console.WriteLine($"── Piso {floor + 1}{(last ? " (jefe)" : "")} · {map.rooms.Count} salas · " +
                              $"{corridors.Count} pasillos ({corridors.Count(IsDuel)} con duelo) · " +
                              $"{Branches(map)} rama(s){LoopsText(map)}{(map.usedFallback ? "  ⚠ MAPA SEGURO" : "")}");
            Console.WriteLine(Draw(map, corridors));
            Console.WriteLine("Pasillos: " + CorridorList(map, corridors));

            bool ok = MapValidator.IsValid(map, settings, out var reason);
            Console.WriteLine(ok ? "Validación: OK" : $"Validación: FALLA → {reason}");
        }
        return 0;
    }

    static string SettingsText(MapGenerationSettings s) =>
        $"duelos por piso: {string.Join("/", s.duelsByFloor)}" +
        $"   ·   guardián: {(s.guardianRoom ? "sí" : "no")}" +
        $"   ·   secreta: {(s.requireSecret ? "en todos los pisos" : $"{s.secretChance:P0} desde {s.secretMinRooms} salas")}" +
        $"   ·   eventos/vacías: {Weight(s, RoomType.Event)}/{Weight(s, RoomType.Empty)}" +
        (s.linkMinNeighbors > 0 ? $"   ·   adyacencia ≥{s.linkMinNeighbors}" : "") +
        (s.loopChance > 0f ? $"   ·   ciclos: {s.loopChance:0.##} (máx. {s.maxLoops})" : "");

    static int Weight(MapGenerationSettings s, RoomType type)
    {
        int i = s.rules.FindIndex(r => r.type == type);
        return i < 0 ? 0 : s.rules[i].weight;
    }

    static void SetWeight(MapGenerationSettings s, RoomType type, int weight)
    {
        if (weight < 0) return;
        int i = s.rules.FindIndex(r => r.type == type);
        if (i < 0) return;
        var rule = s.rules[i];
        rule.weight = rule.repeatWeight = weight;
        s.rules[i] = rule;
    }

    static int ShowTutorial()
    {
        var map = TutorialLayout.Build();
        var corridors = TutorialLayout.Corridors(map);
        Console.WriteLine("Tutorial «El sueño del Truc» (TutorialLayout, piso fijo)");
        Console.WriteLine("Recorrido: Sueño → pasillo de duelo → Primer duelo (sala de paso) → Corona (elegir Rey) → Práctica (duelo final en la sala)");
        Console.WriteLine();
        Console.WriteLine(Draw(map, corridors));
        Console.WriteLine("Pasillos: " + CorridorList(map, corridors));
        var duel = corridors.First(IsDuel);
        Console.WriteLine($"Duelo obligatorio: {(CorridorPlanner.IsMandatory(map, duel) ? "sí" : "NO")}");
        return 0;
    }

    static bool IsDuel(CorridorNode c) => c.encounter == CorridorEncounter.Combat;

    // ------------------------------------------------------------------ Dibujo

    /// <summary>
    /// Cuadrícula con hueco para el pasillo entre salas (5 columnas en horizontal, 3 filas en vertical),
    /// marcando los pasillos con duelo (C) y el del guardián (G).
    /// </summary>
    static string Draw(FloorMap m, List<CorridorNode> corridors)
    {
        const int gapX = 5, gapY = 3;
        const int stepX = CellWidth + gapX, stepY = gapY + 1;
        int minX = m.rooms.Min(r => r.pos.x), maxX = m.rooms.Max(r => r.pos.x);
        int minY = m.rooms.Min(r => r.pos.y), maxY = m.rooms.Max(r => r.pos.y);
        int width = (maxX - minX + 1) * stepX, height = (maxY - minY) * stepY + 1;

        var g = new char[height, width];
        for (int r = 0; r < height; r++) for (int c = 0; c < width; c++) g[r, c] = ' ';

        int Row(int y) => (maxY - y) * stepY;   // y positivo arriba (fondo), negativo abajo (primer plano)
        int Col(int x) => (x - minX) * stepX;

        foreach (var room in m.rooms)
        {
            string t = Tag(room);
            for (int i = 0; i < t.Length; i++) g[Row(room.pos.y), Col(room.pos.x) + i] = t[i];
        }

        foreach (var c in corridors)
        {
            var a = m.Get(c.fromId).pos;
            var b = m.Get(c.toId).pos;
            char mark = c.guardian ? 'G' : 'C';
            bool duel = IsDuel(c);

            if (a.y == b.y)
            {
                var left = a.x < b.x ? m.Get(c.fromId) : m.Get(c.toId);
                int row = Row(a.y), start = Col(left.pos.x) + Tag(left).Length, end = Col(left.pos.x) + stepX;
                for (int col = start; col < end; col++)
                    g[row, col] = c.hidden ? '.' : duel && col == (start + end) / 2 ? mark : '-';
            }
            else
            {
                int col = Col(a.x) + 1, top = Math.Min(Row(a.y), Row(b.y)) + 1;
                for (int i = 0; i < gapY; i++)
                    g[top + i, col] = c.hidden ? ':' : duel && i == gapY / 2 ? mark : '|';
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

    static string Tag(RoomNode r)
    {
        string label = Label(r.type);
        return r.secret ? $"{{{label}}}" : $"[{label}]";
    }

    static string Label(RoomType t) => t switch
    {
        RoomType.Start  => "E",
        RoomType.Exit   => "S",
        RoomType.Boss   => "J",
        RoomType.Combat => "C",
        RoomType.Chest  => "TS",
        RoomType.Event  => "EV",
        RoomType.Shop   => "T",
        RoomType.Empty  => "·",
        _ => "?"
    };

    static string CorridorList(FloorMap m, List<CorridorNode> corridors) => string.Join("  ",
        corridors.Select(c => $"{Label(m.Get(c.fromId).type)}{c.fromId}→{Label(m.Get(c.toId).type)}{c.toId}" +
                              (c.guardian ? "(guardián)" : IsDuel(c) ? "(duelo)" : c.hidden ? "(oculto)" : "")));

    /// <summary>Ciclos del piso: conexiones de más respecto a un árbol (salas − 1).</summary>
    static int Loops(FloorMap m) => m.rooms.Sum(r => r.connections.Count) / 2 - (m.rooms.Count - 1);

    static string LoopsText(FloorMap m) => Loops(m) > 0 ? $" · {Loops(m)} ciclo(s)" : "";

    /// <summary>Nº de ramas: salas fuera de la fila 0 conectadas directamente a la ruta (la secreta cuenta).</summary>
    static int Branches(FloorMap m) =>
        m.rooms.Count(r => r.pos.y != 0 && r.connections.Any(c => m.Get(c).pos.y == 0));

    // ------------------------------------------------------------------ Validación masiva

    class Stats
    {
        public int failures, fallbacks, secrets, guardians;
        public Dictionary<int, int> sizes = new(), branches = new(), loops = new();
        public Dictionary<RoomType, Dictionary<int, int>> histogram = new();
        public int shops, shopsInDeadEnd, chests, chestsInDeadEnd, shopsGuarded, chestsGuarded;
        public Dictionary<int, int> corridors = new(), duels = new(), minDuels = new();
        public Dictionary<string, int> problems = new();
    }

    static int Validate(MapGenerationSettings settings, Func<int, int, FloorMap> generate, int n, int floors)
    {
        var stats = Enumerable.Range(0, floors).Select(_ => new Stats()).ToArray();
        int nonDeterministic = 0;

        for (int s = 0; s < n; s++)
            for (int f = 0; f < floors; f++)
            {
                var st = stats[f];
                var m = generate(s, f);
                var corridors = CorridorPlanner.Plan(m, settings);

                if (!MapValidator.IsValid(m, settings, out var reason))
                {
                    st.failures++;
                    st.problems[reason] = st.problems.GetValueOrDefault(reason) + 1;
                    if (st.failures <= 3) Console.WriteLine($"Piso {f + 1}, semilla {s}: {reason}\n{Draw(m, corridors)}\n");
                }
                if (m.usedFallback) st.fallbacks++;
                if (m.rooms.Any(r => r.secret)) st.secrets++;
                if (corridors.Any(c => c.guardian)) st.guardians++;

                Add(st.sizes, m.rooms.Count);
                Add(st.branches, Branches(m));
                Add(st.loops, Loops(m));
                foreach (var rule in settings.rules)
                {
                    if (!st.histogram.TryGetValue(rule.type, out var h)) st.histogram[rule.type] = h = new();
                    Add(h, m.rooms.Count(r => r.type == rule.type));
                }

                var deadEnds = new HashSet<int>(MapValidator.DeadEnds(m));
                // Se entra por un pasillo con duelo (el que viene del lado de la entrada).
                bool Guarded(RoomNode r) => corridors.Any(c => c.toId == r.id && IsDuel(c));
                foreach (var r in m.rooms)
                {
                    if (r.type == RoomType.Shop)
                    {
                        st.shops++;
                        if (deadEnds.Contains(r.id)) st.shopsInDeadEnd++;
                        if (Guarded(r)) st.shopsGuarded++;
                    }
                    if (r.type == RoomType.Chest)
                    {
                        st.chests++;
                        if (deadEnds.Contains(r.id)) st.chestsInDeadEnd++;
                        if (Guarded(r)) st.chestsGuarded++;
                    }
                }

                Add(st.corridors, corridors.Count);
                Add(st.duels, corridors.Count(IsDuel));
                Add(st.minDuels, CorridorPlanner.MinDuelsToExit(m, corridors));

                if (s < 200)
                {
                    var again = generate(s, f);
                    if (Signature(m) != Signature(again) || DuelSignature(corridors) != DuelSignature(CorridorPlanner.Plan(again, settings)))
                        nonDeterministic++;
                }
            }

        Console.WriteLine(SettingsText(settings));
        Console.WriteLine($"Expediciones: {n} × {floors} pisos   ·   no deterministas: {nonDeterministic}");
        for (int f = 0; f < floors; f++)
        {
            var st = stats[f];
            Console.WriteLine();
            Console.WriteLine($"── Piso {f + 1}{(f == floors - 1 ? " (jefe)" : "")}   inválidos: {st.failures}   mapas seguros: {st.fallbacks}");
            foreach (var (problem, count) in st.problems.OrderByDescending(p => p.Value))
                Console.WriteLine($"     {count,6} × {problem}");
            Console.WriteLine($"  Salas      {Hist(st.sizes, n)}");
            Console.WriteLine($"  Ramas      {Hist(st.branches, n)}");
            if (settings.loopChance > 0f || settings.linkMinNeighbors > 0) Console.WriteLine($"  Ciclos     {Hist(st.loops, n)}");
            foreach (var (type, h) in st.histogram)
                Console.WriteLine($"  {type,-10} {Hist(h, n)}");
            Console.WriteLine($"  En callejón: tienda {Pct(st.shopsInDeadEnd, st.shops)}   tesoro {Pct(st.chestsInDeadEnd, st.chests)}");
            Console.WriteLine($"  Tras un duelo: tienda {Pct(st.shopsGuarded, st.shops)}   tesoro {Pct(st.chestsGuarded, st.chests)}");
            Console.WriteLine($"  Secreta    {Pct(st.secrets, n)} de los pisos");
            if (settings.guardianRoom) Console.WriteLine($"  Guardián   {Pct(st.guardians, n)} de los pisos");
            Console.WriteLine($"  Pasillos   {Hist(st.corridors, n)}");
            Console.WriteLine($"  Con duelo  {Hist(st.duels, n)}");
            Console.WriteLine($"  Duelos en el mejor camino  {Hist(st.minDuels, n)}");
        }

        return stats.Sum(s => s.failures) + nonDeterministic == 0 ? 0 : 1;
    }

    static void Add(Dictionary<int, int> h, int k) => h[k] = h.GetValueOrDefault(k) + 1;
    static string Hist(Dictionary<int, int> h, int n) =>
        string.Join("   ", h.OrderBy(k => k.Key).Select(k => $"{k.Key} → {100.0 * k.Value / n,5:F1} %"));
    static string Pct(int a, int b) => b == 0 ? "—" : $"{100.0 * a / b:F1} %";

    static string Signature(FloorMap m) => $"{m.visualSeed}|" + string.Join("|", m.rooms.Select(r =>
        $"{r.id}:{r.type}:{r.pos}:{r.secret}:{string.Join(",", r.connections.OrderBy(c => c))}"));

    static string DuelSignature(List<CorridorNode> cs) =>
        string.Join(",", cs.Where(IsDuel).Select(c => c.id + (c.guardian ? "G" : "")));

    static float ReadFloat(string[] a, string name, float fallback)
    {
        int i = Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length &&
               float.TryParse(a[i + 1].Replace(',', '.'), System.Globalization.NumberStyles.Float,
                              System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : fallback;
    }

    static int[] ReadInts(string[] a, string name, int[] fallback)
    {
        int i = Array.IndexOf(a, name);
        if (i < 0 || i + 1 >= a.Length) return fallback;
        var values = a[i + 1].Split(',').Select(v => int.TryParse(v, out var n) ? n : -1).ToArray();
        return values.Length > 0 && values.All(v => v >= 0) ? values : fallback;
    }

    static int ReadInt(string[] a, string name, int fallback)
    {
        int i = Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out var v) ? v : fallback;
    }
}
