using System.Collections.Generic;
using System.Linq;
using Balatruc.Core.Common;
using Balatruc.Core.Map;
using NUnit.Framework;

namespace Balatruc.Tests
{
    /// <summary>
    /// Generador de pisos: reglas del GDD 7.1, determinismo y navegación por puertas.
    /// </summary>
    public sealed class MapGeneratorTests
    {
        private const int Floors = 2;
        private MapGenerationSettings settings;
        private MapGenerator generator;

        [SetUp]
        public void SetUp()
        {
            settings = new MapGenerationSettings();
            generator = new MapGenerator(settings);
        }

        private FloorMap Generate(int seed, int floor) =>
            generator.Generate(new SeededRng(SeededRng.Derive(seed, 0, floor)), floor, isFinalFloor: floor == Floors - 1);

        [Test]
        public void ThousandSeeds_AllFloorsValid_AndAlmostNeverFallback()
        {
            int fallbacks = 0;
            for (int seed = 0; seed < 1000; seed++)
            {
                for (int floor = 0; floor < Floors; floor++)
                {
                    var map = Generate(seed, floor);
                    Assert.IsTrue(MapValidator.IsValid(map, settings, out var reason), $"Semilla {seed}, piso {floor}: {reason}");
                    if (map.usedFallback) fallbacks++;
                }
            }
            Assert.Less(fallbacks, 10, "Demasiados mapas seguros: revisar reglas o pesos.");
        }

        [Test]
        public void SameSeed_SameMap()
        {
            Assert.AreEqual(Signature(Generate(42, 1)), Signature(Generate(42, 1)));
        }

        [Test]
        public void LastFloor_EndsInBoss_OthersInExit()
        {
            var first = Generate(7, 0);
            var last = Generate(7, Floors - 1);
            Assert.AreEqual(RoomType.Exit, first.Get(first.exitId).type);
            Assert.AreEqual(RoomType.Boss, last.Get(last.exitId).type);
        }

        [Test]
        public void EveryRoom_ReachableThroughDoors_SecretOnlyThroughHiddenDoor()
        {
            for (int seed = 0; seed < 500; seed++)
            {
                var map = Generate(seed, 1);
                var seen = new HashSet<int> { map.entranceId };
                var queue = new Queue<int>(seen);
                while (queue.Count > 0)
                {
                    int id = queue.Dequeue();
                    foreach (var direction in DirectionExtensions.All)
                    {
                        if (!map.TryGetNeighbor(id, direction, out int next) || map.IsHiddenDoor(id, next)) continue;
                        Assert.IsTrue(map.TryGetNeighbor(next, direction.Opposite(), out int back) && back == id, $"Semilla {seed}: puerta sin vuelta");
                        if (seen.Add(next)) queue.Enqueue(next);
                    }
                }
                Assert.AreEqual(map.rooms.Count(r => !r.secret), seen.Count, $"Semilla {seed}: salas inalcanzables por puertas");
            }
        }

        private static string Signature(FloorMap map) => string.Join("|", map.rooms.Select(r =>
            $"{r.id}:{r.type}:{r.pos}:{r.secret}:{string.Join(",", r.connections.OrderBy(c => c))}"));
    }
}
