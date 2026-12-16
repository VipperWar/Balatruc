using System;
using System.Collections.Generic;

namespace Balatruc.Core.Map
{
    /// <summary>
    /// Nodo del mapa: tipo, posición en la cuadrícula, conexiones y estado durante la expedición.
    /// Solo datos: se guarda tal cual en RunState (JsonUtility).
    /// </summary>
    [Serializable]
    public sealed class RoomNode
    {
        public int id;
        public RoomType type;
        public GridPos pos;

        /// <summary>Salas conectadas. Bidireccional: se puede volver atrás dentro del piso.</summary>
        public List<int> connections = new List<int>();

        /// <summary>Sala secreta (2º evento): desde fuera, su puerta está oculta.</summary>
        public bool secret;

        /// <summary>Guardián del piso (subjefe): sala de combate fija y siempre obligatoria (MapGenerationSettings.guardianRoom).</summary>
        public bool guardian;

        // Estado de la expedición: no se reinicia al volver a la sala (GDD 7.1).
        public bool visited;
        /// <summary>Vecino de primera llegada al patio. Se conserva al volver y al continuar la partida.</summary>
        public int playgroundEntryNeighbor = -1;
        public bool resolved; // rival derrotado, cofre abierto, evento consumido...
    }
}
