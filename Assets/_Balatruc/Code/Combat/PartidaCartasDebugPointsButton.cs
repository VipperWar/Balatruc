using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Balatruc.Combat
{
    /// <summary>
    /// Botón temporal de pruebas en la escena <c>PartidaCartas</c> para sumar +15 puntos al jugador.
    ///
    /// PARA ELIMINARLO: basta con borrar este único archivo (<c>PartidaCartasDebugPointsButton.cs</c>).
    /// No modifica la escena ni deja referencias rotas.
    /// </summary>
    public static class PartidaCartasDebugPointsButton
    {
        private const string ButtonName = "DEBUG_Boton_Mas15Puntos";
        private const int PointsToAdd = 15;

        private static bool _subscribed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            if (_subscribed)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                _subscribed = false;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            if (!_subscribed)
            {
                SceneManager.sceneLoaded += OnSceneLoaded;
                _subscribed = true;
            }

            // Si se arranca directamente en PartidaCartas en el editor, crear el botón ya.
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                TryAttachToScene(SceneManager.GetSceneAt(i));
            }
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TryAttachToScene(scene);
        }

        private static void TryAttachToScene(Scene scene)
        {
            if (!scene.isLoaded || scene.name != PartidaCartasLauncher.SCENE_NAME)
                return;

            PartidaCartasManager manager = FindManagerInScene(scene);
            if (manager == null)
                return;

            Transform parent = ResolveUiParent(manager, scene);
            if (parent == null || parent.Find(ButtonName) != null)
                return;

            CreateButton(parent, manager);
        }

        private static PartidaCartasManager FindManagerInScene(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                PartidaCartasManager found = roots[i].GetComponentInChildren<PartidaCartasManager>(includeInactive: true);
                if (found != null)
                    return found;
            }
            return null;
        }

        private static Transform ResolveUiParent(PartidaCartasManager manager, Scene scene)
        {
            if (manager.ManoJugador != null && manager.ManoJugador.transform.parent != null)
                return manager.ManoJugador.transform.parent;

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Canvas canvas = roots[i].GetComponentInChildren<Canvas>(includeInactive: true);
                if (canvas != null)
                    return canvas.transform;
            }
            return null;
        }

        private static void CreateButton(Transform parent, PartidaCartasManager manager)
        {
            var buttonObj = new GameObject(
                ButtonName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button));
            buttonObj.transform.SetParent(parent, false);
            buttonObj.transform.SetAsLastSibling();

            RectTransform rt = buttonObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -24f);
            rt.sizeDelta = new Vector2(250f, 52f);
            rt.localScale = Vector3.one;

            Image bg = buttonObj.GetComponent<Image>();
            bg.color = new Color(0.82f, 0.45f, 0.12f, 0.95f);
            bg.raycastTarget = true;

            Button button = buttonObj.GetComponent<Button>();
            button.targetGraphic = bg;
            button.onClick.AddListener(() =>
            {
                if (manager != null)
                    manager.SumarPuntosJugadorPrueba(PointsToAdd);
            });

            var textObj = new GameObject(
                "Texto",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            textObj.transform.SetParent(buttonObj.transform, false);

            RectTransform textRt = textObj.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;
            textRt.localScale = Vector3.one;

            TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
            tmp.text = $"+{PointsToAdd} Puntos (TEST)";
            tmp.fontSize = 22f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
        }
    }
}
