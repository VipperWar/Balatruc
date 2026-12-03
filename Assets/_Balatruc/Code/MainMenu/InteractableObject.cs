using System.Collections.Generic;
using Balatruc.Presentation.Vfx;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;

namespace Balatruc.MainMenu
{
    /// <summary>
    /// Va en cada objeto de la habitacion. RoomRaycaster le avisa de hover y click.
    /// Si el objeto tiene ObjectOutline, el contorno pasa a su color de resaltado con el raton encima.
    /// Con ObjectParts (p. ej. la cama, que son varias piezas del FBX) el grupo es un solo objeto: se resaltan todas
    /// las piezas y el clic en cualquiera de ellas cuenta (RoomRaycaster lo busca con Under).
    /// </summary>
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

        // Colliders de las piezas sueltas (ObjectParts) → su objeto. Los propios se encuentran subiendo por la jerarquía.
        private static readonly Dictionary<Collider, InteractableObject> PartOwners = new Dictionary<Collider, InteractableObject>();

        private readonly List<Renderer> renderers = new List<Renderer>();
        private readonly List<Collider> partColliders = new List<Collider>();
        private MaterialPropertyBlock block;
        private ObjectOutline outline;
        private bool outlineSearched;
        private string localizedLabel;

        // Primero el texto localizado; si no hay (o aun no ha cargado), displayName o el nombre del objeto.
        public string DisplayName =>
            !string.IsNullOrEmpty(localizedLabel) ? localizedLabel :
            string.IsNullOrEmpty(displayName) ? name.Replace("_lowpoly", "") : displayName;

        /// <summary>El objeto interactuable al que pertenece un collider (el suyo o el de una de sus piezas), o null.</summary>
        public static InteractableObject Under(Collider collider)
        {
            if (collider == null) return null;
            var own = collider.GetComponentInParent<InteractableObject>();
            if (own != null) return own;
            return PartOwners.TryGetValue(collider, out var owner) && owner != null ? owner : null;
        }

        // Enter Play Mode sin domain reload: los estáticos sobreviven entre Play y Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => PartOwners.Clear();

        void Awake()
        {
            block = new MaterialPropertyBlock();
            if (TryGetComponent(out Renderer own)) renderers.Add(own);

            var parts = TryGetComponent(out ObjectParts group) ? group.Parts : null;
            if (parts == null || parts.Count == 0)
            {
                if (!TryGetComponent<Collider>(out _)) AddFallbackCollider(gameObject);
                return;
            }

            // Grupo: las piezas ponen la malla y el collider; el objeto del grupo no necesita ninguno.
            foreach (var part in parts)
            {
                if (part == null) continue;
                foreach (var r in part.GetComponentsInChildren<Renderer>(true))
                    if (!renderers.Contains(r)) renderers.Add(r);
                if (part.GetComponentInChildren<Collider>(true) == null) AddFallbackCollider(part);
                partColliders.AddRange(part.GetComponentsInChildren<Collider>(true));
            }
        }

        // Lo correcto es que el collider venga guardado en el prefab (Unity lo prepara al compilar).
        // Crearlo aquí solo funciona en el editor: en la build la malla no es legible (Read/Write desactivado en el FBX)
        // y, con static batching, ni siquiera es la original. En ese caso se usa una caja con el tamaño del objeto.
        private void AddFallbackCollider(GameObject target)
        {
            var rend = target.GetComponent<Renderer>();
            var filter = target.GetComponent<MeshFilter>();
            var mesh = filter != null ? filter.sharedMesh : null;
            bool canUseMesh = mesh != null && mesh.isReadable && !(rend != null && rend.isPartOfStaticBatch);
            if (canUseMesh)
            {
                target.AddComponent<MeshCollider>();
                return;
            }

            Debug.LogWarning($"[InteractableObject] '{target.name}' no tiene collider guardado en el prefab y su malla no se puede leer " +
                             "en la build: se usa una caja aproximada. Añade un Mesh Collider al objeto en el prefab.", this);

            // Sin malla ni renderer no hay de dónde sacar el tamaño: mejor sin collider que con una caja en cualquier sitio.
            if (rend == null) return;

            // Caja a partir de los límites en el mundo del renderer (válidos aunque la malla esté fusionada).
            var box = target.AddComponent<BoxCollider>();
            var bounds = rend.bounds;
            var scale = target.transform.lossyScale;
            box.center = target.transform.InverseTransformPoint(bounds.center);
            box.size = new Vector3(
                bounds.size.x / Mathf.Max(Mathf.Abs(scale.x), 0.0001f),
                bounds.size.y / Mathf.Max(Mathf.Abs(scale.y), 0.0001f),
                bounds.size.z / Mathf.Max(Mathf.Abs(scale.z), 0.0001f));
        }

        void OnEnable()
        {
            if (label != null && !label.IsEmpty) label.StringChanged += OnLabelChanged;
            foreach (var c in partColliders)
                if (c != null) PartOwners[c] = this;
        }

        void OnDisable()
        {
            if (label != null) label.StringChanged -= OnLabelChanged;
            foreach (var c in partColliders)
                if (c != null && PartOwners.TryGetValue(c, out var owner) && owner == this) PartOwners.Remove(c);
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

        // Aclara el objeto (y sus piezas) sin tocar el material compartido (los demas objetos no cambian) y resalta el contorno.
        private void SetHighlight(bool on)
        {
            if (Outline != null) Outline.Highlighted = on;
            if (!useHighlight) return;

            foreach (var rend in renderers)
            {
                if (rend == null) continue;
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
}
