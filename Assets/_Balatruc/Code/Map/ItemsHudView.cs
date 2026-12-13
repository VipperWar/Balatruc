using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using Balatruc.Data;
using Balatruc.Presentation.Hud;
using Balatruc.Run;
using UnityEngine;
using UnityEngine.UI;

namespace Balatruc.Map
{
    /// <summary>
    /// Objetos en el HUD, arriba a la derecha, como en The Binding of Isaac (lo monta ExplorationHud):
    ///   · Recuadro redondeado del objeto activo. Vacío: solo el marco, semitransparente, y el interior transparente.
    ///     Con objeto: marco opaco, fondo tinta translúcido, el icono (o sus iniciales si no tiene) y la tecla de usarlo.
    ///   · A su izquierda, la barra de carga: vertical, una parte por carga, se llena de abajo arriba (la de tiempo,
    ///     poco a poco). Llena, la barra y el marco se vuelven oro y laten (quietos con «Reducir animaciones»).
    ///     Al usarlo, el recuadro da un salto; sin carga, tiembla. Los activos de un solo uso no tienen barra.
    ///   · A la izquierda de la barra, las llaves (objeto Llave): su icono y «×N». Solo si hay alguna.
    ///   · Algo más abajo, los pasivos: sin marco ni fondo, en filas de derecha a izquierda. Solo con
    ///     Opciones › Accesibilidad › Mostrar objetos pasivos, y con su opacidad.
    /// Lee RunManager.Instance.Items: la lista se rehace solo cuando cambia; la barra se pinta en cada fotograma.
    /// </summary>
    public sealed class ItemsHudView : MonoBehaviour
    {
        private const float SlotSize = 88f;
        private const float Gap = 16f;            // entre el recuadro y la lista de pasivos
        private const float CellSize = 52f;
        private const float CellSpacing = 6f;
        private const int Columns = 4;
        private const int Radius = 12;            // radius.m del Design System
        private const int Stroke = 3;             // stroke.m
        private const float EmptyFrameAlpha = 0.4f;
        private const float FilledBackgroundAlpha = 0.55f;
        private const float BarWidth = 14f;
        private const float BarGap = 6f;          // entre la barra y el recuadro
        private const float BarPadding = 3f;
        private const float SegmentGap = 2f;
        private const float KeysSize = 44f;       // contador de llaves, a la izquierda de la barra
        private const float KeysGap = 12f;
        private const string KeyItemId = "llave";

        private static readonly Color Oro = new Color32(0xF9, 0xAC, 0x13, 0xFF);

        private Color crema;
        private Color tinta;
        private RectTransform slot;
        private Vector2 slotPosition;
        private Image frame;
        private Image background;
        private Image activeIcon;
        private Text activeInitials;
        private Text keyHint;

        private RectTransform bar;
        private Image barFrame;
        private RectTransform segmentsArea;
        private readonly List<(Image back, Image fill, RectTransform fillRect)> segments = new List<(Image, Image, RectTransform)>();

        private RectTransform keys;
        private Image keysIcon;
        private Text keysCount;
        private int shownKeys = -1;

        private RectTransform list;
        private CanvasGroup listGroup;
        private readonly List<GameObject> cells = new List<GameObject>();

        private int shownKey = int.MinValue;
        private bool hasActive;
        private float pulse;
        private float shake;

        public static float Width => Mathf.Max(Columns * CellSize + (Columns - 1) * CellSpacing, SlotSize + BarGap + BarWidth);
        public static float Height => SlotSize + Gap + 3 * CellSize + 2 * CellSpacing;

        /// <summary>Monta la vista dentro de <paramref name="parent"/> (pivote arriba a la derecha).</summary>
        public static ItemsHudView Create(RectTransform parent, Color crema, Color tinta, string useKeyLabel, Action onSlotClicked)
        {
            var view = parent.gameObject.AddComponent<ItemsHudView>();
            view.crema = crema;
            view.tinta = tinta;
            view.Build(parent, useKeyLabel, onSlotClicked);
            view.ApplySettings();
            return view;
        }

        /// <summary>Animación al usar el activo.</summary>
        public void PlayUsed() => pulse = 1f;

        /// <summary>Animación al intentar usarlo sin carga.</summary>
        public void PlayDenied() => shake = 1f;

