using System.Collections.Generic;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Balatruc.Presentation.Vfx
{
    /// <summary>
    /// Contorno de color alrededor de un objeto 3D, para que se vea que se puede usar. El color se elige en el
    /// inspector (uno en reposo y otro al resaltarlo, p. ej. al pasar el ratón) y se ve al momento, también sin Play.
    /// Es un efecto de pantalla: el grosor va en píxeles (a 1080p; escala con la resolución), no se ve encima de lo que
    /// tape al objeto, y no necesita materiales ni tocar el URP Renderer. Lo pinta ObjectOutlinePass, que se
    /// añade solo a cada cámara mientras haya algún contorno activo. Dibuja el Renderer del objeto y, si se marca,
    /// los de sus hijos (MeshRenderer y SkinnedMeshRenderer), y también los de sus piezas sueltas (ObjectParts).
    /// En juego respeta Opciones > Accesibilidad > Resaltar objetos interactuables (GameplaySettings.HighlightInteractables).
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class ObjectOutline : MonoBehaviour
    {
        /// <summary>Igual que OUTLINE_WIDTH_SCALE en el shader: el grosor va en el alfa de la máscara dividido por esto.</summary>
        internal const float WidthScale = 64f;

        /// <summary>Grosor máximo en el inspector. Cada píxel de más es una vuelta más del bucle del shader.</summary>
        public const float MaxWidth = 10f;

        internal const string ShaderName = "Hidden/Balatruc/ObjectOutline";

        [Header("En reposo")]
        [Tooltip("Color del contorno.")]
        [SerializeField, ColorUsage(false)] private Color color = new Color(1f, 0.83f, 0.35f);

        [Tooltip("Grosor en píxeles a 1080p.")]
        [SerializeField, Range(0.5f, MaxWidth)] private float width = 2.5f;

        [Tooltip("Desactivado = el contorno solo aparece al resaltar el objeto.")]
        [SerializeField] private bool showWhenIdle = true;

        [Header("Resaltado (al pasar el ratón)")]
        [Tooltip("Color del contorno mientras el objeto está resaltado.")]
        [SerializeField, ColorUsage(false)] private Color highlightColor = Color.white;

        [Tooltip("Grosor en píxeles a 1080p mientras el objeto está resaltado.")]
        [SerializeField, Range(0.5f, MaxWidth)] private float highlightWidth = 4f;

        [Header("Objetos")]
        [Tooltip("Incluir los renderers de los hijos. Si cambian los hijos en juego, llama a RefreshRenderers().")]
        [SerializeField] private bool includeChildren = true;

        [Tooltip("Ocultarlo si en Opciones > Accesibilidad se desactiva «Resaltar objetos interactuables». " +
                 "En el editor sin Play se ve siempre.")]
        [SerializeField] private bool followAccessibilityOption = true;

        // Se rellena solo (Reset / OnValidate). Al estar referenciado, el shader entra en la build.
        [SerializeField, HideInInspector] private Shader shader;

        private static readonly List<ObjectOutline> Active = new List<ObjectOutline>();
        private static ObjectOutlinePass pass;
        private static bool subscribed;
        private static bool optionEnabled = true;

        private readonly List<Renderer> renderers = new List<Renderer>();
        private readonly List<int> submeshCounts = new List<int>();
        private bool visible = true;

        /// <summary>Color en reposo. Se puede cambiar en juego.</summary>
        public Color Color { get => color; set => color = value; }

        /// <summary>Color al resaltar. Se puede cambiar en juego.</summary>
        public Color HighlightColor { get => highlightColor; set => highlightColor = value; }

        /// <summary>Grosor en reposo, en píxeles a 1080p.</summary>
        public float Width { get => width; set => width = Mathf.Clamp(value, 0f, MaxWidth); }

        /// <summary>Grosor al resaltar, en píxeles a 1080p.</summary>
        public float HighlightWidth { get => highlightWidth; set => highlightWidth = Mathf.Clamp(value, 0f, MaxWidth); }

        /// <summary>Si se ve sin resaltar.</summary>
        public bool ShowWhenIdle { get => showWhenIdle; set => showWhenIdle = value; }

        /// <summary>Resaltado (p. ej. con el ratón encima): usa el color y el grosor de resaltado.</summary>
        public bool Highlighted { get => HighlightAmount > 0f; set => HighlightAmount = value ? 1f : 0f; }

        /// <summary>Lo mismo, de 0 (reposo) a 1 (resaltado), para pasar de uno a otro poco a poco.</summary>
        public float HighlightAmount { get; set; }

        /// <summary>Interruptor general: false lo oculta aunque esté resaltado (p. ej. durante una cinemática).</summary>
        public bool Visible { get => visible; set => visible = value; }

        internal bool IsShown => visible && (Highlighted || showWhenIdle) && CurrentWidth > 0f && renderers.Count > 0 &&
                                 (!followAccessibilityOption || optionEnabled || !Application.isPlaying);

        internal Color CurrentColor => Color.Lerp(color, highlightColor, HighlightAmount);

        internal float CurrentWidth => Mathf.Lerp(showWhenIdle ? width : 0f, highlightWidth, HighlightAmount);

        private void Reset() => FindShader();

        private void OnValidate()
        {
            FindShader();
            if (isActiveAndEnabled) RefreshRenderers();
        }

        private void OnEnable()
        {
            FindShader();
            RefreshRenderers();
            if (!Active.Contains(this)) Active.Add(this);
            Subscribe();
        }

        private void OnDisable()
        {
            Highlighted = false;
            Active.Remove(this);
            if (Active.Count == 0) Unsubscribe();
        }

        /// <summary>Vuelve a buscar los renderers (por si se han añadido o quitado hijos).</summary>
        public void RefreshRenderers()
        {
            renderers.Clear();
            submeshCounts.Clear();

            AddRenderers(gameObject);

            // Piezas sueltas del mismo objeto (ObjectParts): se dibujan como si fueran hijos.
            if (TryGetComponent(out ObjectParts group))
                foreach (var part in group.Parts)
                    if (part != null) AddRenderers(part);
        }

        private void AddRenderers(GameObject source)
        {
            if (includeChildren)
            {
                foreach (var r in source.GetComponentsInChildren<Renderer>(true)) AddRenderer(r);
            }
            else if (source.TryGetComponent(out Renderer own))
            {
                AddRenderer(own);
            }
        }

        private void AddRenderer(Renderer r)
        {
            if (renderers.Contains(r)) return;
            Mesh mesh;
            if (r is MeshRenderer) mesh = r.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
            else if (r is SkinnedMeshRenderer skinned) mesh = skinned.sharedMesh;
            else return; // partículas, líneas, sprites...

            if (mesh == null) return;

            // Una pasada por material. Con static batching la malla es la combinada: se fía de los materiales.
            int count = r.sharedMaterials.Length;
            if (!r.isPartOfStaticBatch) count = Mathf.Min(count, mesh.subMeshCount);
            if (count <= 0) return;

            renderers.Add(r);
            submeshCounts.Add(count);
        }

        /// <summary>Pinta la silueta en la máscara. El color y el grosor ya los ha puesto ObjectOutlinePass.</summary>
        internal void DrawMask(RasterCommandBuffer cmd, Material material)
        {
            for (int i = 0; i < renderers.Count; i++)
            {
                var r = renderers[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                for (int sub = 0; sub < submeshCounts[i]; sub++)
                    cmd.DrawRenderer(r, material, sub, 0);
            }
        }

        /// <summary>Los contornos que hay que pintar ahora y el grosor máximo entre ellos (píxeles a 1080p).</summary>
        internal static float CollectShown(List<ObjectOutline> into)
        {
            into.Clear();
            float maxWidth = 0f;
            foreach (var outline in Active)
            {
                if (outline == null || !outline.IsShown) continue;
                into.Add(outline);
                maxWidth = Mathf.Max(maxWidth, outline.CurrentWidth);
            }
            return maxWidth;
        }

        private void FindShader()
        {
            if (shader == null) shader = Shader.Find(ShaderName);
        }

        // ------------------------------------------------------------------ Pase de render

        private static void Subscribe()
        {
            if (subscribed) return;
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            GameplaySettings.Changed += OnSettingsChanged;
            optionEnabled = GameplaySettings.HighlightInteractables;
            subscribed = true;
        }

        private static void Unsubscribe()
        {
            if (!subscribed) return;
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            GameplaySettings.Changed -= OnSettingsChanged;
            subscribed = false;
            pass?.Dispose();
            pass = null;
        }

        // PlayerPrefs no se lee cada fotograma: se guarda al cambiar un ajuste.
        private static void OnSettingsChanged() => optionEnabled = GameplaySettings.HighlightInteractables;

        // Sin recarga de dominio al darle a Play, lo estático sobrevive: se limpia aquí.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Unsubscribe();
            Active.Clear();
        }

        private static void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType != CameraType.Game && camera.cameraType != CameraType.SceneView) return;

            bool any = false;
            Shader found = null;
            foreach (var outline in Active)
            {
                if (outline == null || !outline.IsShown) continue;
                any = true;
                if (outline.shader != null) { found = outline.shader; break; }
            }
            if (!any) return;

            var cameraData = camera.GetUniversalAdditionalCameraData();
            if (cameraData == null || cameraData.renderType == CameraRenderType.Overlay) return; // la base ya lo pinta
            var renderer = cameraData.scriptableRenderer;
            if (renderer == null) return;

            if (pass == null)
            {
                if (found == null) found = Shader.Find(ShaderName);
                if (found == null || !found.isSupported) return;
                pass = new ObjectOutlinePass(found);
            }
            renderer.EnqueuePass(pass);
        }
    }
}
