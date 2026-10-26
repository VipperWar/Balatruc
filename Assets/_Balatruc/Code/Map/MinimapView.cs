using System.Collections.Generic;
using Balatruc.Core.Map;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace Balatruc.Map
{
    /// <summary>
    /// Minimapa de la exploración (GDD 10.2), arriba a la derecha, dentro de un marco de esquinas rectas.
    ///
    /// Cambia según el modo de mapa:
    ///   · Sala a sala: salas pegadas, unidas por una puerta corta y gruesa.
    ///   · Salas y pasillos: salas separadas, unidas por un pasillo largo y fino; el pasillo actual se resalta.
    ///
    /// Se ven todas las salas salvo la secreta, que aparece al entrar en ella (y su puerta o pasillo, al cruzarlo).
    /// Las salas sin visitar se ven más apagadas; la actual lleva un marco. Color por tipo de sala (por defecto:
    /// tesoro amarillo, jefe rojo, el resto blanco), editable en el inspector y por código (SetColor), pensado para
    /// un futuro submenú de opciones.
    ///
    /// El marco tiene siempre el mismo tamaño. La escala de opciones solo amplía lo de dentro: a escala 1 el piso
    /// entero cabe en el marco y, si al ampliar no cabe, se centra en la sala o el pasillo actual (lo que sobra se
    /// recorta). La opacidad de opciones afecta al marco y al mapa, no a la semilla.
    /// Debajo del marco puede verse la semilla de la run: se activa en Opciones (oculta por defecto);
    /// seedAllowed la desactiva del todo desde el script.
    ///
    /// Solo se redibuja cuando cambia algo (piso, sala o pasillo actual, salas visitadas, colores o ajustes).
    /// </summary>
    public sealed class MinimapView : MonoBehaviour
    {
        [SerializeField] private MapBuilder builder;

        [Header("Colores por tipo de sala")]
        [SerializeField] private Color startColor = Color.white;
        [SerializeField] private Color combatColor = Color.white;
        [SerializeField] private Color guardianColor = Color.white;
        [SerializeField] private Color eventColor = Color.white;
        [SerializeField] private Color chestColor = new Color32(0xFF, 0xD2, 0x1F, 0xFF); // amarillo
        [SerializeField] private Color shopColor = Color.white;
        [SerializeField] private Color exitColor = Color.white;
        [SerializeField] private Color bossColor = new Color32(0xE0, 0x24, 0x1B, 0xFF);  // rojo

        [Header("Colores del minimapa")]
        [SerializeField] private Color connectionColor = new Color(1f, 1f, 1f, 0.8f);
        [SerializeField] private Color currentFrameColor = new Color32(0xF9, 0xAC, 0x13, 0xFF); // oro: sala o pasillo actual
        [SerializeField] private Color frameColor = new Color32(0xFB, 0xEB, 0xC9, 0xFF);        // crema
        [SerializeField] private Color backgroundColor = new Color(0.012f, 0.125f, 0.153f, 0.9f); // tinta
        [Tooltip("Multiplica la opacidad de las salas que aún no se han visitado.")]
        [SerializeField, Range(0.1f, 1f)] private float unvisitedAlpha = 0.4f;

        [Header("Marco (px a 1920×1080; no cambia con la escala de opciones)")]
        [SerializeField] private Vector2 frameSize = new Vector2(280f, 220f);

        [Header("Semilla")]
        [Tooltip("Permite mostrar la semilla. Si está desactivado, no se ve aunque se active en Opciones.")]
        [SerializeField] private bool seedAllowed = true;
        [SerializeField] private LocalizedString seedText = new LocalizedString("UI", "map.minimap.seed");
        [SerializeField] private Color seedColor = new Color32(0xFB, 0xEB, 0xC9, 0xFF);

        [Header("Mapa (px a 1920×1080, antes de la escala de opciones)")]
        [SerializeField, Min(8f)] private float roomSize = 26f;
        [SerializeField, Min(2f)] private float doorGap = 6f;        // sala a sala
        [SerializeField, Min(2f)] private float doorThickness = 10f;
        [SerializeField, Min(6f)] private float corridorGap = 22f;   // salas y pasillos
        [SerializeField, Min(1f)] private float corridorThickness = 4f;
        [SerializeField, Min(0f)] private float padding = 12f;
        [SerializeField, Min(1f)] private float border = 3f;
        [SerializeField] private Vector2 margin = new Vector2(24f, 24f);

        private RectTransform root;
        private CanvasGroup group;
        private RectTransform content;
        private RectTransform frame;
        private RectTransform background;
        private Text seedLabel;
        private readonly List<GameObject> drawn = new List<GameObject>();
        private int drawnKey;
        private int colorsVersion;
        private int shownSeed = int.MinValue;
        private Vector2 naturalSize;     // tamaño del piso dibujado a escala 1
        private Vector2 focus;           // centro de la sala o pasillo actual, en coordenadas del contenido

        /// <summary>Permitir la semilla bajo el marco (además del ajuste de Opciones).</summary>
        public bool SeedAllowed
        {
            get => seedAllowed;
            set => seedAllowed = value;
        }

        private bool SeedVisible => seedAllowed && GameplaySettings.MinimapShowSeed;

        /// <summary>Lo usa MapBuilder si la escena no trae minimapa.</summary>
        public static MinimapView Ensure(MapBuilder mapBuilder)
        {
            var existing = FindFirstObjectByType<MinimapView>(FindObjectsInactive.Include);
            if (existing != null) return existing;
            var view = mapBuilder.gameObject.AddComponent<MinimapView>();
            view.builder = mapBuilder;
            return view;
        }

        /// <summary>Color de un tipo de sala (para el futuro submenú de opciones).</summary>
        public Color GetColor(RoomType type)
        {
            switch (type)
            {
                case RoomType.Start:  return startColor;
                case RoomType.Combat: return combatColor;
                case RoomType.Event:  return eventColor;
                case RoomType.Chest:  return chestColor;
                case RoomType.Shop:   return shopColor;
                case RoomType.Exit:   return exitColor;
                case RoomType.Boss:   return bossColor;
                default:              return Color.white;
            }
        }

        public void SetColor(RoomType type, Color color)
        {
            switch (type)
            {
                case RoomType.Start:  startColor = color; break;
                case RoomType.Combat: combatColor = color; break;
                case RoomType.Event:  eventColor = color; break;
                case RoomType.Chest:  chestColor = color; break;
                case RoomType.Shop:   shopColor = color; break;
                case RoomType.Exit:   exitColor = color; break;
                case RoomType.Boss:   bossColor = color; break;
            }
            colorsVersion++;
        }

        public Color GuardianColor
        {
            get => guardianColor;
            set { guardianColor = value; colorsVersion++; }
        }

        private Color ColorFor(RoomNode room) => room.guardian ? guardianColor : GetColor(room.type);

        private void OnEnable()
        {
            GameplaySettings.Changed += ApplySettings;
            if (seedText != null && !seedText.IsEmpty) seedText.StringChanged += OnSeedTextChanged;
        }

        private void OnDisable()
        {
            GameplaySettings.Changed -= ApplySettings;
            if (seedText != null) seedText.StringChanged -= OnSeedTextChanged;
        }

        private void OnDestroy()
        {
            if (root != null) Destroy(root.parent.gameObject);
        }

        private void OnValidate() => colorsVersion++; // cambios de color en el inspector, en Play

        private void LateUpdate()
        {
            if (builder == null) return;
            var map = builder.Map;
            if (root == null) Build();
            root.gameObject.SetActive(map != null);
            if (map == null) return;

            UpdateSeed();

            int key = StateKey(map);
            if (key == drawnKey) return;
            drawnKey = key;
            Redraw(map);
        }

        // ------------------------------------------------------------------ Estado

        private int CurrentRoomId =>
            builder.RoomNavigator != null && builder.RoomNavigator.Current != null ? builder.RoomNavigator.Current.Node.id : -1;

        private CorridorNode CurrentCorridor =>
            builder.CorridorMode && builder.CorridorNavigator != null && builder.CorridorNavigator.Current != null
                ? builder.CorridorNavigator.Current.Node
                : null;

        private int StateKey(FloorMap map)
        {
            unchecked
            {
                int key = map.GetHashCode();
                key = key * 31 + (builder.CorridorMode ? 1 : 0);
                key = key * 31 + CurrentRoomId;
                key = key * 31 + (CurrentCorridor?.id ?? -1);
                key = key * 31 + colorsVersion;
                foreach (var r in map.rooms) key = key * 31 + (r.visited ? 1 : 0) + (r.resolved ? 2 : 0);
                if (builder.CorridorMode)
                    foreach (var c in builder.Corridors) if (c != null) key = key * 31 + (c.Node.hidden ? 1 : 0) + (c.Node.visited ? 2 : 0);
                return key;
            }
        }

        // ------------------------------------------------------------------ Dibujo

        private void Redraw(FloorMap map)
        {
            foreach (var go in drawn) Destroy(go);
            drawn.Clear();

            bool corridors = builder.CorridorMode;
            float gap = corridors ? corridorGap : doorGap;
            float step = roomSize + gap;

            var visible = new List<RoomNode>();
            foreach (var r in map.rooms) if (!r.secret || r.visited) visible.Add(r);
            if (visible.Count == 0) return;

            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            foreach (var r in visible)
            {
                minX = Mathf.Min(minX, r.pos.x); maxX = Mathf.Max(maxX, r.pos.x);
                minY = Mathf.Min(minY, r.pos.y); maxY = Mathf.Max(maxY, r.pos.y);
            }

            naturalSize = new Vector2((maxX - minX) * step + roomSize, (maxY - minY) * step + roomSize);
            content.sizeDelta = naturalSize;

            // Centro de una celda, con el origen arriba a la izquierda del contenido (Norte arriba).
            Vector2 Center(GridPos p) => new Vector2((p.x - minX) * step + roomSize * 0.5f, -((maxY - p.y) * step + roomSize * 0.5f));

            // Conexiones primero, para que las salas queden encima.
            var current = CurrentCorridor;
            int currentRoom = CurrentRoomId;
            focus = naturalSize * new Vector2(0.5f, -0.5f);
            if (currentRoom >= 0) focus = Center(map.Get(currentRoom).pos);
            else if (current != null) focus = (Center(map.Get(current.fromId).pos) + Center(map.Get(current.toId).pos)) * 0.5f;
            if (corridors)
            {
                foreach (var c in builder.Corridors)
                {
                    if (c == null || c.Node.hidden) continue;
                    var a = map.Get(c.Node.fromId);
                    var b = map.Get(c.Node.toId);
                    if ((a.secret && !a.visited) || (b.secret && !b.visited)) continue;
                    bool isCurrent = current != null && current.id == c.Node.id;
                    DrawLink(Center(a.pos), Center(b.pos), isCurrent ? corridorThickness * 2f : corridorThickness,
                             isCurrent ? currentFrameColor : Dim(connectionColor, c.Node.visited));
                }
            }
            else
            {
                foreach (var room in visible)
                {
                    foreach (int otherId in room.connections)
                    {
                        if (otherId < room.id) continue;
                        var other = map.Get(otherId);
                        if (other.secret && !other.visited) continue;
                        DrawLink(Center(room.pos), Center(other.pos), doorThickness, connectionColor);
                    }
                }
            }

            foreach (var room in visible)
            {
                var center = Center(room.pos);
                if (room.id == currentRoom)
                    DrawRect("Current", center, Vector2.one * (roomSize + 6f), currentFrameColor);
                DrawRect($"Room {room.id}", center, Vector2.one * roomSize, Dim(ColorFor(room), room.visited));
            }

            ApplySettings();
        }

        /// <summary>
        /// Escala de opciones sobre el contenido. A escala 1 el piso cabe entero en el marco; si ampliado no cabe,
        /// se centra en la posición actual sin dejar huecos en los bordes.
        /// </summary>
        private void PlaceContent()
        {
            if (content == null || naturalSize == Vector2.zero) return;

            var area = frameSize - Vector2.one * (border + padding) * 2f;
            float fit = Mathf.Min(1f, area.x / naturalSize.x, area.y / naturalSize.y);
            float scale = fit * GameplaySettings.MinimapScale;
            content.localScale = Vector3.one * scale;

            var scaled = naturalSize * scale;
            // Desplazamiento del centro del contenido respecto al centro del marco, por eje.
            float Offset(float size, float available, float focusFromCenter)
            {
                if (size <= available) return 0f;                 // cabe: centrado
                float limit = (size - available) * 0.5f;
                return Mathf.Clamp(-focusFromCenter, -limit, limit); // no cabe: la posición actual al centro
            }
            var focusFromCenter = new Vector2(focus.x - naturalSize.x * 0.5f, focus.y + naturalSize.y * 0.5f) * scale;
            content.anchoredPosition = new Vector2(Offset(scaled.x, area.x, focusFromCenter.x),
                                                   Offset(scaled.y, area.y, focusFromCenter.y));
        }

        // ------------------------------------------------------------------ Semilla

        private string seedFormat;

        private void OnSeedTextChanged(string value)
        {
            seedFormat = value;
            shownSeed = int.MinValue; // se reescribe en el siguiente fotograma
        }

        private void UpdateSeed()
        {
            if (seedLabel == null) return;
            bool visible = SeedVisible && root.gameObject.activeSelf;
            seedLabel.gameObject.SetActive(visible);
            var run = RunManager.Instance != null ? RunManager.Instance.State : null;
            if (!visible || run == null || run.seed == shownSeed) return;
            shownSeed = run.seed;
            seedLabel.text = string.IsNullOrEmpty(seedFormat) ? $"#{run.seed}" : string.Format(seedFormat, run.seed);
        }

        private Color Dim(Color color, bool visited) => visited ? color : new Color(color.r, color.g, color.b, color.a * unvisitedAlpha);

        // Una conexión es siempre horizontal o vertical (puertas N/S/E/O).
        private void DrawLink(Vector2 a, Vector2 b, float thickness, Color color)
        {
            var center = (a + b) * 0.5f;
            var length = (b - a).magnitude;
            bool horizontal = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.y - a.y);
            DrawRect("Link", center, horizontal ? new Vector2(length, thickness) : new Vector2(thickness, length), color);
        }

        private void DrawRect(string name, Vector2 center, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(content, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = center;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            drawn.Add(go);
        }

        // ------------------------------------------------------------------ Marco

        private void Build()
        {
            var canvasGo = new GameObject("Minimap", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50; // HUD: por debajo de la pausa (300), los diálogos (400) y el fundido (500)
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Raíz anclada arriba a la derecha: la escala crece hacia abajo y a la izquierda.
            root = NewRect("Root", canvasGo.transform, new Vector2(1f, 1f));
            root.anchoredPosition = new Vector2(-margin.x, -margin.y);
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            // Marco de tamaño fijo (esquinas rectas: imágenes sin sprite) → fondo que recorta → contenido.
            frame = NewRect("Frame", root, new Vector2(1f, 1f));
            frame.sizeDelta = frameSize;
            AddImage(frame, frameColor);
            background = NewRect("Background", frame, new Vector2(0.5f, 0.5f));
            background.sizeDelta = frameSize - Vector2.one * border * 2f;
            AddImage(background, backgroundColor);
            background.gameObject.AddComponent<RectMask2D>(); // al ampliar, lo que no cabe se recorta
            content = NewRect("Content", background, new Vector2(0.5f, 0.5f));

            // Semilla bajo el marco, alineada a la derecha. Fuera de la raíz: no le afecta la opacidad.
            var seedRect = NewRect("Seed", canvasGo.transform, new Vector2(1f, 1f));
            seedRect.anchoredPosition = new Vector2(-margin.x, -margin.y - frameSize.y - 4f);
            seedRect.sizeDelta = new Vector2(frameSize.x, 28f);
            seedLabel = seedRect.gameObject.AddComponent<Text>();
            seedLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            seedLabel.fontSize = 20;
            seedLabel.color = seedColor;
            seedLabel.alignment = TextAnchor.UpperRight;
            seedLabel.raycastTarget = false;
            var outline = seedRect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.7f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            ApplySettings();
        }

        private static RectTransform NewRect(string name, Transform parent, Vector2 anchorAndPivot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchorAndPivot;
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }

        private static void AddImage(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private void ApplySettings()
        {
            if (root == null) return;
            group.alpha = GameplaySettings.MinimapOpacity; // marco y mapa (la semilla va aparte)
            PlaceContent();                                 // la escala solo afecta a lo de dentro
        }

        /// <summary>Lo usan las herramientas de editor al preparar la escena.</summary>
        public void SetUp(MapBuilder mapBuilder) => builder = mapBuilder;
    }
}
