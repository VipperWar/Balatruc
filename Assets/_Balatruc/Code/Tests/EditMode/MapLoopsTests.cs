using System.Linq;
using Balatruc.Core.Common;
using Balatruc.Core.Map;
using NUnit.Framework;

namespace Balatruc.Tests
{
    /// <summary>
    /// Ciclos opcionales (loopChance): unir salas pegadas de ramas distintas sin romper las reglas del piso
    /// en ninguno de los dos modos. Con loopChance = 0 (por defecto) el piso sigue siendo un árbol.
    /// </summary>
    public sealed class MapLoopsTests
    {
        private const int Floors = 2;

        private static FloorMap Generate(MapGenerationSettings settings, int seed, int floor) =>
            new MapGenerator(settings).Generate(new SeededRng(SeededRng.Derive(seed, 0, floor)), floor, isFinalFloor: floor == Floors - 1);

        private static int Loops(FloorMap m) => m.rooms.Sum(r => r.connections.Count) / 2 - (m.rooms.Count - 1);

        [Test]
        public void ByDefault_FloorsAreTrees()
        {
            var settings = new MapGenerationSettings();
            for (int seed = 0; seed < 500; seed++)
                for (int floor = 0; floor < Floors; floor++)
                    Assert.AreEqual(0, Loops(Generate(settings, seed, floor)), $"Semilla {seed}, piso {floor}");
        }

        [Test]
        public void WithLoops_FloorsStayValid_InBothModes()
        {
            var settings = new MapGenerationSettings { loopChance = 1f, maxLoops = 2 };
            int withLoops = 0;
            for (int seed = 0; seed < 3000; seed++)
            {
                for (int floor = 0; floor < Floors; floor++)
                {
                    var map = Generate(settings, seed, floor);
                    Assert.IsTrue(MapValidator.IsValid(map, settings, out var reason), $"Semilla {seed}, piso {floor}: {reason}");
                    Assert.LessOrEqual(Loops(map), settings.maxLoops);
                    if (Loops(map) > 0) withLoops++;

                    // La entrada y la salida/jefe, una sola puerta.
                    Assert.AreEqual(1, map.Get(map.entranceId).connections.Count);
                    Assert.AreEqual(1, map.Get(map.exitId).connections.Count);

                    // Ningún ciclo toca la sala secreta.
                    foreach (var secret in map.rooms.Where(r => r.secret))
                        Assert.AreEqual(1, secret.connections.Count, $"Semilla {seed}: la sala secreta tiene un ciclo");

                    // Modo pasillos: un duelo por sala de combate y uno en un pasillo obligatorio.
                    var corridors = CorridorPlanner.Plan(map);
                    var duels = corridors.Where(c => c.encounter == CorridorEncounter.Combat).ToList();
                    Assert.AreEqual(map.rooms.Count(r => r.type == RoomType.Combat), duels.Count, $"Semilla {seed}, piso {floor}");
                    Assert.IsTrue(duels.Any(c => CorridorPlanner.IsMandatory(map, c)), $"Semilla {seed}, piso {floor}");
                }
            }
            Assert.Greater(withLoops, 0, "Ninguna semilla generó un ciclo: revisar la regla.");
        }

        [Test]
        public void WithLoops_SameSeed_SameMap()
        {
            var settings = new MapGenerationSettings { loopChance = 1f, maxLoops = 2 };
            string Sig(FloorMap m) => string.Join("|", m.rooms.Select(r =>
                $"{r.id}:{r.type}:{r.pos}:{string.Join(",", r.connections.OrderBy(c => c))}"));
            for (int seed = 0; seed < 200; seed++)
                Assert.AreEqual(Sig(Generate(settings, seed, 1)), Sig(Generate(settings, seed, 1)));
        }

        [Test]
        public void Loops_DoNotChangeRooms()
        {
            var tree = new MapGenerationSettings();
            var loops = new MapGenerationSettings { loopChance = 1f, maxLoops = 2 };
            for (int seed = 0; seed < 500; seed++)
            {
                var a = Generate(tree, seed, 1);
                var b = Generate(loops, seed, 1);
                Assert.AreEqual(a.rooms.Count, b.rooms.Count, $"Semilla {seed}");
                for (int i = 0; i < a.rooms.Count; i++)
                {
                    Assert.AreEqual(a.rooms[i].type, b.rooms[i].type, $"Semilla {seed}, sala {i}");
                    Assert.AreEqual(a.rooms[i].pos, b.rooms[i].pos, $"Semilla {seed}, sala {i}");
                    Assert.IsTrue(a.rooms[i].connections.All(b.rooms[i].connections.Contains), $"Semilla {seed}, sala {i}: se ha perdido una puerta");
                }
            }
        }
    }
}
