using System;
using System.Collections;
using Balatruc.Presentation.Hud;
using Balatruc.Run;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;

namespace Balatruc.MainMenu
{
    /// <summary>
    /// Cinemática del menú al empezar una expedición NUEVA. La lanza MainMenuController y, al acabar, avisa para que
    /// empiece la run:
    ///   1. La cámara pasa de la CinemachineCamera del menú a la de la puerta (el blend lo pone el CinemachineBrain).
    ///   2. Aparecen la pared de la puerta, la puerta y el pasillo.
    ///   3. Aparece el niño, anda hasta la puerta, la hoja se abre sobre las bisagras y sale por el pasillo.
    /// Todo lo que se quiera afinar está en el Inspector: las dos cámaras, los puntos del recorrido (hijos de este
    /// objeto), los tiempos y el Animator Controller del personaje.
    /// Con «Reducir animaciones» activado (Opciones > Accesibilidad) se salta entera.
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

        [Header("Habitación")]
        [Tooltip("Componente de la raíz del prefab MainMenu_Room: enseña la pared de la puerta y gira la hoja.")]
        [SerializeField] private MainMenuRoomParts room;

        [Header("Puerta")]
        [Tooltip("Grados que gira Door_Leaf en Y al abrirse. Las bisagras están en el lado del armario: +90 abre hacia dentro.")]
        [SerializeField] private float doorOpenAngle = 90f;
        [SerializeField, Min(0.05f)] private float doorOpenDuration = 1.1f;
        [SerializeField] private AnimationCurve doorCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Personaje")]
        [Tooltip("Prefab del niño (Nino). Se instancia como marioneta: se le quitan el movimiento por teclado y el CharacterController.")]
        [SerializeField] private GameObject characterPrefab;
        [Tooltip("La habitación está hecha al doble de tamaño: 1 = tamaño del prefab.")]
        [SerializeField, Min(0.01f)] private float characterScale = 1.8f;
        [Tooltip("Dónde aparece. El eje Z (flecha azul) es hacia dónde mira.")]
        [SerializeField] private Transform spawnPoint;
        [Tooltip("Dónde se para a abrir la puerta. Tiene que quedar fuera del arco que barre la hoja.")]
        [SerializeField] private Transform doorPoint;
        [Tooltip("Recorrido con la puerta ya abierta: cruza el hueco y se aleja por el pasillo. Al llegar al último punto acaba la cinemática.")]
        [SerializeField] private Transform[] exitPath = new Transform[0];
        [Tooltip("Unidades por segundo")]
        [SerializeField, Min(0.01f)] private float walkSpeed = 3.2f;
        [Tooltip("Grados por segundo")]
        [SerializeField, Min(0f)] private float turnSpeed = 540f;

        [Header("Animación del personaje")]
        [Tooltip("Vacío = el Animator Controller que trae el prefab (Chibi, con el blend tree «Walking»). Asigna aquí el definitivo.")]
        [SerializeField] private RuntimeAnimatorController animatorController;
        [Tooltip("Parámetro float del Animator con la velocidad. Vacío = no se toca.")]
        [SerializeField] private string speedParameter = "Speed";
        [Tooltip("Valor del parámetro mientras anda (en Chibi: 0 quieto, 0,5 andando, 1 corriendo).")]
        [SerializeField] private float walkingValue = 0.5f;
        [Tooltip("Trigger del Animator que se lanza al llegar a la puerta (animación de abrirla). Vacío = ninguno.")]
        [SerializeField] private string openDoorTrigger = "";
        [Tooltip("Segundos entre ese trigger y que la hoja empiece a girar (lo que tarde la mano en llegar al tirador).")]
        [SerializeField, Min(0f)] private float openDoorLead;

        [Header("Tiempos (segundos)")]
        [Tooltip("De que llega la cámara a que aparece la pared de la puerta.")]
        [SerializeField, Min(0f)] private float wallDelay = 0.2f;
        [Tooltip("De que aparece la pared a que aparece el niño.")]
        [SerializeField, Min(0f)] private float characterDelay = 0.5f;
        [Tooltip("Lo que espera el niño quieto antes de echar a andar.")]
        [SerializeField, Min(0f)] private float walkDelay = 0.4f;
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
        private GameObject actorHolder;
        private int menuPriority;
        private int doorPriority;
        private bool prioritiesSaved;
        private bool inSequence;

        public bool IsPlaying => routine != null;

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
        /// Deja el menú como al cargarlo: cámara del menú, paredes ocultas, puerta cerrada y sin personaje.
        /// Solo hace falta si después de la cinemática no se cambia de escena (MainMenu abierto sin Boot).
        /// </summary>
        public void ResetToMenu()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            EndSequence();

            if (actorHolder != null) Destroy(actorHolder);
            actorHolder = null;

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

            // 1. La cámara va a la vista de la puerta: gana la CinemachineCamera con más prioridad.
            menuPriority = menuCamera != null ? menuCamera.Priority.Value : 0;
            doorPriority = doorCamera.Priority.Value;
            prioritiesSaved = true;
            doorCamera.Priority = menuPriority + 1;
            yield return WaitForBlend();

            // 2. Aparece la pared con la puerta (y el pasillo que se ve al abrirla).
            yield return Wait(wallDelay);
            room.SetDoorAngle(0f);
            room.SetDoorSideVisible(true);

