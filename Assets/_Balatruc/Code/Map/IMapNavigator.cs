using System.Collections;
using Balatruc.Core.Map;
using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Lo que MapBuilder y MapDebugTool necesitan de quien mueve al jugador por el piso.
    /// RoomNavigator (sala a sala) y CorridorNavigator (salas y pasillos) lo implementan;
    /// MapBuilder.Navigator devuelve el del modo de la run.
    /// </summary>
    public interface IMapNavigator
    {
        /// <summary>Raíz del jugador, o null si se navega sin jugador (pruebas).</summary>
        Transform Player { get; }

        bool IsTransitioning { get; }

        /// <summary>Coloca al jugador en una sala del piso recién construido.</summary>
        void Begin(int roomId);

        /// <summary>Cruza la puerta en esa dirección (MapDebugTool, sin jugador). false si no se puede.</summary>
        bool Move(Direction direction);

        /// <summary>Fundido a negro (1) o desde negro (0).</summary>
        IEnumerator FadeTo(float target);
    }
}
