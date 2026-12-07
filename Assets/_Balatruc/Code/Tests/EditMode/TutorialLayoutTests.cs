using System.Linq;
using Balatruc.Core.Map;
using NUnit.Framework;

namespace Balatruc.Tests
{
    /// <summary>
    /// Piso fijo del tutorial: recorrido lineal, puertas entre celdas pegadas y su duelo fijo en el primer pasillo.
    /// </summary>
    public sealed class TutorialLayoutTests
    {
        [Test]
        public void Build_IsAlwaysTheSame()
        {
            var a = TutorialLayout.Build();
            var b = TutorialLayout.Build();
            Assert.AreEqual(a.rooms.Count, b.rooms.Count);
            for (int i = 0; i < a.rooms.Count; i++)
            {
                Assert.AreEqual(a.rooms[i].type, b.rooms[i].type);
                Assert.AreEqual(a.rooms[i].pos, b.rooms[i].pos);
                CollectionAssert.AreEqual(a.rooms[i].connections, b.rooms[i].connections);
            }
        }

        [Test]
        public void Build_IsALinearPathFromDreamToPractice()
        {
            var map = TutorialLayout.Build();
            Assert.AreEqual(4, map.rooms.Count);
            Assert.AreEqual(TutorialLayout.DreamId, map.entranceId);
            Assert.AreEqual(TutorialLayout.PracticeId, map.exitId);

            for (int i = 0; i < map.rooms.Count; i++) Assert.AreEqual(i, map.rooms[i].id, "Los ids deben coincidir con el índice");

            Assert.AreEqual(1, map.Get(map.entranceId).connections.Count, "La entrada tiene una sola puerta");
            Assert.AreEqual(1, map.Get(map.exitId).connections.Count, "La práctica tiene una sola puerta");
            Assert.AreEqual(map.rooms.Count, MapValidator.Reachable(map, map.entranceId).Count, "Se llega a todas las salas");
        }

        [Test]
        public void Build_ConnectsOnlyAdjacentCellsWithVisibleDoors()
        {
            var map = TutorialLayout.Build();
            foreach (var room in map.rooms)
            {
                Assert.IsFalse(room.secret);
                foreach (int other in room.connections)
                {
                    Assert.IsTrue(DirectionExtensions.TryBetween(room.pos, map.Get(other).pos, out _),
                                  $"Las salas {room.id} y {other} no están pegadas");
                    Assert.IsFalse(map.IsHiddenDoor(room.id, other));
                }
            }
        }

        [Test]
        public void Build_UsesBothDoorOrientations()
        {
            var map = TutorialLayout.Build();
            var directions = map.rooms
                .SelectMany(r => r.connections.Where(c => c > r.id).Select(c =>
                {
                    DirectionExtensions.TryBetween(r.pos, map.Get(c).pos, out var d);
                    return d;
                }))
                .ToList();
            Assert.That(directions, Has.Some.EqualTo(Direction.East));
            Assert.That(directions, Has.Some.EqualTo(Direction.North));
        }

        [Test]
        public void Corridors_FirstDuelIsInTheCorridorAndPracticeStaysInItsRoom()
        {
            var map = TutorialLayout.Build();
            var corridors = TutorialLayout.Corridors(map);
            Assert.AreEqual(3, corridors.Count, "Un pasillo por conexión");

            var intoDuel = CorridorPlanner.Find(corridors, TutorialLayout.DreamId, TutorialLayout.FirstDuelId);
            Assert.IsTrue(CorridorPlanner.HasPendingDuel(intoDuel));
            Assert.IsFalse(intoDuel.guardian);
            Assert.IsTrue(CorridorPlanner.IsMandatory(map, intoDuel));

            // Desde la sala de duelo hacia la corona no hay nada que disputar.
            var toCrown = CorridorPlanner.Find(corridors, TutorialLayout.FirstDuelId, TutorialLayout.CrownId);
            Assert.IsFalse(CorridorPlanner.HasPendingDuel(toCrown));

            intoDuel.resolved = true;
            Assert.IsFalse(CorridorPlanner.HasPendingDuel(intoDuel), "Ganado, el pasillo queda despejado");

            var toPractice = CorridorPlanner.Find(corridors, TutorialLayout.CrownId, TutorialLayout.PracticeId);
            Assert.AreEqual(CorridorEncounter.None, toPractice.encounter, "El pasillo hacia la práctica es solo de exploración");

            Assert.IsTrue(CorridorPlanner.IsTransitRoom(map.Get(TutorialLayout.FirstDuelId)));
            Assert.IsFalse(CorridorPlanner.IsTransitRoom(map.Get(TutorialLayout.PracticeId)), "El duelo de práctica sigue en su sala");
        }

        [Test]
        public void Corridors_IdsFollowTheRoute()
        {
            // TutorialCatalog asigna formas de pasillo por id: 0 = Sueño→Duelo, 1 = Duelo→Corona, 2 = Corona→Práctica.
            var corridors = TutorialLayout.Corridors(TutorialLayout.Build());
            Assert.IsTrue(corridors[0].Connects(TutorialLayout.DreamId, TutorialLayout.FirstDuelId));
            Assert.IsTrue(corridors[1].Connects(TutorialLayout.FirstDuelId, TutorialLayout.CrownId));
            Assert.IsTrue(corridors[2].Connects(TutorialLayout.CrownId, TutorialLayout.PracticeId));
        }
    }
}
