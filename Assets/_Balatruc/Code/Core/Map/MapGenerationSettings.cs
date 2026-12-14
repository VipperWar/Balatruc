using System;
using System.Collections.Generic;
using Balatruc.Core.Common;

namespace Balatruc.Core.Map
{
    /// <summary>
    /// Parámetros de diseño del generador. Viven en el asset MapGenerationConfig (Data).
    /// Los valores por defecto son el punto medio con el GDD 7.1 (modelo «solo pasillos de duelo»):
    /// 6 salas en el piso 1 y 7 en el 2, 1 y 2 callejones más una sala secreta, sin ciclos, 2 y 3 duelos en pasillos.
    ///
    /// Tamaño (estilo Isaac): salas = baseRooms + piso × roomsPerFloor + random(0..randomExtraRooms),
    /// entre minRooms y maxRooms. Ramas: hasta 1 por cada roomsPerBranch salas, solo callejones sin salida.
    /// </summary>
    [Serializable]
    public sealed class MapGenerationSettings
    {
        // ---------------------------------------------------------------- Tamaño del piso

        /// <summary>Salas mínimas de cualquier piso, incluidas entrada y salida/jefe.</summary>
        public int minRooms = 6;
        /// <summary>Salas del primer piso antes de la variación aleatoria.</summary>
        public int baseRooms = 6;
        /// <summary>Salas extra por cada piso que se baja.</summary>
        public int roomsPerFloor = 1;
        /// <summary>Variación aleatoria: se suman entre 0 y este valor.</summary>
        public int randomExtraRooms = 0;
        /// <summary>Máximo absoluto de salas por piso.</summary>
        public int maxRooms = 7;

        // ---------------------------------------------------------------- Ramas

        /// <summary>Una rama posible por cada N salas (6–7 → 1, 8 → 2).</summary>
        public int roomsPerBranch = 4;
        /// <summary>Probabilidad de que cada rama posible exista.</summary>
        public float branchChance = 0.75f;
        /// <summary>Probabilidad de que un callejón tenga 2 salas (solo en pisos de 8 o más).</summary>
        public float longBranchChance = 0.35f;
        /// <summary>Callejones garantizados en pisos pequeños (para la tienda).</summary>
        public int deadEndsMin = 1;
        /// <summary>Callejones garantizados a partir de largeFloorRooms (tienda y tesoro).</summary>
        public int deadEndsMinLarge = 2;
        /// <summary>Desde cuántas salas un piso cuenta como grande.</summary>
        public int largeFloorRooms = 7;

        // ---------------------------------------------------------------- Sala secreta (2º evento)

        /// <summary>
        /// Una sala secreta en cada piso. Si no hay hueco rodeado de salas, el piso se reintenta (no se convierte en
        /// callejón). Con false, se usa secretChance y secretMinRooms.
        /// </summary>
        public bool requireSecret = true;
        /// <summary>Probabilidad de sala secreta en pisos de secretMinRooms o más (sin requireSecret).</summary>
        public float secretChance = 0.05f;
        /// <summary>Salas mínimas del piso para que pueda haber sala secreta (sin requireSecret).</summary>
        public int secretMinRooms = 8;
        /// <summary>Salas pegadas que necesita el hueco de la sala secreta, contando la que le da acceso.</summary>
        public int secretMinNeighbors = 2;

        // ---------------------------------------------------------------- Ciclos

        /// <summary>
        /// Probabilidad de unir con una puerta dos salas pegadas de ramas distintas (no de la ruta principal).
        /// 0 = nunca: el piso es un árbol, como siempre. Usa un rng derivado aparte, así que con 0 los pisos
        /// son idénticos a los de antes y con otro valor solo cambian las uniones, no las salas.
        /// </summary>
        public float loopChance = 0f;
        /// <summary>Máximo de uniones (ciclos) por piso.</summary>
        public int maxLoops = 1;

        // ---------------------------------------------------------------- Duelos (en pasillos)

