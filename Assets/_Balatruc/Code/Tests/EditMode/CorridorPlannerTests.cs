using System.Linq;
using Balatruc.Core.Common;
using Balatruc.Core.Map;
using NUnit.Framework;

namespace Balatruc.Tests
{
    /// <summary>
    /// Capa de pasillos (modo sala-pasillo-sala): un pasillo por conexión, duelos en pasillos
    /// y, sobre todo, que no cambia el mapa del modo sala-sala.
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
                CorridorPlanner.Plan(map);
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
                    var corridors = CorridorPlanner.Plan(map);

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
        public void Duels_MoveFromCombatRoomsToCorridors()
        {
            for (int seed = 0; seed < 500; seed++)
            {
                for (int floor = 0; floor < Floors; floor++)
                {
                    var map = Generate(seed, floor);
                    var corridors = CorridorPlanner.Plan(map);
                    var duels = corridors.Where(c => c.encounter == CorridorEncounter.Combat).ToList();

                    Assert.AreEqual(map.rooms.Count(r => r.type == RoomType.Combat), duels.Count, $"Semilla {seed}, piso {floor}");
                    Assert.IsTrue(duels.All(c => map.Get(c.toId).type == RoomType.Combat));
                    Assert.IsTrue(duels.Any(c => CorridorPlanner.IsMandatory(map, c)),
                                  $"Semilla {seed}, piso {floor}: se llega a la salida sin pasar por un pasillo con duelo");
                }
            }
        }

        [Test]
        public void SecretRoomCorridor_IsHidden_AndHasNoDuel()
        {
            int found = 0;
            for (int seed = 0; seed < 2000 && found < 5; seed++)
            {
                var map = Generate(seed, Floors - 1);
                var secret = map.rooms.FirstOrDefault(r => r.secret);
                if (secret == null) continue;
                found++;

                var corridor = CorridorPlanner.Plan(map).Single(c => c.toId == secret.id || c.fromId == secret.id);
                Assert.IsTrue(corridor.hidden);
                Assert.AreEqual(CorridorEncounter.None, corridor.encounter);
            }
            Assert.Greater(found, 0, "Ninguna semilla generó sala secreta: revisar el rango de semillas.");
        }

        private static string Signature(FloorMap m) =>
            $"{m.entranceId}/{m.exitId}/{m.visualSeed}/{m.usedFallback}|" + string.Join("|", m.rooms.Select(r =>
                $"{r.id}:{r.type}:{r.pos}:{r.secret}:{r.visited}:{r.resolved}:{string.Join(",", r.connections)}"));
    }
}
