using Balatruc.Core.Map;
using Balatruc.Data;
using Balatruc.Map;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Balatruc.Tests
{
    public sealed class SchoolCorridorTests
    {
        private const string Catalogs = "Assets/_Balatruc/Content/Map/";
        private MapBuilder builder;
        private RoomNavigator rooms;
        private CorridorCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            var root = new GameObject("School corridor test");
            builder = root.AddComponent<MapBuilder>();
            rooms = root.AddComponent<RoomNavigator>();
            rooms.SetUp(builder, null, null);
            var corridors = root.AddComponent<CorridorNavigator>();
            corridors.SetUp(builder, rooms, null);
            builder.SetUp(AssetDatabase.LoadAssetAtPath<RoomCatalog>(Catalogs + "RoomCatalog_Patio_Test.asset"), null, rooms);
            catalog = Object.Instantiate(AssetDatabase.LoadAssetAtPath<CorridorCatalog>(Catalogs + "CorridorCatalog_School_Test.asset"));
            builder.SetUpCorridors(catalog, corridors, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(builder.gameObject);
            Object.DestroyImmediate(catalog);
        }

        private static FloorMap Line(Direction direction)
        {
            var map = new FloorMap { entranceId = 0, exitId = 2 };
            map.rooms.Add(new RoomNode { id = 0, type = RoomType.Start, pos = direction.Opposite().Offset() });
            map.rooms.Add(new RoomNode { id = 1, type = RoomType.Event });
            map.rooms.Add(new RoomNode { id = 2, type = RoomType.Exit, pos = direction.Offset() });
            map.Connect(0, 1);
            map.Connect(1, 2);
            return map;
        }

        private static void CheckGate(CorridorController path, int patio)
        {
            Assert.IsNotNull(path.GetComponent<ExteriorCorridorLayout>());
            var gate = path.transform.Find("Paisaje/02 Entrada patio/ENV_Hoja_Izquierda");
            var school = path.transform.Find("Paisaje/01 Colegio/ENV_Fachada_Acceso_2m");
            float sign = path.EndFor(patio) == CorridorEnd.Start ? -1 : 1;
            Assert.Greater((gate.position.x - path.transform.position.x) * sign, 11);
            Assert.Less((school.position.x - path.transform.position.x) * sign, -11);
            Assert.Less(path.SpawnAt(CorridorEnd.Start).position.x, path.SpawnAt(CorridorEnd.End).position.x);
            foreach (var exit in path.GetComponentsInChildren<CorridorExitTrigger>(true))
                Assert.AreEqual(exit.End == CorridorEnd.Start, exit.transform.position.x < path.transform.position.x);
        }

        [TestCase(Direction.East)]
        [TestCase(Direction.West)]
        [TestCase(Direction.North)]
        [TestCase(Direction.South)]
        public void FirstArrivalKeepsIndoorEntranceAndOrientsOtherPath(Direction direction)
        {
            var map = Line(direction);
            builder.Build(map);
            var indoor = builder.Corridor(0, 1);
            var original = builder.Corridor(1, 2);
            var duel = original.Content;
            var node = original.Node;
            Assert.IsNotNull(indoor.GetComponent<CorridorSignage>());
            Assert.IsNotNull(duel);
            rooms.EnterRoom(1, direction.Opposite());
            var path = builder.Corridor(1, 2);
            CheckGate(path, 1);
            Assert.AreSame(node, path.Node);
            Assert.AreSame(duel, path.Content);
            Assert.AreEqual(path.EncounterAnchor, duel.transform.parent);
            rooms.EnterRoom(2, direction.Opposite());
            rooms.EnterRoom(1, direction);
            Assert.AreSame(path, builder.Corridor(2, 1));
            Assert.AreSame(indoor, builder.Corridor(1, 0));
            Assert.AreEqual(0, map.Get(1).playgroundEntryNeighbor);
            builder.Build(JsonUtility.FromJson<FloorMap>(JsonUtility.ToJson(map)));
            CheckGate(builder.Corridor(1, 2), 1);
            Assert.IsNotNull(builder.Corridor(0, 1).GetComponent<CorridorSignage>());
        }

        [Test]
        public void ArrivalFromDeeperRoomOverridesPlannerOrder()
        {
            builder.Build(Line(Direction.East));
            rooms.EnterRoom(1, Direction.East);
            CheckGate(builder.Corridor(0, 1), 1);
            Assert.IsNotNull(builder.Corridor(1, 2).GetComponent<CorridorSignage>());
        }

        [Test]
        public void TwoPreviouslyVisitedPatiosCanShareAnOutdoorPath()
        {
            var map = Line(Direction.East);
            map.Get(2).type = RoomType.Event;
            map.rooms.Add(new RoomNode { id = 3, pos = new GridPos(2, 0), type = RoomType.Exit });
            map.exitId = 3;
            map.Connect(2, 3);
            map.Get(1).playgroundEntryNeighbor = 0;
            map.Get(2).playgroundEntryNeighbor = 3;
            builder.Build(map);
            var view = builder.Corridor(1, 2).transform.Find("Paisaje");
            Assert.IsFalse(view.Find("01 Colegio").gameObject.activeSelf);
            Assert.IsTrue(view.Find("Segundo portillo").gameObject.activeSelf);
        }

        [Test]
        public void FixedShapeOverridesGate()
        {
            catalog.SetFixedShapes(new[] { new CorridorCatalog.FixedCorridor(1, catalog.Shapes[0]) });
            builder.Build(Line(Direction.East));
            rooms.EnterRoom(1, Direction.West);
            Assert.IsNotNull(builder.Corridor(1, 2).GetComponent<CorridorSignage>());
        }
    }
}
