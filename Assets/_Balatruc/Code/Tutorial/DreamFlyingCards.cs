using System.Collections.Generic;
using Balatruc.Deck;
using Balatruc.Map;
using Balatruc.Run;
using UnityEngine;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// De vez en cuando una carta cruza volando por delante de la cámara del pasillo, girando, por la franja de arriba o
    /// la de abajo de la pantalla: nunca tapa el puente ni la pantalla entera. Se mueve en el espacio de la cámara, así
    /// que cruza igual aunque el jugador ande. Las cartas salen de las del DreamDecorationGenerator del pasillo si no se
    /// ponen aquí. Solo en juego, con la cámara de pasillo en perspectiva y sin «Reducir movimiento».
    /// Va en la raíz del pasillo: al desactivarse el pasillo, la carta que vuela desaparece.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public sealed class DreamFlyingCards : MonoBehaviour
    {
        [Tooltip("Cartas que pueden cruzar. Vacío = las de la decoración del pasillo.")]
        [SerializeField] private GameObject[] cards = System.Array.Empty<GameObject>();

        [Tooltip("Segundos entre dos cartas (mínimo y máximo). La primera sale a mitad de ese tiempo.")]
        [SerializeField] private Vector2 interval = new Vector2(15f, 30f);

        [Tooltip("Segundos que tarda en cruzar la pantalla (mínimo y máximo).")]
        [SerializeField] private Vector2 duration = new Vector2(1.2f, 2.2f);

        [Tooltip("Distancia a la cámara, en metros (mínimo y máximo).")]
        [SerializeField] private Vector2 distance = new Vector2(4f, 6f);

        [Tooltip("Alto de la carta en pantalla (fracción del alto de la pantalla).")]
        [SerializeField] private Vector2 screenHeight = new Vector2(0.2f, 0.26f);

        [Tooltip("Franjas por las que cruza (altura del centro de la carta: 0 = abajo, 1 = arriba). El puente queda " +
                 "entre las dos.")]
        [SerializeField] private Vector2 bottomBand = new Vector2(0.04f, 0.1f);
        [SerializeField] private Vector2 topBand = new Vector2(0.8f, 0.92f);

        [Tooltip("Vueltas por segundo alrededor de su eje largo (mínimo y máximo).")]
        [SerializeField] private Vector2 spin = new Vector2(0.4f, 1.1f);

        private float timer = -1f;
        private Transform card;
        private float elapsed, length, depth, screenY, direction, cardHalfWidth, spinSpeed, tilt;
        private Camera cam;

        private void OnEnable() => timer = -1f;

        private void OnDisable() => Clear();

        private void Update()
        {
            if (!Application.isPlaying || Balatruc.Combat.PartidaCartasLauncher.IsActive || DeckManagementLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.IsActive) return;
            if (card != null) return;
            if (timer < 0f) timer = Random.Range(interval.x, interval.y) * 0.5f;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = Random.Range(interval.x, interval.y);
            if (!GameplaySettings.ReduceMotion) Launch();
        }

        private void LateUpdate()
        {
            if (card == null || DeckManagementLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.IsActive) return;
            if (cam == null || cam.orthographic)
            {
                Clear();
                return;
            }

            elapsed += Time.deltaTime;
            float t = elapsed / length;
            if (t >= 1f)
            {
                Clear();
                return;
            }

            // En el espacio de la cámara: de fuera de la pantalla por un lado a fuera por el otro.
            float halfHeight = depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfWidth = halfHeight * cam.aspect + cardHalfWidth * 1.5f;
            float x = Mathf.Lerp(-halfWidth, halfWidth, t) * direction;
            float y = (screenY * 2f - 1f) * halfHeight + Mathf.Sin(t * Mathf.PI) * halfHeight * 0.08f;
            card.position = cam.transform.TransformPoint(new Vector3(x, y, depth));
            // La cara (+Y de la carta) mira a la cámara; gira sobre su eje largo y se ladea un poco.
            card.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, tilt * direction)
                          * Quaternion.Euler(0f, elapsed * spinSpeed * 360f, 0f) * Quaternion.Euler(-90f, 0f, 0f);
        }

        private void Launch()
        {
            cam = Camera.main;
            if (cam == null || cam.orthographic) return;
            var corridorCamera = cam.GetComponent<CorridorCamera>();
            if (corridorCamera == null || !corridorCamera.IsActive) return;

            var pool = Pool();
            if (pool.Count == 0) return;
            var prefab = pool[Random.Range(0, pool.Count)];

            card = Instantiate(prefab, transform).transform;
            card.name = "~FlyingCard";
            foreach (var c in card.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var r in card.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            depth = Random.Range(distance.x, distance.y);
            float halfHeight = depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            // La carta mide 2,4 m de largo (Z): se escala para ocupar ese alto de pantalla.
            float targetHeight = Random.Range(screenHeight.x, screenHeight.y) * 2f * halfHeight;
            float scale = targetHeight / 2.4f;
            card.localScale = Vector3.one * scale;
            cardHalfWidth = 0.8f * scale;

            bool top = Random.value < 0.5f;
            screenY = top ? Random.Range(topBand.x, topBand.y) : Random.Range(bottomBand.x, bottomBand.y);
            direction = Random.value < 0.5f ? 1f : -1f;
            length = Random.Range(duration.x, duration.y);
            spinSpeed = Random.Range(spin.x, spin.y) * (Random.value < 0.5f ? 1f : -1f);
            tilt = Random.Range(-25f, 25f);
            elapsed = 0f;
            LateUpdate();
        }

        private List<GameObject> Pool()
        {
            var list = new List<GameObject>();
            foreach (var c in cards) if (c != null) list.Add(c);
            if (list.Count == 0 && TryGetComponent(out DreamDecorationGenerator generator))
                foreach (var c in generator.Cards) if (c != null) list.Add(c);
            return list;
        }

        private void Clear()
        {
            if (card != null) Destroy(card.gameObject);
            card = null;
        }
    }
}
