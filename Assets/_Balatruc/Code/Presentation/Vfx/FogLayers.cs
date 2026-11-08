using System;
using System.Collections.Generic;
using Balatruc.Run;
using UnityEngine;

namespace Balatruc.Presentation.Vfx
{
    /// <summary>
    /// Varía la niebla capa a capa sin duplicar materiales. A cada Renderer hijo con el shader SG_Niebla (en orden de
    /// jerarquía) le aplica, con un MaterialPropertyBlock, multiplicadores de velocidad, tamaño del ruido y densidad
    /// sobre los valores de su material. Así varias capas con el mismo material no se mueven a la vez ni repiten dibujo.
    /// Encima, unos ajustes para toda la niebla de este objeto (densidad, velocidad y, si se quiere, otro color).
    /// Si hay más renderers que capas, los que sobran usan la última capa. Su inspector está en FogLayersEditor.
    /// En juego aplica también Opciones: Gráficos > Niebla (apagarla y su densidad, DisplayOptions) y
    /// Accesibilidad > Reducir animaciones (niebla quieta, GameplaySettings.ReduceMotion).
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class FogLayers : MonoBehaviour
    {
        /// <summary>Multiplicadores de una capa sobre los valores del material.</summary>
        [Serializable]
        public struct Layer
        {
            [Tooltip("Multiplica _Speed del material. Negativo invierte la dirección.")]
            public float speed;

            [Tooltip("Multiplica _NoiseScale. Más alto = manchas más pequeñas.")]
            public float noiseScale;

            [Tooltip("Multiplica _Density.")]
            [Range(0f, 2f)] public float density;

            public Layer(float speed, float noiseScale, float density)
            {
                this.speed = speed;
                this.noiseScale = noiseScale;
                this.density = density;
            }
        }

        private static readonly int SpeedId = Shader.PropertyToID("_Speed");
        private static readonly int NoiseScaleId = Shader.PropertyToID("_NoiseScale");
        private static readonly int DensityId = Shader.PropertyToID("_Density");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        /// <summary>Capas por defecto: abajo la más densa, en medio fina y al revés, arriba grande, lenta y suave.</summary>
        public static Layer[] DefaultLayers => new[]
        {
            new Layer(1f, 1f, 1f),
            new Layer(-0.6f, 1.7f, 0.8f),
            new Layer(0.4f, 0.6f, 0.6f),
        };

        [Tooltip("Multiplica la densidad de todas las capas de este objeto.")]
        [SerializeField, Range(0f, 3f)] private float density = 1f;

        [Tooltip("Multiplica la velocidad de todas las capas de este objeto (0 = quieta).")]
        [SerializeField, Range(0f, 3f)] private float speed = 1f;

        [Tooltip("Usar otro color en vez del del material, solo en este objeto.")]
        [SerializeField] private bool overrideColor;

        [SerializeField] private Color color = new Color32(0xCF, 0xB7, 0xDB, 0xFF); // lavanda del sueño

        [SerializeField] private Layer[] layers = DefaultLayers;

        private MaterialPropertyBlock block;

        /// <summary>Sustituye las capas y las aplica (lo usan las herramientas de editor).</summary>
        public void SetUp(Layer[] newLayers)
        {
            layers = newLayers;
            Apply();
        }

        /// <summary>Vuelve a los valores por defecto (también desde el menú ⋮ > Reset del componente).</summary>
        public void ResetDefaults()
        {
            density = 1f;
            speed = 1f;
            overrideColor = false;
            color = new Color32(0xCF, 0xB7, 0xDB, 0xFF);
            layers = DefaultLayers;
            Apply();
        }

        private void Reset() => ResetDefaults();

        private void OnEnable()
        {
            if (Application.isPlaying)
            {
                DisplayOptions.Changed += Apply;
                GameplaySettings.Changed += Apply;
            }
            Apply();
        }

        private void OnValidate() => Apply();

        private void OnDisable()
        {
            DisplayOptions.Changed -= Apply;
            GameplaySettings.Changed -= Apply;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                r.SetPropertyBlock(null);
                r.forceRenderingOff = false;
            }
        }

        /// <summary>Renderers hijos con el shader de niebla, en orden de jerarquía: una capa por renderer.</summary>
        public List<Renderer> FogRenderers()
        {
            var result = new List<Renderer>();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (IsFog(r)) result.Add(r);
            return result;
        }

        /// <summary>El renderer usa un material de SG_Niebla (tiene _Speed, _NoiseScale y _Density).</summary>
        public static bool IsFog(Renderer r)
        {
            var m = r != null ? r.sharedMaterial : null;
            return m != null && m.HasProperty(SpeedId) && m.HasProperty(NoiseScaleId) && m.HasProperty(DensityId);
        }

        /// <summary>
        /// Aplica las capas a los renderers hijos. Hay que llamarlo si se cambia el material (lo hace el inspector),
        /// porque los valores de cada capa se calculan a partir de él. También en el menú ⋮ del componente.
        /// </summary>
        [ContextMenu("Aplicar capas")]
        public void Apply()
        {
            if (this == null || layers == null || layers.Length == 0) return;
            block ??= new MaterialPropertyBlock();

            // Opciones del jugador, solo en juego: en el editor se ve la niebla tal cual se ajusta.
            bool playing = Application.isPlaying;
            bool visible = !playing || DisplayOptions.FogEnabled;
            float densityOption = playing ? DisplayOptions.FogDensity : 1f;
            float speedOption = playing && GameplaySettings.ReduceMotion ? 0f : 1f;

            var renderers = FogRenderers();
            for (int i = 0; i < renderers.Count; i++)
            {
                var r = renderers[i];
                var material = r.sharedMaterial;
                var layer = layers[Mathf.Min(i, layers.Length - 1)];

                block.Clear();
                r.forceRenderingOff = !visible;
                block.SetVector(SpeedId, material.GetVector(SpeedId) * (layer.speed * speed * speedOption));
                block.SetFloat(NoiseScaleId, material.GetFloat(NoiseScaleId) * layer.noiseScale);
                block.SetFloat(DensityId, material.GetFloat(DensityId) * layer.density * density * densityOption);
                if (overrideColor) block.SetColor(ColorId, color);
                r.SetPropertyBlock(block);
            }
        }
    }
}
