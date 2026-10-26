using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;

namespace Balatruc.MainMenu
{
    // Va en cada objeto de la habitacion. RoomRaycaster le avisa de hover y click.
    public class InteractableObject : MonoBehaviour
    {
        [Tooltip("Vacio = nombre del objeto sin \"_lowpoly\". Menu ⋮ > \"Nombre automatico\" lo rellena")]
        [SerializeField] private string displayName;

        [Tooltip("Texto localizado (tabla UI). Si esta vacio, se usa Display Name.")]
        [SerializeField] private LocalizedString label;

        [SerializeField] private bool useHighlight = true;

        [SerializeField, ColorUsage(false, true)]
        private Color highlightColor = new Color(1.5f, 1.5f, 1.3f, 1f);

        [Header("Eventos")]
        public UnityEvent onClick = new UnityEvent();
        public UnityEvent onHoverEnter = new UnityEvent();
        public UnityEvent onHoverExit = new UnityEvent();

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private Renderer rend;
        private MaterialPropertyBlock block;
        private string localizedLabel;

        // Primero el texto localizado; si no hay (o aun no ha cargado), displayName o el nombre del objeto.
        public string DisplayName =>
            !string.IsNullOrEmpty(localizedLabel) ? localizedLabel :
            string.IsNullOrEmpty(displayName) ? name.Replace("_lowpoly", "") : displayName;

        void Awake()
        {
            rend = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();

            if (!TryGetComponent<Collider>(out _)) gameObject.AddComponent<MeshCollider>();
        }

        void OnEnable()
        {
            if (label != null && !label.IsEmpty) label.StringChanged += OnLabelChanged;
        }

        void OnDisable()
        {
            if (label != null) label.StringChanged -= OnLabelChanged;
        }

        private void OnLabelChanged(string value) => localizedLabel = value;

        public void HoverEnter()
        {
            SetHighlight(true);
            onHoverEnter.Invoke();
        }

        public void HoverExit()
        {
            SetHighlight(false);
            onHoverExit.Invoke();
        }

        [ContextMenu("Probar click")]
        public void Click()
        {
            Debug.Log($"Click en {DisplayName}");
            onClick.Invoke();
        }

        [ContextMenu("Nombre automatico")]
        private void ResetName()
        {
#if UNITY_EDITOR
            UnityEditor.Undo.RecordObject(this, "Nombre automatico");
#endif
            displayName = name.Replace("_lowpoly", "");
        }

        // Aclara el objeto sin tocar el material compartido (los demas objetos no cambian).
        private void SetHighlight(bool on)
        {
            if (rend == null || !useHighlight) return;

            if (on)
            {
                rend.GetPropertyBlock(block);
                block.SetColor(BaseColor, highlightColor);
                rend.SetPropertyBlock(block);
            }
            else
            {
                rend.SetPropertyBlock(null);
            }
        }
    }
}
