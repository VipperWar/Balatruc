using Balatruc.Deck;
using UnityEngine;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Nube del sueño: un plano con una textura de nube (Art/Environment/Dream/Textures/Clouds) que en juego mira
    /// siempre a la cámara principal. El material es blanco y lo comparten todas las nubes de la misma textura: el
    /// color de cada una se pone aquí (multiplica la textura; el alfa la hace más transparente).
    /// Para que suba y baje, DreamFloat en el mismo objeto con giro 0.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Renderer))]
    public sealed class DreamCloud : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Color de la nube (multiplica la textura). El alfa la hace más transparente. Admite valores por " +
                 "encima de 1 (Intensity) para aclararla más que la textura.")]
        [SerializeField, ColorUsage(true, true)] private Color tint = Color.white;

        [Tooltip("En juego, girar el plano para que mire siempre a la cámara principal.")]
        [SerializeField] private bool faceCamera = true;

        private Renderer cachedRenderer;
        private MaterialPropertyBlock block;
        private Camera cam;

        /// <summary>Color de la nube. Se puede cambiar en juego.</summary>
        public Color Tint
        {
            get => tint;
            set
            {
                tint = value;
                ApplyTint();
            }
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetUp(Color color, bool billboard = true)
        {
            tint = color;
            faceCamera = billboard;
            ApplyTint();
        }

        private void OnEnable() => ApplyTint();

        private void OnValidate() => ApplyTint();

        private void LateUpdate()
        {
            // Solo en juego: en el editor no se toca la rotación, para no ensuciar la escena ni los prefabs.
            if (!faceCamera || !Application.isPlaying || DeckManagementLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.IsActive) return;
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            // Las cámaras del mapa son ortográficas: basta con copiar su giro para que el plano quede de frente.
            if (cam != null) transform.rotation = cam.transform.rotation;
        }

        private void ApplyTint()
        {
            if (cachedRenderer == null) cachedRenderer = GetComponent<Renderer>();
            if (cachedRenderer == null) return;
            block ??= new MaterialPropertyBlock();
            cachedRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, tint);
            cachedRenderer.SetPropertyBlock(block);
        }
    }
}
