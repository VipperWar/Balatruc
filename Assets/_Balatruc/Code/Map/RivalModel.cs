using Balatruc.Core.Common;
using Balatruc.Core.Map;
using Balatruc.Data;
using Balatruc.Run;
using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>
    /// Pone el modelo de un rival del catálogo de personajes (RivalCatalog) donde antes había un cubo de color.
    /// El personaje depende de la semilla de la run, el piso y el duelo: al volver o recargar, es el mismo.
    /// Se gira hacia el jugador cuando está cerca; si no, mira hacia la cámara. Solo es visual.
    /// </summary>
    public sealed class RivalModel : MonoBehaviour
    {
        [SerializeField] private RivalCatalog catalog;
        [SerializeField] private RivalRole role = RivalRole.Normal;

        [Tooltip("Opcional: id de un personaje concreto del catálogo. Vacío = el que toque por la semilla.")]
        [SerializeField] private string fixedId = "";

        [Tooltip("Distancia (m) a la que se gira hacia el jugador.")]
        [Min(0f)] [SerializeField] private float lookDistance = 7f;

        private const float TurnSpeed = 6f;
        private static readonly Quaternion TowardsCamera = Quaternion.Euler(0f, 180f, 0f);

        private Transform model;
        private Transform player;

        // En Start, no en Awake: MapBuilder asigna el nodo del pasillo o de la sala justo después de crear el contenido.
        private void Start()
        {
            var entry = catalog != null ? catalog.Find(fixedId) ?? Pick() : null;
            if (entry == null)
            {
                Debug.LogWarning($"[RivalModel] No hay ningún personaje para {role} en el catálogo.", this);
                return;
            }

            model = Instantiate(entry.prefab, transform, false).transform;
            model.name = entry.prefab.name;
            model.rotation = TowardsCamera;

            // Que varios rivales no respiren a la vez.
            foreach (var animator in model.GetComponentsInChildren<Animator>())
                if (animator.runtimeAnimatorController != null) animator.Play(0, 0, Random.value);

            var interactor = FindFirstObjectByType<PlayerInteractor>();
            if (interactor != null) player = interactor.transform;
        }

        private void Update()
        {
            if (model == null) return;
            var target = TowardsCamera;
            if (player != null)
            {
                var direction = player.position - model.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.01f && direction.sqrMagnitude < lookDistance * lookDistance)
                    target = Quaternion.LookRotation(direction);
            }
            model.rotation = Quaternion.Slerp(model.rotation, target, 1f - Mathf.Exp(-TurnSpeed * Time.deltaTime));
        }

        private RivalCatalog.Entry Pick()
        {
            var state = RunManager.Instance != null ? RunManager.Instance.State : null;
            int seed = state != null ? SeededRng.Derive(state.seed, state.floorIndex, (int)role) : 0;
            return catalog.Pick(role, seed, DuelIndex(state));
        }

        /// <summary>Qué número de duelo es en el piso, para no repetir personaje en duelos seguidos.</summary>
        private int DuelIndex(RunState state)
        {
            var corridor = GetComponentInParent<CorridorController>(true);
            if (corridor != null && corridor.Node != null)
            {
                int index = 0;
                if (state != null && state.currentCorridors != null)
                    foreach (var node in state.currentCorridors)
                        if (node.encounter == CorridorEncounter.Combat && node.guardian == corridor.Node.guardian && node.id < corridor.Node.id)
                            index++;
                return index;
            }

            var room = GetComponentInParent<RoomController>(true);
            return room != null && room.Node != null ? room.Node.id : 0;
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetUp(RivalCatalog rivals, RivalRole rivalRole, string rivalId = "")
        {
            catalog = rivals;
            role = rivalRole;
            fixedId = rivalId ?? "";
        }
    }
}
