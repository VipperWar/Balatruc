using System.Linq;
using Balatruc.Core.Common;
using Balatruc.Core.Map;
using NUnit.Framework;

namespace Balatruc.Tests
{
    /// <summary>
    /// Pasillos y sus duelos (modelo «solo pasillos de duelo»): un pasillo por conexión, el planificador no cambia el
    /// mapa, los duelos son deterministas y siguen las reglas (cuántos, uno obligatorio, nunca en el pasillo oculto).
    /// </summary>
    public sealed class CorridorPlannerTests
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
        public void Plan_DoesNotChangeTheMap()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var map = Generate(seed, 1);
                string before = Signature(map);
                CorridorPlanner.Plan(map, settings);
                Assert.AreEqual(before, Signature(map), $"Semilla {seed}: el planificador ha modificado el FloorMap");
                Assert.AreEqual(before, Signature(Generate(seed, 1)), $"Semilla {seed}: el piso ya no es determinista");
            }
        }

        [Test]
        public void OneCorridorPerConnection_OrientedFromTheEntrance()
        {
            for (int seed = 0; seed < 500; seed++)
            {
                for (int floor = 0; floor < Floors; floor++)
                {
                    var map = Generate(seed, floor);
                    var corridors = CorridorPlanner.Plan(map, settings);

                    int edges = map.rooms.Sum(r => r.connections.Count) / 2;
                    Assert.AreEqual(edges, corridors.Count, $"Semilla {seed}, piso {floor}");

                    foreach (var room in map.rooms)
                        foreach (int other in room.connections)
                            Assert.IsNotNull(CorridorPlanner.Find(corridors, room.id, other), $"Falta el pasillo {room.id}–{other}");

                    foreach (var c in corridors)
                    {
                        Assert.IsTrue(map.TryGetNeighbor(c.fromId, c.direction, out int to) && to == c.toId,
                                      $"Semilla {seed}: la dirección del pasillo {c.id} no lleva a su sala");
                        Assert.AreNotEqual(map.entranceId, c.toId, "Ningún pasillo debe apuntar hacia la entrada");
                    }
                }
            }
        }

        [Test]
        public void Duels_AreInCorridors_WithTheRightCount_AndOneMandatory()
        {
            for (int seed = 0; seed < 1000; seed++)
            {
                for (int floor = 0; floor < Floors; floor++)
                {
                    var map = Generate(seed, floor);
                    var corridors = CorridorPlanner.Plan(map, settings, out var problem);
                    var duels = corridors.Where(c => c.encounter == CorridorEncounter.Combat).ToList();

                    Assert.IsNull(problem, $"Semilla {seed}, piso {floor}");
                    Assert.IsNull(CorridorPlanner.Check(map, corridors, settings), $"Semilla {seed}, piso {floor}");
                    Assert.AreEqual(settings.DuelsFor(floor), duels.Count, $"Semilla {seed}, piso {floor}");
                    Assert.IsFalse(map.rooms.Any(r => r.type == RoomType.Combat), $"Semilla {seed}: sala de combate");
                    Assert.IsTrue(duels.Any(c => CorridorPlanner.IsMandatory(map, c)),
                                  $"Semilla {seed}, piso {floor}: se llega a la salida sin pasar por un pasillo con duelo");
                    Assert.GreaterOrEqual(CorridorPlanner.MinDuelsToExit(map, corridors), 1);
                }
            }
        }

        [Test]
        public void Treasure_AlwaysBehindADuel()
        {
            for (int seed = 0; seed < 1000; seed++)
            {
                for (int floor = 0; floor < Floors; floor++)
                {
                    var map = Generate(seed, floor);
                    var corridors = CorridorPlanner.Plan(map, settings);
                    var chest = map.rooms.Single(r => r.type == RoomType.Chest);
                    Assert.IsTrue(CorridorPlanner.HasPendingDuel(CorridorPlanner.TreasureCorridor(corridors, chest.id)),
                                  $"Semilla {seed}, piso {floor}: el tesoro se coge sin duelo");
                }
            }
        }

        [Test]
        public void Duels_SameFloor_SameDuels()
        {
            string Duels(FloorMap m) => string.Join(",", CorridorPlanner.Plan(m, settings)
                .Where(c => c.encounter == CorridorEncounter.Combat).Select(c => c.id + (c.guardian ? "G" : "")));
            for (int seed = 0; seed < 300; seed++)
                Assert.AreEqual(Duels(Generate(seed, 1)), Duels(Generate(seed, 1)), $"Semilla {seed}");
        }

        [Test]
        public void DuelsByFloor_RepeatsTheLastValue()
        {
            var s = new MapGenerationSettings { duelsByFloor = new[] { 2, 4 } };
            Assert.AreEqual(2, s.DuelsFor(0));
            Assert.AreEqual(4, s.DuelsFor(1));
            Assert.AreEqual(4, s.DuelsFor(5));
        }

        [Test]
        public void EveryFloorHasASecretRoom_WithAHiddenCorridorWithoutDuel()
        {
            for (int seed = 0; seed < 500; seed++)
            {
                for (int floor = 0; floor < Floors; floor++)
                {
                    var map = Generate(seed, floor);
                    var secret = map.rooms.Single(r => r.secret);
                    var corridor = CorridorPlanner.Plan(map, settings).Single(c => c.toId == secret.id || c.fromId == secret.id);
                    Assert.IsTrue(corridor.hidden);
                    Assert.AreEqual(CorridorEncounter.None, corridor.encounter);
                }
            }
        }

        private static string Signature(FloorMap m) =>
            $"{m.entranceId}/{m.exitId}/{m.visualSeed}/{m.usedFallback}|" + string.Join("|", m.rooms.Select(r =>
                $"{r.id}:{r.type}:{r.pos}:{r.secret}:{r.visited}:{r.resolved}:{string.Join(",", r.connections)}"));
    }
}
