using Balatruc.Core.Map;
using NUnit.Framework;

namespace Balatruc.Tests
{
    /// <summary>Descubrir la sala secreta (Lentes de la verdad): solo desde la sala que tiene su entrada.</summary>
    public sealed class SecretRoomTests
    {
        // 2 — 0 — 1 (secreta). La 2 no da a la secreta.
        private static FloorMap Map()
        {
            var map = new FloorMap();
            for (int i = 0; i < 3; i++) map.rooms.Add(new RoomNode { id = i });
            map.Get(1).secret = true;
            map.Connect(0, 1);
            map.Connect(0, 2);
            return map;
        }

        [Test]
        public void OnlyTheRoomWithTheEntranceSeesTheSecret()
        {
            var map = Map();
            CollectionAssert.AreEqual(new[] { 1 }, map.ConcealedSecretsNextTo(0));
            CollectionAssert.IsEmpty(map.ConcealedSecretsNextTo(2));
            CollectionAssert.IsEmpty(map.ConcealedSecretsNextTo(1)); // desde dentro no hay nada que descubrir
            CollectionAssert.IsEmpty(map.ConcealedSecretsNextTo(-1));
            CollectionAssert.IsEmpty(map.ConcealedSecretsNextTo(7));
        }

        [Test]
        public void Discover_OpensTheDoor_ButKeepsTheShapeOfTheFloor()
        {
            var map = Map();
            Assert.IsTrue(map.IsDoorConcealed(0, 1));

            CollectionAssert.AreEqual(new[] { 1 }, map.DiscoverSecretsNextTo(0));

            Assert.IsTrue(map.Get(1).discovered);
            Assert.IsFalse(map.Get(1).Concealed);
            Assert.IsFalse(map.IsDoorConcealed(0, 1));
            Assert.IsTrue(map.IsHiddenDoor(0, 1)); // CorridorPlanner sigue viendo la misma forma
            CollectionAssert.IsEmpty(map.DiscoverSecretsNextTo(0)); // otra vez: nada
        }

        [Test]
        public void Discover_FromAnotherRoom_DoesNothing()
        {
            var map = Map();
            CollectionAssert.IsEmpty(map.DiscoverSecretsNextTo(2));
            Assert.IsTrue(map.Get(1).Concealed);
        }

        [Test]
        public void VisitedSecret_IsNotConcealed()
        {
            var map = Map();
            map.Get(1).visited = true;
            Assert.IsFalse(map.Get(1).Concealed);
            Assert.IsFalse(map.IsDoorConcealed(0, 1));
        }
    }
}
