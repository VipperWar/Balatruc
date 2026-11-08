using UnityEngine;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Atrezo que flota en el sueño (naipes, garbanzos, nubes): sube y baja y gira despacio.
    /// Solo decorado: no lleva colisión. El desfase sale de la posición, así que no hay azar.
    /// </summary>
    public sealed class DreamFloat : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float amplitude = 0.25f;
        [SerializeField, Min(0f)] private float speed = 0.6f;
        [Tooltip("Giro en grados por segundo alrededor de Y.")]
        [SerializeField] private float spin = 6f;

        private Vector3 origin;
        private float phase;

        private void OnEnable()
        {
            origin = transform.localPosition;
            var p = transform.position;
            phase = (p.x * 0.53f + p.y * 0.29f + p.z * 0.71f) % (Mathf.PI * 2f);
        }

        private void OnDisable() => transform.localPosition = origin;

        private void Update()
        {
            transform.localPosition = origin + Vector3.up * (Mathf.Sin(Time.time * speed + phase) * amplitude);
            if (spin != 0f) transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetUp(float bob, float bobSpeed, float spinSpeed)
        {
            amplitude = bob;
            speed = bobSpeed;
            spin = spinSpeed;
        }
    }
}
