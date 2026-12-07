using System.Collections.Generic;
using Balatruc.Core.Map;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.UI;

namespace Balatruc.Map
{
    /// <summary>
    /// Mapa del piso (GDD 10.4: tecla M). Se abre centrado sobre la exploración, sin pausar, y se cierra con M o Esc.
    /// También lo abre el botón M del HUD (ExplorationHud).
    ///
    /// Cambia según el modo de mapa:
    ///   · Sala a sala: salas pegadas, unidas por una puerta corta y gruesa.
    ///   · Salas y pasillos: salas separadas, unidas por un pasillo largo y fino; el pasillo actual se resalta.
    ///
    /// Se ven todas las salas salvo la secreta, que aparece al entrar en ella (y su puerta o pasillo, al cruzarlo).
    /// Las salas sin visitar se ven más apagadas; la actual lleva un marco. Color por tipo de sala (por defecto:
    /// tesoro amarillo, jefe rojo, el resto blanco), editable en el inspector y por código (SetColor), pensado para
    /// un futuro submenú de opciones; la brújula usa los mismos colores.
    ///
    /// El marco tiene siempre el mismo tamaño. La escala de opciones solo amplía lo de dentro: a escala 1 el piso
    /// entero cabe en el marco y, si al ampliar no cabe, se centra en la sala o el pasillo actual (lo que sobra se
    /// recorta). La opacidad de opciones afecta al marco y al mapa.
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
        [Tooltip("Sala vacía (sin contenido, de paso).")]
        [SerializeField] private Color emptyColor = new Color32(0x8C, 0x8C, 0x8C, 0xFF); // gris

        [Header("Colores del minimapa")]
        [SerializeField] private Color connectionColor = new Color(1f, 1f, 1f, 0.8f);
        [SerializeField] private Color currentFrameColor = new Color32(0xF9, 0xAC, 0x13, 0xFF); // oro: sala o pasillo actual
        [SerializeField] private Color frameColor = new Color32(0xFB, 0xEB, 0xC9, 0xFF);        // crema
        [SerializeField] private Color backgroundColor = new Color(0.012f, 0.125f, 0.153f, 0.9f); // tinta
        [Tooltip("Multiplica la opacidad de las salas que aún no se han visitado.")]
        [SerializeField, Range(0.1f, 1f)] private float unvisitedAlpha = 0.4f;

        [Header("Marco (px a 1920×1080; no cambia con la escala de opciones)")]
        [SerializeField] private Vector2 panelSize = new Vector2(720f, 520f);

        [Header("Mapa (px a 1920×1080, antes de la escala de opciones)")]
        [SerializeField, Min(8f)] private float panelRoomSize = 56f;
        [SerializeField, Min(2f)] private float panelDoorGap = 12f;       // sala a sala
        [SerializeField, Min(2f)] private float panelDoorThickness = 18f;
        [SerializeField, Min(6f)] private float panelCorridorGap = 44f;   // salas y pasillos
        [SerializeField, Min(1f)] private float panelCorridorThickness = 8f;
        [SerializeField, Min(0f)] private float panelPadding = 24f;
        [SerializeField, Min(1f)] private float panelBorder = 4f;

        private RectTransform root;
        private CanvasGroup group;
        private RectTransform content;
        private RectTransform frame;
        private RectTransform background;
        private readonly List<GameObject> drawn = new List<GameObject>();
        private int drawnKey;
        private int colorsVersion;
        private Vector2 naturalSize;     // tamaño del piso dibujado a escala 1
        private Vector2 focus;           // centro de la sala o pasillo actual, en coordenadas del contenido

