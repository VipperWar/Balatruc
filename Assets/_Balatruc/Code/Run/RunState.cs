using System.Collections.Generic;
using Balatruc.Core.Map;

namespace Balatruc.Run
{
    /// <summary>
    /// Estado de la partida: semilla, baraja del jugador, objetos, progreso en el mapa.
    /// Se guarda en JSON (SaveSystem); por eso solo tiene campos públicos serializables.
    /// Al cambiar o quitar un campo de forma incompatible, sube SaveSystem.FormatVersion.
    /// </summary>
    [System.Serializable]
    public sealed class RunState
    {
        public int seed;

        /// <summary>
        /// Run del tutorial («El sueño del Truc»): piso fijo (TutorialLayout), nunca se guarda en disco
        /// y lo que se consiga en ella no pasa a la colección (GDD 6.1).
        /// </summary>
        public bool tutorial;

        // ---------------------------------------------------------------- Mapa
        public int floorCount;
        public int floorIndex;
        public FloorMap currentFloor;
        public int currentRoomId;

        /// <summary>Modo de recorrido de esta run (GameplaySettings al empezarla). 0 = sala a sala en partidas antiguas.</summary>
        public MapLayoutMode mapLayout;

        /// <summary>
        /// Pasillos del piso actual (solo en modo salas y pasillos; vacío en sala a sala).
        /// Se guardan con la partida porque llevan estado: visitado y duelo ganado.
        /// </summary>
        public List<CorridorNode> currentCorridors = new List<CorridorNode>();

        // TODO: baraja del jugador, objetos, bolsa de garbanzos.
    }
}