            // 3. El niño aparece dentro de la habitación y va hasta la puerta.
            yield return Wait(characterDelay);
            Transform actor = SpawnActor(out Animator animator, out int speedHash);
            if (actor != null)
            {
                yield return Wait(walkDelay);
                if (doorPoint != null) yield return WalkTo(actor, animator, speedHash, doorPoint.position);
                yield return Idle(animator, speedHash, 0f);
                if (animator != null && HasParameter(animator, openDoorTrigger, AnimatorControllerParameterType.Trigger))
                    animator.SetTrigger(openDoorTrigger);
                yield return Idle(animator, speedHash, openDoorLead);
            }

            // 4. La hoja gira sobre las bisagras.
            onDoorOpening.Invoke();
            for (float t = 0f; t < doorOpenDuration; t += Time.deltaTime)
            {
                room.SetDoorAngle(doorOpenAngle * doorCurve.Evaluate(t / doorOpenDuration));
                if (animator != null && speedHash != 0) animator.SetFloat(speedHash, 0f, AnimatorDamping, Time.deltaTime);
                yield return null;
            }
            room.SetDoorAngle(doorOpenAngle);

            // 5. Sale por la puerta hacia el pasillo.
            if (actor != null && exitPath != null)
            {
                foreach (Transform point in exitPath)
                    if (point != null) yield return WalkTo(actor, animator, speedHash, point.position);
            }
            yield return Idle(animator, speedHash, endDelay);

            routine = null;
            EndSequence();
            onFinished.Invoke();
            finished?.Invoke();
        }

        // Espera a que la cámara llegue a la vista de la puerta. El brain tarda algún fotograma en cambiar de cámara:
        // primero se espera a que la de la puerta sea la activa y después a que termine el blend.
        private IEnumerator WaitForBlend()
        {
            CinemachineBrain activeBrain = brain;
            if (activeBrain == null && CinemachineBrain.ActiveBrainCount > 0) activeBrain = CinemachineBrain.GetActiveBrain(0);
            yield return null;
            if (activeBrain == null) yield break;

            for (float waited = 0f; waited < MaxSwitchWait && activeBrain != null && !ReferenceEquals(activeBrain.ActiveVirtualCamera, doorCamera); waited += Time.unscaledDeltaTime)
                yield return null;
            for (float waited = 0f; waited < MaxBlendWait && activeBrain != null && activeBrain.IsBlending; waited += Time.unscaledDeltaTime)
                yield return null;
        }

        private static IEnumerator Wait(float seconds)
        {
            if (seconds > 0f) yield return new WaitForSeconds(seconds);
        }

        // ------------------------------------------------------------------ Personaje

        /// <summary>
        /// Instancia el prefab bajo un objeto inactivo para quitarle, antes de que despierten, los scripts de juego de
        /// la raíz (ChibiController, PlayerInteractor) y el CharacterController: aquí lo mueve la cinemática.
        /// </summary>
        private Transform SpawnActor(out Animator animator, out int speedHash)
        {
            animator = null;
            speedHash = 0;
            if (characterPrefab == null) return null;

            actorHolder = new GameObject("NewRunCinematic_Actor");
            actorHolder.SetActive(false);
            actorHolder.transform.SetParent(transform, false);

            GameObject actor = Instantiate(characterPrefab, actorHolder.transform);
            actor.name = characterPrefab.name;
            foreach (var behaviour in actor.GetComponents<MonoBehaviour>()) DestroyImmediate(behaviour);
            foreach (var body in actor.GetComponents<Collider>()) DestroyImmediate(body);

            Transform start = spawnPoint != null ? spawnPoint : transform;
            actor.transform.SetPositionAndRotation(start.position, Quaternion.Euler(0f, start.eulerAngles.y, 0f));
            actor.transform.localScale = characterPrefab.transform.localScale * characterScale;

            animator = actor.GetComponentInChildren<Animator>(true);
            if (animator != null)
            {
                if (animatorController != null) animator.runtimeAnimatorController = animatorController;
                animator.applyRootMotion = false;
            }

            actorHolder.SetActive(true);
            if (animator != null && HasParameter(animator, speedParameter, AnimatorControllerParameterType.Float))
            {
                speedHash = Animator.StringToHash(speedParameter);
                animator.SetFloat(speedHash, 0f);
            }
            return actor.transform;
        }

        // Anda en línea recta por el suelo hasta el punto, girándose hacia él.
        private IEnumerator WalkTo(Transform actor, Animator animator, int speedHash, Vector3 target)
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

                if (animator != null && speedHash != 0) animator.SetFloat(speedHash, walkingValue, AnimatorDamping, Time.deltaTime);
                yield return null;
            }
        }

        // Quieto durante unos segundos, bajando la velocidad del Animator con suavidad.
        private static IEnumerator Idle(Animator animator, int speedHash, float seconds)
        {
            if (animator != null && speedHash != 0) animator.SetFloat(speedHash, 0f, AnimatorDamping, Time.deltaTime);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                yield return null;
                if (animator != null && speedHash != 0) animator.SetFloat(speedHash, 0f, AnimatorDamping, Time.deltaTime);
            }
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
            DrawPoint(spawnPoint, ref previous);
            DrawPoint(doorPoint, ref previous);
            if (exitPath != null)
                foreach (Transform point in exitPath) DrawPoint(point, ref previous);
        }

        private static void DrawPoint(Transform point, ref Vector3? previous)
        {
            if (point == null) return;
            Gizmos.DrawWireSphere(point.position, 0.15f);
            if (previous.HasValue) Gizmos.DrawLine(previous.Value, point.position);
            previous = point.position;
        }
    }
}
