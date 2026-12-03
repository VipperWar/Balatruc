using UnityEngine;
using Random = System.Random;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Coloca las nubes del sueño al activarse, según DreamCloudSettings (cuántas, tamaño, color). Las nubes no se
    /// guardan en el prefab: se crean al vuelo, así que basta cambiar los ajustes para verlas recolocadas, también en
    /// Play. Tres tipos:
    ///  · Room: nubes lejanas y pequeñas en el vacío que la isla deja en pantalla, muy por debajo y por detrás.
    ///  · CorridorSea: tres filas solapadas delante del puente y bajo el suelo, que tapan el vacío de abajo.
    ///  · CorridorBackground: nubes en el horizonte de la capa de fondo del pasillo (va dentro de un ParallaxLayer).
    /// Lo añade y configura TutorialDreamBuilder.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class DreamCloudField : MonoBehaviour
    {
        public enum Kind
        {
            Room,
            CorridorSea,
            CorridorBackground,
        }

        // Prefijo de las nubes creadas: así se reconocen y se borran aunque se pierda la lista (recarga de scripts).
        private const string CloudPrefix = "~Cloud_";

        // Filas del mar del pasillo: distancia por delante del puente, altura del borde de arriba del plano (la nube
        // visible empieza algo más abajo, por el margen transparente de la textura) y ancho mínimo y máximo.
        private static readonly (float front, float top, float min, float max)[] SeaRows =
        {
            (2.5f, 0.2f, 8f, 12f),
            (5f, -2f, 10f, 15f),
            (8f, -4.5f, 12f, 18f),
        };

        private static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");

        private static Mesh quadMesh;

        [SerializeField] private DreamCloudSettings settings;
        [SerializeField] private Kind kind;

        [Tooltip("Room: ancho (X) y fondo (Z) de la isla. CorridorSea: largo y medio ancho del pasillo. " +
                 "CorridorBackground: ancho de la capa.")]
        [SerializeField] private Vector2 size = new Vector2(22.5f, 15f);

        [Tooltip("Inclinación de la cámara que las verá (en juego DreamCloud las pone de frente).")]
        [SerializeField] private float pitch = 35f;

        [SerializeField] private int seed;

        private DreamCloudSettings builtSettings;
        private int builtVersion = -1;
        private bool rebuildQueued;

        /// <summary>Lo usa TutorialDreamBuilder. No crea las nubes al momento: se crean al activarse.</summary>
        public void SetUp(DreamCloudSettings cloudSettings, Kind fieldKind, Vector2 fieldSize, float cameraPitch, int fieldSeed)
        {
            settings = cloudSettings;
            kind = fieldKind;
            size = fieldSize;
            pitch = cameraPitch;
            seed = fieldSeed;
        }

        private void OnEnable()
        {
            DreamCloudSettings.Changed += OnSettingsChanged;
            if (settings != null && (builtSettings != settings || builtVersion != settings.Version || !HasClouds())) Rebuild();
        }

        // Al destruirse el objeto se van con él: son sus hijos.
        private void OnDisable() => DreamCloudSettings.Changed -= OnSettingsChanged;

        private void OnValidate() => QueueRebuild();

        private void OnSettingsChanged(DreamCloudSettings changed)
        {
            if (changed == settings) QueueRebuild();
        }

        // Desde OnValidate no se pueden crear objetos: se deja para justo después. Las salas inactivas se recolocan
        // al activarse (la versión de los ajustes ya no coincide).
        private void QueueRebuild()
        {
#if UNITY_EDITOR
            if (rebuildQueued) return;
            rebuildQueued = true;
            UnityEditor.EditorApplication.delayCall += () =>
            {
                rebuildQueued = false;
                if (this != null && isActiveAndEnabled) Rebuild();
            };
#endif
        }

        /// <summary>Borra las nubes y las vuelve a colocar con los ajustes actuales.</summary>
        public void Rebuild()
        {
            Clear();
            builtSettings = settings;
            builtVersion = settings != null ? settings.Version : -1;
            if (settings == null || settings.materials == null || settings.materials.Length == 0) return;

            var rng = new Random(seed * 7919 + settings.seed);
            switch (kind)
            {
                case Kind.Room: BuildRoom(rng); break;
                case Kind.CorridorSea: BuildSea(rng); break;
                case Kind.CorridorBackground: BuildBackground(rng); break;
            }
        }

        // ------------------------------------------------------------------ Tipos

        private void BuildRoom(Random rng)
        {
            // Coordenadas de la cámara de sala (inclinada, sin giro): un punto de pantalla fuera de la isla y una
            // profundidad. La cámara es ortográfica: lo pequeño lo da el tamaño, no la distancia.
            float rad = pitch * Mathf.Deg2Rad;
            var screenUp = new Vector3(0f, Mathf.Cos(rad), Mathf.Sin(rad));
            var forward = new Vector3(0f, -Mathf.Sin(rad), Mathf.Cos(rad));
            // La isla en pantalla: el suelo y, por debajo del borde de delante, el canto y la base (≈ 1,5 m).
            float halfX = size.x * 0.5f + 0.5f;
            float topUp = size.y * 0.5f * Mathf.Sin(rad) + 0.3f;
            float bottomUp = -size.y * 0.5f * Mathf.Sin(rad) - 1.5f;
            float spread = settings.roomSpread;

            int placed = 0;
            for (int attempt = 0; attempt < settings.roomCount * 30 && placed < settings.roomCount; attempt++)
            {
                float width = Range(rng, settings.roomWidth);
                float sx = Range(rng, -halfX - spread, halfX + spread);
                float su = Range(rng, bottomUp - spread * 0.65f, topUp + spread * 0.65f);
                // Fuera de la isla, con margen para que no asome por encima de ella (la nube mide ≈ ancho × 0,5).
                if (Mathf.Abs(sx) < halfX + width * 0.3f && su > bottomUp - width * 0.2f && su < topUp + width * 0.2f) continue;

                var pos = Vector3.right * sx + screenUp * su + forward * Range(rng, settings.roomDepth);
                var tint = Color.Lerp(settings.roomColorA, settings.roomColorB, (float)rng.NextDouble());
                tint.a = Mathf.Clamp01(Range(rng, settings.roomAlpha));
                Spawn(rng, placed, pos, width, tint, Range(rng, 0.1f, 0.25f), Range(rng, 0.15f, 0.3f), keepTop: false,
                      settings.roomBlurred);
                placed++;
            }
        }

        private void BuildSea(Random rng)
        {
            float length = size.x, depth = size.y;
            float span = length + 24f; // más que el pasillo: con el zoom de la rueda se ve más a los lados

            // Primer plano: al andar, el mar se desplaza algo más que el puente (ParallaxLayer en este objeto).
            if (TryGetComponent(out Balatruc.Map.ParallaxLayer parallax)) parallax.SetUp(settings.corridorSeaParallax);

            BuildFrontHaze(span, depth);

            int perRow = Mathf.RoundToInt(settings.corridorSeaPer10m * span / 10f);
            if (perRow <= 0) return;
            float spacing = span / perRow;

            int index = 0;
            for (int r = 0; r < SeaRows.Length; r++)
            {
                var row = SeaRows[r];
                // Las filas hondas, desenfocadas: con cámara ortográfica no hay desenfoque por distancia.
                bool blurred = r >= SeaRows.Length - settings.corridorSeaBlurredRows;
                // Deriva: cada fila en sentido contrario a la de encima y más despacio.
                float drift = settings.corridorSeaDrift * (1f - 0.3f * r) * (r % 2 == 0 ? 1f : -1f);
                for (int i = 0; i < perRow; i++)
                {
                    float width = Range(rng, row.min, row.max) * settings.corridorSeaSize;
                    var tint = r == 0 ? LightColor(i) : r == 1 ? settings.corridorSeaMid : settings.corridorSeaDeep;
                    float x = -span * 0.5f + spacing * (i + 0.5f) + Range(rng, -0.25f, 0.25f) * spacing;
                    // La altura se ajusta en Spawn para que el borde de arriba quede en row.top.
                    var pos = new Vector3(x, row.top - Range(rng, 0f, 0.4f), -depth - row.front - Range(rng, 0f, 1f));
                    var cloud = Spawn(rng, index++, pos, width, tint, Range(rng, 0.1f, 0.2f), Range(rng, 0.25f, 0.45f),
                                      keepTop: true, blurred);
                    if (cloud != null && drift != 0f && cloud.TryGetComponent(out DreamFloat floating)) floating.SetDrift(drift, span);
                }
            }
        }

        /// <summary>
        /// Bruma delante de las filas del mar: degradado transparente arriba (desde corridorFrontHazeTop) que se vuelve
        /// opaco en corridorFrontHazeFade metros. Deja ver las cimas de las nubes y hunde el resto.
        /// </summary>
        private void BuildFrontHaze(float span, float depth)
        {
            if (settings.corridorFrontHaze <= 0f || settings.hazeMaterial == null) return;
            const float height = 20f; // de sobra para llegar al borde de la pantalla con el zoom alejado
            float fade = Mathf.Max(0.5f, settings.corridorFrontHazeFade);
            var go = SpawnPlane(CloudPrefix + "FrontHaze",
                                new Vector3(0f, settings.corridorFrontHazeTop - height * 0.5f, -depth - SeaRows[SeaRows.Length - 1].front - 2.5f),
                                new Vector3(span, height, 1f), settings.hazeMaterial);

            // La textura (T_Dream_CloudSea) es opaca hasta el 65 % de su alto y transparente arriba: se estira para que
            // el degradado mida 'fade' metros. Por debajo se queda opaca (la textura no se repite).
            float scale = 0.35f * height / fade;
            var r = go.GetComponent<MeshRenderer>();
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetVector(BaseMapStId, new Vector4(1f, scale, 0f, 1f - scale));
            r.SetPropertyBlock(block);

            var color = settings.corridorHazeColor;
            color.a = settings.corridorFrontHaze;
            go.AddComponent<DreamCloud>().SetUp(color, billboard: false);
        }

        private void BuildBackground(Random rng)
        {
            float width = size.x;
            int count = Mathf.RoundToInt(settings.corridorBackgroundPer10m * width / 10f);
            for (int i = 0; i < count; i++)
            {
                // Centro entre −3,5 y 1 m: en el horizonte, detrás del suelo del pasillo (y = 0).
                var pos = new Vector3(-width * 0.5f + width * (i + 0.5f) / count, Range(rng, -3.5f, 1f), Range(rng, -2f, 2f));
                Spawn(rng, i, pos, Range(rng, settings.corridorBackgroundWidth), LightColor(i), 0.25f, 0.2f, keepTop: false, blurred: false);
            }
        }

        // ------------------------------------------------------------------ Nubes

        /// <summary>
        /// Una nube: plano con una textura al azar, del ancho dado y el alto que pida la textura (la mitad, volteadas).
        /// Con keepTop, localPos.y es el borde de arriba del plano en vez del centro. Con blurred usa las desenfocadas
        /// (si la herramienta las ha creado). Null si no hay material.
        /// </summary>
        private GameObject Spawn(Random rng, int index, Vector3 localPos, float width, Color tint, float bob, float bobSpeed,
                                 bool keepTop, bool blurred)
        {
            var materials = blurred && settings.blurredMaterials != null && settings.blurredMaterials.Length > 0
                ? settings.blurredMaterials
                : settings.materials;
            var material = materials[rng.Next(materials.Length)];
            if (material == null) return null;
            var texture = material.mainTexture;
            float aspect = texture != null ? texture.height / (float)Mathf.Max(1, texture.width) : 0.5f;
            bool mirror = rng.NextDouble() < 0.5;
            float height = width * aspect;
            if (keepTop) localPos.y -= height * 0.5f;

            var go = SpawnPlane(CloudPrefix + index, localPos, new Vector3(mirror ? -width : width, height, 1f), material);
            go.AddComponent<DreamCloud>().SetUp(tint);
            if (bob > 0f) go.AddComponent<DreamFloat>().SetUp(bob, bobSpeed, 0f);
            return go;
        }

        /// <summary>Plano hijo girado como la cámara, sin sombras ni sondas.</summary>
        private GameObject SpawnPlane(string objectName, Vector3 localPos, Vector3 scale, Material material)
        {
            var go = new GameObject(objectName);
            // En el editor sin Play no se guardan en el prefab ni en la escena: se vuelven a crear al abrirlos.
            go.hideFlags = Application.isPlaying ? HideFlags.None : HideFlags.DontSave;
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.rotation = Quaternion.Euler(pitch, 0f, 0f);
            go.transform.localScale = scale;

            go.AddComponent<MeshFilter>().sharedMesh = QuadMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }

        private bool HasClouds()
        {
            foreach (Transform child in transform)
                if (child.name.StartsWith(CloudPrefix)) return true;
            return false;
        }

        private void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (!child.name.StartsWith(CloudPrefix)) continue;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
        }

        private Color LightColor(int i)
        {
            var colors = settings.lightColors;
            return colors != null && colors.Length > 0 ? colors[i % colors.Length] : Color.white;
        }

        // Plano de 1 × 1 m mirando a −Z, como el Quad de Unity.
        private static Mesh QuadMesh
        {
            get
            {
                if (quadMesh != null) return quadMesh;
                quadMesh = new Mesh { name = "DreamCloudQuad", hideFlags = HideFlags.DontSave };
                quadMesh.vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f),
                };
                quadMesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
                quadMesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
                quadMesh.triangles = new[] { 0, 2, 3, 0, 3, 1 };
                quadMesh.RecalculateBounds();
                return quadMesh;
            }
        }

        private static float Range(Random rng, Vector2 range) => Range(rng, range.x, range.y);

        private static float Range(Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