        private void OnEnable() => GameplaySettings.Changed += ApplySettings;
        private void OnDisable() => GameplaySettings.Changed -= ApplySettings;

        private void Update()
        {
            if (slot == null) return;
            Refresh();
            UpdateKeys();
            UpdateBar();
            Animate();
        }

        // ------------------------------------------------------------------ Contenido

        private void Refresh()
        {
            var run = RunManager.Instance != null ? RunManager.Instance : null;
            var state = run != null ? run.State : null;
            int key = state == null ? 0
                : HashCode.Combine(RuntimeHelpers.GetHashCode(state), state.activeItemId, state.itemIds?.Count ?? 0);
            if (key == shownKey) return;
            shownKey = key;

            ShowActive(state != null ? run.Items.ActiveItem : null);

            foreach (var cell in cells) Destroy(cell);
            cells.Clear();
            if (state == null) return;
            foreach (var item in run.Items.Passives) cells.Add(Cell(item));
        }

        private void ShowActive(ItemDefinition item)
        {
            hasActive = item != null;
            background.color = new Color(tinta.r, tinta.g, tinta.b, hasActive ? FilledBackgroundAlpha : 0f);
            keyHint.enabled = hasActive;

            bool hasIcon = hasActive && item.Icon != null;
            activeIcon.enabled = hasIcon;
            activeIcon.sprite = hasIcon ? item.Icon : null;
            activeInitials.enabled = hasActive && !hasIcon;
            activeInitials.text = hasActive ? Initials(item) : "";
        }

        /// <summary>Contador de llaves (objeto Llave): el icono de la Llave y «×N». Oculto sin llaves.</summary>
        private void UpdateKeys()
        {
            var run = RunManager.Instance;
            int count = run != null && run.State != null ? run.Items.Keys : 0;
            if (count == shownKeys) return;
            shownKeys = count;

            keys.gameObject.SetActive(count > 0);
            if (count <= 0) return;
            if (keysIcon.sprite == null)
            {
                var key = ItemCatalog.Instance != null ? ItemCatalog.Instance.Find(KeyItemId) : null;
                keysIcon.sprite = key != null ? key.Icon : null;
                keysIcon.enabled = keysIcon.sprite != null;
            }
            keysCount.text = keysIcon.enabled ? $"×{count}" : $"Llaves ×{count}";
        }

        private void UpdateBar()
        {
            var run = RunManager.Instance;
            var items = run != null && run.State != null ? run.Items : null;
            int parts = items != null ? items.ActiveParts : 0;
            bool ready = items != null && items.ActiveReady;
            float fill = items != null ? items.ActiveFill : 0f;

            // El marco: tenue sin objeto, crema con objeto, oro (latiendo) cuando se puede usar.
            float glow = ready && !GameplaySettings.ReduceMotion ? 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 4f) : 1f;
            var frameColor = !hasActive ? crema : ready ? Oro : crema;
            frame.color = new Color(frameColor.r, frameColor.g, frameColor.b, hasActive ? glow : EmptyFrameAlpha);

            bar.gameObject.SetActive(parts > 0);
            if (parts <= 0) return;
            if (segments.Count != parts) BuildSegments(parts);

            barFrame.color = ready ? Oro : crema;
            var fillColor = ready ? Oro : crema;
            for (int i = 0; i < parts; i++)
            {
                var (back, segmentFill, fillRect) = segments[i];
                float amount = Mathf.Clamp01(fill * parts - i);
                fillRect.anchorMax = new Vector2(1f, amount);
                segmentFill.enabled = amount > 0f;
                segmentFill.color = fillColor;
                back.color = new Color(crema.r, crema.g, crema.b, 0.15f);
            }
        }

