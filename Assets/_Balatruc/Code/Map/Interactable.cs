using UnityEngine;
using UnityEngine.Localization;

namespace Balatruc.Map
{
    /// <summary>
    /// Algo con lo que el jugador interactúa en una sala acercándose y pulsando Interact (E).
    /// Necesita un collider con Is Trigger en el mismo objeto: es el radio de interacción.
    /// MapBuilder rellena Room y Builder al colocar el contenido de la sala.
    /// Base de la salida del piso y, más adelante, de duelo, cofre, tienda y evento.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        [Tooltip("Texto que se muestra al acercarse (sin la tecla). Tabla UI.")]
        [SerializeField] private LocalizedString prompt = new LocalizedString("UI", "interact.default");

        /// <summary>Sala en la que está (null si se colocó a mano fuera del mapa).</summary>
        public RoomController Room { get; internal set; }

        public MapBuilder Builder { get; internal set; }

        /// <summary>Texto localizado del aviso. PlayerInteractor lo resuelve y se actualiza si cambia el idioma.</summary>
        public virtual LocalizedString Prompt => prompt;

        /// <summary>false para ocultarlo sin desactivarlo (p. ej., un cofre ya abierto).</summary>
        public virtual bool CanInteract => true;

        public abstract void Interact(PlayerInteractor player);

        protected virtual void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<PlayerInteractor>();
            if (player != null) player.EnterRange(this);
        }

        protected virtual void OnTriggerExit(Collider other)
        {
            var player = other.GetComponentInParent<PlayerInteractor>();
            if (player != null) player.ExitRange(this);
        }

        protected virtual void Reset()
        {
            if (TryGetComponent<Collider>(out _)) return;
            var area = gameObject.AddComponent<SphereCollider>();
            area.isTrigger = true;
            area.radius = 2.5f;
            area.center = Vector3.up;
        }
    }
}
