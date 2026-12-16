using System;
using System.Collections;
using Balatruc.Presentation.Hud;
using Balatruc.Run;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace Balatruc.MainMenu
{
    /// <summary>
    /// El niño del menú y la cinemática al empezar una expedición NUEVA. Desde que carga el menú, el niño está sentado
    /// en la cama (BedSeatPoint). La cinemática la lanza MainMenuController y, al acabar, avisa para que empiece la run:
    ///   1. La cámara pasa de la CinemachineCamera del menú a la de la puerta (el blend lo pone el CinemachineBrain) y,
    ///      al ritmo de ese blend, el fondo de la cámara funde a negro. Mientras, el niño se levanta de la cama.
    ///   2. La pared de la puerta crece desde el suelo y, un poco después, el pasillo (MainMenuRoomParts).
    ///   3. El niño anda hasta la puerta, la abre (trigger del Animator; la hoja gira sobre las bisagras) y sale por
    ///      el pasillo.
    /// Todo lo que se quiera afinar está en el Inspector: las dos cámaras, los puntos del recorrido (hijos de este
    /// objeto), los tiempos y el Animator Controller del personaje.
    /// Con «Reducir animaciones» activado (Opciones > Accesibilidad) se salta entera: el niño sigue sentado.
    /// </summary>
    public sealed class NewRunCinematic : MonoBehaviour
    {
        [Header("Cámaras (Cinemachine)")]
        [Tooltip("El CinemachineBrain de la Main Camera. Su Default Blend es la transición entre las dos cámaras.")]
        [SerializeField] private CinemachineBrain brain;
        [Tooltip("Cámara del menú (CM_Menu). Solo se usa para saber qué prioridad hay que superar.")]
        [SerializeField] private CinemachineCamera menuCamera;
        [Tooltip("Cámara de la cinemática (CM_Door): mueve este objeto para cambiar el encuadre.")]
        [SerializeField] private CinemachineCamera doorCamera;
        [Tooltip("Órbita y zoom del menú. Se desactiva mientras dura la cinemática.")]
        [SerializeField] private CameraOrbit orbit;

        [Header("Fondo")]
        [Tooltip("Color al que funde el fondo de la Main Camera mientras la cámara va hacia la puerta. Sigue el progreso real del blend.")]
        [SerializeField] private Color cinematicBackground = Color.black;

        [Header("Habitación")]
        [Tooltip("Componente de la raíz del prefab MainMenu_Room: hace crecer la pared de la puerta y gira la hoja.")]
        [SerializeField] private MainMenuRoomParts room;

        [Header("Puerta")]
        [Tooltip("Grados que gira Door_Leaf en Y al abrirse. Las bisagras están en el lado del armario: +90 abre hacia dentro.")]
        [SerializeField] private float doorOpenAngle = 90f;
        [SerializeField, Min(0.05f)] private float doorOpenDuration = 1.6f;
        [SerializeField] private AnimationCurve doorCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Personaje")]
        [Tooltip("Prefab del niño (Nino). Se instancia como marioneta: se le quitan el movimiento por teclado y el CharacterController, así que no tiene colliders.")]
        [SerializeField] private GameObject characterPrefab;
        [Tooltip("La habitación está hecha al doble de tamaño: 1 = tamaño del prefab.")]
        [SerializeField, Min(0.01f)] private float characterScale = 1.8f;
        [Tooltip("Dónde está sentado en el menú (sobre el colchón). El eje Z (flecha azul) es hacia dónde mira. Súbelo o bájalo hasta que apoye en la cama.")]
        [SerializeField] private Transform bedSeatPoint;
        [Tooltip("Dónde queda de pie al levantarse, en el suelo junto a la cama. El eje Z es hacia dónde mira.")]
        [FormerlySerializedAs("spawnPoint")]
        [SerializeField] private Transform standPoint;
        [Tooltip("Dónde se para a abrir la puerta, mirando hacia el eje Z del punto. Tiene que quedar fuera del arco que barre la hoja.")]
        [SerializeField] private Transform doorPoint;
        [Tooltip("Recorrido con la puerta ya abierta: cruza el hueco y se aleja por el pasillo. Al llegar al último punto acaba la cinemática.")]
        [SerializeField] private Transform[] exitPath = new Transform[0];
        [Tooltip("Unidades por segundo")]
        [SerializeField, Min(0.01f)] private float walkSpeed = 3.2f;
        [Tooltip("Grados por segundo")]
        [SerializeField, Min(0f)] private float turnSpeed = 540f;

        [Header("Animación del personaje")]
        [Tooltip("Animator Controller del menú (Nino_MainMenu): Sentado → Andar → Abrir puerta → Andar. Vacío = el que trae el prefab.")]
        [SerializeField] private RuntimeAnimatorController animatorController;
        [Tooltip("Parámetro bool del Animator: true = sentado. Vacío = no se toca.")]
        [SerializeField] private string seatedParameter = "Seated";
        [Tooltip("Parámetro float del Animator con la velocidad. Vacío = no se toca.")]
        [SerializeField] private string speedParameter = "Speed";
        [Tooltip("Valor del parámetro mientras anda (0 quieto, 0,5 andando, 1 corriendo).")]
        [SerializeField] private float walkingValue = 0.5f;
        [Tooltip("Trigger del Animator que se lanza al llegar a la puerta (animación de abrirla). Vacío = ninguno.")]
        [SerializeField] private string openDoorTrigger = "";
        [Tooltip("Segundos entre ese trigger y que la hoja empiece a girar (lo que tarda la mano en llegar al tirador).")]
        [SerializeField, Min(0f)] private float openDoorLead;

        [Header("Levantarse de la cama")]
        [Tooltip("Segundos desde que empieza la cinemática hasta que se levanta (la cámara ya se está moviendo).")]
        [SerializeField, Min(0f)] private float standUpDelay = 0.5f;
        [Tooltip("Segundos que tarda en pasar de BedSeatPoint a StandPoint. No hay clip de levantarse: es una mezcla de Sentado a Idle.")]
        [SerializeField, Min(0.05f)] private float standUpDuration = 0.9f;
        [Tooltip("Altura del saltito al bajar de la cama (unidades).")]
        [SerializeField, Min(0f)] private float standUpHop = 0.25f;

        [Header("Tiempos (segundos)")]
        [Tooltip("De que llega la cámara a que empieza a crecer la pared de la puerta.")]
        [SerializeField, Min(0f)] private float wallDelay = 0.15f;
        [Tooltip("De que termina de aparecer la pared (y el pasillo) a que el niño echa a andar.")]
        [SerializeField, Min(0f)] private float walkDelay = 0.2f;
        [Tooltip("De que llega al final del pasillo a que empieza la expedición.")]
        [SerializeField, Min(0f)] private float endDelay = 0.3f;

        [Header("Eventos (sonidos, etc.)")]
        public UnityEvent onStarted = new UnityEvent();
        public UnityEvent onDoorOpening = new UnityEvent();
        public UnityEvent onFinished = new UnityEvent();

        private const float AnimatorDamping = 0.12f;
        private const float MaxSwitchWait = 1f; // por si el brain no llega a activar la cámara de la puerta
        private const float MaxBlendWait = 20f; // por si el brain no llega a terminar el blend

        private Coroutine routine;
        private Coroutine standRoutine;
        private bool standing;
        private GameObject actorHolder;
        private Transform actor;
        private Animator animator;
        private int speedHash;
        private int seatedHash;
        private int menuPriority;
        private int doorPriority;
        private bool prioritiesSaved;
        private bool inSequence;
        private Camera backgroundCamera;
        private Color menuBackground;
        private bool backgroundSaved;

        public bool IsPlaying => routine != null;

        private void Start()
        {
            SpawnActor();
            SeatActor();
        }

        /// <summary>
        /// Reproduce la cinemática y llama a onFinished al acabar. Con «Reducir animaciones», o si falta alguna
        /// referencia imprescindible, llama a onFinished sin reproducir nada.
        /// </summary>
        public void Play(Action finished)
        {
            if (IsPlaying) return;

            if (GameplaySettings.ReduceMotion || !isActiveAndEnabled || !IsSetUp())
            {
                finished?.Invoke();
                return;
            }
            routine = StartCoroutine(PlayRoutine(finished));
        }

        /// <summary>
        /// Deja el menú como al cargarlo: cámara del menú, fondo azul, paredes ocultas, puerta cerrada y el niño
        /// sentado en la cama. Solo hace falta si después de la cinemática no se cambia de escena (MainMenu sin Boot).
        /// </summary>
        public void ResetToMenu()
        {
            if (routine != null) StopCoroutine(routine);
            if (standRoutine != null) StopCoroutine(standRoutine);
            routine = null;
            standRoutine = null;
            EndSequence();

            if (actor == null) SpawnActor();
            SeatActor();
            RestoreBackground();

            if (room != null)
            {
                room.SetDoorAngle(0f);
                room.SetDoorSideVisible(false);
            }
            if (prioritiesSaved)
            {
                if (menuCamera != null) menuCamera.Priority = menuPriority;
                if (doorCamera != null) doorCamera.Priority = doorPriority;
                prioritiesSaved = false;
            }
            if (orbit != null) orbit.enabled = true;
        }

        private void OnDisable()
        {
            // La escena se descarga (o se desactiva el objeto) a media cinemática: no dejar la secuencia abierta.
            routine = null;
            standRoutine = null;
            EndSequence();
        }

        private bool IsSetUp()
        {
            if (doorCamera != null && room != null) return true;
            Debug.LogWarning("[NewRunCinematic] Falta la cámara de la puerta o la habitación: se salta la cinemática. " +
                             "Ejecuta Balatruc > Menú > Montar habitación nueva y cinemática en MainMenu.", this);
            return false;
        }

        private IEnumerator PlayRoutine(Action finished)
        {
            BeginSequence();
            if (orbit != null) orbit.enabled = false;
            onStarted.Invoke();

            // 1. La cámara va a la vista de la puerta (gana la CinemachineCamera con más prioridad) y el fondo funde
            //    a negro con ella. El niño se levanta mientras tanto.
            menuPriority = menuCamera != null ? menuCamera.Priority.Value : 0;
            doorPriority = doorCamera.Priority.Value;
            prioritiesSaved = true;
            doorCamera.Priority = menuPriority + 1;
            standing = actor == null;
            if (actor != null) standRoutine = StartCoroutine(StandUp());
            yield return BlendToDoor();

            // 2. La pared con la puerta crece desde el suelo y, detrás, el pasillo que se ve al abrirla.
            yield return Wait(wallDelay);
            yield return room.RiseDoorSide();

            // 3. El niño va hasta la puerta y la abre.
            while (!standing) yield return null;
            if (actor != null)
            {
                yield return Idle(walkDelay);
                if (doorPoint != null)
                {
                    yield return WalkTo(doorPoint.position);
                    yield return TurnTo(doorPoint.eulerAngles.y);
                }
                // Parado del todo antes del trigger: el Animator sale de «abrir puerta» en cuanto vuelve a andar.
                if (speedHash != 0) animator.SetFloat(speedHash, 0f);
                if (animator != null && HasParameter(animator, openDoorTrigger, AnimatorControllerParameterType.Trigger))
                    animator.SetTrigger(openDoorTrigger);
                yield return Idle(openDoorLead);
            }

            // 4. La hoja gira sobre las bisagras, con su sonido.
            PlayDoorSound();
            onDoorOpening.Invoke();
            for (float t = 0f; t < doorOpenDuration; t += Time.deltaTime)
            {
                room.SetDoorAngle(doorOpenAngle * doorCurve.Evaluate(t / doorOpenDuration));
                SetSpeed(0f);
                yield return null;
            }
            room.SetDoorAngle(doorOpenAngle);

            // 5. Sale por la puerta hacia el pasillo.
            if (actor != null && exitPath != null)
            {
                foreach (Transform point in exitPath)
                    if (point != null) yield return WalkTo(point.position);
            }
            yield return Idle(endDelay);

            routine = null;
            EndSequence();
            onFinished.Invoke();
            finished?.Invoke();
        }

        // ------------------------------------------------------------------ Cámara y fondo

        // Espera a que la cámara llegue a la vista de la puerta y, mientras, lleva el fondo de azul a negro según el
        // peso del blend. El brain tarda algún fotograma en cambiar de cámara: primero se espera a que la de la
        // puerta sea la activa y después a que termine el blend.
        private IEnumerator BlendToDoor()
        {
            CinemachineBrain activeBrain = brain;
            if (activeBrain == null && CinemachineBrain.ActiveBrainCount > 0) activeBrain = CinemachineBrain.GetActiveBrain(0);
            SaveBackground(activeBrain);
            yield return null;

            if (activeBrain != null)
            {
                for (float waited = 0f; waited < MaxSwitchWait && activeBrain != null && !ReferenceEquals(activeBrain.ActiveVirtualCamera, doorCamera); waited += Time.unscaledDeltaTime)
                    yield return null;
                for (float waited = 0f; waited < MaxBlendWait && activeBrain != null && activeBrain.IsBlending; waited += Time.unscaledDeltaTime)
                {
                    CinemachineBlend blend = activeBrain.ActiveBlend;
                    if (blend != null && ReferenceEquals(blend.CamB, doorCamera)) SetBackground(blend.BlendWeight);
                    yield return null;
                }
            }
            SetBackground(1f);
        }

        private void SaveBackground(CinemachineBrain activeBrain)
        {
            if (backgroundSaved) return;
            backgroundCamera = activeBrain != null ? activeBrain.OutputCamera : null;
            if (backgroundCamera == null) backgroundCamera = Camera.main;
            if (backgroundCamera == null) return;
            menuBackground = backgroundCamera.backgroundColor;
            backgroundSaved = true;
        }

        private void SetBackground(float weight)
        {
            if (backgroundSaved && backgroundCamera != null)
                backgroundCamera.backgroundColor = Color.Lerp(menuBackground, cinematicBackground, Mathf.Clamp01(weight));
        }

        private void RestoreBackground()
        {
            if (backgroundSaved && backgroundCamera != null) backgroundCamera.backgroundColor = menuBackground;
            backgroundSaved = false;
        }

        private static IEnumerator Wait(float seconds)
        {
            if (seconds > 0f) yield return new WaitForSeconds(seconds);
        }

        // ------------------------------------------------------------------ Personaje

        /// <summary>
        /// Instancia el prefab bajo un objeto inactivo para quitarle, antes de que despierten, los scripts de juego de
        /// la raíz (ChibiController, PlayerInteractor; no los pasos) y el CharacterController: aquí lo mueve la cinemática y no
        /// tiene que estorbar al RoomRaycaster. Cuelga de este objeto, no de la habitación, para no cambiar el centro
        /// de la órbita.
        /// </summary>
        private void SpawnActor()
        {
            actor = null;
            animator = null;
            speedHash = seatedHash = 0;
            if (characterPrefab == null) return;

            actorHolder = new GameObject("NewRunCinematic_Actor");
            actorHolder.SetActive(false);
            actorHolder.transform.SetParent(transform, false);

            GameObject instance = Instantiate(characterPrefab, actorHolder.transform);
            instance.name = characterPrefab.name;
            // Los pasos (ChibiFootsteps) se quedan: siguen los pies del Animator y no necesitan el ChibiController.
            foreach (var behaviour in instance.GetComponents<MonoBehaviour>())
                if (behaviour is not Balatruc.Presentation.Audio.ChibiFootsteps) DestroyImmediate(behaviour);
            foreach (var body in instance.GetComponentsInChildren<Collider>(true)) DestroyImmediate(body);
            instance.transform.localScale = characterPrefab.transform.localScale * characterScale;
            actor = instance.transform;

            animator = instance.GetComponentInChildren<Animator>(true);
            if (animator != null)
            {
                if (animatorController != null) animator.runtimeAnimatorController = animatorController;
                animator.applyRootMotion = false;
            }

            actorHolder.SetActive(true);
            if (animator != null)
            {
                if (HasParameter(animator, speedParameter, AnimatorControllerParameterType.Float)) speedHash = Animator.StringToHash(speedParameter);
                if (HasParameter(animator, seatedParameter, AnimatorControllerParameterType.Bool)) seatedHash = Animator.StringToHash(seatedParameter);
            }
        }

        // Sentado en la cama, como al cargar el menú.
        private void SeatActor()
        {
            standing = false;
            if (actor == null) return;

            Transform seat = bedSeatPoint != null ? bedSeatPoint : transform;
            actor.SetPositionAndRotation(seat.position, Quaternion.Euler(0f, seat.eulerAngles.y, 0f));
            if (animator == null) return;

            animator.Rebind(); // vuelve al estado inicial del controller (Sentado)
            if (speedHash != 0) animator.SetFloat(speedHash, 0f);
            if (seatedHash != 0) animator.SetBool(seatedHash, true);
            animator.Update(0f);
        }

        // De la cama al suelo: el Animator mezcla de Sentado a Idle mientras el niño se desliza de BedSeatPoint a
        // StandPoint con un saltito.
        private IEnumerator StandUp()
        {
            yield return Wait(standUpDelay);
            if (actor == null) { standing = true; yield break; }

            if (seatedHash != 0) animator.SetBool(seatedHash, false);
            Vector3 from = actor.position;
            Quaternion fromRotation = actor.rotation;
            Vector3 to = standPoint != null ? standPoint.position : from;
            Quaternion toRotation = standPoint != null ? Quaternion.Euler(0f, standPoint.eulerAngles.y, 0f) : fromRotation;

            for (float t = 0f; t < standUpDuration && actor != null; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / standUpDuration);
                Vector3 position = Vector3.Lerp(from, to, k);
                position.y += Mathf.Sin(k * Mathf.PI) * standUpHop;
                actor.SetPositionAndRotation(position, Quaternion.Slerp(fromRotation, toRotation, k));
                yield return null;
            }
            if (actor != null) actor.SetPositionAndRotation(to, toRotation);
            standing = true;
            standRoutine = null;
        }

        // Anda en línea recta por el suelo hasta el punto, girándose hacia él.
        private IEnumerator WalkTo(Vector3 target)
        {
            while (actor != null)
            {
                Vector3 toTarget = target - actor.position;
                float height = toTarget.y;
                toTarget.y = 0f;
                float distance = toTarget.magnitude;
                if (distance < 0.01f) break;

                float step = Mathf.Min(walkSpeed * Time.deltaTime, distance);
                Vector3 direction = toTarget / distance;
                Vector3 position = actor.position + direction * step;
                position.y += height * (step / distance); // rampas o escalones entre puntos
                actor.position = position;
                actor.rotation = Quaternion.RotateTowards(actor.rotation, Quaternion.LookRotation(direction, Vector3.up), turnSpeed * Time.deltaTime);

                SetSpeed(walkingValue);
                yield return null;
            }
        }

        // Se queda en el sitio y gira hasta mirar hacia donde se le pide.
        private IEnumerator TurnTo(float yaw)
        {
            Quaternion target = Quaternion.Euler(0f, yaw, 0f);
            while (actor != null && Quaternion.Angle(actor.rotation, target) > 0.5f)
            {
                actor.rotation = Quaternion.RotateTowards(actor.rotation, target, turnSpeed * Time.deltaTime);
                SetSpeed(0f);
                yield return null;
            }
            if (actor != null) actor.rotation = target;
        }

        // Quieto durante unos segundos, bajando la velocidad del Animator con suavidad.
        private IEnumerator Idle(float seconds)
        {
            SetSpeed(0f);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                yield return null;
                SetSpeed(0f);
            }
        }

        private void SetSpeed(float value)
        {
            if (animator != null && speedHash != 0) animator.SetFloat(speedHash, value, AnimatorDamping, Time.deltaTime);
        }

        private AudioSource sfxSource;

        /// <summary>
        /// Sonido de la puerta al abrirse (AudioLibrary.doorOpen), sin posición en el espacio, con el volumen general y
        /// el de efectos de Opciones. Sin clip en la biblioteca no suena nada.
        /// </summary>
        private void PlayDoorSound()
        {
            var library = Balatruc.Presentation.Audio.AudioLibrary.Instance;
            if (library == null || library.doorOpen == null) return;
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.spatialBlend = 0f;
            }
            float volume = library.doorOpenVolume * Balatruc.Run.GameplaySettings.MasterVolume * Balatruc.Run.GameplaySettings.SfxVolume;
            sfxSource.PlayOneShot(library.doorOpen, Mathf.Clamp01(volume));
        }

        private static bool HasParameter(Animator animator, string parameter, AnimatorControllerParameterType type)
        {
            if (string.IsNullOrEmpty(parameter) || animator.runtimeAnimatorController == null) return false;
            foreach (var p in animator.parameters)
                if (p.type == type && p.name == parameter) return true;
            return false;
        }

        // ------------------------------------------------------------------ Secuencia que no se puede interrumpir

        private void BeginSequence()
        {
            if (inSequence) return;
            inSequence = true;
            UiLayers.BeginSequence();
        }

        private void EndSequence()
        {
            if (!inSequence) return;
            inSequence = false;
            UiLayers.EndSequence();
        }

        // ------------------------------------------------------------------ Ayudas del editor

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.75f, 0.2f);
            Vector3? previous = null;
            DrawPoint(bedSeatPoint, ref previous);
            DrawPoint(standPoint, ref previous);
            DrawPoint(doorPoint, ref previous);
            if (exitPath != null)
                foreach (Transform point in exitPath) DrawPoint(point, ref previous);
        }

        private static void DrawPoint(Transform point, ref Vector3? previous)
        {
            if (point == null) return;
            Gizmos.DrawWireSphere(point.position, 0.15f);
            Gizmos.DrawRay(point.position, point.forward * 0.4f);
            if (previous.HasValue) Gizmos.DrawLine(previous.Value, point.position);
            previous = point.position;
        }
    }
}
