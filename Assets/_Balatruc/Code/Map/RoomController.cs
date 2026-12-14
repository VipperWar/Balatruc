using System;
using System.Collections.Generic;
using Balatruc.Core.Map;
using UnityEngine;
using UnityEngine.Rendering;

namespace Balatruc.Map
{
    // El entorno de la forma es independiente del encuentro (RoomType) y de la semilla.
    public enum SignDestination { Unknown = 0, Classroom = 1, Playground = 2, Library = 3 }

    /// <summary>
    /// Comportamiento de una sala en escena: raíz del prefab de una FORMA de sala (decorado, colisiones y puertas).
    /// El contenido (mesa de duelo, cofre, tienda...) lo coloca MapBuilder aparte según el tipo.
    ///
    /// Convenciones del prefab:
    ///   · Pivote en el centro del suelo de la celda; todo cabe en RoomCatalog.CellSize.
    ///   · Mirando hacia +Z: North = pared del fondo, South = borde frontal (hacia la cámara).
    ///   · La pared South (la de la cámara) la oculta RoomCamera: se detecta sola o se asigna en Camera Side Renderers.
    ///   · Un hijo RoomTransitionTrigger por cada dirección que admita esta forma.
    /// </summary>
    public sealed class RoomController : MonoBehaviour
    {
        [Tooltip("Entorno indicado por las flechas de los pasillos conectados a esta sala.")]
        [SerializeField] private SignDestination signDestination;
        public SignDestination Destination => signDestination;

        [Tooltip("Placa opcional de esta sala para las puertas del pasillo. Dejar vacía si no tiene identificación propia.")]
        [SerializeField] private GameObject corridorPlate;
        public GameObject CorridorPlate => corridorPlate;
        public int ClassroomNumber { get; internal set; }

        [Tooltip("Se rellena solo con los RoomTransitionTrigger hijos.")]
        [SerializeField] private RoomTransitionTrigger[] doors = Array.Empty<RoomTransitionTrigger>();

        [Tooltip("Donde se instancia el contenido. Si está vacío, el pivote.")]
        [SerializeField] private Transform contentAnchor;

        [Tooltip("Punto al que mira la cámara. Si está vacío, el pivote.")]
        [SerializeField] private Transform cameraFocus;

        [Tooltip("Dónde aparece el jugador si entra sin cruzar una puerta (inicio o continuar). Si está vacío, el pivote.")]
        [SerializeField] private Transform startPoint;

        [Tooltip("Piezas del lado de la cámara (pared South) que RoomCamera oculta. Si está vacío, se detectan solas.")]
        [SerializeField] private Renderer[] cameraSideRenderers = Array.Empty<Renderer>();

        [Tooltip("Suelo cuyos límites usa la cámara para seguir al jugador en esta sala.")]
        [SerializeField] private Collider cameraFloor;

        public Collider CameraFloor => cameraFloor;

        [Tooltip("Altura del muro norte en metros para el seguimiento en perspectiva. Cero usa la cámara habitual.")]
        [SerializeField, Min(0f)] private float perspectiveWallHeight;
        public float PerspectiveWallHeight => perspectiveWallHeight;

        /// <summary>Profundidad (m) desde el borde South en la que una pieza cuenta como pared del lado de la cámara.</summary>
        private const float CameraSideDepth = 1f;
        /// <summary>Altura mínima (m) para considerarla pared y no una marca en el suelo.</summary>
        private const float CameraSideMinHeight = 0.3f;

        /// <summary>Datos de la sala en el mapa (tipo, visitada, resuelta...).</summary>
        public RoomNode Node { get; private set; }

        /// <summary>Contenido instanciado, o null si el tipo no tiene.</summary>
        public GameObject Content { get; internal set; }

        public Transform ContentAnchor => contentAnchor ? contentAnchor : transform;
        public Transform CameraFocus => cameraFocus ? cameraFocus : transform;
        public Transform StartPoint => startPoint ? startPoint : transform;

