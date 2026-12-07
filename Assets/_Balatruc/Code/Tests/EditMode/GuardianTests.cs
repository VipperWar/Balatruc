using System.Linq;
using Balatruc.Core.Common;
using Balatruc.Core.Map;
using NUnit.Framework;

namespace Balatruc.Tests
{
    /// <summary>
    /// Guardián del piso (guardianRoom): en los pisos sin jefe es el duelo del pasillo que entra en la salida.
    /// Ya no hay sala del guardián.
    /// </summary>
    public sealed class GuardianTests
    {
        private const int Floors = 2;

        private static FloorMap Generate(MapGenerationSettings settings, int seed, int floor) =>
            new MapGenerator(settings).Generate(new SeededRng(SeededRng.Derive(seed, 0, floor)), floor, isFinalFloor: floor == Floors - 1);

        [Test]
        public void Guardian_IsTheCorridorIntoTheExit_AndMandatory_OnlyWithoutBoss()
        {
            var settings = new MapGenerationSettings();
            for (int seed = 0; seed < 3000; seed++)
            {
                for (int floor = 0; floor < Floors; floor++)
                {
                    var map = Generate(settings, seed, floor);
                    Assert.IsTrue(MapValidator.IsValid(map, settings, out var reason), $"Semilla {seed}, piso {floor}: {reason}");
                    Assert.IsFalse(map.usedFallback, $"Semilla {seed}, piso {floor}: mapa seguro");
                    Assert.IsFalse(map.rooms.Any(r => r.guardian), $"Semilla {seed}: sala de guardián");

                    var corridors = CorridorPlanner.Plan(map, settings);
                    var guardians = corridors.Where(c => c.guardian).ToList();
                    if (floor == Floors - 1)
                    {
                        Assert.IsEmpty(guardians, $"Semilla {seed}: guardián en el piso del jefe");
                        Assert.IsFalse(CorridorPlanner.HasPendingDuel(corridors.Single(c => c.toId == map.exitId)),
                                       $"Semilla {seed}: duelo en el pasillo del jefe (el duelo del jefe es en su sala)");
                        continue;
                    }

                    var guardian = guardians.Single();
                    Assert.AreEqual(map.exitId, guardian.toId, $"Semilla {seed}: el guardián no entra en la salida");
                    Assert.IsTrue(CorridorPlanner.HasPendingDuel(guardian));
                    Assert.IsTrue(CorridorPlanner.IsMandatory(map, guardian), $"Semilla {seed}: el guardián no es obligatorio");
                }
            }
        }

        [Test]
        public void WithoutGuardian_TheMandatoryDuelIsARandomCorridor_NeverTheExit()
        {
            var settings = new MapGenerationSettings { guardianRoom = false };
            for (int seed = 0; seed < 1000; seed++)
            {
                var map = Generate(settings, seed, 0);
                Assert.IsTrue(MapValidator.IsValid(map, settings, out var reason), $"Semilla {seed}: {reason}");
                var corridors = CorridorPlanner.Plan(map, settings);
                Assert.IsFalse(corridors.Any(c => c.guardian));
                Assert.IsFalse(CorridorPlanner.HasPendingDuel(corridors.Single(c => c.toId == map.exitId)));
                Assert.IsTrue(corridors.Any(c => CorridorPlanner.HasPendingDuel(c) && CorridorPlanner.IsMandatory(map, c)));
            }
        }

        [Test]
        public void Check_RejectsAMovedGuardian()
        {
            var settings = new MapGenerationSettings();
            var map = Generate(settings, 7, 0);
            var corridors = CorridorPlanner.Plan(map, settings);
            Assert.IsNull(CorridorPlanner.Check(map, corridors, settings));

            var guardian = corridors.Single(c => c.guardian);
            var other = corridors.First(c => !c.hidden && c.encounter == CorridorEncounter.None);
            guardian.guardian = false;
            guardian.encounter = CorridorEncounter.None;
            other.guardian = true;
            other.encounter = CorridorEncounter.Combat;
            Assert.IsNotNull(CorridorPlanner.Check(map, corridors, settings));
        }
    }
}
