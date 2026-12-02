using System.Collections.Generic;
using Balatruc.Core.Items;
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

        // ---------------------------------------------------------------- Objetos (RunInventory)

        /// <summary>Garbanzos de la bolsa de expedición (GDD 9.5): se gastan en la tienda. Nunca baja de 0.</summary>
        public int chickpeas;

        /// <summary>Id (ItemDefinition.Id) del objeto activable que lleva el jugador; vacío si no lleva. Solo cabe uno.</summary>
        public string activeItemId = "";

        /// <summary>Barra de carga del objeto activo (partes llenas y segundos hacia la siguiente).</summary>
        public ActiveCharge activeItemCharge;

        /// <summary>Ids de los objetos pasivos conseguidos en la run, en orden. Los instantáneos no se guardan.</summary>
        public List<string> itemIds = new List<string>();

        /// <summary>
        /// Ids (LootDefinition.Id) de lo que se ha perdido en esta run, como el activo que se cambia por otro.
        /// Ya no vuelve a salir en ninguna pool hasta la próxima expedición.
        /// </summary>
        public List<string> lostLootIds = new List<string>();

        // TODO: baraja del jugador.
    }
}
