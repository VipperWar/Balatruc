using System.Collections.Generic;

namespace Balatruc.Core.Map
{
    /// <summary>
    /// Piso fijo del tutorial, «El sueño del Truc» (GDD 7.2). No usa MapGenerator ni rng: siempre es el mismo.
    /// No pasa por MapValidator: sus duelos no siguen las reglas de los pisos generados. Corridors pone un pasillo por
    /// conexión y el primer duelo en el pasillo que entra en la sala de duelo (que queda como sala de paso);
    /// el duelo de práctica sigue en su sala (la del jefe).
    ///
    ///   (1,1) Corona  ─E─  (2,1) Práctica
    ///     │N
    ///   (0,0) Sueño ─E─ (1,0) Primer duelo
    ///
    /// Recorrido: Sueño (moverse y E) → Primer duelo → Corona (elegir Rey) → Práctica (acompañante y duelo final).
    /// Las puertas se recorren en las dos orientaciones (E/O y N/S) para que el tutorial pruebe las dos.
    /// </summary>
    public static class TutorialLayout
    {
        public const int DreamId = 0;
        public const int FirstDuelId = 1;
        public const int CrownId = 2;
        public const int PracticeId = 3;

        public static FloorMap Build()
        {
            var map = new FloorMap
            {
                floorIndex = 0,
                entranceId = DreamId,
                exitId = PracticeId,
                usedFallback = false,
                visualSeed = 0
            };

            Add(map, DreamId, RoomType.Start, 0, 0);
            Add(map, FirstDuelId, RoomType.Combat, 1, 0);
            Add(map, CrownId, RoomType.Chest, 1, 1);
            Add(map, PracticeId, RoomType.Boss, 2, 1);

            map.Connect(DreamId, FirstDuelId);  // Este
            map.Connect(FirstDuelId, CrownId);  // Norte
            map.Connect(CrownId, PracticeId);   // Este
            return map;
        }

        /// <summary>Pasillos del tutorial: uno por conexión y el primer duelo en el de Sueño → Primer duelo.</summary>
        public static List<CorridorNode> Corridors(FloorMap map)
        {
            var corridors = CorridorPlanner.Corridors(map);
            var duel = CorridorPlanner.Find(corridors, DreamId, FirstDuelId);
            if (duel != null) duel.encounter = CorridorEncounter.Combat;
            return corridors;
        }

        private static void Add(FloorMap map, int id, RoomType type, int x, int y) =>
            map.rooms.Add(new RoomNode { id = id, type = type, pos = new GridPos(x, y) });
    }
}
