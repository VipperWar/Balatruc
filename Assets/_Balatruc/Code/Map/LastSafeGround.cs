using Balatruc.Deck;
using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Último punto seguro del jugador: dónde estaba la última vez que pisaba suelo firme bajo su centro.
    /// La red contra caídas de RoomNavigator y CorridorNavigator lo usa si está en el jugador; si no, vuelven
    /// al punto de inicio como siempre. Los navegadores lo reinician (Mark) al entrar en cada sala o pasillo.
    /// Pensado para el tutorial, cuyas islas flotan sobre el vacío con paredes invisibles.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class LastSafeGround : MonoBehaviour
    {
        [Tooltip("Cada cuánto se apunta la posición (s).")]
        [SerializeField, Min(0.05f)] private float interval = 0.25f;

        [Tooltip("Distancia del rayo hacia abajo desde la cintura. Solo cuenta si hay suelo justo debajo del centro.")]
        [SerializeField, Min(0.1f)] private float probe = 1.2f;

        [SerializeField] private LayerMask groundMask = ~0;

        private CharacterController controller;
        private Vector3 point;
        private bool hasPoint;
        private float next;

        private void Awake() => controller = GetComponent<CharacterController>();

        private void Update()
        {
            if (DeckManagementLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.IsActive) return;
            if (Time.time < next || controller == null || !controller.enabled || !controller.isGrounded) return;
            next = Time.time + interval;

            var origin = transform.position + Vector3.up * 0.5f;
            if (!Physics.Raycast(origin, Vector3.down, probe, groundMask, QueryTriggerInteraction.Ignore)) return;
            point = transform.position;
            hasPoint = true;
        }

        /// <summary>Punto seguro conocido en el espacio actual. false si no hay ninguno.</summary>
        public bool TryGet(out Vector3 position)
        {
            position = point;
            return hasPoint;
        }

        /// <summary>Empieza de nuevo desde este punto (el de aparición en la sala o el pasillo).</summary>
        public void Mark(Vector3 position)
        {
            point = position;
            hasPoint = true;
            next = Time.time + interval;
        }

        /// <summary>Dónde devolver al jugador si cae: su último punto seguro o, si no tiene, `fallback`.</summary>
        public static Vector3 Resolve(Transform player, Vector3 fallback) =>
            player != null && player.TryGetComponent<LastSafeGround>(out var safe) && safe.TryGet(out var p) ? p : fallback;

        /// <summary>Reinicia el punto seguro del jugador, si lo lleva.</summary>
        public static void MarkOn(Transform player, Vector3 position)
        {
            if (player != null && player.TryGetComponent<LastSafeGround>(out var safe)) safe.Mark(position);
        }
    }
}
