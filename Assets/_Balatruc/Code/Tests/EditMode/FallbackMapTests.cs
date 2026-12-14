using System.Linq;
using Balatruc.Core.Common;
using Balatruc.Core.Map;
using NUnit.Framework;

namespace Balatruc.Tests
{
    /// <summary>
    /// Mapa seguro: válido con cualquier combinación de reglas, con sus duelos en los pasillos.
    /// Se fuerza con maxAttempts = 0 (el generador no lo intenta y va directo al mapa seguro).
    /// </summary>
    public sealed class FallbackMapTests
    {
        private static readonly MapGenerationSettings[] Variants =
        {
            new MapGenerationSettings(),
            new MapGenerationSettings { guardianRoom = false },
            new MapGenerationSettings { linkMinNeighbors = 3 },
            new MapGenerationSettings { requireSecret = false },
            new MapGenerationSettings { duelsByFloor = new[] { 4, 4 }, treasureDuel = false },
            new MapGenerationSettings { linkMinNeighbors = 3, loopChance = 1f, maxLoops = 2 },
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
        public void Fallback_ShopAndChestInDeadEnds_EntranceAndExitOneDoor_AndASecret([Values] bool finalFloor)
        {
            var map = Fallback(new MapGenerationSettings(), finalFloor);
            var deadEnds = MapValidator.DeadEnds(map);

            Assert.Contains(map.rooms.Single(r => r.type == RoomType.Shop).id, deadEnds);
            Assert.Contains(map.rooms.Single(r => r.type == RoomType.Chest).id, deadEnds);
            Assert.AreEqual(1, map.Get(map.entranceId).connections.Count);
            Assert.AreEqual(1, map.Get(map.exitId).connections.Count);
            Assert.AreEqual(1, map.rooms.Count(r => r.secret));
            Assert.IsFalse(map.rooms.Any(r => r.type == RoomType.Combat || r.guardian));
        }

        [Test]
        public void Fallback_Duels_GuardianOnlyWithoutBoss([Values] bool finalFloor)
        {
            var settings = new MapGenerationSettings();
            var map = Fallback(settings, finalFloor);
            var corridors = CorridorPlanner.Plan(map, settings);

            Assert.AreEqual(6, corridors.Count);
            Assert.AreEqual(settings.DuelsFor(map.floorIndex), corridors.Count(c => c.encounter == CorridorEncounter.Combat));
            Assert.IsTrue(corridors.Any(c => c.encounter == CorridorEncounter.Combat && CorridorPlanner.IsMandatory(map, c)));

            var guardians = corridors.Where(c => c.guardian).ToList();
            if (finalFloor) Assert.IsEmpty(guardians);
            else Assert.AreEqual(map.exitId, guardians.Single().toId);
        }
    }
}
