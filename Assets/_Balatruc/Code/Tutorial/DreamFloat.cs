using Balatruc.Deck;
using UnityEngine;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Atrezo que flota en el sueño (naipes, garbanzos, nubes): sube y baja, gira despacio y, si se pide, deriva en X.
    /// Solo decorado: no lleva colisión. El desfase sale de la posición, así que no hay azar.
    /// </summary>
    public sealed class DreamFloat : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float amplitude = 0.25f;
        [SerializeField, Min(0f)] private float speed = 0.6f;
        [Tooltip("Giro en grados por segundo alrededor de Y.")]
        [SerializeField] private float spin = 6f;
        [Tooltip("Deriva en X local, en m/s (0 = sin deriva).")]
        [SerializeField] private float drift;
        [Tooltip("Con deriva: ancho (m) del tramo, centrado en el padre, por el que da la vuelta (0 = sigue sin parar).")]
        [SerializeField, Min(0f)] private float wrapWidth;

        private Vector3 origin;
        private float phase;
        private float elapsed;

        private void OnEnable()
        {
            origin = transform.localPosition;
            var p = transform.position;
            phase = (p.x * 0.53f + p.y * 0.29f + p.z * 0.71f) % (Mathf.PI * 2f);
            elapsed = 0f;
        }

        private void OnDisable() => transform.localPosition = origin;

        private void Update()
        {
            if (DeckManagementLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.IsActive) return;

            elapsed += Time.deltaTime;
            if (drift != 0f)
            {
                origin.x += drift * Time.deltaTime;
                if (wrapWidth > 0f)
                {
                    float half = wrapWidth * 0.5f;
                    if (origin.x > half) origin.x -= wrapWidth;
                    else if (origin.x < -half) origin.x += wrapWidth;
                }
            }
            transform.localPosition = origin + Vector3.up * (Mathf.Sin(elapsed * speed + phase) * amplitude);
            if (spin != 0f) transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetUp(float bob, float bobSpeed, float spinSpeed)
        {
            amplitude = bob;
            speed = bobSpeed;
            spin = spinSpeed;
        }

        /// <summary>Deriva horizontal (m/s) que da la vuelta en un tramo de <paramref name="wrap"/> metros centrado en el padre.</summary>
        public void SetDrift(float speed, float wrap)
        {
            drift = speed;
            wrapWidth = wrap;
        }
    }
}
