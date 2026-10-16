using UnityEngine;
using UnityEngine.InputSystem;

namespace Balatruc.Map
{
    /// <summary>
    /// Movimiento del personaje en el plano; rotación solo en el eje Y.
    /// Andar con Move, correr manteniendo Sprint (Shift). La dirección es relativa a la cámara.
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

        public float CurrentSpeed => horizontalVelocity.magnitude;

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
            Vector2 input = moveAction != null ? moveAction.action.ReadValue<Vector2>() : Vector2.zero;
            input = Vector2.ClampMagnitude(input, 1f);
            bool sprinting = sprintAction != null && sprintAction.action.IsPressed();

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
