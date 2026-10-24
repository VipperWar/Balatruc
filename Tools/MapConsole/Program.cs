// Prueba por consola del generador de pisos de Balatruc (el mismo código de Core que usa el juego).
//
//   dotnet run                          → expedición de 2 pisos con semilla aleatoria
//   dotnet run -- --semilla 42          → misma semilla que en el juego (SeedService, RngSystem.Map)
//   dotnet run -- --pisos 4             → nº de pisos de la expedición
//   dotnet run -- --lineas              → pinta también las puertas ( - | ) entre salas
//   dotnet run -- --validar 20000       → genera 20 000 expediciones y saca estadísticas por piso
//
// Leyenda:  [E] entrada · [S] salida · [J] jefe · [C] combate · [TS] tesoro · [EV] evento · [T] tienda · {EV} sala secreta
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

    static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        int seed     = ReadInt(args, "--semilla", Guid.NewGuid().GetHashCode());
        int floors   = ReadInt(args, "--pisos", 2);
        int validate = ReadInt(args, "--validar", 0);
        bool lines   = args.Contains("--lineas");

        var settings = new MapGenerationSettings();
        var generator = new MapGenerator(settings);
        FloorMap Generate(int s, int floor) =>
            generator.Generate(new SeededRng(SeededRng.Derive(s, MapSystem, floor)), floor, floor == floors - 1);

        if (validate > 0) return Validate(settings, Generate, validate, floors);

        Console.WriteLine($"Semilla de la run: {seed}");
        Console.WriteLine("Leyenda: [E] entrada · [S] salida · [J] jefe · [C] combate · [TS] tesoro · [EV] evento · [T] tienda · {EV} sala secreta");

        for (int floor = 0; floor < floors; floor++)
        {
            var map = Generate(seed, floor);
            bool last = floor == floors - 1;

            Console.WriteLine();
            Console.WriteLine($"── Piso {floor + 1}{(last ? " (jefe)" : "")} · {map.rooms.Count} salas · " +
                              $"{Branches(map)} rama(s){(map.usedFallback ? "  ⚠ MAPA SEGURO" : "")}");
            Console.WriteLine(lines ? DrawWithDoors(map) : Draw(map));
            if (!lines) Console.WriteLine("Conexiones: " + Connections(map));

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

    static string Tag(RoomNode r) => r.secret ? $"{{{Label(r.type)}}}" : $"[{Label(r.type)}]";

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
            .Select(c => $"{Label(r.type)}{r.id}–{Label(m.Get(c).type)}{c}")));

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

                if (!MapValidator.IsValid(m, settings, out var reason))
                {
                    st.failures++;
                    if (st.failures <= 3) Console.WriteLine($"Piso {f + 1}, semilla {s}: {reason}\n{DrawWithDoors(m)}\n");
                }
                if (m.usedFallback) st.fallbacks++;
                if (m.rooms.Any(r => r.secret)) st.secrets++;

                Add(st.sizes, m.rooms.Count);
                Add(st.branches, Branches(m));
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
            }

        Console.WriteLine($"Expediciones: {n} × {floors} pisos   ·   no deterministas: {nonDeterministic}");
        for (int f = 0; f < floors; f++)
        {
            var st = stats[f];
            Console.WriteLine();
            Console.WriteLine($"── Piso {f + 1}{(f == floors - 1 ? " (jefe)" : "")}   inválidos: {st.failures}   mapas seguros: {st.fallbacks}");
            Console.WriteLine($"  Salas      {Hist(st.sizes, n)}");
            Console.WriteLine($"  Ramas      {Hist(st.branches, n)}");
            foreach (var (type, h) in st.histogram)
                Console.WriteLine($"  {type,-10} {Hist(h, n)}");
            Console.WriteLine($"  En callejón: tienda {Pct(st.shopsInDeadEnd, st.shops)}   tesoro {Pct(st.chestsInDeadEnd, st.chests)}");
            Console.WriteLine($"  Secreta    {Pct(st.secrets, n)} de los pisos");
        }

        return stats.Sum(s => s.failures) + nonDeterministic == 0 ? 0 : 1;
    }

    static void Add(Dictionary<int, int> h, int k) => h[k] = h.GetValueOrDefault(k) + 1;
    static string Hist(Dictionary<int, int> h, int n) =>
        string.Join("   ", h.OrderBy(k => k.Key).Select(k => $"{k.Key} → {100.0 * k.Value / n,5:F1} %"));
    static string Pct(int a, int b) => b == 0 ? "—" : $"{100.0 * a / b:F1} %";

    static string Signature(FloorMap m) => string.Join("|", m.rooms.Select(r =>
        $"{r.id}:{r.type}:{r.pos}:{r.secret}:{string.Join(",", r.connections.OrderBy(c => c))}"));

    static int ReadInt(string[] a, string name, int fallback)
    {
        int i = Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out var v) ? v : fallback;
    }
}
