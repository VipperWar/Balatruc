using Balatruc.Presentation.Vfx;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;

namespace Balatruc.MainMenu
{
    // Va en cada objeto de la habitacion. RoomRaycaster le avisa de hover y click.
    // Si el objeto tiene ObjectOutline, el contorno pasa a su color de resaltado con el raton encima.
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
        private ObjectOutline outline;
        private bool outlineSearched;
        private string localizedLabel;

        // Primero el texto localizado; si no hay (o aun no ha cargado), displayName o el nombre del objeto.
        public string DisplayName =>
            !string.IsNullOrEmpty(localizedLabel) ? localizedLabel :
            string.IsNullOrEmpty(displayName) ? name.Replace("_lowpoly", "") : displayName;

        void Awake()
        {
            rend = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();

            if (!TryGetComponent<Collider>(out _)) AddFallbackCollider();
        }

        // Lo correcto es que el collider venga guardado en el prefab (Unity lo prepara al compilar).
        // Crearlo aquí solo funciona en el editor: en la build la malla no es legible (Read/Write desactivado en el FBX)
        // y, con static batching, ni siquiera es la original. En ese caso se usa una caja con el tamaño del objeto.
        private void AddFallbackCollider()
        {
            var filter = GetComponent<MeshFilter>();
            var mesh = filter != null ? filter.sharedMesh : null;
            bool canUseMesh = mesh != null && mesh.isReadable && !(rend != null && rend.isPartOfStaticBatch);
            if (canUseMesh)
            {
                gameObject.AddComponent<MeshCollider>();
                return;
            }

            Debug.LogWarning($"[InteractableObject] '{name}' no tiene collider guardado en el prefab y su malla no se puede leer " +
                             "en la build: se usa una caja aproximada. Añade un Mesh Collider al objeto en el prefab.", this);

            // Caja a partir de los límites en el mundo del renderer (válidos aunque la malla esté fusionada).
            var box = gameObject.AddComponent<BoxCollider>();
            if (rend == null) return;
            var bounds = rend.bounds;
            var scale = transform.lossyScale;
            box.center = transform.InverseTransformPoint(bounds.center);
            box.size = new Vector3(
                bounds.size.x / Mathf.Max(Mathf.Abs(scale.x), 0.0001f),
                bounds.size.y / Mathf.Max(Mathf.Abs(scale.y), 0.0001f),
                bounds.size.z / Mathf.Max(Mathf.Abs(scale.z), 0.0001f));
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

        // Se busca al usarlo: RoomRaycaster puede llamar antes del Awake de este objeto.
        private ObjectOutline Outline
        {
            get
            {
                if (!outlineSearched) { outline = GetComponent<ObjectOutline>(); outlineSearched = true; }
                return outline;
            }
        }

        /// <summary>Muestra u oculta el contorno (si lo tiene). RoomRaycaster lo oculta mientras el menu no se puede usar.</summary>
        public void SetOutlineVisible(bool visible)
        {
            if (Outline != null) Outline.Visible = visible;
        }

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

        // Aclara el objeto sin tocar el material compartido (los demas objetos no cambian) y resalta el contorno.
        private void SetHighlight(bool on)
        {
            if (Outline != null) Outline.Highlighted = on;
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
