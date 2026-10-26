using System.Linq;
using Balatruc.Core.Common;
using Balatruc.Core.Map;
using NUnit.Framework;

namespace Balatruc.Tests
{
    /// <summary>
    /// Mapa seguro: válido con cualquier combinación de reglas y en los dos modos.
    /// Se fuerza con maxAttempts = 0 (el generador no lo intenta y va directo al mapa seguro).
    /// </summary>
    public sealed class FallbackMapTests
    {
        private static readonly MapGenerationSettings[] Variants =
        {
            new MapGenerationSettings(),
            new MapGenerationSettings { guardianRoom = true },
            new MapGenerationSettings { linkMinNeighbors = 3 },
            new MapGenerationSettings { linkMinNeighbors = 3, linkOnlyFromCombat = true },
            new MapGenerationSettings { guardianRoom = true, linkMinNeighbors = 3 },
            new MapGenerationSettings { guardianRoom = true, linkMinNeighbors = 3, loopChance = 1f, maxLoops = 2 },
        };

        private static FloorMap Fallback(MapGenerationSettings settings, bool finalFloor)
        {
            settings.maxAttempts = 0;
            return new MapGenerator(settings).Generate(new SeededRng(1), finalFloor ? 1 : 0, finalFloor);
        }

        [Test]
        public void Fallback_IsValid_WithEveryRuleCombination([Values(0, 1, 2, 3, 4, 5)] int variant, [Values] bool finalFloor)
        {
            var settings = Variants[variant];
            var map = Fallback(settings, finalFloor);

            Assert.IsTrue(map.usedFallback);
            Assert.IsTrue(MapValidator.IsValid(map, settings, out var reason), reason);
            Assert.IsEmpty(MapValidator.RequiredLinks(map, settings).Where(l => !map.Get(l.a).connections.Contains(l.b)));
        }

        [Test]
        public void Fallback_ShopAndChestInDeadEnds_EntranceAndExitOneDoor([Values] bool finalFloor)
        {
            var map = Fallback(new MapGenerationSettings(), finalFloor);
            var deadEnds = MapValidator.DeadEnds(map);

            Assert.Contains(map.rooms.Single(r => r.type == RoomType.Shop).id, deadEnds);
            Assert.Contains(map.rooms.Single(r => r.type == RoomType.Chest).id, deadEnds);
            Assert.AreEqual(1, map.Get(map.entranceId).connections.Count);
            Assert.AreEqual(1, map.Get(map.exitId).connections.Count);
        }

        [Test]
        public void Fallback_Guardian_OnlyWithoutBoss([Values] bool finalFloor)
        {
            var map = Fallback(new MapGenerationSettings { guardianRoom = true }, finalFloor);
            var guardians = map.rooms.Where(r => r.guardian).ToList();
            if (finalFloor) Assert.IsEmpty(guardians);
            else Assert.AreEqual(MapValidator.GuardianSlot(map), guardians.Single().id);
        }

        [Test]
        public void Fallback_CorridorMode_EveryPathCrossesADuel([Values] bool finalFloor)
        {
            var map = Fallback(new MapGenerationSettings { guardianRoom = true }, finalFloor);
            Assert.IsTrue(MapValidator.EveryPathCrossesCombat(map));
            var corridors = CorridorPlanner.Plan(map);
            Assert.AreEqual(5, corridors.Count);
            Assert.IsTrue(corridors.Any(c => c.encounter == CorridorEncounter.Combat && CorridorPlanner.IsMandatory(map, c)));
        }
    }
}
