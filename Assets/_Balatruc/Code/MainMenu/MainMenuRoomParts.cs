using UnityEngine;

namespace Balatruc.MainMenu
{
    /// <summary>
    /// Va en la raíz del prefab de la habitación del menú (MainMenu_Room). Agrupa las piezas que el menú no enseña,
    /// porque la habitación se ve como una casa de muñecas: las dos paredes delanteras, la puerta y el pasillo.
    /// Al cargar las oculta todas. La cinemática de «Nueva expedición» enseña el lado de la puerta y abre la hoja.
    /// Para hornear la luz con todo a la vista: menú ⋮ del componente > «Mostrar todo».
    /// </summary>
    public sealed class MainMenuRoomParts : MonoBehaviour
    {
        [Tooltip("Pared de la puerta, puerta y pasillo (Wall_Front_R, Door_Frame, Door_Leaf, Corridor_*). Aparecen en la cinemática.")]
        [SerializeField] private GameObject[] doorSide = new GameObject[0];

        [Tooltip("Pared que queda entre la cámara de la cinemática y la habitación (Wall_Front_L). En el menú no se enseña nunca.")]
        [SerializeField] private GameObject[] cameraSide = new GameObject[0];

        [Tooltip("Hoja de la puerta (Door_Leaf). Su pivote está en las bisagras: se abre girando en Y.")]
        [SerializeField] private Transform doorLeaf;

        private Quaternion closedRotation = Quaternion.identity;
        private bool closedRotationKnown;

        public Transform DoorLeaf => doorLeaf;

        private void Awake()
        {
            RememberClosedRotation();
            SetDoorSideVisible(false);
            SetCameraSideVisible(false);
        }

        /// <summary>Enseña u oculta la pared de la puerta, la puerta y el pasillo.</summary>
        public void SetDoorSideVisible(bool visible) => SetActive(doorSide, visible);

        /// <summary>Enseña u oculta la pared delantera del lado de la cámara.</summary>
        public void SetCameraSideVisible(bool visible) => SetActive(cameraSide, visible);

        /// <summary>Gira la hoja sobre las bisagras. 0 = cerrada; el signo depende del lado de las bisagras.</summary>
        public void SetDoorAngle(float degrees)
        {
            if (doorLeaf == null) return;
            RememberClosedRotation();
            doorLeaf.localRotation = closedRotation * Quaternion.Euler(0f, degrees, 0f);
        }

        // La hoja se guarda cerrada en el prefab: esa rotación es el punto de partida.
        private void RememberClosedRotation()
        {
            if (closedRotationKnown || doorLeaf == null) return;
            closedRotation = doorLeaf.localRotation;
            closedRotationKnown = true;
        }

        private static void SetActive(GameObject[] objects, bool active)
        {
            if (objects == null) return;
            foreach (var go in objects)
                if (go != null && go.activeSelf != active) go.SetActive(active);
        }

        // ------------------------------------------------------------------ Ayudas del editor

        [ContextMenu("Mostrar todo (para hornear la luz)")]
        private void ShowAllInEditor() => SetAllInEditor(true);

        [ContextMenu("Ocultar paredes, puerta y pasillo (vista del menú)")]
        private void HideAllInEditor() => SetAllInEditor(false);

        private void SetAllInEditor(bool visible)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                foreach (var go in doorSide) if (go != null) UnityEditor.Undo.RecordObject(go, "Piezas de la habitación");
                foreach (var go in cameraSide) if (go != null) UnityEditor.Undo.RecordObject(go, "Piezas de la habitación");
            }
#endif
            SetDoorSideVisible(visible);
            SetCameraSideVisible(visible);
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                foreach (var go in doorSide) if (go != null) UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(go);
                foreach (var go in cameraSide) if (go != null) UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(go);
            }
#endif
        }
    }
}