        private void Animate()
        {
            if (pulse > 0f)
            {
                pulse = Mathf.Max(0f, pulse - Time.unscaledDeltaTime * 5f);
                slot.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(pulse * Mathf.PI));
            }
            if (shake > 0f)
            {
                shake = Mathf.Max(0f, shake - Time.unscaledDeltaTime * 3.5f);
                float offset = GameplaySettings.ReduceMotion ? 0f : Mathf.Sin(Time.unscaledTime * 70f) * 5f * shake;
                slot.anchoredPosition = slotPosition + new Vector2(offset, 0f);
            }
        }

        private void ApplySettings()
        {
            if (list == null) return;
            list.gameObject.SetActive(GameplaySettings.ShowPassiveItems);
            listGroup.alpha = GameplaySettings.PassiveItemsOpacity;
        }

        private GameObject Cell(ItemDefinition item)
        {
            var go = new GameObject($"Item {item.Id}", typeof(RectTransform));
            go.transform.SetParent(list, false);

            if (item.Icon != null)
            {
                var icon = Icon(go.transform, "Icon", Vector2.zero);
                icon.sprite = item.Icon;
            }
            else
            {
                var text = ExplorationHud.NewText(go.transform, "Initials", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * CellSize, 22);
                text.alignment = TextAnchor.MiddleCenter;
                text.text = Initials(item);
            }
            return go;
        }

        /// <summary>Mientras los objetos no tengan icono: «Lentes de la verdad» → «LV».</summary>
        private static string Initials(ItemDefinition item)
        {
            string name = item.DisplayName;
            var initials = new StringBuilder();
            foreach (string word in name.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (word.Length < 3) continue; // de, la, el...
                initials.Append(char.ToUpperInvariant(word[0]));
                if (initials.Length == 2) break;
            }
            if (initials.Length > 0) return initials.ToString();
            return name.Length <= 2 ? name.ToUpperInvariant() : name.Substring(0, 2).ToUpperInvariant();
        }

        // ------------------------------------------------------------------ UI

        private void Build(RectTransform parent, string useKeyLabel, Action onSlotClicked)
        {
            // Recuadro del objeto activo: fondo y marco, con las esquinas redondeadas.
            var slotGo = new GameObject("ActiveItem", typeof(RectTransform), typeof(Image), typeof(Button));
            slotGo.transform.SetParent(parent, false);
            slot = (RectTransform)slotGo.transform;
            slot.anchorMin = slot.anchorMax = new Vector2(1f, 1f);
            slot.pivot = new Vector2(0.5f, 0.5f); // centro: el salto al usarlo no lo desplaza
            slotPosition = new Vector2(-SlotSize * 0.5f, -SlotSize * 0.5f);
            slot.anchoredPosition = slotPosition;
            slot.sizeDelta = Vector2.one * SlotSize;

            background = slotGo.GetComponent<Image>();
            background.sprite = RoundedSprite.Fill(Radius);
            background.type = Image.Type.Sliced;

            frame = Stretch(slot, "Frame").gameObject.AddComponent<Image>();
            frame.sprite = RoundedSprite.Frame(Radius, Stroke);
            frame.type = Image.Type.Sliced;
            frame.raycastTarget = false;

            activeIcon = Icon(slot, "Icon", Vector2.one * 14f);
            activeInitials = ExplorationHud.NewText(slot, "Initials", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * SlotSize, 34);
            activeInitials.alignment = TextAnchor.MiddleCenter;

            keyHint = ExplorationHud.NewText(slot, "Key", new Vector2(1f, 0f), new Vector2(-8f, 4f), new Vector2(60f, 24f), 18);
            keyHint.alignment = TextAnchor.LowerRight;
            keyHint.text = useKeyLabel;

            var button = slotGo.GetComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => onSlotClicked?.Invoke());

            // Barra de carga, a la izquierda del recuadro.
            var barGo = new GameObject("ChargeBar", typeof(RectTransform), typeof(Image));
            barGo.transform.SetParent(parent, false);
            bar = (RectTransform)barGo.transform;
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(1f, 1f);
            bar.anchoredPosition = new Vector2(-(SlotSize + BarGap), 0f);
            bar.sizeDelta = new Vector2(BarWidth, SlotSize);
            var barBackground = barGo.GetComponent<Image>();
            barBackground.sprite = RoundedSprite.Fill(5);
            barBackground.type = Image.Type.Sliced;
            barBackground.color = new Color(tinta.r, tinta.g, tinta.b, FilledBackgroundAlpha);
            barBackground.raycastTarget = false;
            barFrame = Stretch(bar, "Frame").gameObject.AddComponent<Image>();
            barFrame.sprite = RoundedSprite.Frame(5, 2);
            barFrame.type = Image.Type.Sliced;
            barFrame.raycastTarget = false;
            segmentsArea = Stretch(bar, "Segments", BarPadding);
            barGo.SetActive(false);

            // Llaves: a la izquierda de la barra, centradas con el recuadro. Solo con alguna.
            var keysGo = new GameObject("Keys", typeof(RectTransform));
            keysGo.transform.SetParent(parent, false);
            keys = (RectTransform)keysGo.transform;
            keys.anchorMin = keys.anchorMax = keys.pivot = new Vector2(1f, 1f);
            keys.anchoredPosition = new Vector2(-(SlotSize + BarGap + BarWidth + KeysGap), -(SlotSize - KeysSize) * 0.5f);
            keys.sizeDelta = new Vector2(KeysSize * 2f, KeysSize);
            var iconRect = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            iconRect.SetParent(keys, false);
            iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.sizeDelta = Vector2.one * KeysSize;
            keysIcon = iconRect.GetComponent<Image>();
            keysIcon.preserveAspect = true;
            keysIcon.raycastTarget = false;
            keysCount = ExplorationHud.NewText(keys, "Count", new Vector2(1f, 0.5f), Vector2.zero, new Vector2(KeysSize * 2f, KeysSize), 26);
            keysCount.alignment = TextAnchor.MiddleRight;
            keysCount.horizontalOverflow = HorizontalWrapMode.Overflow; // sin icono, «Llaves ×N» no cabe: crece a la izquierda
            keysGo.SetActive(false);

            // Pasivos: transparentes, sin marco.
            var listGo = new GameObject("Passives", typeof(RectTransform), typeof(GridLayoutGroup), typeof(CanvasGroup));
            listGo.transform.SetParent(parent, false);
            list = (RectTransform)listGo.transform;
            list.anchorMin = list.anchorMax = list.pivot = new Vector2(1f, 1f);
            list.anchoredPosition = new Vector2(0f, -(SlotSize + Gap));
            list.sizeDelta = new Vector2(Columns * CellSize + (Columns - 1) * CellSpacing, Height - SlotSize - Gap);
            listGroup = listGo.GetComponent<CanvasGroup>();
            listGroup.interactable = false;
            listGroup.blocksRaycasts = false;

            var grid = listGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = Vector2.one * CellSize;
            grid.spacing = Vector2.one * CellSpacing;
            grid.startCorner = GridLayoutGroup.Corner.UpperRight;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperRight;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Columns;

            ShowActive(null);
        }

        /// <summary>Una parte por carga, de abajo arriba; cada una con su fondo tenue y su relleno.</summary>
        private void BuildSegments(int parts)
        {
            foreach (var (back, _, _) in segments) Destroy(back.gameObject);
            segments.Clear();

            for (int i = 0; i < parts; i++)
            {
                var segment = new GameObject($"Part {i + 1}", typeof(RectTransform), typeof(Image));
                segment.transform.SetParent(segmentsArea, false);
                var rect = (RectTransform)segment.transform;
                rect.anchorMin = new Vector2(0f, (float)i / parts);
                rect.anchorMax = new Vector2(1f, (float)(i + 1) / parts);
                rect.offsetMin = new Vector2(0f, i == 0 ? 0f : SegmentGap * 0.5f);
                rect.offsetMax = new Vector2(0f, i == parts - 1 ? 0f : -SegmentGap * 0.5f);
                var back = segment.GetComponent<Image>();
                back.sprite = RoundedSprite.Fill(2);
                back.type = Image.Type.Sliced;
                back.raycastTarget = false;

                var fillRect = Stretch(rect, "Fill");
                fillRect.anchorMax = new Vector2(1f, 0f);
                var fill = fillRect.gameObject.AddComponent<Image>();
                fill.sprite = RoundedSprite.Fill(2);
                fill.type = Image.Type.Sliced;
                fill.raycastTarget = false;

                segments.Add((back, fill, fillRect));
            }
        }

        private static RectTransform Stretch(Transform parent, string name, float inset = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = -Vector2.one * inset;
            return rect;
        }

        private static Image Icon(Transform parent, string name, Vector2 inset)
        {
            var image = Stretch(parent, name, inset.x).gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }
    }
}