        /// <summary>El mapa está abierto.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Fotograma en que se cerró con Esc: la pausa no debe abrirse con la misma pulsación.</summary>
        public static int EscClosedFrame { get; private set; } = -1;

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (builder == null || builder.Map == null) return;
            IsOpen = true;
            drawnKey = 0; // redibujar al abrir
        }

        public void Close() => IsOpen = false;

        /// <summary>Cerrar con Esc (lo llama ExplorationHud antes que la pausa).</summary>
        public bool CloseWithEsc()
        {
            if (!IsOpen) return false;
            Close();
            EscClosedFrame = Time.frameCount;
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => EscClosedFrame = -1;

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
                case RoomType.Empty:  return emptyColor;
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
                case RoomType.Empty:  emptyColor = color; break;
            }
            colorsVersion++;
        }

        public Color GuardianColor
        {
            get => guardianColor;
            set { guardianColor = value; colorsVersion++; }
        }

        /// <summary>Color de una sala concreta (el guardián tiene el suyo). Lo usa también la brújula.</summary>
        public Color ColorFor(RoomNode room) => room.guardian ? guardianColor : GetColor(room.type);

        /// <summary>Para la brújula: versión de los colores, para saber cuándo redibujar.</summary>
        public int ColorsVersion => colorsVersion;

        private void OnEnable() => GameplaySettings.Changed += ApplySettings;
        private void OnDisable() => GameplaySettings.Changed -= ApplySettings;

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
            if (map == null) IsOpen = false;
            root.gameObject.SetActive(IsOpen);
            if (!IsOpen) return;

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
            float gap = corridors ? panelCorridorGap : panelDoorGap;
            float step = panelRoomSize + gap;

            var visible = new List<RoomNode>();
            foreach (var r in map.rooms) if (!r.secret || r.visited) visible.Add(r);
            if (visible.Count == 0) return;

            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            foreach (var r in visible)
            {
                minX = Mathf.Min(minX, r.pos.x); maxX = Mathf.Max(maxX, r.pos.x);
                minY = Mathf.Min(minY, r.pos.y); maxY = Mathf.Max(maxY, r.pos.y);
            }

            naturalSize = new Vector2((maxX - minX) * step + panelRoomSize, (maxY - minY) * step + panelRoomSize);
            content.sizeDelta = naturalSize;

            // Centro de una celda, con el origen arriba a la izquierda del contenido (Norte arriba).
            Vector2 Center(GridPos p) => new Vector2((p.x - minX) * step + panelRoomSize * 0.5f, -((maxY - p.y) * step + panelRoomSize * 0.5f));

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
                    DrawLink(Center(a.pos), Center(b.pos), isCurrent ? panelCorridorThickness * 2f : panelCorridorThickness,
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
                        DrawLink(Center(room.pos), Center(other.pos), panelDoorThickness, connectionColor);
                    }
                }
            }

            foreach (var room in visible)
            {
                var center = Center(room.pos);
                if (room.id == currentRoom)
                    DrawRect("Current", center, Vector2.one * (panelRoomSize + 6f), currentFrameColor);
                DrawRect($"Room {room.id}", center, Vector2.one * panelRoomSize, Dim(ColorFor(room), room.visited));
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

            var area = panelSize - Vector2.one * (panelBorder + panelPadding) * 2f;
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
            canvas.sortingOrder = 250; // sobre el HUD (50); por debajo de la pausa (300), los diálogos (400) y el fundido (500)
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Raíz centrada en pantalla.
            root = NewRect("Root", canvasGo.transform, new Vector2(0.5f, 0.5f));
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            // Marco de tamaño fijo (esquinas rectas: imágenes sin sprite) → fondo que recorta → contenido.
            frame = NewRect("Frame", root, new Vector2(0.5f, 0.5f));
            frame.sizeDelta = panelSize;
            AddImage(frame, frameColor);
            background = NewRect("Background", frame, new Vector2(0.5f, 0.5f));
            background.sizeDelta = panelSize - Vector2.one * panelBorder * 2f;
            AddImage(background, backgroundColor);
            background.gameObject.AddComponent<RectMask2D>(); // al ampliar, lo que no cabe se recorta
            content = NewRect("Content", background, new Vector2(0.5f, 0.5f));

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
