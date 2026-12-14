using Balatruc.Deck;
using Balatruc.Run;
using UnityEngine;

namespace Balatruc.Presentation.Audio
{
    /// <summary>
    /// Pasos del niño: un paso suelto (uno al azar de AudioLibrary, sin repetir el anterior) cada vez que un pie toca
    /// el suelo en la animación. Sigue los huesos de los pies del rig humanoide, así que va a tiempo al andar, al
    /// correr y en la cinemática del menú (NewRunCinematic usa otro Animator Controller y quita el ChibiController).
    /// Sin rig humanoide, da los pasos por distancia recorrida. Solo con el niño moviéndose, en el suelo, sin pausa y
    /// fuera de la gestión del mazo. Suelo: en la habitación del menú, el de casa; en el resto, el de madera.
    /// Volumen: el general por el de los efectos (GameplaySettings). Va en el prefab Nino.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChibiFootsteps : MonoBehaviour
    {
        public enum Surface { Auto, Indoor, Wood }

        [Tooltip("Auto = de casa en el menú (MainMenu) y de madera en el resto.")]
        [SerializeField] private Surface surface = Surface.Auto;

        [Tooltip("Volumen de los pasos al andar (antes del de Opciones).")]
        [SerializeField, Range(0f, 1f)] private float volume = 0.7f;

        [Tooltip("Cuánto más fuertes suenan al correr.")]
        [SerializeField, Range(1f, 2f)] private float runBoost = 1.25f;

        [Tooltip("Variación al azar de cada paso: tono (±) y volumen (−).")]
        [SerializeField, Range(0f, 0.2f)] private float pitchJitter = 0.06f;
        [SerializeField, Range(0f, 0.5f)] private float volumeJitter = 0.15f;

        [Tooltip("Por debajo de esta velocidad (m/s) no suenan pasos. Alta a propósito: al soltar la tecla el niño " +
                 "frena en 0,1 s, y con un umbral bajo el pie que baja al volver a Idle sonaba como un paso de más.")]
        [SerializeField, Min(0f)] private float minSpeed = 1f;

        [Tooltip("Velocidad de andar y de correr (m/s), como en ChibiController.")]
        [SerializeField] private Vector2 walkRunSpeed = new Vector2(2.5f, 5f);

        [Tooltip("Pisada: el pie baja de esta fracción de su recorrido vertical (0 = lo más bajo, 1 = lo más alto).")]
        [SerializeField, Range(0.05f, 0.5f)] private float plantLevel = 0.2f;

        [Tooltip("Una pisada solo cuenta si en el frame anterior el pie ya estaba por debajo de esta fracción de su " +
                 "recorrido. La animación de correr no cierra bien el bucle (el pie derecho baja de golpe de arriba " +
                 "abajo al reiniciarse) y sin esto sonaría un paso de más.")]
        [SerializeField, Range(0.3f, 1f)] private float maxDropPerFrame = 0.65f;

        [Tooltip("Al echar a andar tras estar quieto al menos este tiempo (s), suena un paso en el acto: el pie que " +
                 "pisa primero en la animación tarda medio paso (0,3–0,7 s) y sin esto los pasos parecen ir con retraso.")]
        [SerializeField, Min(0f)] private float startStepAfterStill = 0.25f;

        [Tooltip("Sin rig humanoide: metros entre dos pasos.")]
        [SerializeField, Min(0.1f)] private float strideLength = 0.7f;

        private AudioSource source;
        private CharacterController controller;
        private Animator animator;
        private readonly Foot left = new Foot(), right = new Foot();
        private Vector3 lastPosition;
        private float speed, distance, lastStepTime, stillTime, quietUntil;
        private bool wasWalking;
        private int lastClip = -1;

        /// <summary>Pasos que han sonado desde que se activó (para depurar la sincronización).</summary>
        public int StepCount { get; private set; }

        // Altura de un pie respecto al niño, con su mínimo y su máximo recientes (se van olvidando poco a poco).
        private sealed class Foot
        {
            public Transform bone;
            public float min = float.MaxValue, max = float.MinValue, previous = -1f;
            public bool lifted;

            public void Reset()
            {
                min = float.MaxValue;
                max = float.MinValue;
                previous = -1f;
                lifted = false;
            }
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f; // la cámara va lejos: en 3D casi no se oirían
            FindFeet();
        }

        private void FindFeet()
        {
            animator = GetComponentInChildren<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman) return;
            left.bone = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            right.bone = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        }

        private void OnEnable()
        {
            lastPosition = transform.position;
            speed = distance = 0f;
            stillTime = startStepAfterStill;
            wasWalking = false;
            left.Reset();
            right.Reset();
        }

