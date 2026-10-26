using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Balatruc.Run
{
    /// <summary>
    /// Arranque: carga MainMenu y después Map en modo aditivo. Vive en Boot, que no se descarga nunca.
    /// StartRun: empieza la run (RunManager genera el piso 0), descarga MainMenu y carga Map encima de Boot.
    /// ContinueRun: carga la partida guardada y hace lo mismo; MapBuilder reconstruye el piso desde RunState.
    /// AbandonRun / SaveAndQuit: los botones del menú de pausa.
    /// </summary>
    public sealed class Bootstrapper : MonoBehaviour
    {
        public static Bootstrapper Instance { get; private set; }

        [SerializeField] private RunManager runManager;
        [SerializeField] private string mainMenuScene = "MainMenu";
        [SerializeField] private string mapScene = "Map";
        [SerializeField] private string combatScene = "Combat";

        public bool IsBusy { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            if (runManager == null) runManager = GetComponent<RunManager>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            // Si se abrió Boot solo, carga el menú. Si ya hay otra escena abierta (pruebas en el editor), no toca nada.
            if (!IsLoaded(mainMenuScene) && !IsLoaded(mapScene)) StartCoroutine(Load(mainMenuScene));
        }

        /// <summary>Empieza una run nueva y pasa del menú al mapa. Sin semilla, se crea una nueva.</summary>
        public void StartRun(int? seed = null)
        {
            if (IsBusy) return;
            if (runManager == null) { Debug.LogError("[Bootstrapper] Falta el RunManager.", this); return; }
            StartCoroutine(StartRunRoutine(seed));
        }

        /// <summary>Continúa la partida guardada. false si no hay o está dañada (no cambia de escena).</summary>
        public bool ContinueRun()
        {
            if (IsBusy || runManager == null) return false;
            if (!runManager.TryContinue()) return false;
            StartCoroutine(EnterMapRoutine());
            return true;
        }

        /// <summary>Abandona la run (borra la partida guardada) y vuelve al menú.</summary>
        public void AbandonRun()
        {
            if (IsBusy) return;
            Time.timeScale = 1f;
            if (runManager != null) runManager.Abandon();
            ReturnToMenu();
        }

        /// <summary>Guarda y cierra el juego. false si no se ha podido guardar (no se cierra).</summary>
        public bool SaveAndQuit()
        {
            if (runManager != null && !runManager.Save()) return false;
            Quit();
            return true;
        }

        public static void Quit()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private IEnumerator EnterMapRoutine()
        {
            IsBusy = true;
            yield return Unload(mainMenuScene);
            yield return Load(mapScene);
            IsBusy = false;
        }

        /// <summary>Vuelve al menú: descarga Combat y Map y carga MainMenu.</summary>
        public void ReturnToMenu()
        {
            if (!IsBusy) StartCoroutine(ReturnToMenuRoutine());
        }

        private IEnumerator StartRunRoutine(int? seed)
        {
            IsBusy = true;
            runManager.StartNewRun(seed);  // el piso 0 queda en RunState antes de cargar Map
            yield return Unload(mainMenuScene);
            yield return Load(mapScene);
            IsBusy = false;
        }

        private IEnumerator ReturnToMenuRoutine()
        {
            IsBusy = true;
            yield return Unload(combatScene);
            yield return Unload(mapScene);
            yield return Load(mainMenuScene);
            IsBusy = false;
        }

        private static bool IsLoaded(string scene) => SceneManager.GetSceneByName(scene).isLoaded;

        private static IEnumerator Load(string scene)
        {
            if (!IsLoaded(scene)) yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(scene)); // su iluminación y su cielo
        }

        private static IEnumerator Unload(string scene)
        {
            if (IsLoaded(scene)) yield return SceneManager.UnloadSceneAsync(scene);
        }

        /// <summary>Lo usan las herramientas de editor al preparar Boot.</summary>
        public void SetUp(RunManager manager) => runManager = manager;
    }
}
