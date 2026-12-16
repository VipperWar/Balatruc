using System;
using Balatruc.Core.Map;
using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Raíz del prefab de un pasillo (modo salas y pasillos): suelo estrecho, paredes, capas de fondo y dos salidas.
    ///
    /// Convenciones del prefab:
    ///   · Pivote en el centro del suelo. El pasillo va a lo largo de X: Start a la izquierda (−X), End a la derecha (+X).
    ///   · Ancho en Z de unas 5 unidades; la pared del fondo (+Z) se ve, la del frente (−Z) solo choca.
    ///   · Un CorridorExitTrigger en cada extremo y un punto de aparición junto a cada uno, hacia dentro.
    ///   · Las capas de fondo llevan ParallaxLayer.
    /// El duelo (si lo hay) lo coloca MapBuilder en EncounterAnchor.
    /// </summary>
    public sealed class CorridorController : MonoBehaviour
    {
        [Tooltip("Largo del pasillo en X (metros). La cámara no sale de él.")]
        [SerializeField, Min(4f)] private float length = 24f;

        [SerializeField] private Transform startSpawn;
        [SerializeField] private Transform endSpawn;

        [Tooltip("Dónde se coloca el duelo. Si está vacío, el pivote.")]
        [SerializeField] private Transform encounterAnchor;

        [Tooltip("Altura y fondo a los que mira la cámara (la X la marca el jugador). Si está vacío, el pivote.")]
        [SerializeField] private Transform cameraFocus;

        [Header("Encuadre (pasillos cerrados)")]
        [Tooltip("Activado: la cámara no enseña nada por encima del techo ni por debajo del suelo, sea cual sea la " +
                 "proporción de la pantalla. Desactivado (pasillos abiertos, con cielo o nubes): sin límite.")]
        [SerializeField] private bool limitView;

        [Tooltip("Altura del suelo respecto al pivote.")]
        [SerializeField] private float viewFloor;

        [Tooltip("Altura del techo respecto al pivote.")]
        [SerializeField] private float viewCeiling = 3f;

        [Tooltip("Z del borde del suelo y del techo más cercano a la cámara, respecto al pivote.")]
        [SerializeField] private float viewFront = -2.5f;

        [Tooltip("Se rellena solo con los CorridorExitTrigger hijos.")]
        [SerializeField] private CorridorExitTrigger[] exits = Array.Empty<CorridorExitTrigger>();

        public CorridorNode Node { get; private set; }
        public GameObject Content { get; internal set; }

        /// <summary>Sala desde la que ha entrado el jugador (la fija CorridorNavigator antes de activar el pasillo). -1 = ninguna.</summary>
        public int EnteredFromRoomId { get; internal set; } = -1;

        /// <summary>true si el jugador ha entrado por Start y avanza hacia +X.</summary>
        public bool EnteredFromStart => Node != null && EnteredFromRoomId >= 0 && EndFor(EnteredFromRoomId) == CorridorEnd.Start;

        /// <summary>
        /// Pasillo hacia el oeste: se monta al revés (toId a la izquierda) para que en pantalla coincida con el mapa.
        /// Este/norte/sur: fromId a la izquierda.
        /// </summary>
        public bool Flipped => Node != null && Node.direction == Direction.West;

        /// <summary>Sala a la que da un extremo.</summary>
        public int RoomAt(CorridorEnd end) => (end == CorridorEnd.Start) != Flipped ? Node.fromId : Node.toId;

        /// <summary>Extremo que da a una sala (Start si no es ninguna de las dos).</summary>
        public CorridorEnd EndFor(int roomId) => RoomAt(CorridorEnd.End) == roomId ? CorridorEnd.End : CorridorEnd.Start;

        /// <summary>
        /// Para ChibiController.LockToLine: en un pasillo norte/sur, el signo con el que W (arriba en el mapa)
        /// avanza en X. 0 en los pasillos este/oeste, donde A/D ya coinciden con el mapa (y W/S no hacen nada).
        /// </summary>
        public int VerticalKeysAlongX
        {
            get
            {
                if (Node == null) return 0;
                // Ir hacia el norte es ir hacia +X si la sala del norte está a la derecha (End).
                switch (Node.direction)
                {
                    case Direction.North: return RoomAt(CorridorEnd.End) == Node.toId ? 1 : -1;
                    case Direction.South: return RoomAt(CorridorEnd.End) == Node.toId ? -1 : 1;
                    default: return 0;
                }
            }
        }

        public float Length => length;
        public float MinX => transform.position.x - length * 0.5f;
        public float MaxX => transform.position.x + length * 0.5f;

        public Transform EncounterAnchor => encounterAnchor ? encounterAnchor : transform;
        public Transform CameraFocus => cameraFocus ? cameraFocus : transform;

        /// <summary>
        /// Hueco por el que se ve un pasillo cerrado, en el mundo: alturas del suelo y del techo y Z de su borde
        /// delantero. False si el pasillo es abierto y la cámara no tiene límite.
        /// </summary>
        public bool TryGetViewOpening(out float floorY, out float ceilingY, out float frontZ)
        {
            var origin = transform.position;
            floorY = origin.y + viewFloor;
            ceilingY = origin.y + viewCeiling;
            frontZ = origin.z + viewFront;
            return limitView && viewCeiling > viewFloor;
        }

        public Transform SpawnAt(CorridorEnd end)
        {
            var spawn = end == CorridorEnd.Start ? startSpawn : endSpawn;
            return spawn ? spawn : transform;
        }

        internal event Action<CorridorController, CorridorEnd, Collider> ExitReached;

        internal void Bind(CorridorNode node)
        {
            Node = node;
            if (exits == null || exits.Length == 0) exits = GetComponentsInChildren<CorridorExitTrigger>(true);
            foreach (var exit in exits)
                if (exit != null) exit.Corridor = this;
        }

        internal void NotifyExit(CorridorExitTrigger exit, Collider other) => ExitReached?.Invoke(this, exit.End, other);

        /// <summary>Lo usan las herramientas de editor al montar un prefab de pasillo.</summary>
        public void SetUp(float corridorLength, Transform start, Transform end, Transform encounter, Transform focus)
        {
            length = corridorLength;
            startSpawn = start;
            endSpawn = end;
            encounterAnchor = encounter;
            cameraFocus = focus;
            exits = GetComponentsInChildren<CorridorExitTrigger>(true);
        }

        private void Reset() => exits = GetComponentsInChildren<CorridorExitTrigger>(true);

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(transform.position + Vector3.up, new Vector3(length, 2f, 5f));
            if (!TryGetViewOpening(out float floorY, out float ceilingY, out float frontZ)) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(new Vector3(transform.position.x, (floorY + ceilingY) * 0.5f, frontZ),
                                new Vector3(length, ceilingY - floorY, 0f));
        }
    }
}