        internal event Action<RoomController, RoomTransitionTrigger, Collider> DoorCrossed;

        public RoomTransitionTrigger Door(Direction direction)
        {
            foreach (var door in doors)
                if (door != null && door.Direction == direction) return door;
            return null;
        }

        /// <summary>¿Tiene esta forma un hueco de puerta en todas las direcciones pedidas?</summary>
        public bool Supports(IEnumerable<Direction> required)
        {
            foreach (var direction in required)
                if (Door(direction) == null) return false;
            return true;
        }

        internal void Bind(RoomNode node)
        {
            Node = node;
            foreach (var door in doors)
                if (door != null) door.Room = this;
            if (cameraSideRenderers == null || cameraSideRenderers.Length == 0) DetectCameraSideRenderers();
        }

        /// <summary>
        /// Muestra u oculta la pared del lado de la cámara. Oculta = invisible pero sigue proyectando sombra
        /// y su collider sigue funcionando (el jugador no puede salir por ahí).
        /// </summary>
        public void SetCameraSideVisible(bool visible)
        {
            var mode = visible ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
            foreach (var r in cameraSideRenderers)
                if (r != null) r.shadowCastingMode = mode;
        }

        /// <summary>
        /// Busca las piezas pegadas al borde South (las que taparían la sala desde la cámara).
        /// Usa la malla, no Renderer.bounds, para incluir también piezas desactivadas (p. ej. el tapón de una puerta).
        /// </summary>
        [ContextMenu("Detectar pared del lado de la cámara")]
        public void DetectCameraSideRenderers()
        {
            var candidates = new List<(Renderer renderer, Bounds bounds)>();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (TryLocalBounds(r, out var b)) candidates.Add((r, b));
            if (candidates.Count == 0) { cameraSideRenderers = Array.Empty<Renderer>(); return; }

            float southEdge = float.MaxValue;
            foreach (var c in candidates) southEdge = Mathf.Min(southEdge, c.bounds.min.z);

            var result = new List<Renderer>();
            foreach (var c in candidates)
                if (c.bounds.center.z <= southEdge + CameraSideDepth && c.bounds.size.y >= CameraSideMinHeight)
                    result.Add(c.renderer);
            cameraSideRenderers = result.ToArray();
        }

        // Caja de la pieza en el espacio local de la sala.
        private bool TryLocalBounds(Renderer r, out Bounds bounds)
        {
            bounds = default;
            var filter = r.GetComponent<MeshFilter>();
            Bounds meshBounds;
            Transform space;
            if (filter != null && filter.sharedMesh != null) { meshBounds = filter.sharedMesh.bounds; space = r.transform; }
            else if (r.enabled && r.gameObject.activeInHierarchy) { meshBounds = r.bounds; space = null; }
            else return false;

            bool first = true;
            for (int i = 0; i < 8; i++)
            {
                var corner = meshBounds.center + Vector3.Scale(meshBounds.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var world = space != null ? space.TransformPoint(corner) : corner;
                var local = transform.InverseTransformPoint(world);
                if (first) { bounds = new Bounds(local, Vector3.zero); first = false; }
                else bounds.Encapsulate(local);
            }
            return true;
        }

        internal void NotifyDoorCrossed(RoomTransitionTrigger door, Collider other) => DoorCrossed?.Invoke(this, door, other);

        /// <summary>Lo usan las herramientas de editor al montar un prefab de sala.</summary>
        public void SetUp(Transform content, Transform focus, Transform start)
        {
            contentAnchor = content;
            cameraFocus = focus;
            startPoint = start;
            CollectDoors();
            DetectCameraSideRenderers();
        }

        [ContextMenu("Recoger puertas")]
        public void CollectDoors() => doors = GetComponentsInChildren<RoomTransitionTrigger>(true);

        private void OnValidate() => CollectDoors();
    }
}