        /// <summary>
        /// Duelos de cada piso, todos en pasillos (CorridorPlanner). A partir del último valor se repite el último.
        /// Uno siempre es obligatorio (GDD 7.1): el del guardián o, en el piso del jefe, un pasillo obligatorio al azar.
        /// Con treasureDuel, otro va en el pasillo del tesoro. Con 3 y 4, en el piso 2 tienen duelo todos los pasillos
        /// visibles menos el del jefe.
        /// </summary>
        public int[] duelsByFloor = { 3, 4 };

        /// <summary>El tesoro siempre se gana: duelo en el pasillo que entra en la sala del tesoro (cuenta para duelsByFloor).</summary>
        public bool treasureDuel = true;

        /// <summary>
        /// Guardián (subjefe): en los pisos SIN jefe, el duelo asegurado (GDD 7.1) va en el pasillo que entra en la
        /// salida, que es obligatorio porque la salida tiene una sola puerta. En el piso del jefe no hay guardián.
        /// false = el duelo asegurado va en un pasillo obligatorio al azar también en esos pisos.
        /// </summary>
        public bool guardianRoom = true;

        public int DuelsFor(int floorIndex) =>
            duelsByFloor == null || duelsByFloor.Length == 0
                ? 2
                : duelsByFloor[Math.Min(Math.Max(0, floorIndex), duelsByFloor.Length - 1)];

        // ---------------------------------------------------------------- Regla de adyacencia

        /// <summary>
        /// Regla de adyacencia: una sala con al menos este número de salas pegadas (N/S/E/O) abre puerta a todas.
        /// 0 = desactivada (el piso es un árbol, como siempre). No usa azar.
        /// Las salas de una sola puerta (SingleDoorTypes) ni abren ni reciben puertas nuevas; la sala secreta tampoco.
        /// MapValidator exige siempre una sola conexión en entrada y salida/jefe.
        /// </summary>
        public int linkMinNeighbors = 0;

        /// <summary>
        /// Tipos con una sola puerta: entrada, salida y jefe. Tienda y tesoro siguen prefiriendo callejón al repartirse,
        /// pero la regla de adyacencia sí les puede abrir puertas.
        /// </summary>
        public static readonly RoomType[] SingleDoorTypes =
            { RoomType.Start, RoomType.Exit, RoomType.Boss };

        public static bool IsSingleDoor(RoomType type) => Array.IndexOf(SingleDoorTypes, type) >= 0;

        // ---------------------------------------------------------------- Tipos de sala

        /// <summary>
        /// Ya no hay salas de duelo: los huecos que no reciben tienda, tesoro ni evento son salas vacías (poco peso).
        /// Tienda y tesoro, uno de cada en todos los pisos.
        /// Eventos: hasta 3 contando la secreta (que siempre hay con requireSecret), así que 2 normales como mucho.
        /// </summary>
        public List<RoomRule> rules = new List<RoomRule>
        {
            //           tipo               min  max  peso  peso repetición
            new RoomRule(RoomType.Empty,     0,  -1,   10,   10),
            new RoomRule(RoomType.Shop,      1,   1,   70,    0) { preferDeadEnd = true },
            new RoomRule(RoomType.Chest,     1,   1,   20,    0) { preferDeadEnd = true },
            new RoomRule(RoomType.Event,     0,   3,   40,   40),
        };

        /// <summary>Intentos antes de recurrir al mapa seguro.</summary>
        public int maxAttempts = 50;

        public int RoomCountFor(int floorIndex, SeededRng rng)
        {
            int count = baseRooms + floorIndex * roomsPerFloor + rng.Next(randomExtraRooms + 1);
            return Math.Min(maxRooms, Math.Max(minRooms, count));
        }

        public int DeadEndsFor(int roomCount) => roomCount >= largeFloorRooms ? deadEndsMinLarge : deadEndsMin;

        public RoomRule RuleFor(RoomType type) => rules.Find(r => r.type == type);
    }
}
