using System;
using Balatruc.Core.Common;
using Balatruc.Data;
using Balatruc.Presentation.Hud;
using Balatruc.Rewards;
using Balatruc.Run;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace Balatruc.Map
{
    /// <summary>
    /// Interfaz provisional de la tienda (la abre ShopStall). Se crea por código, como ConfirmDialog, con los colores
    /// del Design System (§3, §8.4): columna izquierda con el título, la bolsa, el piso y los botones (Renovar, Salir);
    /// a la derecha, los objetos a la venta con su precio y, debajo, los sobres de cartas.
    /// Esc o «Salir» la cierran. Va por debajo de ConfirmDialog (el cambio de activo se pregunta encima).
    /// </summary>
    public sealed class ShopView : MonoBehaviour
    {
        // Design System §3.
        private static readonly Color Tinta = Hex(0x032027);
        private static readonly Color TintaSuave = Hex(0x2E3B3F);
        private static readonly Color Crema = Hex(0xFBEBC9);
        private static readonly Color Oro = Hex(0xF9AC13);
        private static readonly Color Rojo = Hex(0xE04A1F);
        private static readonly Color Verde = Hex(0x4E8A3A);
        private static readonly Color Garbanzo = Hex(0xECC478);
        private static readonly Color Madera = Hex(0x5A3E1D);
        private static readonly Color Gris = Hex(0x8C8F85);
        private static readonly Color PanelOscuro = new Color(Tinta.r, Tinta.g, Tinta.b, 0.92f);
        private static readonly Color Hueco = new Color(1f, 1f, 1f, 0.06f);

        private const int SortingOrder = 350; // por debajo de ConfirmDialog (400) y por encima del HUD
        private const int DebugChickpeas = 25;

        private static readonly LocalizedString TitleText = Text("shop.title");
        private static readonly LocalizedString SubtitleText = Text("shop.subtitle");
        private static readonly LocalizedString PurseText = Text("shop.purse");
        private static readonly LocalizedString ChickpeasText = Text("shop.chickpeas");
        private static readonly LocalizedString ChickpeasWordText = Text("shop.chickpeas.word");
        private static readonly LocalizedString FloorText = Text("shop.floor");
        private static readonly LocalizedString LeaveText = Text("shop.leave");
        private static readonly LocalizedString RerollText = Text("shop.reroll");
        private static readonly LocalizedString ItemsText = Text("shop.items");
        private static readonly LocalizedString PacksText = Text("shop.packs");
        private static readonly LocalizedString BuyText = Text("shop.buy");
        private static readonly LocalizedString SoldText = Text("shop.sold");
        private static readonly LocalizedString EmptyText = Text("shop.empty");
        private static readonly LocalizedString MissingText = Text("shop.missing");
        private static readonly LocalizedString NotGivenText = Text("shop.not_given");
        private static readonly LocalizedString DebugMoneyText = Text("shop.debug.money");

        private static ShopView current;
        private static int closedFrame = -1;

        private ShopStall stall;
        private PlayerInteractor player;
        private Action onClosed;
        private RectTransform root;
        private readonly System.Collections.Generic.List<Canvas> hidden = new System.Collections.Generic.List<Canvas>();
        private string message = "";
        private bool busy;
        private int openedFrame;

        public static bool IsOpen => current != null;

        /// <summary>true durante el fotograma en que se cerró: la Esc que la cerró no debe abrir la pausa.</summary>
        public static bool ClosedThisFrame => closedFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = null;
            closedFrame = -1;
        }

        public static void Open(ShopStall stall, PlayerInteractor player, Action onClosed)
        {
            if (current != null) current.Close();

            var canvasGo = new GameObject("ShopView", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (EventSystem.current == null)
                new GameObject("EventSystem (temporal)", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var view = canvasGo.AddComponent<ShopView>();
            view.stall = stall;
            view.player = player;
            view.onClosed = onClosed;
            view.openedFrame = Time.frameCount;
            view.root = (RectTransform)canvasGo.transform;
            current = view;
            view.HideLowerCanvases();
            view.Rebuild();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || Time.frameCount == openedFrame) return;
            if (ConfirmDialog.IsOpen || ConfirmDialog.ClosedThisFrame || busy) return;
            // Con la gestión de mazo encima (Rotulador permanente comprado aquí), Esc no cierra la tienda de detrás.
            if (Balatruc.Deck.DeckManagementLauncher.IsActive || Balatruc.Deck.DeckManagementLauncher.ClosedThisFrame || Balatruc.Rewards.RewardSceneLauncher.IsActive || Balatruc.Rewards.RewardSceneLauncher.ClosedThisFrame) return;
            if (keyboard.escapeKey.wasPressedThisFrame) Close();
        }

        private void Close()
        {
            if (current == this) current = null;
            closedFrame = Time.frameCount;
            foreach (var canvas in hidden)
                if (canvas != null) canvas.enabled = true;
            hidden.Clear();
            Destroy(gameObject);
            onClosed?.Invoke();
        }

        /// <summary>
        /// El HUD de exploración (brújula, teclas, aviso de E...) no pinta nada mientras se compra: se apagan los Canvas
        /// por debajo de la tienda y se vuelven a encender al cerrarla. Los de encima (diálogo, fundido) siguen.
        /// </summary>
        private void HideLowerCanvases()
        {
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || !canvas.enabled || canvas.gameObject == gameObject) continue;
                if (canvas.sortingOrder >= SortingOrder) continue;
                canvas.enabled = false;
                hidden.Add(canvas);
            }
        }

        // ------------------------------------------------------------------ Acciones

        private void Buy(int index)
        {
            if (busy) return;
            var loot = stall.Offers[index];
            busy = true;
            stall.Buy(index, player, bought =>
            {
                busy = false;
                message = bought ? "" : (loot is ItemDefinition ? "" : NotGivenText.GetLocalizedString());
                if (this != null) Rebuild();
            });
        }

        private void BuyPack(int index)
        {
            if (busy) return;
            busy = true;
            stall.BuyPack(index, _ =>
            {
                busy = false;
                message = "";
                if (this != null) Rebuild();
            });
        }

        private void Reroll()
        {
            if (busy || !stall.Reroll()) return;
            message = "";
            Rebuild();
        }

        // ------------------------------------------------------------------ Montaje

        /// <summary>Vuelve a montar todo (es provisional: basta con rehacerla tras cada cambio).</summary>
        private void Rebuild()
        {
            for (int i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);

            var shade = Rect("Shade", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            shade.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

            BuildSidebar();
            BuildItems();
            BuildPacks();
        }

        /// <summary>Columna izquierda: título, bolsa, piso y botones.</summary>
        private void BuildSidebar()
        {
            var side = Box("Sidebar", root, new Vector2(-676f, 0f), new Vector2(440f, 984f), PanelOscuro, 12, shadow: false);
            Rect("TopLine", side, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -3f), new Vector2(-12f, 0f))
                .gameObject.AddComponent<Image>().color = Oro;

            // Título (banda de título, §8.6): texto oro grande sobre tinta, con una banda naranja debajo.
            Label(side, TitleText.GetLocalizedString().ToUpperInvariant(), 76f, Oro, new Vector2(0f, 400f), new Vector2(400f, 96f), bold: true);
            Rect("TitleUnderline", side, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 346f), new Vector2(220f, 6f))
                .gameObject.AddComponent<Image>().color = Hex(0xEF7D1A);
            Label(side, SubtitleText.GetLocalizedString(), 26f, Crema, new Vector2(0f, 306f), new Vector2(400f, 40f));

            // Bolsa (GDD 9.5).
            var purse = Box("Purse", side, new Vector2(0f, 150f), new Vector2(380f, 190f), new Color(1f, 1f, 1f, 0.07f), 12, shadow: false);
            Label(purse, PurseText.GetLocalizedString().ToUpperInvariant(), 20f, Crema, new Vector2(0f, 62f), new Vector2(340f, 30f), bold: true);
            var coin = Rect("Garbanzo", purse, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-120f, -10f), new Vector2(56f, 56f));
            Rounded(coin, Garbanzo, 28);
            Frame(coin, Madera, 28, 3);
            Label(purse, ShopStall.Chickpeas.ToString(), 72f, Oro, new Vector2(30f, -10f), new Vector2(240f, 90f), bold: true);
            Label(purse, ChickpeasWordText.GetLocalizedString(), 20f, Crema, new Vector2(30f, -66f), new Vector2(240f, 28f));

            var run = RunManager.Instance != null ? RunManager.Instance.State : null;
            if (run != null && !run.tutorial)
                Label(side, FloorText.GetLocalizedString(run.floorIndex + 1, run.floorCount), 26f, Crema, new Vector2(0f, 10f), new Vector2(380f, 40f));

            // Mensajes (falta de bolsa, cartas que aún no se pueden dar...).
            if (!string.IsNullOrEmpty(message))
                Label(side, message, 22f, Garbanzo, new Vector2(0f, -70f), new Vector2(380f, 80f));

            // Botones: Renovar (verde) y Salir (rojo).
            bool canReroll = ShopStall.Chickpeas >= stall.RerollPrice;
            Button(side, $"{RerollText.GetLocalizedString()}\n<size=70%>{ChickpeasText.GetLocalizedString(stall.RerollPrice)}</size>",
                   new Vector2(0f, -220f), new Vector2(380f, 110f), Verde, Crema, canReroll, Reroll);
            Button(side, LeaveText.GetLocalizedString(), new Vector2(0f, -350f), new Vector2(380f, 90f), Rojo, Crema, true, Close);

            if (Debug.isDebugBuild)
                Button(side, DebugMoneyText.GetLocalizedString(), new Vector2(0f, -450f), new Vector2(380f, 50f), TintaSuave, Crema, true, () =>
                {
                    stall.DebugAddChickpeas(DebugChickpeas);
                    Rebuild();
                }, fontSize: 20f);
        }

        /// <summary>Fila superior: los objetos a la venta.</summary>
        private void BuildItems()
        {
            var panel = Box("Items", root, new Vector2(240f, 150f), new Vector2(1312f, 684f), PanelOscuro, 12, shadow: false);
            Label(panel, ItemsText.GetLocalizedString().ToUpperInvariant(), 28f, Oro, new Vector2(-500f, 300f), new Vector2(260f, 44f), bold: true);

            int count = stall.Offers.Count;
            const float cardWidth = 300f, gap = 60f;
            float start = -(count - 1) * (cardWidth + gap) * 0.5f;
            bool anything = false;
            for (int i = 0; i < count; i++)
            {
                var loot = stall.Offers[i];
                anything |= loot != null;
                OfferCard(panel, i, loot, stall.IsSold(i), new Vector2(start + i * (cardWidth + gap), -10f), cardWidth);
            }
            if (!anything)
                Label(panel, EmptyText.GetLocalizedString(), 24f, Crema, new Vector2(0f, -310f), new Vector2(900f, 36f));
        }

        private void OfferCard(RectTransform parent, int index, LootDefinition loot, bool isSold, Vector2 pos, float width)
        {
            const float height = 440f;
            if (loot == null) // hueco vendido, o vacío porque la pool no da para más
            {
                var empty = Box($"Slot {index}", parent, pos, new Vector2(width, height), Hueco, 12, shadow: false);
                Frame(empty, new Color(Crema.r, Crema.g, Crema.b, 0.25f), 12, 3);
                if (isSold)
                    Label(empty, SoldText.GetLocalizedString(), 26f, new Color(Crema.r, Crema.g, Crema.b, 0.5f), Vector2.zero, new Vector2(width, 40f));
                return;
            }

            int price = stall.PriceOf(loot);
            var card = Box($"Offer {index} · {loot.DisplayName}", parent, pos, new Vector2(width, height), Crema, 12, shadow: true);
            Frame(card, Tinta, 12, 3);

            // Precio, encima de la carta.
            var tag = Box("Price", card, new Vector2(0f, height * 0.5f + 32f), new Vector2(150f, 48f), Oro, 8, shadow: false);
            Frame(tag, Tinta, 8, 3);
            Label(tag, price.ToString(), 30f, Tinta, new Vector2(14f, 0f), new Vector2(90f, 44f), bold: true);
            var dot = Rect("Garbanzo", tag, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-36f, 0f), new Vector2(26f, 26f));
            Rounded(dot, Garbanzo, 13);
            Frame(dot, Madera, 13, 2);

            // Ilustración: el icono o, sin icono, las iniciales sobre el color de la rareza.
            var art = Box("Art", card, new Vector2(0f, 100f), new Vector2(width - 40f, 190f), RarityColor(loot.Rarity), 8, shadow: false);
            Frame(art, Tinta, 8, 3);
            if (loot.Icon != null)
            {
                var icon = Rect("Icon", art, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 150f));
                var image = icon.gameObject.AddComponent<Image>();
                image.sprite = loot.Icon;
                image.preserveAspect = true;
            }
            else Label(art, Initials(loot.DisplayName), 72f, Crema, Vector2.zero, new Vector2(width - 60f, 120f), bold: true);

            var title = Label(card, loot.DisplayName, 30f, Tinta, new Vector2(0f, -22f), new Vector2(width - 30f, 40f), bold: true);
            title.enableWordWrapping = false;
            title.enableAutoSizing = true;
            title.fontSizeMin = 18f;
            title.fontSizeMax = 30f;

            var chip = Box("Rarity", card, new Vector2(0f, -62f), new Vector2(150f, 30f), RarityColor(loot.Rarity), 6, shadow: false);
            Label(chip, RarityName(loot.Rarity), 18f, Color.white, Vector2.zero, new Vector2(150f, 30f), bold: true);

            var description = Label(card, loot.Description, 20f, TintaSuave, new Vector2(0f, -140f), new Vector2(width - 36f, 110f));
            description.alignment = TextAlignmentOptions.Top;
            description.enableAutoSizing = true;
            description.fontSizeMin = 16f;
            description.fontSizeMax = 20f;

            // Comprar (debajo de la carta). Sin bolsa suficiente, gris y con lo que falta (GDD 9.5: sin deuda).
            int missing = price - ShopStall.Chickpeas;
            bool affordable = missing <= 0;
            Button(card, affordable ? BuyText.GetLocalizedString() : MissingText.GetLocalizedString(missing),
                   new Vector2(0f, -height * 0.5f - 52f), new Vector2(width, 64f),
                   affordable ? Oro : Gris, Tinta, affordable && !busy, () => Buy(index));
        }

        /// <summary>Fila inferior: los sobres de cartas.</summary>
        private void BuildPacks()
        {
            const float rowWidth = 1312f, slotWidth = 420f, slotHeight = 196f, packScale = 0.46f;
            var panel = Box("Packs", root, new Vector2(240f, -342f), new Vector2(rowWidth, 252f), PanelOscuro, 12, shadow: false);
            Label(panel, PacksText.GetLocalizedString().ToUpperInvariant(), 28f, Oro, new Vector2(-500f, 100f), new Vector2(260f, 44f), bold: true);

            int count = stall.Packs.Count;
            float start = -(count - 1) * slotWidth * 0.5f;
            for (int i = 0; i < count; i++)
            {
                int index = i;
                var pack = stall.Packs[i];
                var slot = Rect($"Pack {i}", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                new Vector2(start + i * slotWidth, -18f), new Vector2(slotWidth - 20f, slotHeight));
                if (pack == null)
                {
                    Rounded(slot, Hueco, 12);
                    Frame(slot, new Color(Crema.r, Crema.g, Crema.b, 0.25f), 12, 3);
                    Label(slot, SoldText.GetLocalizedString(), 26f, new Color(Crema.r, Crema.g, Crema.b, 0.5f), Vector2.zero, new Vector2(slotWidth, 40f));
                    continue;
                }

                // El mismo sobre que se abre en Recompensa, en pequeño y sin poder abrirlo aquí.
                var view = RewardBoosterPackView.Create(slot, BoosterPackOpener.Preview(pack), i, null);
                view.SetBaseTransform(new Vector2(-132f, 0f), packScale);
                view.SetLocked(true);

                var title = Label(slot, BoosterPackOpener.NameOf(pack), 26f, Crema, new Vector2(66f, 66f), new Vector2(250f, 52f), bold: true);
                title.enableAutoSizing = true;
                title.fontSizeMin = 18f;
                title.fontSizeMax = 26f;
                Label(slot, BoosterPackOpener.DescriptionOf(pack), 18f, Crema, new Vector2(66f, 12f), new Vector2(250f, 50f));

                int price = stall.PriceOf(pack);
                int missing = price - ShopStall.Chickpeas;
                bool affordable = missing <= 0;
                Button(slot, affordable ? $"{BuyText.GetLocalizedString()} · {price}" : MissingText.GetLocalizedString(missing),
                       new Vector2(66f, -56f), new Vector2(240f, 60f), affordable ? Oro : Gris, Tinta, affordable && !busy, () => BuyPack(index), fontSize: 26f);
            }
        }

        // ------------------------------------------------------------------ Piezas

        private static RectTransform Box(string name, Transform parent, Vector2 pos, Vector2 size, Color color, int radius, bool shadow)
        {
            if (shadow) // sombra dura del Design System (§5): tinta, 4 × 6 px, sin desenfoque
            {
                var s = Rect(name + " (sombra)", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos + new Vector2(4f, -6f), size);
                Rounded(s, Tinta, radius);
            }
            var rect = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            Rounded(rect, color, radius);
            return rect;
        }

        private static void Rounded(RectTransform rect, Color color, int radius)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = RoundedSprite.Fill(radius);
            image.type = Image.Type.Sliced;
            image.color = color;
        }

        private static void Frame(RectTransform parent, Color color, int radius, int stroke)
        {
            var frame = Rect("Frame", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var image = frame.gameObject.AddComponent<Image>();
            image.sprite = RoundedSprite.Frame(radius, stroke);
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
        }

        private static TextMeshProUGUI Label(Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box, bool bold = false)
        {
            var rect = Rect("Text", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, box);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? "";
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private void Button(Transform parent, string label, Vector2 pos, Vector2 size, Color color, Color textColor, bool enabled,
                            Action onClick, float fontSize = 32f)
        {
            var rect = Box(label, parent, pos, size, enabled ? color : new Color(Gris.r, Gris.g, Gris.b, 0.6f), 12, shadow: enabled);
            Frame(rect, Tinta, 12, 3);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.interactable = enabled;
            if (enabled) button.onClick.AddListener(() => onClick());
            Label(rect, label, fontSize, enabled ? textColor : Tinta, Vector2.zero, size, bold: true);
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            if (anchorMin == anchorMax)
            {
                rect.anchoredPosition = pos;
                rect.sizeDelta = size;
            }
            else
            {
                rect.offsetMin = pos;
                rect.offsetMax = size;
            }
            return rect;
        }

        private static Color RarityColor(Rarity rarity) => rarity switch
        {
            Rarity.Rare => Hex(0x0C7FC7),
            Rarity.Special => Hex(0x8A5BC4),
            _ => Gris
        };

        private static string RarityName(Rarity rarity) => Text(rarity switch
        {
            Rarity.Rare => "shop.rarity.rare",
            Rarity.Special => "shop.rarity.special",
            _ => "shop.rarity.common"
        }).GetLocalizedString();

        private static string Initials(string name)
        {
            var words = (name ?? "?").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string result = "";
            foreach (var w in words)
                if (char.IsLetter(w[0]) && result.Length < 2) result += char.ToUpperInvariant(w[0]);
            return result.Length > 0 ? result : "?";
        }

        private static LocalizedString Text(string key) => new LocalizedString("UI", key);

        private static Color Hex(int rgb) => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}
