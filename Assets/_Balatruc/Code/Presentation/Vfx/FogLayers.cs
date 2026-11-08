using System;
using UnityEngine;

namespace Balatruc.Presentation.Vfx
{
    /// <summary>
    /// Varía la niebla capa a capa sin duplicar materiales. A cada Renderer hijo con el shader SG_Niebla (en orden de
    /// jerarquía) le aplica, con un MaterialPropertyBlock, multiplicadores de velocidad, tamaño del ruido y densidad
    /// sobre los valores de su material. Así varias capas con el mismo material no se mueven a la vez ni repiten dibujo.
    /// Si hay más renderers que capas, los que sobran usan la última capa.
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

        [SerializeField]
        private Layer[] layers =
        {
            new Layer(1f, 1f, 1f),       // abajo: la más densa
            new Layer(-0.6f, 1.7f, 0.8f), // en medio: más fina y en sentido contrario
            new Layer(0.4f, 0.6f, 0.6f),  // arriba: manchas grandes, lenta y suave
        };

        private MaterialPropertyBlock block;

        /// <summary>Sustituye las capas y las aplica (lo usan las herramientas de editor).</summary>
        public void SetUp(Layer[] newLayers)
        {
            layers = newLayers;
            Apply();
        }

        private void OnEnable() => Apply();

        private void OnValidate() => Apply();

        private void OnDisable()
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (r != null) r.SetPropertyBlock(null);
        }

        /// <summary>Aplica las capas a los renderers hijos. También en el menú ⋮ del componente.</summary>
        [ContextMenu("Aplicar capas")]
        public void Apply()
        {
            if (layers == null || layers.Length == 0) return;
            block ??= new MaterialPropertyBlock();

            int index = 0;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var material = r.sharedMaterial;
                if (material == null || !material.HasProperty(SpeedId)) continue;

                var layer = layers[Mathf.Min(index, layers.Length - 1)];
                index++;

                block.Clear();
                block.SetVector(SpeedId, material.GetVector(SpeedId) * layer.speed);
                block.SetFloat(NoiseScaleId, material.GetFloat(NoiseScaleId) * layer.noiseScale);
                block.SetFloat(DensityId, material.GetFloat(DensityId) * layer.density);
                r.SetPropertyBlock(block);
            }
        }
    }
}
