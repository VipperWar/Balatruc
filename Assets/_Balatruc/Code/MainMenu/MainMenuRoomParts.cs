using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Balatruc.MainMenu
{
    /// <summary>
    /// Va en la raíz del prefab de la habitación del menú (MainMenu_Room). Agrupa las piezas que el menú no enseña,
    /// porque la habitación se ve como una casa de muñecas: las dos paredes delanteras, la puerta y el pasillo.
    /// Al cargar las oculta todas. La cinemática de «Nueva expedición» hace crecer desde el suelo la pared de la
    /// puerta y, un poco después, el pasillo (RiseDoorSide), y abre la hoja (SetDoorAngle).
    /// Las piezas que crecen no pueden ser Batching Static: el montaje (Balatruc > Menú) les quita ese flag.
    /// Para hornear la luz con todo a la vista: menú ⋮ del componente > «Mostrar todo».
    /// </summary>
    public sealed class MainMenuRoomParts : MonoBehaviour
    {
        [Header("Piezas")]
        [Tooltip("Pared de la puerta con el marco y la hoja (Wall_Front_R, Door_Frame, Door_Leaf). Crecen juntas desde el suelo.")]
        [FormerlySerializedAs("doorSide")]
        [SerializeField] private GameObject[] doorWall = new GameObject[0];

        [Tooltip("Pasillo (Corridor_Shell, Corridor_Ceiling, Corridor_EndLight). Crece después de la pared.")]
        [SerializeField] private GameObject[] corridor = new GameObject[0];

        [Tooltip("Pared que queda entre la cámara de la cinemática y la habitación (Wall_Front_L). En el menú no se enseña nunca.")]
        [SerializeField] private GameObject[] cameraSide = new GameObject[0];

        [Tooltip("Hoja de la puerta (Door_Leaf). Su pivote está en las bisagras: se abre girando en Y.")]
        [SerializeField] private Transform doorLeaf;

        [Header("Aparición (crecen desde el suelo)")]
        [Tooltip("Segundos que tarda cada grupo en crecer.")]
        [SerializeField, Min(0.05f)] private float riseDuration = 0.75f;
        [Tooltip("Altura (0 = nada, 1 = entera) a lo largo de la animación. Pasarse de 1 y volver es el rebote del final.")]
        [SerializeField] private AnimationCurve riseCurve = DefaultRiseCurve();
        [Tooltip("Segundos que espera el pasillo desde que empieza a crecer la pared.")]
        [SerializeField, Min(0f)] private float corridorDelay = 0.3f;
        [Tooltip("Altura del suelo en el espacio de la habitación. Las piezas se escalan en Y desde aquí, así que nunca asoman por debajo.")]
        [SerializeField] private float floorHeight;

        private struct Rest
        {
            public Vector3 position;
            public Vector3 scale;
        }

        private readonly Dictionary<Transform, Rest> rest = new Dictionary<Transform, Rest>();
        private Quaternion closedRotation = Quaternion.identity;
        private bool closedRotationKnown;

        public Transform DoorLeaf => doorLeaf;

        /// <summary>Lo que tarda RiseDoorSide en total.</summary>
        public float RiseTime => corridorDelay + riseDuration;

        private void Awake()
        {
            RememberRest();
            SetDoorSideVisible(false);
            SetCameraSideVisible(false);
        }

        /// <summary>Enseña u oculta de golpe la pared de la puerta, la puerta y el pasillo, a su tamaño normal.</summary>
        public void SetDoorSideVisible(bool visible)
        {
            RememberRest();
            Apply(doorWall, 1f, visible);
            Apply(corridor, 1f, visible);
        }

        /// <summary>Enseña u oculta la pared delantera del lado de la cámara.</summary>
        public void SetCameraSideVisible(bool visible)
        {
            if (cameraSide == null) return;
            foreach (var go in cameraSide)
                if (go != null && go.activeSelf != visible) go.SetActive(visible);
        }

        /// <summary>
        /// La pared de la puerta crece desde el suelo y, tras corridorDelay, el pasillo. Es una corrutina: quien la
        /// llama hace «yield return room.RiseDoorSide()». La hoja queda cerrada y lista para SetDoorAngle.
        /// </summary>
        public IEnumerator RiseDoorSide()
        {
            RememberRest();
            SetDoorAngle(0f);
            Apply(corridor, 1f, false);

            float total = RiseTime;
            for (float t = 0f; t < total; t += Time.deltaTime)
            {
                Apply(doorWall, riseCurve.Evaluate(Mathf.Clamp01(t / riseDuration)), true);
                if (t >= corridorDelay) Apply(corridor, riseCurve.Evaluate(Mathf.Clamp01((t - corridorDelay) / riseDuration)), true);
                yield return null;
            }
            Apply(doorWall, 1f, true);
            Apply(corridor, 1f, true);
        }

        /// <summary>Gira la hoja sobre las bisagras. 0 = cerrada; el signo depende del lado de las bisagras.</summary>
        public void SetDoorAngle(float degrees)
        {
            if (doorLeaf == null) return;
            RememberRest();
            doorLeaf.localRotation = closedRotation * Quaternion.Euler(0f, degrees, 0f);
        }

        // Las piezas se guardan en el prefab a su tamaño y con la hoja cerrada: ese es el punto de partida.
        private void RememberRest()
        {
            if (!closedRotationKnown && doorLeaf != null)
            {
                closedRotation = doorLeaf.localRotation;
                closedRotationKnown = true;
            }
            Remember(doorWall);
            Remember(corridor);
        }

        private void Remember(GameObject[] group)
        {
            if (group == null) return;
            foreach (var go in group)
            {
                if (go == null || rest.ContainsKey(go.transform)) continue;
                rest[go.transform] = new Rest { position = go.transform.localPosition, scale = go.transform.localScale };
            }
        }

        // Escala en Y con el pivote en el suelo: la posición se corrige para que la base no se mueva.
        // (La hoja gira en Y, así que escalarla en Y no cambia cómo se abre.)
        private void Apply(GameObject[] group, float height, bool active)
        {
            if (group == null) return;
            float factor = Mathf.Max(height, 0.0001f);
            foreach (var go in group)
            {
                if (go == null) continue;
                if (rest.TryGetValue(go.transform, out Rest r))
                {
                    go.transform.localScale = new Vector3(r.scale.x, r.scale.y * factor, r.scale.z);
                    go.transform.localPosition = new Vector3(r.position.x, floorHeight + (r.position.y - floorHeight) * factor, r.position.z);
                }
                if (go.activeSelf != active) go.SetActive(active);
            }
        }

        // Sube rápido, se pasa un 7 %, baja un poco y se asienta.
        private static AnimationCurve DefaultRiseCurve() => new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 2.4f),
            new Keyframe(0.6f, 1.07f, 0f, 0f),
            new Keyframe(0.82f, 0.985f, 0f, 0f),
            new Keyframe(1f, 1f, 0f, 0f));

        // ------------------------------------------------------------------ Ayudas del editor

        [ContextMenu("Mostrar todo (para hornear la luz)")]
        private void ShowAllInEditor() => SetAllInEditor(true);

        [ContextMenu("Ocultar paredes, puerta y pasillo (vista del menú)")]
        private void HideAllInEditor() => SetAllInEditor(false);

        private void SetAllInEditor(bool visible)
        {
            var groups = new[] { doorWall, corridor, cameraSide };
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                foreach (var group in groups)
                    foreach (var go in group) if (go != null) UnityEditor.Undo.RecordObject(go, "Piezas de la habitación");
            }
#endif
            foreach (var group in groups)
                foreach (var go in group) if (go != null && go.activeSelf != visible) go.SetActive(visible);
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                foreach (var group in groups)
                    foreach (var go in group) if (go != null) UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(go);
            }
#endif
        }
    }
}
