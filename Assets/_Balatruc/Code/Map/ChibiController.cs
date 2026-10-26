using UnityEngine;
using UnityEngine.InputSystem;

namespace Balatruc.Map
{
    /// <summary>
    /// Movimiento del personaje en el plano; rotación solo en el eje Y.
    /// Andar con Move, correr manteniendo Sprint (Shift). La dirección es relativa a la cámara.
    /// InputLocked (diálogos, cambios de piso): ignora las teclas pero sigue frenando y animando, así que
    /// el personaje se detiene con suavidad en lugar de cortar la animación.
    /// En los pasillos norte/sur, SetVerticalKeysAlongX hace que W/S recorran el pasillo (eje X).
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

        private int verticalKeysAlongX;

        public float CurrentSpeed => horizontalVelocity.magnitude;

        /// <summary>true = ignora las teclas (frena y pasa a idle con la animación mezclada). Lo usa PlayerInteractor.</summary>
        public bool InputLocked { get; set; }

        /// <summary>
        /// Pasillos norte/sur: +1 = W avanza hacia +X y S hacia −X; −1 = al revés; 0 = normal.
        /// A/D siguen moviendo en X. Mientras está activo, W/S no mueven en profundidad.
        /// </summary>
        public void SetVerticalKeysAlongX(int sign) => verticalKeysAlongX = System.Math.Sign(sign);

        /// <summary>Para tras un teletransporte: sin inercia ni caída acumulada (la animación se mezcla sola).</summary>
        public void ResetMotion()
        {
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
            Vector2 input = moveAction != null && !InputLocked ? moveAction.action.ReadValue<Vector2>() : Vector2.zero;
            if (verticalKeysAlongX != 0) input = new Vector2(Mathf.Clamp(input.x + verticalKeysAlongX * input.y, -1f, 1f), 0f);
            input = Vector2.ClampMagnitude(input, 1f);
            bool sprinting = !InputLocked && sprintAction != null && sprintAction.action.IsPressed();

            Vector3 direction = ToWorldDirection(input);
            float targetSpeed = (sprinting ? runSpeed : walkSpeed) * input.magnitude;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, direction * targetSpeed, acceleration * Time.deltaTime);

            // Pegado al suelo mientras está apoyado; si no, cae.
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;

            Vector3 motion = horizontalVelocity;
            motion.y = verticalVelocity;
            controller.Move(motion * Time.deltaTime);

            if (direction.sqrMagnitude > 0.0001f)
            {
                Quaternion target = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
            }

            if (animator != null)
                animator.SetFloat(SpeedParam, NormalizedSpeed(CurrentSpeed), animatorDamping, Time.deltaTime);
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
