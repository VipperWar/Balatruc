using System.Collections.Generic;
using System.Linq;
using Balatruc.Presentation.Vfx;
using UnityEditor;
using UnityEngine;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Inspector de FogLayers: controla la niebla desde un solo sitio.
    ///   · Toda la niebla: densidad, velocidad y color propio de este objeto.
    ///   · Capas: una ficha por capa (encendida, altura, velocidad, tamaño del ruido y densidad), y añadir o quitar capas.
    ///   · Material: el material de la niebla dentro del inspector (cambia todos los objetos que lo usan).
    /// Todo con Deshacer. Los cambios se ven al momento en la escena.
    /// </summary>
    [CustomEditor(typeof(FogLayers))]
    public sealed class FogLayersEditor : Editor
    {
        private const string MaterialFoldoutKey = "Balatruc.FogLayersEditor.Material";
        private const float LayerSpacing = 0.4f; // altura extra de una capa nueva respecto a la anterior

        private SerializedProperty density, speed, overrideColor, color, layers;
        private readonly Dictionary<Material, Editor> materialEditors = new Dictionary<Material, Editor>();

        private void OnEnable()
        {
            density = serializedObject.FindProperty("density");
            speed = serializedObject.FindProperty("speed");
            overrideColor = serializedObject.FindProperty("overrideColor");
            color = serializedObject.FindProperty("color");
            layers = serializedObject.FindProperty("layers");
        }

        private void OnDisable()
        {
            foreach (var editor in materialEditors.Values)
                if (editor != null) DestroyImmediate(editor);
            materialEditors.Clear();
        }

        public override void OnInspectorGUI()
        {
            var fog = (FogLayers)target;
            var renderers = fog.FogRenderers();
            serializedObject.Update();

            DrawGlobal();
            EditorGUILayout.Space(8f);
            DrawLayers(fog, renderers);

            if (serializedObject.ApplyModifiedProperties()) fog.Apply();

            EditorGUILayout.Space(8f);
            DrawMaterials(fog, renderers);

            EditorGUILayout.Space(8f);
            DrawFooter(fog);
        }

        // ------------------------------------------------------------------ Toda la niebla

        private void DrawGlobal()
        {
            EditorGUILayout.LabelField("Toda la niebla", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(density, new GUIContent("Densidad ×", "Multiplica la densidad de todas las capas."));
            EditorGUILayout.PropertyField(speed, new GUIContent("Velocidad ×", "Multiplica la velocidad de todas las capas. 0 = quieta."));
            EditorGUILayout.PropertyField(overrideColor, new GUIContent("Color propio", "Usar otro color que el del material, solo aquí."));
            if (overrideColor.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(color, new GUIContent("Color"));
                EditorGUI.indentLevel--;
            }
        }

        // ------------------------------------------------------------------ Capas

        private void DrawLayers(FogLayers fog, List<Renderer> renderers)
        {
            EditorGUILayout.LabelField($"Capas ({renderers.Count})", EditorStyles.boldLabel);
            if (renderers.Count == 0)
            {
                EditorGUILayout.HelpBox("No hay capas: añade hijos con un material de SG_Niebla (por ejemplo, un Quad).", MessageType.Info);
                return;
            }

            // Una ficha por capa: si faltan, se crean copiando la última.
            while (layers.arraySize < renderers.Count)
            {
                layers.InsertArrayElementAtIndex(Mathf.Max(0, layers.arraySize - 1));
                if (layers.arraySize == 1) SetLayer(layers.GetArrayElementAtIndex(0), 1f, 1f, 1f);
            }

            for (int i = 0; i < renderers.Count; i++) DrawLayer(i, renderers[i]);

            if (layers.arraySize > renderers.Count)
            {
                EditorGUILayout.HelpBox($"Hay {layers.arraySize - renderers.Count} ajuste(s) de capa sin renderer.", MessageType.None);
                if (GUILayout.Button("Quitar ajustes sobrantes")) layers.arraySize = renderers.Count;
            }

            DrawAddRemove(fog, renderers);
        }

        private void DrawLayer(int index, Renderer r)
        {
            var layer = layers.GetArrayElementAtIndex(index);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginChangeCheck();
            bool on = EditorGUILayout.ToggleLeft($"{index + 1} · {r.name}", r.enabled, EditorStyles.boldLabel);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(r, on ? "Encender capa de niebla" : "Apagar capa de niebla");
                r.enabled = on;
            }
            if (GUILayout.Button(new GUIContent("Ver", "Seleccionar la capa en la jerarquía."), EditorStyles.miniButton, GUILayout.Width(40f)))
                EditorGUIUtility.PingObject(r.gameObject);
            EditorGUILayout.EndHorizontal();

            using (new EditorGUI.DisabledScope(!r.enabled))
            {
                var t = r.transform;
                EditorGUI.BeginChangeCheck();
                float height = EditorGUILayout.FloatField(new GUIContent("Altura (Y)", "Posición Y local de la capa."), t.localPosition.y);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(t, "Altura de la capa de niebla");
                    var p = t.localPosition;
                    t.localPosition = new Vector3(p.x, height, p.z);
                }

                Slider(layer.FindPropertyRelative("speed"), -3f, 3f, "Velocidad ×", "Negativo = en sentido contrario.");
                Slider(layer.FindPropertyRelative("noiseScale"), 0.1f, 5f, "Tamaño del ruido ×", "Más alto = manchas más pequeñas.");
                Slider(layer.FindPropertyRelative("density"), 0f, 2f, "Densidad ×", null);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawAddRemove(FogLayers fog, List<Renderer> renderers)
        {
            // Dentro de una instancia de prefab no se pueden quitar hijos del prefab: se hace en el propio prefab.
            bool inInstance = PrefabUtility.IsPartOfPrefabInstance(fog);
            if (inInstance)
                EditorGUILayout.HelpBox("Para añadir o quitar capas, abre el prefab (VFX_Niebla).", MessageType.None);

            using (new EditorGUI.DisabledScope(inInstance))
            {
                EditorGUILayout.BeginHorizontal();
                bool add = GUILayout.Button("Añadir capa");
                bool remove;
                using (new EditorGUI.DisabledScope(renderers.Count <= 1))
                    remove = GUILayout.Button("Quitar la última");
                EditorGUILayout.EndHorizontal();

                if (add || remove)
                {
                    if (add) AddLayer(renderers[renderers.Count - 1]);
                    else RemoveLayer(renderers[renderers.Count - 1]);
                    // La jerarquía ha cambiado: se guarda y se repinta el inspector desde cero.
                    serializedObject.ApplyModifiedProperties();
                    fog.Apply();
                    GUIUtility.ExitGUI();
                }
            }
        }

        private void AddLayer(Renderer last)
        {
            var copy = Instantiate(last.gameObject, last.transform.parent);
            copy.name = $"Fog_{last.transform.parent.childCount}";
            copy.transform.SetSiblingIndex(last.transform.GetSiblingIndex() + 1);
            copy.transform.localPosition = last.transform.localPosition + Vector3.up * LayerSpacing;
            Undo.RegisterCreatedObjectUndo(copy, "Añadir capa de niebla");

            int i = layers.arraySize;
            layers.InsertArrayElementAtIndex(Mathf.Max(0, i - 1)); // copia los ajustes de la última
        }

        private void RemoveLayer(Renderer last)
        {
            Undo.DestroyObjectImmediate(last.gameObject);
            if (layers.arraySize > 0) layers.arraySize--;
        }

        // ------------------------------------------------------------------ Material

        private void DrawMaterials(FogLayers fog, List<Renderer> renderers)
        {
            var materials = renderers.Where(r => r != null).Select(r => r.sharedMaterial).Where(m => m != null).Distinct().ToList();
            bool open = SessionState.GetBool(MaterialFoldoutKey, false);
            open = EditorGUILayout.Foldout(open, $"Material ({materials.Count})", true, EditorStyles.foldoutHeader);
            SessionState.SetBool(MaterialFoldoutKey, open);
            if (!open) return;

            EditorGUILayout.HelpBox("Cambia el material para todos los objetos que lo usan. Para cambiar solo este, usa «Toda la niebla» o las capas.",
                                    MessageType.Info);

            foreach (var material in materials)
            {
                materialEditors.TryGetValue(material, out var editor);
                CreateCachedEditor(material, null, ref editor);
                materialEditors[material] = editor;

                EditorGUI.BeginChangeCheck();
                editor.DrawHeader();
                editor.OnInspectorGUI();
                // Los valores de cada capa salen del material: se recalculan al cambiarlo.
                if (EditorGUI.EndChangeCheck()) fog.Apply();
            }
        }

        // ------------------------------------------------------------------ Pie

        private void DrawFooter(FogLayers fog)
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(new GUIContent("Aplicar", "Recalcula las capas (por si se ha cambiado el material desde otro sitio).")))
                fog.Apply();
            if (GUILayout.Button(new GUIContent("Restablecer", "Vuelve a los valores por defecto de toda la niebla y las capas.")))
            {
                Undo.RecordObject(fog, "Restablecer niebla");
                fog.ResetDefaults();
                EditorUtility.SetDirty(fog);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.HelpBox("Para ver moverse la niebla en la vista Scene, activa «Always Refresh» en el menú de efectos de la vista Scene.",
                                    MessageType.None);
        }

        // ------------------------------------------------------------------ Utilidades

        private static void Slider(SerializedProperty property, float min, float max, string label, string tooltip)
        {
            EditorGUILayout.Slider(property, min, max, new GUIContent(label, tooltip));
        }

        private static void SetLayer(SerializedProperty layer, float speed, float noiseScale, float density)
        {
            layer.FindPropertyRelative("speed").floatValue = speed;
            layer.FindPropertyRelative("noiseScale").floatValue = noiseScale;
            layer.FindPropertyRelative("density").floatValue = density;
        }
    }
}
