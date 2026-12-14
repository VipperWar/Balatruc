using System;
using System.Collections.Generic;
using Balatruc.Core.Dialogue;
using Balatruc.Data;
using Balatruc.Presentation.Hud;
using Balatruc.Run;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Balatruc.Dialogue
{
    /// <summary>
    /// Interfaz principal de diálogos de Balatruc, construida con los tokens del Design System (§3, §5, §8.4, §9 y §10):
    ///   · Estética «naipe primero»: tarjeta Crema (#FBEBC9) + interior Marfil (#FFF8EC), contorno Tinta (#032027),
    ///     sombra dura desplazada 4×6 px y banda superior con el color del hablante.
    ///   · Doble marco de retrato estilo carta (izquierda protagonista cálido, derecha NPC con su paleta). El hablante
    ///     activo crece con rebote suave y borde oro; el oyente se atenúa.
    ///   · Máquina de escribir con TMP maxVisibleCharacters (respeta etiquetas rich-text), pausas en signos de puntuación
    ///     y blips vocales procedurales (DialogueVoiceSynth).
    ///   · Tarjetas de decisión con segunda línea de consecuencia clara (GDD 10.2), navegables con ratón, flechas/W-S,
    ///     números 1-4 y E / Espacio / Intro. Respeta GameplaySettings.ReduceMotion y HudScale.
    /// </summary>
    public sealed class DialogueView : MonoBehaviour
    {
        // Paleta núcleo Design System §3.
        private static readonly Color Tinta = Hex(0x032027);
        private static readonly Color TintaSuave = Hex(0x2E3B3F);
        private static readonly Color Crema = Hex(0xFBEBC9);
        private static readonly Color Marfil = Hex(0xFFF8EC);
        private static readonly Color Oro = Hex(0xF9AC13);
        private static readonly Color Naranja = Hex(0xEF7D1A);
        private static readonly Color Rojo = Hex(0xE04A1F);
        private static readonly Color Verde = Hex(0x4E8A3A);
        private static readonly Color Azul = Hex(0x0C7FC7);
        private static readonly Color Madera = Hex(0x5A3E1D);
        private static readonly Color Garbanzo = Hex(0xECC478);
        private static readonly Color Gris = Hex(0x8C8F85);

        private const int SortingOrder = 380; // encima de ShopView (350) y Pausa (300); debajo de ConfirmDialog (400)
        private const float BaseCharsPerSecond = 46f;

        private static DialogueView current;
        private static int closedFrame = -1;

        public static bool IsOpen => current != null;
        public static bool ClosedThisFrame => closedFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = null;
            closedFrame = -1;
        }

        private DialogueSession session;
        private DialogueSequence sequenceAsset;
        private NpcDefinition fallbackPlayer;
        private IDialogueContext context;
        private Action onClosed;

        private RectTransform root;
        private RectTransform stageGroup;
        private RectTransform boxCard;
        private Image topAccentBar;
        private RectTransform nameplateBox;
        private Image nameplateBg;
        private TextMeshProUGUI nameplateText;
        private TextMeshProUGUI roleText;
        private TextMeshProUGUI emotionBadgeText;
        private Image emotionBadgeBg;
        private TextMeshProUGUI bodyText;
        private RectTransform continuePrompt;
        private TextMeshProUGUI continueLabel;
        private RectTransform choicesContainer;
        private RectTransform resourcePill;
        private TextMeshProUGUI resourceLabel;
        private RectTransform toastBanner;
        private TextMeshProUGUI toastText;
        private CanvasGroup toastGroup;

        private PortraitSlot leftSlot;
        private PortraitSlot rightSlot;

        private readonly List<Canvas> hiddenCanvases = new List<Canvas>();
        private readonly List<ChoiceButtonSlot> choiceSlots = new List<ChoiceButtonSlot>();

        private int openedFrame;
        private int selectedChoiceIndex;
        private bool isTyping;
        private float typeTimer;
        private int visibleChars;
        private int totalChars;
        private string fullPlainCache = "";
        private DialogueNodeModel activeNode;
        private float nodeEnterTime;
        private float shakeTimer;
        private float toastTimer;
        private Vector2 boxRestPos = new Vector2(0f, -310f);

        private sealed class PortraitSlot
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public Image CardBg;
            public Image FrameImage;
            public Image ArtBg;
            public Image PortraitImage;
            public TextMeshProUGUI Initials;
            public TextMeshProUGUI Tag;
            public Vector2 RestPos;
            public float TargetScale = 1f;
            public float TargetAlpha = 1f;
            public float TargetYOffset;
            public float BounceTimer;
        }

        private sealed class ChoiceButtonSlot
        {
            public RectTransform Root;
            public Image Bg;
            public Image FocusFrame;
            public Button Button;
            public int Index;
            public bool Available;
            public Color BaseColor;
        }

        public static DialogueView Open(
            DialogueSession session,
            DialogueSequence sequenceAsset,
            NpcDefinition fallbackPlayer,
            IDialogueContext context,
            Action onClosed)
        {
            if (current != null) current.CloseInternal(invokeCallback: false);

            var canvasGo = new GameObject("DialogueView",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (EventSystem.current == null)
                new GameObject("EventSystem (temporal)", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var view = canvasGo.AddComponent<DialogueView>();
            view.session = session;
            view.sequenceAsset = sequenceAsset;
            view.fallbackPlayer = fallbackPlayer;
            view.context = context;
            view.onClosed = onClosed;
            view.openedFrame = Time.frameCount;
            view.root = (RectTransform)canvasGo.transform;
            current = view;

            view.HideLowerCanvases();
            view.BuildLayout();
            view.Subscribe();

            if (session.CurrentNode != null)
                view.ShowNode(session.CurrentNode);

            return view;
        }

        public static void CloseCurrent()
        {
            if (current != null) current.CloseInternal(invokeCallback: true);
        }

        private void OnDestroy()
        {
            Unsubscribe();
            RestoreHiddenCanvases();
            if (current == this) current = null;
        }

        private void Subscribe()
        {
            if (session == null) return;
            session.NodeEntered += OnNodeEntered;
            session.EffectApplied += OnEffectApplied;
            session.Finished += OnSessionFinished;
        }

        private void Unsubscribe()
        {
            if (session == null) return;
            session.NodeEntered -= OnNodeEntered;
            session.EffectApplied -= OnEffectApplied;
            session.Finished -= OnSessionFinished;
        }

        private void OnNodeEntered(DialogueNodeModel node)
        {
            ShowNode(node);
        }

        private void OnEffectApplied(DialogueEffectResult result)
        {
            UpdateResourcePill();
            if (!string.IsNullOrWhiteSpace(result.Summary))
            {
                ShowToast(result.Summary, result.Applied);
                if (result.Applied) DialogueVoiceSynth.PlayReward();
            }
        }

        private void OnSessionFinished()
        {
            CloseInternal(invokeCallback: true);
        }

        private void CloseInternal(bool invokeCallback)
        {
            if (current == this) current = null;
            closedFrame = Time.frameCount;
            Unsubscribe();
            RestoreHiddenCanvases();
            var cb = onClosed;
            onClosed = null;
            Destroy(gameObject);
            if (invokeCallback) cb?.Invoke();
        }

        // ------------------------------------------------------------------ Update & Input

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool reduceMotion = GameplaySettings.ReduceMotion;

            AnimateStage(dt, reduceMotion);
            AnimatePortraits(dt, reduceMotion);
            AnimateTypewriter(dt, reduceMotion);
            AnimateContinuePrompt(reduceMotion);
            AnimateToast(dt);

            if (Time.frameCount == openedFrame) return;
            if (ConfirmDialog.IsOpen || ConfirmDialog.ClosedThisFrame) return;
            if (session == null || !session.IsActive || session.IsAwaitingEffect) return;

            HandleInput();
        }

        private void HandleInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            bool advanceKey = kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame ||
                              kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;

            // Si sigue escribiendo, cualquier tecla de confirmación completa la línea al instante.
            if (isTyping)
            {
                if (advanceKey) FinishTypingImmediately();
                return;
            }

            if (activeNode != null && activeNode.HasChoices && choiceSlots.Count > 0)
            {
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
                    MoveChoiceSelection(-1);
                else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
                    MoveChoiceSelection(1);
                else if (kb.digit1Key.wasPressedThisFrame) TryChooseIndex(0);
                else if (kb.digit2Key.wasPressedThisFrame) TryChooseIndex(1);
                else if (kb.digit3Key.wasPressedThisFrame) TryChooseIndex(2);
                else if (kb.digit4Key.wasPressedThisFrame) TryChooseIndex(3);
                else if (advanceKey) TryChooseIndex(selectedChoiceIndex);
                return;
            }

            if (advanceKey)
            {
                DialogueVoiceSynth.PlayConfirm();
                session.Advance();
            }
        }

        private void MoveChoiceSelection(int delta)
        {
            if (choiceSlots.Count == 0) return;
            int next = (selectedChoiceIndex + delta + choiceSlots.Count) % choiceSlots.Count;
            selectedChoiceIndex = next;
            DialogueVoiceSynth.PlaySelect();
            RefreshChoiceHighlight();
        }

        private void TryChooseIndex(int index)
        {
            if (index < 0 || index >= choiceSlots.Count) return;
            selectedChoiceIndex = index;
            RefreshChoiceHighlight();
            var slot = choiceSlots[index];
            if (!slot.Available)
            {
                DialogueVoiceSynth.PlayDenied();
                shakeTimer = 0.22f;
                return;
            }
            DialogueVoiceSynth.PlayConfirm();
            session.Choose(index);
        }

        private void OnBoxClicked()
        {
            if (ConfirmDialog.IsOpen || session == null || !session.IsActive || session.IsAwaitingEffect) return;
            if (isTyping)
            {
                FinishTypingImmediately();
                return;
            }
            if (activeNode != null && !activeNode.HasChoices)
            {
                DialogueVoiceSynth.PlayConfirm();
                session.Advance();
            }
        }

        // ------------------------------------------------------------------ Mostrar nodo

        private void ShowNode(DialogueNodeModel node)
        {
            activeNode = node;
            nodeEnterTime = Time.unscaledTime;

            Color speakerColor = Hex((int)node.Speaker.AccentHex);
            topAccentBar.color = speakerColor;
            nameplateBg.color = speakerColor;
            nameplateText.text = node.Speaker.DisplayName;
            nameplateText.color = NeedsDarkText(speakerColor) ? Tinta : Marfil;
            roleText.text = string.IsNullOrWhiteSpace(node.Speaker.RoleTitle) ? "" : node.Speaker.RoleTitle.ToUpperInvariant();

            ApplyEmotionBadge(node.Emotion);
            UpdatePortraitsForNode(node);
            UpdateResourcePill();

            // Texto + typewriter con rich-text limpio.
            bodyText.text = node.Text;
            bodyText.ForceMeshUpdate();
            totalChars = bodyText.textInfo.characterCount;
            fullPlainCache = bodyText.GetParsedText() ?? "";

            if (GameplaySettings.ReduceMotion || totalChars == 0)
            {
                visibleChars = totalChars;
                bodyText.maxVisibleCharacters = totalChars;
                isTyping = false;
                ShowChoicesOrContinue();
            }
            else
            {
                visibleChars = 0;
                typeTimer = 0f;
                bodyText.maxVisibleCharacters = 0;
                isTyping = true;
                ClearChoices();
                continuePrompt.gameObject.SetActive(false);
            }

            // Reacción física según emoción.
            if (!GameplaySettings.ReduceMotion)
            {
                if (node.Emotion == DialogueEmotion.Surprised || node.Emotion == DialogueEmotion.Confident)
                    shakeTimer = 0.24f;
                var activeSlot = node.Side == DialogueSide.Left ? leftSlot : rightSlot;
                if (activeSlot != null) activeSlot.BounceTimer = 0.26f;
            }
        }

        private void FinishTypingImmediately()
        {
            isTyping = false;
            visibleChars = totalChars;
            bodyText.maxVisibleCharacters = totalChars;
            ShowChoicesOrContinue();
        }

        private void ShowChoicesOrContinue()
        {
            ClearChoices();
            if (activeNode == null) return;

            if (activeNode.HasChoices)
            {
                continuePrompt.gameObject.SetActive(false);
                BuildChoices(activeNode.Choices);
            }
            else
            {
                bool isEnd = string.IsNullOrEmpty(activeNode.NextNodeId);
                continueLabel.text = isEnd ? "[E] Cerrar  ●" : "[E] Continuar  ▼";
                continuePrompt.gameObject.SetActive(true);
            }
        }

        private void UpdatePortraitsForNode(DialogueNodeModel node)
        {
            var leftNpc = sequenceAsset != null && sequenceAsset.LeftSpeaker != null
                ? sequenceAsset.LeftSpeaker
                : fallbackPlayer;
            var rightNpc = sequenceAsset != null ? sequenceAsset.RightSpeaker : null;

            if (node.Side == DialogueSide.Left)
            {
                var resolved = sequenceAsset != null ? sequenceAsset.ResolveSpeakerNpc(node.Id, DialogueSide.Left, fallbackPlayer) : leftNpc;
                PopulatePortrait(leftSlot, resolved, node.Speaker, node.Emotion);
                if (rightNpc != null) PopulatePortrait(rightSlot, rightNpc, rightNpc.ToSpeakerInfo(), DialogueEmotion.Neutral);
            }
            else if (node.Side == DialogueSide.Right)
            {
                var resolved = sequenceAsset != null ? sequenceAsset.ResolveSpeakerNpc(node.Id, DialogueSide.Right, fallbackPlayer) : rightNpc;
                PopulatePortrait(rightSlot, resolved, node.Speaker, node.Emotion);
                if (leftNpc != null) PopulatePortrait(leftSlot, leftNpc, leftNpc.ToSpeakerInfo(), DialogueEmotion.Neutral);
            }

            bool leftActive = node.Side == DialogueSide.Left;
            bool rightActive = node.Side == DialogueSide.Right;

            leftSlot.Root.gameObject.SetActive(leftNpc != null || leftActive);
            rightSlot.Root.gameObject.SetActive(rightNpc != null || rightActive);

            leftSlot.TargetScale = leftActive ? 1.07f : 0.93f;
            leftSlot.TargetAlpha = leftActive ? 1f : 0.56f;
            leftSlot.TargetYOffset = leftActive ? 14f : -6f;
            leftSlot.FrameImage.color = leftActive ? Oro : Tinta;

            rightSlot.TargetScale = rightActive ? 1.07f : 0.93f;
            rightSlot.TargetAlpha = rightActive ? 1f : 0.56f;
            rightSlot.TargetYOffset = rightActive ? 14f : -6f;
            rightSlot.FrameImage.color = rightActive ? Oro : Tinta;
        }

        private static void PopulatePortrait(PortraitSlot slot, NpcDefinition npc, DialogueSpeakerInfo info, DialogueEmotion emotion)
        {
            if (slot == null) return;
            Color accent = npc != null ? npc.AccentColor : Hex((int)info.AccentHex);
            slot.ArtBg.color = Color.Lerp(accent, Marfil, 0.25f);
            slot.Tag.text = npc != null ? npc.DisplayName : info.DisplayName;

            Sprite sprite = npc != null ? npc.GetPortrait(emotion) : null;
            if (sprite != null)
            {
                slot.PortraitImage.sprite = sprite;
                slot.PortraitImage.enabled = true;
                slot.Initials.enabled = false;
            }
            else
            {
                slot.PortraitImage.enabled = false;
                slot.Initials.enabled = true;
                slot.Initials.text = InitialsOf(slot.Tag.text);
                slot.Initials.color = NeedsDarkText(slot.ArtBg.color) ? Tinta : Marfil;
            }
        }

        private void ApplyEmotionBadge(DialogueEmotion emotion)
        {
            var (label, bg) = emotion switch
            {
                DialogueEmotion.Happy => ("★ ALEGRE", Verde),
                DialogueEmotion.Curious => ("? CURIOSO", Azul),
                DialogueEmotion.Confident => ("✦ SEGURO", Oro),
                DialogueEmotion.Surprised => ("¡! SORPRESA", Naranja),
                DialogueEmotion.Worried => ("… NERVIOSO", Gris),
                DialogueEmotion.Mischievous => ("♦ PÍCARO", Hex(0x8A5BC4)),
                DialogueEmotion.Defeated => ("× TOCADO", Rojo),
                _ => ("", Color.clear)
            };

            bool show = !string.IsNullOrEmpty(label);
            emotionBadgeBg.gameObject.SetActive(show);
            if (!show) return;
            emotionBadgeBg.color = bg;
            emotionBadgeText.text = label;
            emotionBadgeText.color = NeedsDarkText(bg) ? Tinta : Marfil;
        }

        private void UpdateResourcePill()
        {
            if (resourcePill == null || context == null) return;
            resourceLabel.text = $"● {context.Chickpeas} garbanzos   ◆ {context.Keys} llaves";
        }

        // ------------------------------------------------------------------ Animaciones

        private void AnimateStage(float dt, bool reduceMotion)
        {
            float elapsed = Time.unscaledTime - nodeEnterTime;
            Vector2 pos = boxRestPos;

            if (!reduceMotion && shakeTimer > 0f)
            {
                shakeTimer = Mathf.Max(0f, shakeTimer - dt);
                float mag = 5f * (shakeTimer / 0.24f);
                pos.x += Mathf.Sin(Time.unscaledTime * 85f) * mag;
                pos.y += Mathf.Cos(Time.unscaledTime * 68f) * mag * 0.6f;
            }

            // Entrada suave del panel al abrir (ease-out-back 220ms).
            float openT = Mathf.Clamp01((Time.frameCount - openedFrame) / 14f);
            if (!reduceMotion && openT < 1f)
            {
                float back = 1f - Mathf.Pow(1f - openT, 3f);
                pos.y = Mathf.Lerp(boxRestPos.y - 70f, boxRestPos.y, back);
            }

            boxCard.anchoredPosition = pos;

            // Escala accesible desde el borde inferior.
            float scale = Mathf.Clamp(GameplaySettings.HudScale, 0.85f, 1.25f);
            stageGroup.localScale = Vector3.one * scale;
        }

        private void AnimatePortraits(float dt, bool reduceMotion)
        {
            AnimatePortrait(leftSlot, dt, reduceMotion);
            AnimatePortrait(rightSlot, dt, reduceMotion);
        }

        private static void AnimatePortrait(PortraitSlot slot, float dt, bool reduceMotion)
        {
            if (slot == null || !slot.Root.gameObject.activeSelf) return;

            float k = reduceMotion ? 1f : Mathf.Clamp01(dt * 14f);
            float curScale = Mathf.Lerp(slot.Root.localScale.x, slot.TargetScale, k);
            slot.Root.localScale = Vector3.one * curScale;
            slot.Group.alpha = Mathf.Lerp(slot.Group.alpha, slot.TargetAlpha, k);

            float hop = 0f;
            if (!reduceMotion && slot.BounceTimer > 0f)
            {
                slot.BounceTimer = Mathf.Max(0f, slot.BounceTimer - dt);
                float bt = 1f - (slot.BounceTimer / 0.26f);
                hop = Mathf.Sin(bt * Mathf.PI) * 14f;
            }

            Vector2 targetPos = slot.RestPos + new Vector2(0f, slot.TargetYOffset + hop);
            slot.Root.anchoredPosition = Vector2.Lerp(slot.Root.anchoredPosition, targetPos, k);
        }

        private void AnimateTypewriter(float dt, bool reduceMotion)
        {
            if (!isTyping || activeNode == null) return;
            if (reduceMotion) { FinishTypingImmediately(); return; }

            typeTimer -= dt;
            if (typeTimer > 0f) return;

            visibleChars++;
            bodyText.maxVisibleCharacters = visibleChars;

            char c = visibleChars - 1 < fullPlainCache.Length ? fullPlainCache[visibleChars - 1] : ' ';
            if (char.IsLetterOrDigit(c))
                DialogueVoiceSynth.PlayVoiceBlip(activeNode.Speaker.VoiceStyle, activeNode.Speaker.VoicePitch, c, activeNode.Emotion);

            float delay = 1f / BaseCharsPerSecond;
            if (c == ',' || c == ';' || c == ':') delay *= 4.5f;
            else if (c == '.' || c == '!' || c == '?') delay *= 7.5f;
            typeTimer = delay;

            if (visibleChars >= totalChars)
            {
                isTyping = false;
                ShowChoicesOrContinue();
            }
        }

        private void AnimateContinuePrompt(bool reduceMotion)
        {
            if (continuePrompt == null || !continuePrompt.gameObject.activeSelf) return;
            float bob = reduceMotion ? 0f : Mathf.Sin(Time.unscaledTime * 5.2f) * 4f;
            continuePrompt.anchoredPosition = new Vector2(540f, -108f + bob);
        }

        private void ShowToast(string text, bool positive)
        {
            toastText.text = (positive ? "★  " : "•  ") + text;
            toastBanner.gameObject.SetActive(true);
            toastTimer = 3.2f;
            toastGroup.alpha = 1f;
        }

        private void AnimateToast(float dt)
        {
            if (toastBanner == null || !toastBanner.gameObject.activeSelf) return;
            toastTimer -= dt;
            if (toastTimer <= 0f)
            {
                toastBanner.gameObject.SetActive(false);
                return;
            }
            if (toastTimer < 0.6f) toastGroup.alpha = toastTimer / 0.6f;
        }

        // ------------------------------------------------------------------ Construcción UI (Design System)

        private void BuildLayout()
        {
            // Sombra degradada suave en la parte inferior para lectura impecable sin tapar al niño ni al NPC.
            var dim = Rect("BottomVignette", root, new Vector2(0f, 0f), new Vector2(1f, 0.44f), Vector2.zero, Vector2.zero);
            var dimImg = dim.gameObject.AddComponent<Image>();
            dimImg.color = new Color(Tinta.r, Tinta.g, Tinta.b, 0.36f);
            dimImg.raycastTarget = false;

            // Grupo escalable centrado.
            stageGroup = Rect("Stage", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));

            // 1. Retratos estilo carta a izquierda y derecha, ligeramente por detrás de la caja principal.
            leftSlot = BuildPortraitSlot("PortraitLeft", new Vector2(-650f, -165f));
            rightSlot = BuildPortraitSlot("PortraitRight", new Vector2(650f, -165f));

            // 2. Caja principal estilo naipe Balatruc (1340 x 270).
            boxCard = Box("DialogueCard", stageGroup, boxRestPos, new Vector2(1340f, 276f), Crema, 16, shadow: true);
            Frame(boxCard, Tinta, 16, 4);

            // Interior marfil con margen de carta.
            var inner = Box("InnerPlate", boxCard, new Vector2(0f, -6f), new Vector2(1308f, 240f), Marfil, 12, shadow: false);
            var clickBtn = boxCard.gameObject.AddComponent<Button>();
            clickBtn.transition = Selectable.Transition.None;
            clickBtn.onClick.AddListener(OnBoxClicked);

            // Filete superior de 7 px con color del personaje activo.
            var topBarRect = Rect("SpeakerAccentBar", boxCard, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -10f), new Vector2(-16f, -3f));
            topAccentBar = topBarRect.gameObject.AddComponent<Image>();
            topAccentBar.color = Oro;
            topAccentBar.raycastTarget = false;

            // Destellos decorativos en esquinas (Design System §5: estrella de 4 puntas).
            Label(boxCard, "✦", 22f, Oro, new Vector2(-636f, 110f), new Vector2(36f, 36f), bold: true);
            Label(boxCard, "✦", 22f, Oro, new Vector2(636f, 110f), new Vector2(36f, 36f), bold: true);

            // 3. Nameplate flotando sobre el borde superior izquierdo de la carta.
            nameplateBox = Box("Nameplate", boxCard, new Vector2(-415f, 146f), new Vector2(450f, 58f), Oro, 10, shadow: true);
            nameplateBg = nameplateBox.GetComponent<Image>();
            Frame(nameplateBox, Tinta, 10, 3);
            nameplateText = Label(nameplateBox, "Personaje", 30f, Tinta, Vector2.zero, new Vector2(420f, 48f), bold: true);
            nameplateText.enableAutoSizing = true;
            nameplateText.fontSizeMin = 20f;
            nameplateText.fontSizeMax = 30f;

            // Subtítulo de rol al lado de la etiqueta.
            roleText = Label(boxCard, "", 17f, Madera, new Vector2(45f, 112f), new Vector2(460f, 28f), bold: true);
            roleText.alignment = TextAlignmentOptions.Left;

            // Chip de emoción arriba a la derecha.
            var emoRect = Box("EmotionBadge", boxCard, new Vector2(530f, 144f), new Vector2(180f, 36f), Azul, 8, shadow: false);
            emotionBadgeBg = emoRect.GetComponent<Image>();
            Frame(emoRect, Tinta, 8, 2);
            emotionBadgeText = Label(emoRect, "", 16f, Marfil, Vector2.zero, new Vector2(170f, 30f), bold: true);

            // 4. Cuerpo del texto (Design System §4.2: type.body.l 26-28 px, alto contraste Tinta).
            bodyText = Label(inner, "", 28f, Tinta, new Vector2(0f, 4f), new Vector2(1210f, 184f), bold: false);
            bodyText.alignment = TextAlignmentOptions.TopLeft;
            bodyText.enableWordWrapping = true;
            bodyText.lineSpacing = 12f;

            // 5. Indicador de continuar abajo a la derecha.
            continuePrompt = Box("ContinuePrompt", boxCard, new Vector2(540f, -108f), new Vector2(215f, 42f), Oro, 8, shadow: false);
            Frame(continuePrompt, Tinta, 8, 2);
            continueLabel = Label(continuePrompt, "[E] Continuar  ▼", 19f, Tinta, Vector2.zero, new Vector2(205f, 34f), bold: true);

            // 6. Contenedor de opciones (encima de la caja principal).
            choicesContainer = Rect("Choices", stageGroup, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 36f), new Vector2(900f, 360f));

            // 7. Pastilla de garbanzos y llaves arriba a la derecha.
            resourcePill = Box("ResourcePill", stageGroup, new Vector2(730f, 470f), new Vector2(360f, 52f), new Color(Tinta.r, Tinta.g, Tinta.b, 0.92f), 10, shadow: true);
            Frame(resourcePill, Oro, 10, 2);
            resourceLabel = Label(resourcePill, "● 0 garbanzos   ◆ 0 llaves", 21f, Garbanzo, Vector2.zero, new Vector2(340f, 42f), bold: true);

            // 8. Toast de recompensa flotante arriba al centro.
            toastBanner = Box("RewardToast", stageGroup, new Vector2(0f, 420f), new Vector2(680f, 64f), Tinta, 12, shadow: true);
            Frame(toastBanner, Oro, 12, 3);
            toastGroup = toastBanner.gameObject.AddComponent<CanvasGroup>();
            toastText = Label(toastBanner, "", 26f, Oro, Vector2.zero, new Vector2(640f, 54f), bold: true);
            toastBanner.gameObject.SetActive(false);
        }

        private PortraitSlot BuildPortraitSlot(string slotName, Vector2 restPos)
        {
            var card = Box(slotName, stageGroup, restPos, new Vector2(236f, 296f), Crema, 14, shadow: true);
            var group = card.gameObject.AddComponent<CanvasGroup>();

            var frameRect = Rect("Frame", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var frameImg = frameRect.gameObject.AddComponent<Image>();
            frameImg.sprite = RoundedSprite.Frame(14, 4);
            frameImg.type = Image.Type.Sliced;
            frameImg.color = Tinta;
            frameImg.raycastTarget = false;

            var artBox = Box("ArtBg", card, new Vector2(0f, 16f), new Vector2(204f, 224f), Oro, 10, shadow: false);
            Frame(artBox, Tinta, 10, 2);

            var imgRect = Rect("Sprite", artBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(194f, 214f));
            var portraitImg = imgRect.gameObject.AddComponent<Image>();
            portraitImg.preserveAspect = true;
            portraitImg.raycastTarget = false;

            var initials = Label(artBox, "?", 74f, Tinta, Vector2.zero, new Vector2(180f, 120f), bold: true);
            var tag = Label(card, "", 19f, Tinta, new Vector2(0f, -118f), new Vector2(216f, 34f), bold: true);
            tag.enableAutoSizing = true;
            tag.fontSizeMin = 14f;
            tag.fontSizeMax = 19f;

            return new PortraitSlot
            {
                Root = card,
                Group = group,
                CardBg = card.GetComponent<Image>(),
                FrameImage = frameImg,
                ArtBg = artBox.GetComponent<Image>(),
                PortraitImage = portraitImg,
                Initials = initials,
                Tag = tag,
                RestPos = restPos
            };
        }

        private void BuildChoices(IReadOnlyList<DialogueChoiceModel> choices)
        {
            ClearChoices();
            if (choices == null || choices.Count == 0) return;

            const float width = 820f;
            const float height = 78f;
            const float gap = 14f;
            float totalH = choices.Count * height + (choices.Count - 1) * gap;
            float topY = -60f + totalH * 0.5f;

            selectedChoiceIndex = -1;
            for (int i = 0; i < choices.Count; i++)
            {
                var choice = choices[i];
                var eval = session.EvaluateCondition(choice.Condition);
                bool available = eval.Available;
                if (available && selectedChoiceIndex < 0) selectedChoiceIndex = i;

                Color bg = !available ? new Color(Gris.r, Gris.g, Gris.b, 0.85f)
                         : choice.IsDanger ? Rojo
                         : choice.IsPrimary ? Oro
                         : Marfil;
                Color fg = !available ? TintaSuave
                         : choice.IsDanger ? Marfil
                         : Tinta;
                Color hintColor = !available ? Tinta
                                : choice.IsDanger ? Crema
                                : Madera;

                float y = topY - i * (height + gap);
                var btnRect = Box($"Choice_{i}", choicesContainer, new Vector2(0f, y), new Vector2(width, height), bg, 12, shadow: true);
                Frame(btnRect, Tinta, 12, 3);

                var focusRect = Rect("FocusFrame", btnRect, Vector2.zero, Vector2.one, new Vector2(-5f, -5f), new Vector2(5f, 5f));
                var focusImg = focusRect.gameObject.AddComponent<Image>();
                focusImg.sprite = RoundedSprite.Frame(14, 4);
                focusImg.type = Image.Type.Sliced;
                focusImg.color = Oro;
                focusImg.raycastTarget = false;
                focusImg.enabled = false;

                // Tecla numérica a la izquierda.
                var keyChip = Box("Key", btnRect, new Vector2(-366f, 0f), new Vector2(46f, 46f), Tinta, 8, shadow: false);
                Label(keyChip, (i + 1).ToString(), 22f, Oro, Vector2.zero, new Vector2(46f, 46f), bold: true);

                // Etiqueta principal + segunda línea de consecuencia clara (GDD 10.2).
                string hint = available ? choice.ConsequenceHint : FormatLockReason(eval);
                bool hasHint = !string.IsNullOrWhiteSpace(hint);

                var mainLbl = Label(btnRect, choice.Label, 24f, fg, new Vector2(24f, hasHint ? 13f : 0f), new Vector2(700f, 36f), bold: true);
                mainLbl.alignment = TextAlignmentOptions.Left;
                mainLbl.enableAutoSizing = true;
                mainLbl.fontSizeMin = 18f;
                mainLbl.fontSizeMax = 24f;

                if (hasHint)
                {
                    var hintLbl = Label(btnRect, available ? $"▸ {hint}" : $"✕ {hint}", 18f, hintColor, new Vector2(24f, -17f), new Vector2(700f, 28f), bold: !available);
                    hintLbl.alignment = TextAlignmentOptions.Left;
                }

                int captured = i;
                var button = btnRect.gameObject.AddComponent<Button>();
                button.targetGraphic = btnRect.GetComponent<Image>();
                button.onClick.AddListener(() => TryChooseIndex(captured));

                choiceSlots.Add(new ChoiceButtonSlot
                {
                    Root = btnRect,
                    Bg = btnRect.GetComponent<Image>(),
                    FocusFrame = focusImg,
                    Button = button,
                    Index = i,
                    Available = available,
                    BaseColor = bg
                });
            }

            if (selectedChoiceIndex < 0) selectedChoiceIndex = 0;
            RefreshChoiceHighlight();
        }

        private void RefreshChoiceHighlight()
        {
            for (int i = 0; i < choiceSlots.Count; i++)
            {
                var slot = choiceSlots[i];
                bool selected = i == selectedChoiceIndex;
                slot.FocusFrame.enabled = selected;
                slot.Root.localScale = selected ? Vector3.one * 1.02f : Vector3.one;
            }
        }

        private void ClearChoices()
        {
            choiceSlots.Clear();
            if (choicesContainer == null) return;
            for (int i = choicesContainer.childCount - 1; i >= 0; i--)
                Destroy(choicesContainer.GetChild(i).gameObject);
        }

        private static string FormatLockReason(DialogueChoiceEvaluation eval) => eval.FailedCondition switch
        {
            DialogueConditionKind.MinChickpeas => $"Te faltan {eval.MissingAmount} garbanzos",
            DialogueConditionKind.MinKeys => $"Te falta {eval.MissingAmount} llave",
            DialogueConditionKind.HasNoCompanion => "Ya llevas un acompañante",
            DialogueConditionKind.HasCompanion => "Necesitas llevar un acompañante",
            _ => "No disponible ahora"
        };

        // ------------------------------------------------------------------ Canvases inferiores

        private void HideLowerCanvases()
        {
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || !canvas.enabled || canvas.gameObject == gameObject) continue;
                if (canvas.sortingOrder >= SortingOrder) continue;
                canvas.enabled = false;
                hiddenCanvases.Add(canvas);
            }
        }

        private void RestoreHiddenCanvases()
        {
            foreach (var canvas in hiddenCanvases)
                if (canvas != null) canvas.enabled = true;
            hiddenCanvases.Clear();
        }

        // ------------------------------------------------------------------ Helpers UI

        private static RectTransform Box(string name, Transform parent, Vector2 pos, Vector2 size, Color color, int radius, bool shadow)
        {
            if (shadow)
            {
                var s = Rect(name + "_Shadow", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos + new Vector2(5f, -7f), size);
                Rounded(s, Tinta, radius, raycast: false);
            }
            var rect = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            Rounded(rect, color, radius, raycast: true);
            return rect;
        }

        private static void Rounded(RectTransform rect, Color color, int radius, bool raycast)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = RoundedSprite.Fill(radius);
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = raycast;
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

        private static TextMeshProUGUI Label(Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box, bool bold)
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

        private static bool NeedsDarkText(Color c)
        {
            float luminance = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
            return luminance > 0.52f;
        }

        private static string InitialsOf(string name)
        {
            var parts = (name ?? "?").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            string res = "";
            foreach (var p in parts)
                if (p.Length > 0 && char.IsLetter(p[0]) && res.Length < 2)
                    res += char.ToUpperInvariant(p[0]);
            return res.Length > 0 ? res : "?";
        }

        private static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}
