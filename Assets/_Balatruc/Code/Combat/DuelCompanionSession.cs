using System;
using System.Collections.Generic;
using System.Text;
using Balatruc.Core.Cards;
using Balatruc.Core.Truc;
using Balatruc.Data;
using Balatruc.Presentation.Audio;
using Balatruc.Presentation.Hud;
using Balatruc.Run;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Balatruc.Combat
{
    /// <summary>
    /// El acompañante en la mesa de Truc (GDD 9.4 y 10.2) y la partida vista desde los objetos (IDuelSession).
    ///   · Mientras la mesa está abierta, es DuelSessions.Current: los efectos de los acompañantes leen la partida
    ///     (manos, marcador) y hablan con Announce o piden una carta con ChooseCard.
    ///   · Si la expedición lleva acompañante, lo muestra como una carta en Seccion_Companeros (encima de los reyes):
    ///     nombre, icono o iniciales, los usos que le quedan en este duelo y lo que dice, en un bocadillo debajo.
    ///   · Clic en la carta o tecla C: interviene (RunInventory.UseCompanion). Solo en la ventana del GDD 9.4: le toca
    ///     decidir al jugador. Fuera de ella, o sin usos, la carta está apagada y tiembla al pulsarla.
    /// Lo añade PartidaCartasManager al despertar (solo en Play). Sin expedición (escena abierta a mano), no se ve.
    /// </summary>
    public sealed class DuelCompanionSession : MonoBehaviour, IDuelSession
    {
        private const Key UseKey = Key.C;
        private const string UseKeyLabel = "C";
        private const float CardWidth = 200f;
        private const float CardHeight = 250f;
        private const float BubbleSeconds = 4.5f;
        private const float BubbleGap = 12f;
        private const float BubbleHeight = 120f;
        private const float DimmedAlpha = 0.45f;
        private const int Radius = 12;
        private const int Stroke = 3;

        private static readonly Color Tinta = new Color32(0x03, 0x20, 0x27, 0xFF);
        private static readonly Color Crema = new Color32(0xFB, 0xEB, 0xC9, 0xFF);
        private static readonly Color Oro = new Color32(0xF9, 0xAC, 0x13, 0xFF);

        private PartidaCartasManager manager;
        private RectTransform card;
        private CanvasGroup cardGroup;
        private Image frame;
        private Image icon;
        private TextMeshProUGUI initials;
        private TextMeshProUGUI title;
        private TextMeshProUGUI uses;
        private RectTransform bubble;
        private TextMeshProUGUI bubbleText;
        private TMP_FontAsset font;

        private string shownItemId;
        private float bubbleUntil;
        private float shake;
        private bool choosing;

        /// <summary>Lo llama PartidaCartasManager en Awake (solo en Play).</summary>
        public static DuelCompanionSession Attach(PartidaCartasManager manager)
        {
            var session = manager.GetComponent<DuelCompanionSession>();
            if (session == null) session = manager.gameObject.AddComponent<DuelCompanionSession>();
            session.manager = manager;
            return session;
        }

        private void OnEnable() => DuelSessions.Begin(this);

        private void OnDisable()
        {
            DuelSessions.End(this);
            if (choosing) ConfirmDialog.CloseCurrent();
            choosing = false;
        }

        // ------------------------------------------------------------------ IDuelSession

        private TrucHand Hand => manager != null ? manager.CurrentHand : null;

        public bool PlayerCanAct
        {
            get
            {
                var hand = Hand;
                if (hand == null || manager.ScoreBoard.IsFinished || choosing || ConfirmDialog.IsOpen) return false;
                if (hand.Phase == HandPhase.AwaitingAction) return hand.Turn == ScoreBoard.Player;
                if (hand.Phase == HandPhase.AwaitingBetResponse)
                    return (hand.WaitingForEnvitResponse ? hand.EnvitResponder : hand.Bets.Responder) == ScoreBoard.Player;
                return false;
            }
        }

        public int PlayerScore => manager != null ? manager.PlayerScore : 0;
        public int RivalScore => manager != null ? manager.OpponentScore : 0;
        public int TargetScore => manager != null ? manager.ScoreBoard.Target : 0;

        public IReadOnlyList<CardModel> PlayerHand => Hand?.GetHand(ScoreBoard.Player) ?? Array.Empty<CardModel>();
        public IReadOnlyList<CardModel> RivalHand => Hand?.GetHand(ScoreBoard.Opponent) ?? Array.Empty<CardModel>();

        public bool CanSetAsideCard => manager != null && manager.PuedeApartarCartaJugador;

        public bool SetAsideCardForNextHand(int playerHandIndex) =>
            manager != null && manager.ApartarCartaJugadorParaSiguienteMano(playerHandIndex);

        public void Announce(string message)
        {
            Debug.Log($"[Objetos] Acompañante: {message}");
            EnsureView();
            if (bubble == null) return;
            bubbleText.text = message;
            bubble.gameObject.SetActive(true);
            bubbleUntil = Time.unscaledTime + BubbleSeconds;
        }

        public void ChooseCard(string prompt, IReadOnlyList<CardModel> cards, Action<int> onChosen)
        {
            if (cards == null || cards.Count == 0)
            {
                onChosen?.Invoke(-1);
                return;
            }

            var options = new string[cards.Count + 1];
            for (int i = 0; i < cards.Count; i++) options[i] = CardNames.Short(cards[i]);
            int cancel = cards.Count;
            options[cancel] = "Cancelar";

            choosing = true;
            ConfirmDialog.Choose(prompt, options, index =>
            {
                choosing = false;
                onChosen?.Invoke(index == cancel || index < 0 ? -1 : index);
            }, cancel);
        }

        // ------------------------------------------------------------------ Uso

        private static RunInventory Items => RunManager.Instance != null ? RunManager.Instance.Items : null;

        private void Update()
        {
            var items = Items;
            var companion = items?.CompanionItem;
            Show(companion);
            if (companion == null) return;

            bool ready = items.CanUseCompanion() == RunInventory.UseResult.Used;
            cardGroup.alpha = ready ? 1f : DimmedAlpha;
            frame.color = ready ? Oro : Tinta;
            uses.text = UsesText(items.CompanionUsesLeft, companion.UsesPerDuel, companion.SingleUse);

            var keyboard = Keyboard.current;
            if (Time.timeScale > 0f && keyboard != null && keyboard[UseKey].wasPressedThisFrame && !ConfirmDialog.IsOpen && !ConfirmDialog.ClosedThisFrame)
                Use();

            if (bubble.gameObject.activeSelf && Time.unscaledTime > bubbleUntil) bubble.gameObject.SetActive(false);

            if (shake > 0f)
            {
                shake = Mathf.Max(0f, shake - Time.unscaledDeltaTime * 3f);
                card.anchoredPosition = new Vector2(Mathf.Sin(shake * 40f) * 8f * shake, 0f); // pivote arriba: y = 0
            }
        }

        private void Use()
        {
            var items = Items;
            if (items == null) return;
            var companion = items.CompanionItem;
            var result = items.UseCompanion();
            if (result == RunInventory.UseResult.Used)
            {
                SfxPlayer.PlayButtonClick();
                return;
            }

            shake = 1f;
            if (companion == null) return;
            Announce(result == RunInventory.UseResult.NotCharged
                ? $"{companion.DisplayName} ya no puede ayudarte más en este duelo."
                : $"{companion.DisplayName} espera a que te toque decidir.");
        }

        private static string UsesText(int left, int perDuel, bool singleUse)
        {
            if (singleUse) return left > 0 ? "Un solo uso" : "Sin usos";
            var text = new StringBuilder(perDuel * 2);
            for (int i = 0; i < perDuel; i++) text.Append(i < left ? "● " : "○ ");
            return text.ToString().TrimEnd();
        }

        // ------------------------------------------------------------------ Vista

        private void Show(ItemDefinition companion)
        {
            string id = companion != null ? companion.Id : null;
            if (id == shownItemId) return;
            shownItemId = id;

            if (companion == null)
            {
                if (card != null) card.gameObject.SetActive(false);
                return;
            }

            EnsureView();
            card.gameObject.SetActive(true);
            title.text = companion.DisplayName;
            icon.sprite = companion.Icon;
            icon.enabled = companion.Icon != null;
            initials.text = companion.Icon != null ? "" : Initials(companion.DisplayName);
        }

        private void EnsureView()
        {
            if (card != null || manager == null) return;

            RectTransform parent = FindSection();
            if (parent == null) return;

            var cardGo = new GameObject("Acompanante", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CanvasGroup));
            cardGo.transform.SetParent(parent, false);
            card = (RectTransform)cardGo.transform;
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 1f); // arriba de la sección; el bocadillo, debajo
            card.pivot = new Vector2(0.5f, 1f);
            card.sizeDelta = new Vector2(CardWidth, CardHeight);
            cardGroup = cardGo.GetComponent<CanvasGroup>();

            var background = cardGo.GetComponent<Image>();
            background.sprite = RoundedSprite.Fill(Radius);
            background.type = Image.Type.Sliced;
            background.color = Crema;
            var button = cardGo.GetComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(Use);

            frame = Child(card, "Marco").gameObject.AddComponent<Image>();
            frame.sprite = RoundedSprite.Frame(Radius, Stroke);
            frame.type = Image.Type.Sliced;
            frame.raycastTarget = false;

            title = Label(card, "Nombre", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -10f), 50f, 22f, FontStyles.Bold);
            var art = Child(card, "Ilustracion");
            art.offsetMin = new Vector2(24f, 64f);
            art.offsetMax = new Vector2(-24f, -64f);
            icon = art.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            initials = Label(art, "Iniciales", Vector2.zero, Vector2.one, Vector2.zero, 0f, 56f, FontStyles.Bold);
            initials.rectTransform.offsetMin = initials.rectTransform.offsetMax = Vector2.zero;
            uses = Label(card, "Usos", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 34f), 30f, 22f, FontStyles.Normal);
            var key = Label(card, "Tecla", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 12f), 22f, 16f, FontStyles.Italic);
            key.text = $"Clic o {UseKeyLabel}: que intervenga";

            // Bocadillo debajo de la carta, con lo que dice (dentro de la sección: no tapa a los reyes).
            var bubbleGo = new GameObject("Bocadillo", typeof(RectTransform), typeof(Image));
            bubbleGo.transform.SetParent(parent, false);
            bubble = (RectTransform)bubbleGo.transform;
            bubble.anchorMin = new Vector2(0f, 1f);
            bubble.anchorMax = new Vector2(1f, 1f);
            bubble.pivot = new Vector2(0.5f, 1f);
            bubble.anchoredPosition = new Vector2(0f, -(CardHeight + BubbleGap));
            bubble.sizeDelta = new Vector2(0f, BubbleHeight);
            var bubbleBack = bubbleGo.GetComponent<Image>();
            bubbleBack.sprite = RoundedSprite.Fill(Radius);
            bubbleBack.type = Image.Type.Sliced;
            bubbleBack.color = new Color(Tinta.r, Tinta.g, Tinta.b, 0.9f);
            bubbleBack.raycastTarget = false;
            bubbleText = Label(bubble, "Texto", Vector2.zero, Vector2.one, Vector2.zero, 0f, 20f, FontStyles.Normal);
            bubbleText.rectTransform.offsetMin = new Vector2(12f, 8f);
            bubbleText.rectTransform.offsetMax = new Vector2(-12f, -8f);
            bubbleText.color = Crema;
            bubbleText.textWrappingMode = TextWrappingModes.Normal;
            bubbleGo.SetActive(false);

            cardGo.SetActive(false);
        }

        /// <summary>Seccion_Companeros del panel lateral (encima de los reyes). Si la escena no la tiene, la zona de juego.</summary>
        private RectTransform FindSection()
        {
            var root = manager.ManoJugador != null ? manager.ManoJugador.transform.root : manager.transform.root;
            var section = FindDeep(root, "Seccion_Companeros") as RectTransform;
            var title = FindDeep(root, "Titulo_ReyesYCompaneros");
            if (title != null && title.TryGetComponent(out TextMeshProUGUI titleText)) font = titleText.font;
            if (section != null) return section;
            return manager.ManoJugador != null ? manager.ManoJugador.transform.parent as RectTransform : null;
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            if (parent.name == name) return parent;
            foreach (Transform child in parent)
            {
                var found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private TextMeshProUGUI Label(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 position, float height, float size, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, anchorMin.y >= 1f ? 1f : 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(-16f, height);
            var text = go.GetComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = Tinta;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        private static RectTransform Child(RectTransform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static readonly HashSet<string> Articles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "el", "la", "los", "las", "de", "del", "y" };

        /// <summary>Mientras no tenga icono, la primera y la última palabra: «Pau, el de las señas» → «PS».</summary>
        private static string Initials(string name)
        {
            var words = new List<string>();
            foreach (string word in name.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
                if (!Articles.Contains(word)) words.Add(word);
            if (words.Count == 0) return name.Substring(0, Math.Min(2, name.Length)).ToUpperInvariant();
            string first = char.ToUpperInvariant(words[0][0]).ToString();
            return words.Count == 1 ? first : first + char.ToUpperInvariant(words[words.Count - 1][0]);
        }
    }
}
