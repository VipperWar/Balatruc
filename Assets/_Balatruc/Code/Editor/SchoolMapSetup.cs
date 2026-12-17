using System.Linq;
using System.Text;
using Balatruc.Map;
using Balatruc.Presentation.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Trae a Map las salas y los pasillos del colegio tal y como están montados en Sandbox_Map: los catálogos (aula, patio,
    /// pasillo interior y camino exterior), el encuadre de las cámaras de sala y de pasillo, con el que se diseñaron los
    /// modelos, y la intensidad de la luz principal. No toca nada más de Map. Se puede repetir: si ya es igual, no guarda.
    /// </summary>
    public static class SchoolMapSetup
    {
        private const string MapPath = "Assets/_Balatruc/Scenes/Map.unity";
        private const string SandboxPath = "Assets/_Balatruc/Scenes/_Sandbox/Sandbox_Map.unity";

        [MenuItem("Balatruc/Mapa/Traer las salas del colegio de Sandbox_Map a Map")]
        private static void RunFromMenu() => Debug.Log("[SchoolMapSetup] " + Run());

        public static string Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "Sal de Play primero.";
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return "Cancelado.";

            var open = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var map = EditorSceneManager.OpenScene(MapPath, OpenSceneMode.Single);
                var sandbox = EditorSceneManager.OpenScene(SandboxPath, OpenSceneMode.Additive);
                var log = new StringBuilder();
                bool changed = Copy(Find<MapBuilder>(sandbox), Find<MapBuilder>(map), log, "catalog", "corridorCatalog");
                changed |= Copy(Find<RoomCamera>(sandbox), Find<RoomCamera>(map), log,
                    "pitch", "distance", "orthographic", "visibleWidth", "margin", "offset", "hideCameraSideWall");
                changed |= Copy(Find<CorridorCamera>(sandbox), Find<CorridorCamera>(map), log,
                    "pitch", "distance", "orthographic", "fieldOfView", "visibleWidth", "offset", "smoothing");
                changed |= Copy(Find<RoomCamera>(sandbox).GetComponent<Camera>(), Find<RoomCamera>(map).GetComponent<Camera>(), log,
                    "orthographic", "field of view");
                changed |= Copy(Sun(sandbox), Sun(map), log, "m_Intensity");
                if (!changed) return "Map ya tenía las salas del colegio.";
                EditorSceneManager.MarkSceneDirty(map);
                EditorSceneManager.SaveScene(map);
                return "Map actualizada:" + log;
            }
            finally
            {
                if (open.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(open);
            }
        }

        private static T Find<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).First();

        private static Light Sun(Scene scene) =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Light>())
                 .First(light => light.type == LightType.Directional && !light.GetComponent<CorridorRimLight>());

        private static bool Copy(Component from, Component to, StringBuilder log, params string[] properties)
        {
            var source = new SerializedObject(from);
            var target = new SerializedObject(to);
            foreach (string name in properties)
            {
                var property = source.FindProperty(name);
                if (SerializedProperty.DataEquals(property, target.FindProperty(name))) continue;
                target.CopyFromSerializedProperty(property);
                log.Append(' ').Append(to.GetType().Name).Append('.').Append(name);
            }
            return target.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
