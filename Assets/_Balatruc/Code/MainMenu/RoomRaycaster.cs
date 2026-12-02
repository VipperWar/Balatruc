using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Balatruc.MainMenu
{
    /// <summary>
    /// Va en la Main Camera. Lanza un rayo desde el raton y avisa al objeto que toca (tambien si toca una pieza
    /// suelta de un grupo, como la cama: InteractableObject.Under).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class RoomRaycaster : MonoBehaviour
    {
        [Header("Habitacion")]
        [Tooltip("Arrastra aqui isometric_room_unity desde la Hierarchy")]
        [SerializeField] private Transform room;

        [Tooltip("Nombres de hijos que no seran interactuables")]
        [SerializeField] private List<string> excluded = new List<string> { "room_lowpoly", "ray_lowpoly" };

        [Header("Contorno")]
        [Tooltip("Ocultar el contorno de los objetos (ObjectOutline) mientras este componente esta desactivado: " +
                 "antes de entrar al menu, con Opciones abiertas y en la cinematica.")]
        [SerializeField] private bool outlinesOnlyWhileActive = true;

        [Header("Raycast")]
        [SerializeField] private LayerMask layers = ~0;
        [SerializeField, Min(0.1f)] private float maxDistance = 100f;

        private InteractableObject current;

        // Avisa cuando cambia el objeto bajo el raton (null = ninguno).
        public event Action<InteractableObject> HoverChanged;

        public InteractableObject Current => current;

        private Camera cam;

        void Awake()
        {
            cam = GetComponent<Camera>();
        }

        void OnEnable()
        {
            SetOutlinesVisible(true);
        }

        void OnDisable()
        {
            SetCurrent(null);
            SetOutlinesVisible(false);
        }

        private void SetOutlinesVisible(bool visible)
        {
            if (!outlinesOnlyWhileActive) return;

            var objects = room != null
                ? room.GetComponentsInChildren<InteractableObject>(true)
                : FindObjectsByType<InteractableObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (InteractableObject o in objects)
                if (o != null) o.SetOutlineVisible(visible);
        }

        void Update()
        {
            if (Mouse.current == null) return;

            InteractableObject hit = null;
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (!overUI)
            {
                Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
                if (Physics.Raycast(ray, out RaycastHit info, maxDistance, layers))
                    hit = InteractableObject.Under(info.collider);
            }

            SetCurrent(hit);

            // Con el clic derecho pulsado se esta rotando la camara: no seleccionar nada.
            if (current != null && Mouse.current.leftButton.wasPressedThisFrame && !Mouse.current.rightButton.isPressed)
                current.Click();
        }

        private void SetCurrent(InteractableObject hit)
        {
            if (hit == current) return;

            if (current != null) current.HoverExit();
            current = hit;
            if (current != null) current.HoverEnter();
            HoverChanged?.Invoke(current);
        }

        // Anade MeshCollider + InteractableObject a cada hijo con malla (menos los excluidos).
        // Para un menu es mas comodo anadir InteractableObject a mano solo a las opciones.
        [ContextMenu("Configurar objetos de la habitacion")]
        public void SetupChildren()
        {
            if (room == null)
            {
                Debug.LogWarning("RoomRaycaster: asigna la habitacion primero.", this);
                return;
            }

            foreach (MeshRenderer r in room.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (excluded.Contains(r.name)) continue;

                GameObject go = r.gameObject;
                if (!go.TryGetComponent<Collider>(out _)) Add<MeshCollider>(go);
                if (!go.TryGetComponent<InteractableObject>(out _)) Add<InteractableObject>(go);
            }
        }

        // Resumen de los objetos interactuables en la consola.
        [ContextMenu("Listar objetos interactuables")]
        private void LogObjects()
        {
            if (room == null) return;

            foreach (InteractableObject o in room.GetComponentsInChildren<InteractableObject>(true))
                Debug.Log($"{o.DisplayName}  (OnClick: {o.onClick.GetPersistentEventCount()})", o);
        }

        private static void Add<T>(GameObject go) where T : Component
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.Undo.AddComponent<T>(go);
                return;
            }
#endif
            go.AddComponent<T>();
        }
    }
}
