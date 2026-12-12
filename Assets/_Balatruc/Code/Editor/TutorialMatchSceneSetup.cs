using System.Collections.Generic;
using Balatruc.Combat;
using Balatruc.Tutorial;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Crea o actualiza la escena <c>Assets/_Balatruc/Scenes/PartidaCartasTutorial.unity</c>
    /// a partir de <c>PartidaCartas.unity</c>, activando el modo guionizado, añadiendo
    /// <see cref="TutorialMatchController"/> y registrándola en Build Settings.
    /// </summary>
    public static class TutorialMatchSceneSetup
    {
        private const string BaseScenePath = "Assets/_Balatruc/Scenes/PartidaCartas.unity";
        private const string TutorialScenePath = "Assets/_Balatruc/Scenes/PartidaCartasTutorial.unity";

        [MenuItem("Balatruc/Tutorial/Crear o Actualizar Escena PartidaCartasTutorial")]
        public static void CreateOrUpdateTutorialScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BaseScenePath) == null)
            {
                Debug.LogError($"[TutorialMatchSceneSetup] No se encontró la escena base en '{BaseScenePath}'.");
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TutorialScenePath) != null)
            {
                AssetDatabase.DeleteAsset(TutorialScenePath);
            }

            if (!AssetDatabase.CopyAsset(BaseScenePath, TutorialScenePath))
            {
                Debug.LogError($"[TutorialMatchSceneSetup] No se pudo copiar '{BaseScenePath}' a '{TutorialScenePath}'.");
                return;
            }

            AssetDatabase.Refresh();

            Scene scene = EditorSceneManager.OpenScene(TutorialScenePath, OpenSceneMode.Single);

            PartidaCartasManager manager = Object.FindFirstObjectByType<PartidaCartasManager>(FindObjectsInactive.Include);
            if (manager == null)
            {
                Debug.LogError("[TutorialMatchSceneSetup] No se encontró PartidaCartasManager en la escena duplicada.");
                return;
            }

            // Activar modo guionizado externo y desactivar automatismos de partida libre
            var managerSo = new SerializedObject(manager);
            SerializedProperty modoGuionizadoProp = managerSo.FindProperty("_modoGuionizadoExterno");
            if (modoGuionizadoProp != null) modoGuionizadoProp.boolValue = true;
            SerializedProperty autoRivalProp = managerSo.FindProperty("_autoTurnoRival");
            if (autoRivalProp != null) autoRivalProp.boolValue = false;
            SerializedProperty autoSigManoProp = managerSo.FindProperty("_autoSiguienteMano");
            if (autoSigManoProp != null) autoSigManoProp.boolValue = false;
            SerializedProperty mostrarBotonesPruebaProp = managerSo.FindProperty("_mostrarBotonesPrueba");
            if (mostrarBotonesPruebaProp != null) mostrarBotonesPruebaProp.boolValue = false;
            managerSo.ApplyModifiedPropertiesWithoutUndo();

            // Dejar la mano y los Reyes limpios/ocultos en el estado inicial de la escena
            manager.LimpiarManoJugador();
            manager.LimpiarZonaJuegoCompleta();
            manager.OcultarYVaciarReyes();
            EditorUtility.SetDirty(manager);

            // Crear o recuperar el controlador del tutorial guionizado
            TutorialMatchController controller = Object.FindFirstObjectByType<TutorialMatchController>(FindObjectsInactive.Include);
            if (controller == null)
            {
                GameObject ctrlObj = new GameObject("[TutorialMatchController]");
                SceneManager.MoveGameObjectToScene(ctrlObj, scene);
                controller = ctrlObj.AddComponent<TutorialMatchController>();
            }

            var ctrlSo = new SerializedObject(controller);
            SerializedProperty matchRef = ctrlSo.FindProperty("_matchManager");
            if (matchRef != null) matchRef.objectReferenceValue = manager;
            SerializedProperty nombreRivalProp = ctrlSo.FindProperty("_nombreRival");
            if (nombreRivalProp != null) nombreRivalProp.stringValue = "Abuela";
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(controller);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, TutorialScenePath);

            EnsureSceneInBuildSettings(TutorialScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[TutorialMatchSceneSetup] Escena tutorial creada y registrada correctamente en '{TutorialScenePath}'.");
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == scenePath)
                {
                    scenes[i].enabled = true;
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
