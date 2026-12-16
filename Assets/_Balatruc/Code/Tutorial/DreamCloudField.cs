using UnityEngine;
using Random = System.Random;

namespace Balatruc.Tutorial
{
    /// <summary>
    /// Coloca las nubes del sueño al activarse, según DreamCloudSettings (cuántas, tamaño, color). Las nubes no se
    /// guardan en el prefab: se crean al vuelo, así que basta cambiar los ajustes para verlas recolocadas, también en
    /// Play. Cuatro tipos:
    ///  · Room: nubes lejanas y pequeñas en el vacío que la isla deja en pantalla, muy por debajo y por detrás.
    ///  · CorridorSea: mar de nubes por capas que se alejan por detrás y por debajo del puente (corridorSeaLayers),
    ///    cada una con un velo de bruma detrás. Pensado para la cámara de pasillo en perspectiva.
    ///  · CorridorBackground: nubes en el horizonte de la capa de fondo del pasillo (va dentro de un ParallaxLayer).
    ///  · CorridorFront: planos de nubes entre el puente y la cámara (corridorFrontLayers), colocados en pantalla a
    ///    partir del encuadre de CorridorCamera. Los de FrontLayer.frame hacen de marco y van pegados a la cámara
    ///    (DreamCloudFrame). Solo en perspectiva: va en un objeto con CorridorZoomFollow, que acompaña en parte con el
    ///    zoom a los que no son marco. Ese encuadre depende de la forma de
    ///    la pantalla (la cámara se acerca o se aleja para ver siempre el mismo ancho), así que se recolocan solas al
    ///    cambiarla: si no, al ensanchar la ventana la cámara las atravesaba y desaparecían.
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
            CorridorFront,
        }

        // Prefijo de las nubes creadas: así se reconocen y se borran aunque se pierda la lista (recarga de scripts).
        private const string CloudPrefix = "~Cloud_";
        // Orden de dibujo de las nubes de delante (sortingOrder): muy alto, se les resta la distancia de su capa.
        private const int FrontSortingBase = 30000;

        // Con la cámara de pasillo la vista se abre unos 0,7 m de ancho por cada metro de fondo (no depende del zoom):
        // las capas lejanas se alargan eso por cada lado para no acabarse antes que la vista.
        private const float WidenPerMeter = 0.8f;

        private static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");

        private static Mesh quadMesh;

        [SerializeField] private DreamCloudSettings settings;
        [SerializeField] private Kind kind;

        [Tooltip("Room: ancho (X) y fondo (Z) de la isla. CorridorSea: largo del pasillo (X). " +
                 "CorridorBackground: ancho de la capa.")]
        [SerializeField] private Vector2 size = new Vector2(22.5f, 15f);

        [Tooltip("Inclinación de la cámara que las verá (en juego DreamCloud las pone de frente).")]
        [SerializeField] private float pitch = 35f;

        [SerializeField] private int seed;

        private DreamCloudSettings builtSettings;
        private int builtVersion = -1;
        private bool rebuildQueued;

        // CorridorFront: forma de pantalla con la que se colocaron y la que se espera que se asiente al redimensionar.
        private float builtAspect;
        private float pendingAspect;
        private float pendingSince;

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

        // CorridorFront: si cambia la forma de la pantalla, se recolocan cuando lleve 0,15 s quieta (al arrastrar el
        // borde de la ventana no se rehacen en cada fotograma).
        private void Update()
        {
            if (kind != Kind.CorridorFront || settings == null) return;
            var cam = Camera.main;
            var corridorCamera = cam != null ? cam.GetComponent<Balatruc.Map.CorridorCamera>() : null;
            if (corridorCamera == null || !corridorCamera.TryGetDefaultView(out _, out _, out _, out float aspect)) return;
            if (Mathf.Abs(aspect - builtAspect) <= 0.005f * aspect) return;

            float now = Time.realtimeSinceStartup;
            if (Mathf.Abs(aspect - pendingAspect) > 0.005f * aspect)
            {
                pendingAspect = aspect;
                pendingSince = now;
                return;
            }
            if (now - pendingSince >= 0.15f) Rebuild();
        }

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
                case Kind.CorridorFront: BuildFront(rng); break;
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
            float length = size.x;

            // Solo en ortográfica: con perspectiva ParallaxLayer no hace nada (la profundidad ya da el paralaje).
            if (TryGetComponent(out Balatruc.Map.ParallaxLayer parallax)) parallax.SetUp(settings.corridorSeaParallax);

            var layers = settings.corridorSeaLayers;
            if (layers == null) return;

            int index = 0;
            for (int l = 0; l < layers.Length; l++)
            {
                var layer = layers[l];
                if (layer == null) continue;
                // Más que el pasillo: con el zoom de la rueda se ve más a los lados, y más cuanto más lejos.
                float span = length + 24f + Mathf.Max(0f, layer.z) * WidenPerMeter;

                BuildVeil(layer, l, span);

                int count = Mathf.RoundToInt(layer.per10m * span / 10f);
                if (count <= 0) continue;
                float spacing = span / count;
                for (int i = 0; i < count; i++)
                {
                    float width = Range(rng, layer.width) * settings.corridorSeaSize;
                    var tint = layer.lightColors ? LightColor(i) : layer.color;
                    float x = -span * 0.5f + spacing * (i + 0.5f) + Range(rng, -0.25f, 0.25f) * spacing;
                    // La altura se ajusta en Spawn para que el borde de arriba quede en layer.top. Un poco de fondo al
                    // azar para que las nubes de la capa no queden en un mismo plano.
                    var pos = new Vector3(x, layer.top - Range(rng, 0f, 0.5f), layer.z + Range(rng, -1.5f, 1.5f));
                    var cloud = Spawn(rng, index++, pos, width, tint, Range(rng, 0.1f, 0.2f), Range(rng, 0.25f, 0.45f),
                                      keepTop: true, layer.blurred);
                    if (cloud != null && layer.drift != 0f && cloud.TryGetComponent(out DreamFloat floating))
                        floating.SetDrift(layer.drift, span);
                }
            }
        }

        /// <summary>
        /// Velo de bruma justo detrás de una capa del mar: degradado transparente arriba (desde veilTop) que se vuelve
        /// opaco en veilFade metros. Deja ver las cimas de las capas de detrás y hunde el resto; el de la última capa,
        /// opaco, hace de fondo del abismo.
        /// </summary>
        private void BuildVeil(DreamCloudSettings.SeaLayer layer, int layerIndex, float span)
        {
            if (layer.veil <= 0f || settings.hazeMaterial == null) return;
            // Alto de sobra para llegar al borde de abajo de la pantalla desde cualquier capa.
            float height = 30f + Mathf.Max(0f, layer.z) * 0.6f;
            float fade = Mathf.Max(0.5f, layer.veilFade);
            var go = SpawnPlane(CloudPrefix + "Veil_" + layerIndex,
                                new Vector3(0f, layer.veilTop - height * 0.5f, layer.z + 2f),
                                new Vector3(span + 8f, height, 1f), settings.hazeMaterial);

            // La textura (T_Dream_CloudSea) es opaca hasta el 65 % de su alto y transparente arriba: se estira para que
            // el degradado mida 'fade' metros. Por debajo se queda opaca (la textura no se repite).
            float scale = 0.35f * height / fade;
            var r = go.GetComponent<MeshRenderer>();
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetVector(BaseMapStId, new Vector4(1f, scale, 0f, 1f - scale));
            r.SetPropertyBlock(block);

            var color = settings.corridorHazeColor;
            color.a = layer.veil;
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
                Spawn(rng, i, pos, Range(rng, settings.corridorBackgroundWidth), LightColor(i), 0.25f, 0.2f, keepTop: false,
                      settings.corridorBackgroundBlurred);
            }
        }

        /// <summary>
        /// Planos de nubes delante del puente. Cada uno va a una distancia fija de la cámara sin zoom y sus nubes se
        /// colocan por su altura en pantalla: las de abajo por su borde de arriba (no suben hasta el puente) y las de
        /// arriba por su borde de abajo. A lo largo del pasillo están quietas: al andar pasan más deprisa que el puente
        /// porque están más cerca. Sin CorridorCamera en perspectiva no se crea nada.
        /// </summary>
        private void BuildFront(Random rng)
        {
            var layers = settings.corridorFrontLayers;
            if (layers == null || layers.Length == 0) return;

            var cam = Camera.main;
            var corridorCamera = cam != null ? cam.GetComponent<Balatruc.Map.CorridorCamera>() : null;
            if (corridorCamera == null ||
                !corridorCamera.TryGetDefaultView(out var eye, out var rotation, out float tan, out float aspect))
                return;
            builtAspect = pendingAspect = aspect;

            // Coordenadas locales de este objeto (sin giro ni escala): el foco del pasillo y los ejes de la cámara.
            var corridor = GetComponentInParent<Balatruc.Map.CorridorController>();
            var focus = corridor != null && corridor.CameraFocus != null
                ? transform.InverseTransformPoint(corridor.CameraFocus.position)
                : Vector3.zero;
            var forward = rotation * Vector3.forward;
            var up = rotation * Vector3.up;
            float length = size.x;

            int index = 0;
            for (int l = 0; l < layers.Length; l++)
            {
                var layer = layers[l];
                if (layer == null) continue;
                float halfHeight = layer.distance * tan;
                float screenWidth = 2f * halfHeight * aspect;
                // De punta a punta del pasillo y lo que se ve a cada lado desde los extremos (de sobra).
                float span = length + screenWidth + 4f;
                if (layer.frame)
                {
                    BuildFrame(rng, ref index, layer, l, focus + eye, rotation, halfHeight, screenWidth);
                    continue;
                }
                var center = focus + eye + forward * layer.distance;

                PlaceFrontRow(rng, ref index, layer, center, up, halfHeight, screenWidth, span,
                              layer.bottomPerScreen, layer.bottomTops, fromTop: false);
                PlaceFrontRow(rng, ref index, layer, center, up, halfHeight, screenWidth, span,
                              layer.topPerScreen, layer.topBottoms, fromTop: true);
            }
        }

        /// <summary>
        /// Marco: nubes repartidas de un borde a otro de la pantalla en un objeto que sigue a la cámara (DreamCloudFrame).
        /// Sus posiciones están en el espacio de la cámara. La primera y la última de cada fila se centran en los bordes:
        /// con dos arriba, una en cada esquina. Sin Play se ven en el encuadre sin zoom.
        /// </summary>
        private void BuildFrame(Random rng, ref int index, DreamCloudSettings.FrontLayer layer, int layerIndex, Vector3 eye,
                                Quaternion rotation, float halfHeight, float screenWidth)
        {
            var root = new GameObject(CloudPrefix + "Frame_" + layerIndex);
            root.hideFlags = Application.isPlaying ? HideFlags.None : HideFlags.DontSave;
            root.transform.SetParent(transform, false);
            root.transform.localPosition = eye;
            root.transform.localRotation = rotation;
            root.AddComponent<DreamCloudFrame>();

            for (int row = 0; row < 2; row++)
            {
                bool fromTop = row == 1;
                int count = Mathf.RoundToInt(fromTop ? layer.topPerScreen : layer.bottomPerScreen);
                for (int i = 0; i < count; i++)
                {
                    float x = count == 1 ? 0f : (i / (count - 1f) - 0.5f + Range(rng, -0.1f, 0.1f) / count) * screenWidth;
                    float y = (Range(rng, fromTop ? layer.topBottoms : layer.bottomTops) * 2f - 1f) * halfHeight;
                    // El vaivén, en proporción a la pantalla: tan cerca, unos centímetros ya son mucho.
                    var cloud = Spawn(rng, index++, new Vector3(x, y, layer.distance), Range(rng, layer.width) * screenWidth,
                                      layer.color, Range(rng, 0.015f, 0.035f) * halfHeight, Range(rng, 0.2f, 0.35f),
                                      keepTop: !fromTop, layer.blurred, keepBottom: fromTop, pool: settings.frameMaterials,
                                      parent: root.transform);
                    if (cloud != null) cloud.GetComponent<MeshRenderer>().sortingOrder = FrontOrder(layer, fromTop, i);
                }
            }
        }

        // Orden de dibujo fijo. Las nubes de una fila están en el mismo plano y se solapan: ordenadas por distancia (lo
        // normal en transparentes), cuál va delante cambiaba de golpe al pasar la cámara. Las capas cercanas van encima
        // de las lejanas y del resto de transparentes. (i·37) mod 101 da un orden distinto a cada una sin gastar azar.
        private static int FrontOrder(DreamCloudSettings.FrontLayer layer, bool fromTop, int i) =>
            FrontSortingBase - Mathf.RoundToInt(layer.distance * 100f) + (fromTop ? 101 : 0) + i * 37 % 101;

        private void PlaceFrontRow(Random rng, ref int index, DreamCloudSettings.FrontLayer layer, Vector3 center,
                                   Vector3 up, float halfHeight, float screenWidth, float span, float perScreen,
                                   Vector2 heights, bool fromTop)
        {
            int count = Mathf.RoundToInt(perScreen * span / screenWidth);
            if (count <= 0) return;
            float spacing = span / count;
            for (int i = 0; i < count; i++)
            {
                float x = -span * 0.5f + spacing * (i + 0.5f) + Range(rng, -0.3f, 0.3f) * spacing;
                float screenY = Range(rng, heights);
                var pos = center + up * ((screenY * 2f - 1f) * halfHeight) + Vector3.right * x;
                float width = Range(rng, layer.width) * screenWidth;
                var cloud = Spawn(rng, index++, pos, width, layer.color, Range(rng, 0.05f, 0.12f), Range(rng, 0.2f, 0.35f),
                                  keepTop: !fromTop, layer.blurred, keepBottom: fromTop);
                if (cloud == null) continue;
                cloud.GetComponent<MeshRenderer>().sortingOrder = FrontOrder(layer, fromTop, i);
                if (layer.drift != 0f && cloud.TryGetComponent(out DreamFloat floating))
                    floating.SetDrift(layer.drift, span);
            }
        }

        // ------------------------------------------------------------------ Nubes

        /// <summary>
        /// Una nube: plano con una textura al azar, del ancho dado y el alto que pida la textura (la mitad, volteadas).
        /// Con keepTop, localPos.y es el borde de arriba del plano en vez del centro; con keepBottom, el de abajo. Con blurred usa las desenfocadas
        /// (si la herramienta las ha creado). Null si no hay material.
        /// </summary>
        private GameObject Spawn(Random rng, int index, Vector3 localPos, float width, Color tint, float bob, float bobSpeed,
                                 bool keepTop, bool blurred, bool keepBottom = false, Material[] pool = null,
                                 Transform parent = null)
        {
            var materials = pool != null && pool.Length > 0 ? pool
                : blurred && settings.blurredMaterials != null && settings.blurredMaterials.Length > 0
                    ? settings.blurredMaterials
                    : settings.materials;
            var material = materials[rng.Next(materials.Length)];
            if (material == null) return null;
            var texture = material.mainTexture;
            float aspect = texture != null ? texture.height / (float)Mathf.Max(1, texture.width) : 0.5f;
            bool mirror = rng.NextDouble() < 0.5;
            float height = width * aspect;
            if (keepTop) localPos.y -= height * 0.5f;
            else if (keepBottom) localPos.y += height * 0.5f;

            var go = SpawnPlane(CloudPrefix + index, localPos, new Vector3(mirror ? -width : width, height, 1f), material, parent);
            go.AddComponent<DreamCloud>().SetUp(tint);
            if (bob > 0f) go.AddComponent<DreamFloat>().SetUp(bob, bobSpeed, 0f);
            return go;
        }

        /// <summary>Plano girado como la cámara, sin sombras ni sondas. Cuelga de parent o, si no hay, de este objeto.</summary>
        private GameObject SpawnPlane(string objectName, Vector3 localPos, Vector3 scale, Material material,
                                      Transform parent = null)
        {
            var go = new GameObject(objectName);
            // En el editor sin Play no se guardan en el prefab ni en la escena: se vuelven a crear al abrirlos.
            go.hideFlags = Application.isPlaying ? HideFlags.None : HideFlags.DontSave;
            go.layer = gameObject.layer;
            go.transform.SetParent(parent != null ? parent : transform, false);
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
