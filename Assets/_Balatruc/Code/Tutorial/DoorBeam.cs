using Balatruc.Deck;
using UnityEngine;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Haz de luz de una puerta del sueño: un velo blanco tenue solo en la parte de abajo del marco
    /// (la textura ya trae el degradado: opaco abajo, transparente arriba). Late despacio para que se vea vivo.
    /// Va en el «openVisual» del RoomTransitionTrigger o en la salida de un pasillo: si la puerta se cierra,
    /// se apaga con él. Es puramente visual: no cambia el estado de la puerta.
    /// </summary>
    public sealed class DoorBeam : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Planos del haz (material transparente con degradado vertical).")]
        [SerializeField] private Renderer[] beams = System.Array.Empty<Renderer>();

        [Tooltip("Color y opacidad base del haz. Blanco tenue.")]
        [SerializeField] private Color color = new Color(1f, 1f, 1f, 0.35f);

        [Tooltip("Cuánto late la opacidad (0 = fija).")]
        [SerializeField, Range(0f, 1f)] private float pulse = 0.25f;

        [SerializeField, Min(0f)] private float speed = 1.2f;

        private MaterialPropertyBlock block;
        private float phase;
        private float elapsed;

        private void OnEnable()
        {
            block ??= new MaterialPropertyBlock();
            // Desfase por posición: las puertas no laten a la vez (sin azar, siempre igual).
            var p = transform.position;
            phase = (p.x * 0.37f + p.z * 0.61f) % (Mathf.PI * 2f);
            elapsed = 0f;
            Apply(1f);
        }

        private void Update()
        {
            if (DeckManagementLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.IsActive) return;
            elapsed += Time.deltaTime;
            Apply(1f + Mathf.Sin(elapsed * speed + phase) * pulse);
        }

        private void Apply(float factor)
        {
            var c = color;
            c.a = Mathf.Clamp01(color.a * factor);
            foreach (var beam in beams)
            {
                if (beam == null) continue;
                beam.GetPropertyBlock(block);
                block.SetColor(BaseColorId, c);
                beam.SetPropertyBlock(block);
            }
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetUp(Renderer[] beamRenderers, Color beamColor)
        {
            beams = beamRenderers;
            color = beamColor;
        }
    }
}
