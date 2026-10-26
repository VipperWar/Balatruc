using System.Linq;
using Balatruc.Core.Common;
using Balatruc.Core.Map;
using NUnit.Framework;

namespace Balatruc.Tests
{
    /// <summary>
    /// Guardián del piso (guardianRoom) y duelo de sala en modo pasillos (CorridorPlanner roomDuels),
    /// también con la regla de adyacencia activa.
    /// </summary>
    public sealed class GuardianTests
    {
        private const int Floors = 2;

        private static FloorMap Generate(MapGenerationSettings settings, int seed, int floor) =>
            new MapGenerator(settings).Generate(new SeededRng(SeededRng.Derive(seed, 0, floor)), floor, isFinalFloor: floor == Floors - 1);

        [Test]
        public void Guardian_IsAlwaysInItsSlot_AndMandatory()
        {
            var settings = new MapGenerationSettings { guardianRoom = true, linkMinNeighbors = 3 };
            for (int seed = 0; seed < 3000; seed++)
            {
                for (int floor = 0; floor < Floors; floor++)
                {
                    var map = Generate(settings, seed, floor);
                    Assert.IsTrue(MapValidator.IsValid(map, settings, out var reason), $"Semilla {seed}, piso {floor}: {reason}");
                    Assert.IsFalse(map.usedFallback, $"Semilla {seed}, piso {floor}: mapa seguro");

                    if (floor == Floors - 1)
                    {
                        Assert.IsFalse(map.rooms.Any(r => r.guardian), $"Semilla {seed}: guardián en el piso del jefe");
                        continue;
                    }

                    var guardian = map.rooms.Single(r => r.guardian);
                    Assert.AreEqual(RoomType.Combat, guardian.type);
                    Assert.AreEqual(MapValidator.GuardianSlot(map), guardian.id);
                    Assert.Contains(map.exitId, guardian.connections, $"Semilla {seed}: el guardián no es la antesala de la salida");
                    Assert.Contains(guardian.id, MapValidator.MandatoryRooms(map), $"Semilla {seed}, piso {floor}: el guardián no es obligatorio");
                }
            }
        }

        [Test]
        public void RoomDuels_EveryCorridorIntoCombatCanDuel_AndEveryPathCrossesOne()
        {
            var settings = new MapGenerationSettings { guardianRoom = true, linkMinNeighbors = 3 };
            for (int seed = 0; seed < 3000; seed++)
            {
                for (int floor = 0; floor < Floors; floor++)
                {
                    var map = Generate(settings, seed, floor);
                    Assert.IsTrue(MapValidator.EveryPathCrossesCombat(map), $"Semilla {seed}, piso {floor}");

                    foreach (var c in CorridorPlanner.Plan(map, roomDuels: true))
                    {
                        bool intoCombat = map.Get(c.toId).type == RoomType.Combat || map.Get(c.fromId).type == RoomType.Combat;
                        Assert.AreEqual(intoCombat && !c.hidden, c.encounter == CorridorEncounter.Combat, $"Semilla {seed}, pasillo {c.id}");
                    }
                }
            }
        }

        [Test]
        public void DuelRoom_IsTheDestination_UntilResolved()
        {
            var map = Generate(new MapGenerationSettings { guardianRoom = true }, 7, 0); // piso 0: sin jefe
            var guardian = map.rooms.Single(r => r.guardian);
            var corridor = CorridorPlanner.Plan(map, roomDuels: true).First(c => c.Connects(guardian.id, map.exitId));

            Assert.AreEqual(guardian.id, CorridorPlanner.DuelRoom(map, corridor, map.exitId), "Volviendo desde la salida hacia el guardián");
            Assert.AreEqual(-1, CorridorPlanner.DuelRoom(map, corridor, guardian.id), "La salida no es de combate");

            guardian.resolved = true;
            Assert.AreEqual(-1, CorridorPlanner.DuelRoom(map, corridor, map.exitId), "Guardián ya derrotado");
        }
    }
}
