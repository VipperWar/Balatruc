using Balatruc.Deck;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Balatruc.Map
{
    /// <summary>
    /// Movimiento del personaje en el plano; rotación solo en el eje Y.
    /// Andar con Move, correr manteniendo Sprint (Shift). La dirección es relativa a la cámara.
    /// InputLocked (diálogos, cambios de piso): ignora las teclas pero sigue frenando y animando, así que
    /// el personaje se detiene con suavidad en lugar de cortar la animación.
    /// En los pasillos (vista lateral), LockToLine lo ata a una línea: solo anda a lo largo de X y nunca en
    /// profundidad. En los pasillos norte/sur, W/S también recorren el pasillo.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class ChibiController : MonoBehaviour
    {
        private static readonly int SpeedParam = Animator.StringToHash("Speed");

        [Header("Input")]
        [Tooltip("Player/Move de InputSystem_Actions")]
        [SerializeField] private InputActionReference moveAction;
        [Tooltip("Player/Sprint de InputSystem_Actions (Shift)")]
        [SerializeField] private InputActionReference sprintAction;

        [Header("Movimiento")]
        [SerializeField, Min(0f)] private float walkSpeed = 2.5f;
        [SerializeField, Min(0f)] private float runSpeed = 5f;
        [Tooltip("Metros por segundo al cuadrado para llegar a la velocidad objetivo")]
        [SerializeField, Min(0.1f)] private float acceleration = 20f;
        [Tooltip("Grados por segundo")]
        [SerializeField, Min(0f)] private float turnSpeed = 720f;
        [SerializeField] private float gravity = -20f;

        [Header("Cámara")]
        [Tooltip("Si está vacío usa Camera.main. Las teclas se orientan según hacia dónde mira la cámara")]
        [SerializeField] private Transform cameraTransform;

        [Header("Animación")]
        [Tooltip("Opcional. Recibe Speed: 0 quieto, 0.5 andando, 1 corriendo")]
        [SerializeField] private Animator animator;
        [SerializeField, Min(0f)] private float animatorDamping = 0.1f;

        private CharacterController controller;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;

        // Pasillo: atado a la línea z = lineZ. verticalKeysAlongX: con qué signo W/S recorren el pasillo (0 = no lo mueven).
        private bool onLine;
        private float lineZ;
        private int verticalKeysAlongX;

        public float CurrentSpeed => horizontalVelocity.magnitude;

        /// <summary>true = ignora las teclas (frena y pasa a idle con la animación mezclada). Lo usa PlayerInteractor.</summary>
        public bool InputLocked { get; set; }
        private IMapNavigator transition;
        internal Vector3 MoveIntent { get; private set; }

        // El fundido no debe liberar el bloqueo de un diálogo ni conservar la inercia de entrada.
        internal void PauseForTransition(IMapNavigator owner)
        {
            transition = owner;
            ResetMotion();
        }

        /// <summary>true mientras está atado a la línea de un pasillo (LockToLine).</summary>
        public bool OnLine => onLine;

        /// <summary>
        /// Pasillo (vista lateral): solo se anda a lo largo de X, sobre la línea z = <paramref name="z"/>; si algo lo
        /// empuja de lado, vuelve a ella. A/D recorren el pasillo. W/S, según <paramref name="verticalKeysAlongX"/>:
        /// +1 = W avanza hacia +X y S hacia −X, −1 = al revés (pasillos norte/sur, para que la tecla que se lleva
        /// pulsada siga valiendo) y 0 = no hacen nada (pasillos este/oeste).
        /// </summary>
        public void LockToLine(float z, int verticalKeysAlongX)
        {
            onLine = true;
            lineZ = z;
            this.verticalKeysAlongX = System.Math.Sign(verticalKeysAlongX);
            horizontalVelocity.z = 0f;
        }

        /// <summary>Vuelve a moverse libre por el plano (al salir del pasillo).</summary>
        public void UnlockLine()
        {
            onLine = false;
            verticalKeysAlongX = 0;
        }

        /// <summary>Para tras un teletransporte: sin inercia ni caída acumulada (la animación se mezcla sola).</summary>
        public void ResetMotion()
        {
            MoveIntent = Vector3.zero;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void OnEnable()
        {
            moveAction?.action.Enable();
            sprintAction?.action.Enable();
        }

        private void OnDisable()
        {
            moveAction?.action.Disable();
            sprintAction?.action.Disable();
        }

        private void Update()
        {
            if (DeckManagementLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.IsActive)
            {
                MoveIntent = Vector3.zero;
                return;
            }
            Vector2 input = moveAction != null && !InputLocked ? moveAction.action.ReadValue<Vector2>() : Vector2.zero;
            bool sprinting = !InputLocked && sprintAction != null && sprintAction.action.IsPressed();
            Step(input, sprinting, Time.deltaTime);
        }

        // Un paso de movimiento con estas teclas (separado de la lectura del Input System).
        private void Step(Vector2 input, bool sprinting, float deltaTime)
        {
            if (transition != null && transition.IsTransitioning) return;
            transition = null;
            Vector3 direction;
            if (onLine)
            {
                // Pasillo: todo el input se queda en el eje del pasillo; nada en profundidad.
                float along = Mathf.Clamp(input.x + verticalKeysAlongX * input.y, -1f, 1f);
                input = new Vector2(along, 0f);
                direction = Mathf.Abs(along) > 0.0001f ? new Vector3(Mathf.Sign(along), 0f, 0f) : Vector3.zero;
                horizontalVelocity.z = 0f;
            }
            else
            {
                input = Vector2.ClampMagnitude(input, 1f);
                direction = ToWorldDirection(input);
            }

            float targetSpeed = (sprinting ? runSpeed : walkSpeed) * input.magnitude;
            MoveIntent = direction;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, direction * targetSpeed, acceleration * deltaTime);

            // Pegado al suelo mientras está apoyado; si no, cae.
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * deltaTime;

            Vector3 motion = horizontalVelocity;
            motion.y = verticalVelocity;
            controller.Move(motion * deltaTime);

            // Al chocar de refilón (un rival, una barrera) el CharacterController resbala de lado: se vuelve a la línea.
            if (onLine)
            {
                float drift = lineZ - transform.position.z;
                if (Mathf.Abs(drift) > 0.0005f) controller.Move(new Vector3(0f, 0f, drift));
            }

            if (direction.sqrMagnitude > 0.0001f)
            {
                Quaternion target = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * deltaTime);
            }

            if (animator != null)
                animator.SetFloat(SpeedParam, NormalizedSpeed(CurrentSpeed), animatorDamping, deltaTime);
        }

        // Proyecta el input sobre el plano XZ usando solo el giro en Y de la cámara.
        private Vector3 ToWorldDirection(Vector2 input)
        {
            if (input.sqrMagnitude < 0.0001f) return Vector3.zero;

            Quaternion yaw = cameraTransform != null
                ? Quaternion.Euler(0f, cameraTransform.eulerAngles.y, 0f)
                : Quaternion.identity;
            return (yaw * new Vector3(input.x, 0f, input.y)).normalized;
        }

        // 0 → quieto, 0.5 → walkSpeed, 1 → runSpeed. Pensado para un Blend Tree 1D.
        private float NormalizedSpeed(float speed)
        {
            if (speed <= walkSpeed) return walkSpeed > 0f ? 0.5f * speed / walkSpeed : 0f;
            float runRange = Mathf.Max(runSpeed - walkSpeed, 0.0001f);
            return Mathf.Clamp01(0.5f + 0.5f * (speed - walkSpeed) / runRange);
        }
    }
}
