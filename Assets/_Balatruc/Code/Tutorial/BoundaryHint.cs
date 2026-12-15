using Balatruc.Deck;
using Balatruc.Map;
using UnityEngine;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Aviso de borde para las paredes invisibles del sueño: velos lavanda que solo aparecen cuando el jugador
    /// se acerca. El límite se entiende sin muros ni iconos (Design System §7: el límite debe ser legible).
    /// El collider que frena es aparte (un bloque sin malla); esto solo se ve.
    /// </summary>
    public sealed class BoundaryHint : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Velos del borde (material transparente).")]
        [SerializeField] private Renderer[] veils = System.Array.Empty<Renderer>();

        [Tooltip("Color del velo con la opacidad máxima (pegado al borde). Lavanda del sueño.")]
        [SerializeField] private Color color = new Color(0.81f, 0.72f, 0.86f, 0.55f);

        [Tooltip("Desde qué distancia (m) empieza a verse.")]
        [SerializeField, Min(0.1f)] private float showDistance = 3f;

        private MaterialPropertyBlock block;
        private Transform player;

        private void OnEnable()
        {
            block ??= new MaterialPropertyBlock();
            if (player == null)
            {
                var interactor = FindFirstObjectByType<PlayerInteractor>();
                if (interactor != null) player = interactor.transform;
            }
            Update();
        }

        private void Update()
        {
            if (DeckManagementLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.IsActive) return;
            foreach (var veil in veils)
            {
                if (veil == null) continue;
                float alpha = 0f;
                if (player != null)
                {
                    var bounds = veil.bounds;
                    float distance = Vector3.Distance(bounds.ClosestPoint(player.position), player.position);
                    alpha = color.a * (1f - Mathf.Clamp01(distance / showDistance));
                }
                var c = color;
                c.a = alpha;
                veil.GetPropertyBlock(block);
                block.SetColor(BaseColorId, c);
                veil.SetPropertyBlock(block);
                veil.enabled = alpha > 0.005f; // invisible del todo cuando el jugador está lejos
            }
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetUp(Renderer[] veilRenderers, Color veilColor, float distance)
        {
            veils = veilRenderers;
            color = veilColor;
            showDistance = distance;
        }
    }
}
