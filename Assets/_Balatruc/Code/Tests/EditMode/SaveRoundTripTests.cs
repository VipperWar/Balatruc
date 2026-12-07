using System;
using System.Collections.Generic;
using System.Linq;
using Balatruc.Core.Common;
using Balatruc.Core.Map;
using NUnit.Framework;
using UnityEngine;

namespace Balatruc.Tests
{
    /// <summary>
    /// El piso y sus pasillos sobreviven a JsonUtility tal cual (es lo que guarda SaveSystem dentro de RunState):
    /// salas, conexiones, estado de la expedición, guardián y pasillos con su estado.
    /// </summary>
    public sealed class SaveRoundTripTests
    {
        [Serializable]
        private sealed class Snapshot
        {
            public FloorMap floor;
            public List<CorridorNode> corridors;
        }

        [Test]
        public void FloorAndCorridors_RoundTripThroughJson()
        {
            var settings = new MapGenerationSettings();
            var generator = new MapGenerator(settings);

            for (int seed = 0; seed < 50; seed++)
            {
                var floor = generator.Generate(new SeededRng(SeededRng.Derive(seed, 0, 0)), 0, isFinalFloor: false);
                var corridors = CorridorPlanner.Plan(floor, settings);

                // Estado de la expedición a mitad de piso: guardián ganado.
                floor.rooms[0].visited = true;
                corridors[0].visited = true;
                var guardian = corridors.Single(c => c.guardian);
                guardian.visited = true;
                guardian.resolved = true;

                var json = JsonUtility.ToJson(new Snapshot { floor = floor, corridors = corridors });
                var copy = JsonUtility.FromJson<Snapshot>(json);

                Assert.AreEqual(Signature(floor), Signature(copy.floor), $"Semilla {seed}: el piso cambia al guardarlo");
                Assert.AreEqual(Corridors(corridors), Corridors(copy.corridors), $"Semilla {seed}: los pasillos cambian al guardarlos");
                Assert.IsTrue(MapValidator.IsValid(copy.floor, settings, out var reason), $"Semilla {seed}: {reason}");
            }
        }

        private static string Signature(FloorMap m) =>
            $"{m.floorIndex}/{m.entranceId}/{m.exitId}/{m.visualSeed}/{m.usedFallback}|" + string.Join("|", m.rooms.Select(r =>
                $"{r.id}:{r.type}:{r.pos}:{r.secret}:{r.guardian}:{r.visited}:{r.resolved}:{string.Join(",", r.connections)}"));

        private static string Corridors(List<CorridorNode> cs) => string.Join("|", cs.Select(c =>
            $"{c.id}:{c.fromId}:{c.toId}:{c.direction}:{c.hidden}:{c.encounter}:{c.guardian}:{c.visited}:{c.resolved}"));
    }
}
