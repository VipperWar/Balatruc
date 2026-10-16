using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Balatruc.MainMenu
{
    // Flujo del menu principal: "Haz clic en la pantalla" -> menu activo -> etiqueta al pasar el raton.
    public class MainMenuController : MonoBehaviour
    {
        [Header("Referencias")]
        [Tooltip("Arrastra aqui la Main Camera (la que tiene RoomRaycaster)")]
        [SerializeField] private RoomRaycaster raycaster;
        [SerializeField] private Text hintText;
        [SerializeField] private Text hoverLabel;

        [Header("Textos")]
        [SerializeField] private string introMessage = "Haz clic en la pantalla";
        [SerializeField] private string menuMessage = "Selecciona el laptop para iniciar partida";
        [SerializeField] private Vector2 labelOffset = new Vector2(24f, -24f);

        [Header("Partida")]
        [Tooltip("Nombre exacto de la escena (debe estar en Build Profiles)")]
        [SerializeField] private string gameScene;

        private bool started;

        void Awake()
        {
            if (hintText == null || hoverLabel == null) CreateUI();
        }

        void Start()
        {
            if (raycaster == null)
            {
                Debug.LogError("MainMenuController: falta asignar el RoomRaycaster.", this);
                enabled = false;
                return;
            }

            raycaster.enabled = false;
            raycaster.HoverChanged += OnHoverChanged;
            hintText.text = introMessage;
            hoverLabel.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (raycaster != null) raycaster.HoverChanged -= OnHoverChanged;
        }

        void Update()
        {
            if (Mouse.current == null) return;

            if (!started)
            {
                SetAlpha(hintText, 0.55f + 0.45f * Mathf.Sin(Time.time * 3f));
                if (Mouse.current.leftButton.wasPressedThisFrame) StartCoroutine(EnterMenu());
                return;
            }

            if (hoverLabel.gameObject.activeSelf)
                hoverLabel.rectTransform.position = Mouse.current.position.ReadValue() + labelOffset;
        }

        // Espera un frame para que el mismo clic no seleccione ya un objeto.
        private IEnumerator EnterMenu()
        {
            started = true;
            hintText.text = menuMessage;
            SetAlpha(hintText, 1f);
            yield return null;
            raycaster.enabled = true;
        }

        private void OnHoverChanged(InteractableObject obj)
        {
            hoverLabel.gameObject.SetActive(obj != null);
            if (obj != null) hoverLabel.text = obj.DisplayName;
        }

        // Asignalo al On Click del laptop.
        public void StartGame()
        {
            if (string.IsNullOrEmpty(gameScene))
            {
                Debug.LogWarning("MainMenuController: no hay escena de partida asignada.");
                return;
            }
            SceneManager.LoadScene(gameScene);
        }

        private static void SetAlpha(Text text, float alpha)
        {
            Color c = text.color;
            c.a = alpha;
            text.color = c;
        }

        // Crea un Canvas con los dos textos. Usalo en el editor (menu ⋮ del componente) para poder editarlos luego a mano.
        [ContextMenu("Crear UI del menu")]
        private void CreateUI()
        {
            if (hintText != null && hoverLabel != null) return;

            var canvasGo = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            hintText = CreateText(canvasGo.transform, "Hint", 48, new Vector2(0.5f, 0f), new Vector2(0f, 90f), TextAnchor.MiddleCenter);
            hoverLabel = CreateText(canvasGo.transform, "HoverLabel", 34, new Vector2(0f, 1f), Vector2.zero, TextAnchor.UpperLeft);
            hintText.text = introMessage;

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.Undo.RegisterCreatedObjectUndo(canvasGo, "Crear UI del menu");
                UnityEditor.EditorUtility.SetDirty(this);
            }
#endif
        }

        private static Text CreateText(Transform parent, string name, int size, Vector2 anchor, Vector2 position, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(parent, false);

            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(1200f, 80f);

            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;

            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.7f);
            outline.effectDistance = new Vector2(2f, -2f);
            return text;
        }
    }
}
