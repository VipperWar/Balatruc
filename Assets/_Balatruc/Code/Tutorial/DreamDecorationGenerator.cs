using System;
using System.Collections.Generic;
using Balatruc.Core.Common;
using UnityEngine;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Decora las zonas de una isla al construir la sala. Cada objeto reserva espacio
    /// para su malla y su movimiento. Las cartas comparten una categoría en el sorteo.
    /// </summary>
    public sealed class DreamDecorationGenerator : MonoBehaviour
    {
        [Tooltip("Un prefab por categoría: cofre, cuenco, pedestal, mesa y lámpara.")]
        [SerializeField] private GameObject[] props = Array.Empty<GameObject>();

        [Tooltip("Variantes que pueden salir cuando el sorteo elige la categoría carta.")]
        [SerializeField] private GameObject[] cards = Array.Empty<GameObject>();

        [Tooltip("Separación mínima entre los volúmenes de dos objetos.")]
        [SerializeField, Min(0f)] private float clearance = 0.4f;

        [Tooltip("Probabilidad de que una carta decorativa gire despacio.")]
        [SerializeField, Range(0f, 1f)] private float cardSpinChance = 0.35f;

        [Tooltip("Los objetos proyectan sombra. En los pasillos flotan en el vacío y su sombra no cae sobre nada: " +
                 "apagarla ahorra que cada objeto se dibuje otra vez en el mapa de sombras.")]
        [SerializeField] private bool castShadows = true;

        private const int AttemptsPerObject = 24;

        /// <summary>Las cartas decorativas (también las usa DreamFlyingCards).</summary>
        public IReadOnlyList<GameObject> Cards => cards;

        /// <summary>
        /// Genera una composición reproducible por sala y conserva las instancias al regresar.
        /// Las zonas desactivadas permiten probar cada lado por separado.
        /// </summary>
        public void Generate(int visualSeed, int roomId)
        {
            if (props.Length == 0 || cards.Length == 0 ||
                Array.Exists(props, item => item == null) ||
                Array.Exists(cards, item => item == null))
            {
                Debug.LogWarning("Revisa los prefabs de Props y Cards en la decoración.", this);
                return;
            }

            var occupied = new List<Bounds>();
            var zones = GetComponentsInChildren<DreamDecorationZone>(true);

            for (int i = 0; i < zones.Length; i++)
            {
                var zone = zones[i];
                if (!zone.isActiveAndEnabled) continue;

                var rng = new SeededRng(SeededRng.Derive(visualSeed, 4, roomId, i));
                for (int slot = 0; slot < zone.ObjectCount; slot++)
                    PlaceObject(zone, rng, occupied);
            }
        }

        /// <summary>
        /// Elige una categoría, prepara su movimiento y busca una posición donde quepa.
        /// Si la zona está llena, deja libre ese hueco.
        /// </summary>
        private void PlaceObject(DreamDecorationZone zone, SeededRng rng, List<Bounds> occupied)
        {
            int category = rng.Next(props.Length + 1);
            bool isCard = category == props.Length;
            var prefab = isCard ? rng.Pick(cards) : props[category];
            var item = Instantiate(prefab, zone.transform, false);

            float yaw = Range(rng, 0f, 360f);
            float tilt = isCard ? Range(rng, 35f, 70f) : Range(rng, -10f, 10f);
            item.transform.localRotation = Quaternion.Euler(tilt, yaw, 0f);

            float amplitude = Range(rng, 0.06f, 0.16f);
            float speed = Range(rng, 0.45f, 0.95f);
            float spin = 0f;
            if (isCard && rng.Chance(cardSpinChance))
                spin = Range(rng, 3f, 9f) * (rng.Chance(0.5) ? 1f : -1f);

            var renderers = item.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                Destroy(item);
                return;
            }

            if (!castShadows)
                foreach (var r in renderers) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Medimos una sola vez. Cada intento posterior solo desplaza esta caja.
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            Vector3 offset = bounds.center - item.transform.position;
            if (spin != 0f)
            {
                // Durante un giro, incluso una esquina alejada del pivote necesita sitio.
                float x = Mathf.Abs(offset.x) + bounds.extents.x;
                float z = Mathf.Abs(offset.z) + bounds.extents.z;
                float radius = Mathf.Sqrt(x * x + z * z);
                bounds.extents = new Vector3(radius, bounds.extents.y, radius);
                offset = new Vector3(0f, offset.y, 0f);
            }

            bounds.Expand(new Vector3(0f, 2f * amplitude, 0f));

            // Las zonas del prototipo están alineadas con los ejes y tienen escala (1, 1, 1).
            Bounds area = zone.LocalBounds;
            Vector3 roomToPlace = area.extents - bounds.extents;
            if (roomToPlace.x >= 0f && roomToPlace.y >= 0f && roomToPlace.z >= 0f)
            {
                Vector3 center = zone.transform.TransformPoint(area.center);
                for (int attempt = 0; attempt < AttemptsPerObject; attempt++)
                {
                    bounds.center = center + new Vector3(
                        Range(rng, -roomToPlace.x, roomToPlace.x),
                        Range(rng, -roomToPlace.y, roomToPlace.y),
                        Range(rng, -roomToPlace.z, roomToPlace.z));

                    if (occupied.Exists(other => other.Intersects(bounds))) continue;

                    item.transform.position = bounds.center - offset;
                    bounds.Expand(2f * clearance);
                    occupied.Add(bounds);

                    // Añadirlo después de colocar el objeto fija bien el origen de la flotación.
                    item.AddComponent<DreamFloat>().SetUp(amplitude, speed, spin);
                    return;
                }
            }

            item.SetActive(false);
            Destroy(item);
        }

        private static float Range(SeededRng rng, float min, float max) =>
            Mathf.Lerp(min, max, (float)rng.NextDouble());
    }
}