using System.Collections.Generic;
using Balatruc.Core.Map;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace Balatruc.Map
{
    /// <summary>
    /// Brújula de la exploración, arriba en el centro: de dónde vienes, dónde estás y adónde ir.
    ///   · Sala a sala:        anterior — ACTUAL — siguiente
    ///   · Salas y pasillos:   anterior — pasillo — ACTUAL — pasillo — siguiente
    ///                         (dentro de un pasillo: anterior — PASILLO — siguiente)
    /// «Anterior» es la sala de la que vienes; «siguiente», la próxima sala del camino más corto hacia la salida
    /// o el jefe (sin pasar por la sala secreta sin descubrir). Cada sala lleva su color (el del mapa: tesoro
    /// amarillo, jefe rojo) y el nombre de su tipo; la actual, un marco dorado. Las salas y los pasillos van unidos
    /// sin huecos. Marco de esquinas rectas solo de borde (interior transparente).
    /// Oculta por defecto: se activa en Opciones (GameplaySettings.CompassVisible). La escala de la interfaz
    /// (GameplaySettings.HudScale) la agranda sin moverla de su sitio. La crea ExplorationHud.
    /// </summary>
    public sealed class CompassView : MonoBehaviour
    {
        private static readonly Color Crema = new Color32(0xFB, 0xEB, 0xC9, 0xFF);
        private static readonly Color Oro = new Color32(0xF9, 0xAC, 0x13, 0xFF);

        [SerializeField] private MapBuilder builder;
        [SerializeField] private MinimapView colors;

        [Header("Tamaño (px a 1920×1080)")]
        [SerializeField] private float height = 104f;
        [SerializeField] private float nodeSize = 34f;
        [SerializeField] private float slotWidth = 140f;
        [SerializeField] private float corridorWidth = 60f;
        [SerializeField] private float frameThickness = 3f;
        [SerializeField] private float topMargin = 20f;

        [Header("Textos (tabla UI)")]
        [SerializeField] private LocalizedString startName = new LocalizedString("UI", "map.room.start");
        [SerializeField] private LocalizedString combatName = new LocalizedString("UI", "map.room.combat");
        [SerializeField] private LocalizedString guardianName = new LocalizedString("UI", "map.room.guardian");
        [SerializeField] private LocalizedString eventName = new LocalizedString("UI", "map.room.event");
        [SerializeField] private LocalizedString chestName = new LocalizedString("UI", "map.room.chest");
        [SerializeField] private LocalizedString shopName = new LocalizedString("UI", "map.room.shop");
        [SerializeField] private LocalizedString exitName = new LocalizedString("UI", "map.room.exit");
        [SerializeField] private LocalizedString bossName = new LocalizedString("UI", "map.room.boss");
        [SerializeField] private LocalizedString emptyName = new LocalizedString("UI", "map.room.empty");
        [SerializeField] private LocalizedString corridorName = new LocalizedString("UI", "map.corridor");

        private RectTransform root;
        private RectTransform content;
        private RectTransform frame;
        private readonly List<GameObject> drawn = new List<GameObject>();
        private readonly Dictionary<LocalizedString, string> names = new Dictionary<LocalizedString, string>();
        private readonly List<(LocalizedString text, LocalizedString.ChangeHandler handler)> bindings =
            new List<(LocalizedString, LocalizedString.ChangeHandler)>();

        private FloorMap trackedMap;
        private int lastRoomId = -1;
        private int previousRoomId = -1;
        private int drawnKey;
        private int namesVersion;

        public void SetUp(MapBuilder mapBuilder, MinimapView mapColors)
        {
            builder = mapBuilder;
            colors = mapColors;
        }

        private void OnEnable()
        {
            GameplaySettings.Changed += ApplyScale;
            foreach (var text in new[] { startName, combatName, guardianName, eventName, chestName, shopName, exitName, bossName, emptyName, corridorName })
            {
                if (text == null || text.IsEmpty) continue;
                var key = text;
                LocalizedString.ChangeHandler handler = value => { names[key] = value; namesVersion++; };
                bindings.Add((text, handler));
                text.StringChanged += handler;
            }
        }

        private void OnDisable()
        {
            GameplaySettings.Changed -= ApplyScale;
            foreach (var (text, handler) in bindings) text.StringChanged -= handler;
            bindings.Clear();
        }

        private void OnDestroy()
        {
            if (root != null) Destroy(root.parent.gameObject);
        }

        private void LateUpdate()
        {
            if (builder == null) return;
            if (root == null) Build();

            var map = builder.Map;
            bool visible = map != null && GameplaySettings.CompassVisible;
            root.gameObject.SetActive(visible);
            if (map == null) return;

            TrackPrevious(map);
            if (!visible) return;

            int key = StateKey(map);
            if (key == drawnKey) return;
            drawnKey = key;
            Redraw(map);
        }

        // ------------------------------------------------------------------ Estado

        private int CurrentRoomId =>
            builder.RoomNavigator != null && builder.RoomNavigator.Current != null ? builder.RoomNavigator.Current.Node.id : -1;

        private CorridorController CurrentCorridor =>
            builder.CorridorMode && builder.CorridorNavigator != null ? builder.CorridorNavigator.Current : null;

        // La sala anterior es la última en la que se estuvo antes de la actual (se reinicia al cambiar de piso).
        private void TrackPrevious(FloorMap map)
        {
            if (map != trackedMap)
            {
                trackedMap = map;
                lastRoomId = -1;
                previousRoomId = -1;
            }
            int current = CurrentRoomId;
            if (current < 0 || current == lastRoomId) return;
            previousRoomId = lastRoomId;
            lastRoomId = current;
        }

        private int StateKey(FloorMap map)
        {
            unchecked
            {
                int key = map.GetHashCode();
                key = key * 31 + CurrentRoomId;
                key = key * 31 + previousRoomId;
                var corridor = CurrentCorridor;
                key = key * 31 + (corridor != null ? corridor.Node.id * 7 + corridor.EnteredFromRoomId : -1);
                key = key * 31 + namesVersion;
                key = key * 31 + (colors != null ? colors.ColorsVersion : 0);
                foreach (var r in map.rooms) key = key * 31 + (r.visited ? 1 : 0);
                return key;
            }
        }

        /// <summary>Próxima sala del camino más corto de `from` a la salida (-1 si ya es la salida o no hay camino).</summary>
        private static int NextTowardsExit(FloorMap map, int from)
        {
            if (from < 0 || from == map.exitId) return -1;
            var parent = new Dictionary<int, int> { [map.exitId] = -1 };
            var queue = new Queue<int>();
            queue.Enqueue(map.exitId);
            while (queue.Count > 0)
            {
                int room = queue.Dequeue();
                foreach (int next in map.Get(room).connections)
                {
                    if (parent.ContainsKey(next)) continue;
                    var node = map.Get(next);
                    if (node.secret && !node.visited) continue; // la secreta sin descubrir no guía
                    parent[next] = room;
                    if (next == from) return room;             // recorrido desde la salida: el padre es el siguiente paso
                    queue.Enqueue(next);
                }
            }
            return -1;
        }

        // ------------------------------------------------------------------ Dibujo

        private enum SlotKind { Room, Corridor, Empty }

        private struct Slot
        {
            public SlotKind kind;
            public RoomNode room;
            public bool current;
            public bool link; // hueco de pasillo (más estrecho)
        }

        private void Redraw(FloorMap map)
        {
            foreach (var go in drawn) Destroy(go);
            drawn.Clear();

            var slots = new List<Slot>();
            var corridor = CurrentCorridor;
            bool corridors = builder.CorridorMode;

            if (corridor != null)
            {
                // Dentro de un pasillo: de dónde vienes — PASILLO — adónde lleva.
                int from = corridor.EnteredFromRoomId;
                int to = corridor.Node.Other(from);
                slots.Add(RoomSlot(map, from));
                slots.Add(new Slot { kind = SlotKind.Corridor, current = true, link = true });
                slots.Add(RoomSlot(map, to));
            }
            else
            {
                int current = CurrentRoomId;
                int next = NextTowardsExit(map, current);
                slots.Add(RoomSlot(map, previousRoomId));
                if (corridors) slots.Add(new Slot { kind = previousRoomId >= 0 ? SlotKind.Corridor : SlotKind.Empty, link = true });
                var here = RoomSlot(map, current);
                here.current = true;
                slots.Add(here);
                if (corridors) slots.Add(new Slot { kind = next >= 0 ? SlotKind.Corridor : SlotKind.Empty, link = true });
                slots.Add(RoomSlot(map, next));
            }

            float width = 0f;
            foreach (var slot in slots) width += Width(slot);
            frame.sizeDelta = new Vector2(width + 32f, height);
            content.sizeDelta = new Vector2(width, height);

            // Centro de cada hueco.
            var centers = new float[slots.Count];
            float x = -width * 0.5f;
            for (int i = 0; i < slots.Count; i++)
            {
                float w = Width(slots[i]);
                centers[i] = x + w * 0.5f;
                x += w;
            }

            // Uniones primero (quedan debajo de las salas), de borde a borde de las salas, sin huecos.
            // Hasta dónde llega una unión por un lado: el borde de la sala vecina, o el del hueco si no hay sala.
            float Edge(int i, int towards) =>
                slots[i].kind == SlotKind.Room
                    ? centers[i] + towards * nodeSize * 0.5f
                    : centers[i] + towards * Width(slots[i]) * 0.5f;

            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot.kind == SlotKind.Corridor)
                {
                    // Pasillo: de la sala de la izquierda a la de la derecha.
                    float left = i > 0 ? Edge(i - 1, 1) : centers[i] - Width(slot) * 0.5f;
                    float right = i < slots.Count - 1 ? Edge(i + 1, -1) : centers[i] + Width(slot) * 0.5f;
                    Link(left, right, slot.current ? 10f : 6f, slot.current ? Oro : new Color(1f, 1f, 1f, 0.75f));
                }
                else if (!corridors && slot.kind == SlotKind.Room && i < slots.Count - 1 && slots[i + 1].kind == SlotKind.Room)
                {
                    // Sala a sala: puerta entre dos salas.
                    Link(Edge(i, 1), Edge(i + 1, -1), 6f, new Color(1f, 1f, 1f, 0.75f));
                }
            }

            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                float w = Width(slot);
                float center = centers[i];
                switch (slot.kind)
                {
                    case SlotKind.Room:
                        if (slot.current) Rect(new Vector2(center, 10f), Vector2.one * (nodeSize + 8f), Oro);
                        Rect(new Vector2(center, 10f), Vector2.one * nodeSize, colors != null ? colors.ColorFor(slot.room) : Color.white);
                        Label(new Vector2(center, -30f), w, RoomName(slot.room), slot.current);
                        break;
                    case SlotKind.Corridor:
                        if (slot.current) Label(new Vector2(center, -30f), w + 80f, Name(corridorName), true);
                        break;
                    case SlotKind.Empty:
                        if (!slot.link) Label(new Vector2(center, 10f), w, "—", false);
                        break;
                }
            }
        }

        private void Link(float left, float right, float thickness, Color color)
        {
            if (right <= left) return;
            Rect(new Vector2((left + right) * 0.5f, 10f), new Vector2(right - left, thickness), color);
        }

        private Slot RoomSlot(FloorMap map, int id) =>
            id >= 0 ? new Slot { kind = SlotKind.Room, room = map.Get(id) } : new Slot { kind = SlotKind.Empty };

        private float Width(Slot slot) => slot.link ? corridorWidth : slotWidth;

        private string RoomName(RoomNode room)
        {
            if (room.guardian) return Name(guardianName);
            switch (room.type)
            {
                case RoomType.Start:  return Name(startName);
                case RoomType.Combat: return Name(combatName);
                case RoomType.Event:  return Name(eventName);
                case RoomType.Chest:  return Name(chestName);
                case RoomType.Shop:   return Name(shopName);
                case RoomType.Exit:   return Name(exitName);
                case RoomType.Boss:   return Name(bossName);
                case RoomType.Empty:  return Name(emptyName);
                default:              return "";
            }
        }

        private string Name(LocalizedString text) => text != null && names.TryGetValue(text, out var value) ? value : "";

        private void Rect(Vector2 center, Vector2 size, Color color)
        {
            var go = new GameObject("Mark", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(content, false);
            var rect = (RectTransform)go.transform;
            rect.anchoredPosition = center;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            drawn.Add(go);
        }

        private void Label(Vector2 center, float width, string value, bool bold)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(content, false);
            var rect = (RectTransform)go.transform;
            rect.anchoredPosition = center;
            rect.sizeDelta = new Vector2(width, 28f);
            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 18;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = bold ? Oro : Crema;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.text = value;
            // Sin fondo: un contorno oscuro para que se lea sobre el escenario.
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            drawn.Add(go);
        }

        // ------------------------------------------------------------------ Marco

        private void Build()
        {
            var canvasGo = new GameObject("Compass", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50; // HUD
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            root = NewRect("Root", canvasGo.transform, new Vector2(0.5f, 1f));
            root.anchoredPosition = new Vector2(0f, -topMargin);

            // Marco de esquinas rectas solo de borde: cuatro tiras crema, interior transparente.
            frame = NewRect("Frame", root, new Vector2(0.5f, 1f));
            Border(frame, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f));
            Border(frame, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f));
            Border(frame, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f));
            Border(frame, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f));
            content = NewRect("Content", frame, new Vector2(0.5f, 0.5f));

            ApplyScale();
        }

        private void Border(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.one * frameThickness; // a lo largo del borde se estira; de grosor, frameThickness
            var image = go.GetComponent<Image>();
            image.color = Crema;
            image.raycastTarget = false;
        }

        // Escala de la interfaz: crece desde arriba en el centro, sin moverse de su sitio.
        private void ApplyScale()
        {
            if (root != null) root.localScale = Vector3.one * GameplaySettings.HudScale;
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
    }
}
