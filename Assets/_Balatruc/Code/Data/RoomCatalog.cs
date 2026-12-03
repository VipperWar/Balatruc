using System;
using System.Collections.Generic;
using System.Linq;
using Balatruc.Core.Map;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Prefabs que usa MapBuilder para montar un piso. Uno por sector (colegio, mercado...).
    /// Las formas son intercambiables entre tipos: el tipo lo decide el generador y solo cambia el contenido.
    /// Las formas son prefabs con un RoomController (Game); aquí se guardan como GameObject porque Data no ve Game.
    /// </summary>
    [CreateAssetMenu(fileName = "RoomCatalog", menuName = "Balatruc/Mapa/Catálogo de salas")]
    public sealed class RoomCatalog : ScriptableObject
    {
        [Tooltip("Tamaño de una celda del mapa en metros (X = ancho, Y = fondo). Todas las formas deben caber.")]
        [SerializeField] private Vector2 cellSize = new Vector2(20f, 12f);

        [Tooltip("Formas genéricas. Para cada sala se elige al azar (con la semilla) una que tenga las puertas necesarias.")]
        [SerializeField] private List<GameObject> shapes = new List<GameObject>();

        [Tooltip("Opcional: formas exclusivas de un tipo (p. ej., la sala del jefe). Tienen prioridad sobre las genéricas.")]
        [SerializeField] private List<TypedShapes> shapesByType = new List<TypedShapes>();

        [Tooltip("Contenido que se coloca en la sala según su tipo (mesa de duelo, cofre, puesto...).")]
        [SerializeField] private List<TypedContent> contents = new List<TypedContent>();

        [Tooltip("Opcional: contenido de la sala del guardián (subjefe). Si está vacío, el de combate.")]
        [SerializeField] private GameObject guardianContent;

        [Tooltip("Opcional, para pisos hechos a mano (tutorial): forma y contenido fijos por id de sala. Tienen prioridad " +
                 "sobre las formas y contenidos de arriba. Vacío en los catálogos de pisos generados.")]
        [SerializeField] private List<FixedRoom> fixedRooms = new List<FixedRoom>();

        public Vector2 CellSize => cellSize;

        /// <summary>Sala fija con ese id (piso hecho a mano). false si el catálogo no la tiene.</summary>
        public bool TryGetFixed(int roomId, out FixedRoom room)
        {
            foreach (var r in fixedRooms)
            {
                if (r.roomId != roomId || r.shape == null) continue;
                room = r;
                return true;
            }
            room = default;
            return false;
        }
        public IReadOnlyList<GameObject> Shapes => shapes;

        public IEnumerable<GameObject> ExclusiveShapesFor(RoomType type) =>
            shapesByType.Where(s => s.type == type && s.shapes != null).SelectMany(s => s.shapes);

        public GameObject ContentFor(RoomType type) => contents.FirstOrDefault(c => c.type == type).prefab;

        /// <summary>Contenido de una sala concreta: el del guardián si lo es y hay uno; si no, el de su tipo.</summary>
        public GameObject ContentFor(RoomNode node) =>
            node.guardian && guardianContent != null ? guardianContent : ContentFor(node.type);

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetGuardianContent(GameObject prefab) => guardianContent = prefab;

        /// <summary>Lo usan las herramientas de editor para rellenar el catálogo.</summary>
        public void SetUp(Vector2 cell, IEnumerable<GameObject> genericShapes, IEnumerable<TypedContent> typedContents)
        {
            cellSize = cell;
            shapes = genericShapes.ToList();
            contents = typedContents.ToList();
        }

        /// <summary>Lo usan las herramientas de editor para los pisos hechos a mano.</summary>
        public void SetFixedRooms(IEnumerable<FixedRoom> rooms) => fixedRooms = rooms.ToList();

        /// <summary>
        /// Sala de un piso hecho a mano. content va en la sala; transitContent la sustituye en modo pasillos
        /// cuando la sala es de paso (su duelo se juega en el pasillo). Los dos pueden ir vacíos.
        /// </summary>
        [Serializable]
        public struct FixedRoom
        {
            public int roomId;
            public GameObject shape;
            public GameObject content;
            public GameObject transitContent;

            public FixedRoom(int roomId, GameObject shape, GameObject content, GameObject transitContent = null)
            {
                this.roomId = roomId;
                this.shape = shape;
                this.content = content;
                this.transitContent = transitContent;
            }
        }

        [Serializable]
        public struct TypedShapes
        {
            public RoomType type;
            public List<GameObject> shapes;
        }

        [Serializable]
        public struct TypedContent
        {
            public RoomType type;
            public GameObject prefab;

            public TypedContent(RoomType type, GameObject prefab)
            {
                this.type = type;
                this.prefab = prefab;
            }
        }
    }
}
