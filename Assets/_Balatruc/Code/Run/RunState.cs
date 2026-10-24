using Balatruc.Core.Map;

namespace Balatruc.Run
{
    /// <summary>
    /// Estado de la partida: semilla, baraja del jugador, objetos, progreso en el mapa.
    /// Se guarda en JSON; por eso solo tiene campos públicos serializables.
    /// </summary>
    [System.Serializable]
    public sealed class RunState
    {
        public int seed;

        // ---------------------------------------------------------------- Mapa
        public int floorCount;
        public int floorIndex;
        public FloorMap currentFloor;
        public int currentRoomId;

        // TODO: baraja del jugador, objetos, bolsa de garbanzos.
    }
}
