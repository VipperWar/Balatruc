using Balatruc.Core.Map;
using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Paso de una sala a otra: uno de los 4 huecos de puerta de un prefab de sala.
    /// MapBuilder decide su estado (pared, abierta u oculta); al entrar el jugador en el trigger,
    /// RoomNavigator lo lleva a la sala vecina sin pasillos.
    /// </summary>
    public sealed class RoomTransitionTrigger : MonoBehaviour
    {
        [SerializeField] private Direction direction;

        [Tooltip("Marco o señal de la puerta abierta.")]
        [SerializeField] private GameObject openVisual;

        [Tooltip("Pared que tapa el hueco cuando no hay sala en esta dirección.")]
        [SerializeField] private GameObject wallVisual;

        [Tooltip("Opcional: pared falsa para la entrada a la sala secreta. Si está vacío, se usa la pared.")]
        [SerializeField] private GameObject hiddenVisual;

        [Tooltip("Dónde aparece el jugador cuando ENTRA a la sala por esta puerta. Hacia dentro y fuera del trigger.")]
        [SerializeField] private Transform spawnPoint;

        [Tooltip("Collider con Is Trigger que detecta al jugador.")]
        [SerializeField] private Collider trigger;

        public Direction Direction => direction;
        public Transform SpawnPoint => spawnPoint;
        public DoorState State { get; private set; } = DoorState.Wall;
        public RoomController Room { get; internal set; }
        private BoxCollider stop;
        private Vector3 Outward
        {
            get
            {
                var offset = direction.Offset();
                return new Vector3(offset.x, 0f, offset.y);
            }
        }

        public void Configure(DoorState state)
        {
            State = state;
            if (openVisual) openVisual.SetActive(state == DoorState.Open);

            if (hiddenVisual)
            {
                hiddenVisual.SetActive(state == DoorState.Hidden);
                if (wallVisual) wallVisual.SetActive(state == DoorState.Wall);
            }
            else if (wallVisual)
            {
                wallVisual.SetActive(state != DoorState.Open);
            }

            if (trigger) trigger.enabled = state == DoorState.Open;
            if (Application.isPlaying && state == DoorState.Open && !stop)
                stop = TransitionThreshold.CreateStop(trigger as BoxCollider, Outward);
            if (stop) stop.enabled = state == DoorState.Open;
        }

        /// <summary>Descubre la entrada a la sala secreta (cómo se descubre está pendiente de diseño).</summary>
        public void Reveal()
        {
            if (State == DoorState.Hidden) Configure(DoorState.Open);
        }

        /// <summary>Lo usan las herramientas de editor al montar un prefab de sala.</summary>
        public void SetUp(Direction doorDirection, GameObject open, GameObject wall, GameObject hidden, Transform spawn, Collider doorTrigger)
        {
            direction = doorDirection;
            openVisual = open;
            wallVisual = wall;
            hiddenVisual = hidden;
            spawnPoint = spawn;
            trigger = doorTrigger;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (State == DoorState.Open && Room != null) Room.NotifyDoorCrossed(this, other);
        }

        private void OnTriggerStay(Collider other)
        {
            if (TransitionThreshold.WantsExit(other, Outward)) OnTriggerEnter(other);
        }

        private void Reset() => trigger = GetComponent<Collider>();
    }
}