        // Después de la animación, para leer los pies ya colocados en este frame.
        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            var delta = transform.position - lastPosition;
            lastPosition = transform.position;
            delta.y = 0f;
            if (dt <= 0f) return; // en pausa (PauseMenu pone timeScale a 0) no hay pasos

            // Un salto grande o imposiblemente rápido (más de 20 m/s) es un teletransporte, no un paso: por ejemplo,
            // NewRunCinematic sienta al niño en la cama justo después de crearlo.
            float moved = delta.magnitude > 2f || delta.magnitude > 20f * dt ? 0f : delta.magnitude;
            // Suavizado corto (≈25 ms): solo quita el ruido de un fotograma; más lento, seguiría «andando» al parar.
            speed = Mathf.Lerp(speed, moved / dt, 1f - Mathf.Exp(-40f * dt));

            // NewRunCinematic cambia el Animator del niño: si el de antes ya no está, se vuelven a buscar los pies.
            if (left.bone == null || right.bone == null || animator == null || !animator.isActiveAndEnabled) FindFeet();

            bool grounded = controller == null || !controller.enabled || controller.isGrounded;
            bool walking = speed > minSpeed && grounded && !DeckManagementLauncher.IsActive;

            // Echa a andar: un paso ya, y la siguiente pisada de la animación no suena hasta pasado un momento.
            bool starting = walking && !wasWalking && stillTime >= startStepAfterStill;
            stillTime = walking ? 0f : stillTime + dt;
            wasWalking = walking;
            if (starting)
            {
                Step();
                quietUntil = Time.time + 0.25f;
            }

            if (left.bone != null && right.bone != null)
            {
                bool l = Track(left, walking, dt), r = Track(right, walking, dt);
                if (l || r) Step();
            }
            else if (walking)
            {
                distance += moved;
                if (distance >= strideLength)
                {
                    distance = 0f;
                    Step();
                }
            }
        }

        // true = el pie acaba de pisar: ha bajado hasta cerca de lo más bajo de su recorrido después de levantarse.
        private bool Track(Foot foot, bool walking, float dt)
        {
            float height = transform.InverseTransformPoint(foot.bone.position).y;
            // El recorrido se adapta a cada animación (andar, correr, la del menú) y a la escala del niño.
            float forget = 1f - Mathf.Exp(-1.5f * dt);
            foot.min = foot.min == float.MaxValue ? height : Mathf.Min(height, Mathf.Lerp(foot.min, height, forget));
            foot.max = foot.max == float.MinValue ? height : Mathf.Max(height, Mathf.Lerp(foot.max, height, forget));
            float range = foot.max - foot.min;
            if (range < 0.02f)
            {
                foot.previous = -1f;
                return false; // quieto o casi: sin pasos
            }

            float t = (height - foot.min) / range;
            float previous = foot.previous;
            foot.previous = t;
            if (t > 0.5f) foot.lifted = true;
            if (!foot.lifted || t > plantLevel) return false;
            foot.lifted = false;
            // Ha bajado de arriba abajo en un solo frame: es el salto del bucle de la animación, no una pisada.
            if (previous > maxDropPerFrame) return false;
            return walking;
        }

        private void Step()
        {
            // Dos pies en el mismo instante (al arrancar o al parar) suenan como uno.
            if (Time.time - lastStepTime < 0.12f || Time.time < quietUntil) return;
            var clips = Clips();
            if (clips == null || clips.Length == 0) return;

            int index = Random.Range(0, clips.Length);
            if (clips.Length > 1 && index == lastClip) index = (index + 1 + Random.Range(0, clips.Length - 1)) % clips.Length;
            var clip = clips[index];
            if (clip == null) return;
            lastClip = index;
            lastStepTime = Time.time;
            StepCount++;

            float run = Mathf.InverseLerp(walkRunSpeed.x, walkRunSpeed.y, speed);
            float level = volume * Mathf.Lerp(1f, runBoost, run) * (1f - Random.Range(0f, volumeJitter));
            source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            source.PlayOneShot(clip, Mathf.Clamp01(level * GameplaySettings.MasterVolume * GameplaySettings.SfxVolume));
        }

        private AudioClip[] Clips()
        {
            var library = AudioLibrary.Instance;
            if (library == null) return null;
            var s = surface;
            if (s == Surface.Auto) s = gameObject.scene.name == "MainMenu" ? Surface.Indoor : Surface.Wood;
            return s == Surface.Indoor ? library.indoorSteps : library.woodSteps;
        }
    }
}
