using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Trigger en un extremo del pasillo: al entrar el jugador, CorridorNavigator lo lleva a la sala de ese lado.
    /// </summary>
    public sealed class CorridorExitTrigger : MonoBehaviour
    {
        [SerializeField] private CorridorEnd end;

        public CorridorEnd End => end;
        public CorridorController Corridor { get; internal set; }
        private Vector3 Outward => end == CorridorEnd.Start ? Vector3.left : Vector3.right;

        private void Start() => TransitionThreshold.CreateStop(GetComponent<BoxCollider>(), Outward);

        private void OnTriggerStay(Collider other)
        {
            if (TransitionThreshold.WantsExit(other, Outward)) OnTriggerEnter(other);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Corridor != null) Corridor.NotifyExit(this, other);
        }

        /// <summary>Lo usan las herramientas de editor al montar un prefab de pasillo.</summary>
        public void SetUp(CorridorEnd corridorEnd) => end = corridorEnd;
    }
}
