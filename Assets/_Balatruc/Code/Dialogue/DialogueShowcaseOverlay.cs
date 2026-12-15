using System;
using System.Collections.Generic;
using Balatruc.Data;
using Balatruc.Map;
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
    /// Probador rápido de diálogos para desarrollo (tecla F8 en Play Mode, solo en Editor / Development Build).
    /// Permite:
    ///   1. Probar al instante cualquiera de las 6 conversaciones del colegio encima de la escena actual.
    ///   2. Colocar los 6 NPCs de bloques provisionales en semicírculo delante del niño para caminar entre ellos
    ///      y probar sus bocadillos 3D, contornos dorados y tecla [E] directamente en el juego.
    ///   3. Sumar +20 garbanzos o reiniciar los eventos completados para repetir cualquier rama.
    /// </summary>
    public sealed class DialogueShowcaseOverlay : MonoBehaviour
    {
        private static readonly Color Tinta = Hex(0x032027);
        private static readonly Color Crema = Hex(0xFBEBC9);
        private static readonly Color Marfil = Hex(0xFFF8EC);
        private static readonly Color Oro = Hex(0xF9AC13);
        private static readonly Color Rojo = Hex(0xE04A1F);
        private static readonly Color Verde = Hex(0x4E8A3A);
        private static readonly Color Azul = Hex(0x0C7FC7);
        private static readonly Color Madera = Hex(0x5A3E1D);

        private const int SortingOrder = 390;

        private static DialogueShowcaseOverlay current;
        private static int closedFrame = -1;
        private static readonly List<GameObject> SpawnedShowcaseNpcs = new List<GameObject>();

        public static bool IsOpen => current != null;
        public static bool ClosedThisFrame => closedFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = null;
            closedFrame = -1;
            SpawnedShowcaseNpcs.Clear();
        }

        private PlayerInteractor player;
        private int openedFrame;

        public static void Toggle(PlayerInteractor player = null)
        {
            if (current != null) { current.Close(); return; }
            if (DialogueView.IsOpen || ShopView.IsOpen || ConfirmDialog.IsOpen) return;
            Open(player);
        }

        public static void Open(PlayerInteractor player = null)
        {
            if (current != null) current.Close();

            var canvasGo = new GameObject("DialogueShowcaseOverlay",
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

            var overlay = canvasGo.AddComponent<DialogueShowcaseOverlay>();
            overlay.player = player != null ? player : FindFirstObjectByType<PlayerInteractor>();
            overlay.openedFrame = Time.frameCount;
            if (overlay.player != null) overlay.player.LockControls(true);
            current = overlay;
            overlay.Build((RectTransform)canvasGo.transform);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || Time.frameCount == openedFrame) return;
            if (kb.escapeKey.wasPressedThisFrame || kb.f8Key.wasPressedThisFrame) Close();
        }

        private void Close()
        {
            if (current == this) current = null;
            closedFrame = Time.frameCount;
            if (player != null) player.LockControls(false);
            Destroy(gameObject);
        }

        private void Build(RectTransform root)
        {
            var shade = Rect("Shade", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            shade.gameObject.AddComponent<Image>().color = new Color(Tinta.r, Tinta.g, Tinta.b, 0.72f);

            var panel = Box("Panel", root, Vector2.zero, new Vector2(1140f, 760f), Crema, 16, shadow: true);
            Frame(panel, Tinta, 16, 4);

            // Cabecera estilo banda de título (§8.6).
            var header = Box("Header", panel, new Vector2(0f, 330f), new Vector2(1090f, 76f), Tinta, 12, shadow: false);
            Label(header, "PROBADOR DE DIÁLOGOS · BALATRUC  (F8)", 32f, Oro, new Vector2(-120f, 0f), new Vector2(780f, 56f), bold: true);
            Button(header, "Cerrar [Esc]", new Vector2(430f, 0f), new Vector2(190f, 48f), Rojo, Marfil, Close, 20f);

            Label(panel, "Elige cualquier conversación para verla en directo o coloca los bloques NPC en la sala actual:",
                  21f, Madera, new Vector2(0f, 260f), new Vector2(1040f, 36f), bold: true);

            // Rejilla 2x3 de los diálogos del catálogo.
            var catalog = DialogueCatalog.Instance;
            var all = catalog != null ? catalog.AllDialogues() : new List<DialogueSequence>();
            for (int i = 0; i < all.Count && i < 6; i++)
            {
                var seq = all[i];
                int col = i % 2;
                int row = i / 2;
                float x = col == 0 ? -265f : 265f;
                float y = 148f - row * 142f;
                BuildDialogueCard(panel, seq, new Vector2(x, y));
            }

            // Barra inferior de acciones rápidas.
            Button(panel, "+ Colocar los 6 bloques NPC aquí", new Vector2(-335f, -310f), new Vector2(390f, 64f), Oro, Tinta, SpawnAllNpcBlocksInRoom, 22f);
            Button(panel, "+20 garbanzos (prueba)", new Vector2(95f, -310f), new Vector2(290f, 64f), Verde, Marfil, AddDebugChickpeas, 21f);
            Button(panel, "Reiniciar eventos", new Vector2(395f, -310f), new Vector2(240f, 64f), Azul, Marfil, ResetEvents, 21f);
        }

        private void BuildDialogueCard(RectTransform parent, DialogueSequence seq, Vector2 pos)
        {
            var speaker = seq.RightSpeaker;
            Color accent = speaker != null ? speaker.AccentColor : Azul;

            var card = Box($"Card_{seq.Id}", parent, pos, new Vector2(500f, 122f), Marfil, 12, shadow: true);
            Frame(card, Tinta, 12, 3);

            var stripe = Box("Stripe", card, new Vector2(-234f, 0f), new Vector2(16f, 104f), accent, 6, shadow: false);
            stripe.GetComponent<Image>().raycastTarget = false;

            var title = Label(card, seq.Title, 24f, Tinta, new Vector2(-10f, 26f), new Vector2(390f, 36f), bold: true);
            title.alignment = TextAlignmentOptions.Left;

            string sub = speaker != null ? $"{speaker.DisplayName}  ·  {speaker.RoleTitle}" : seq.Id;
            var subLbl = Label(card, sub, 17f, Madera, new Vector2(-10f, -6f), new Vector2(390f, 26f), bold: false);
            subLbl.alignment = TextAlignmentOptions.Left;

            string status = DialogueRunner.IsCompleted(seq.Id) ? "[OK] Ya completado en esta sesión" : $"{seq.Nodes.Count} nodos · Con decisiones";
            var statLbl = Label(card, status, 16f, DialogueRunner.IsCompleted(seq.Id) ? Verde : Azul, new Vector2(-10f, -36f), new Vector2(390f, 24f), bold: true);
            statLbl.alignment = TextAlignmentOptions.Left;

            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card.GetComponent<Image>();
            btn.onClick.AddListener(() =>
            {
                var p = player;
                Close();
                DialogueRunner.Play(seq, p);
            });
        }

        private void SpawnAllNpcBlocksInRoom()
        {
            ClearSpawnedNpcs();
            var catalog = DialogueCatalog.Instance;
            if (catalog == null) return;

            var anchor = player != null ? player.transform : null;
            Vector3 center = anchor != null ? anchor.position : Vector3.zero;
            Vector3 forward = anchor != null ? anchor.forward : Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward.Normalize();

            var all = catalog.AllDialogues();
            int count = Mathf.Min(all.Count, 6);
            float radius = 3.6f;

            for (int i = 0; i < count; i++)
            {
                var seq = all[i];
                float t = count > 1 ? (i / (float)(count - 1)) - 0.5f : 0f;
                float angle = t * 130f * Mathf.Deg2Rad;
                Vector3 dir = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f) * forward;
                Vector3 pos = center + dir * radius;
                pos.y = center.y;

                var go = new GameObject($"NPC_Bloque_{seq.name}");
                go.transform.position = pos;
                go.transform.LookAt(new Vector3(center.x, pos.y, center.z));

                var npc = go.AddComponent<DialogueNpc>();
                npc.Configure(seq.RightSpeaker, seq, null, alreadyResolved: false);
                SpawnedShowcaseNpcs.Add(go);
            }

            Debug.Log($"[Diálogos] Colocados {count} bloques NPC interactuables delante del jugador. Acércate y pulsa [E].");
            Close();
        }

        private static void ClearSpawnedNpcs()
        {
            for (int i = 0; i < SpawnedShowcaseNpcs.Count; i++)
                if (SpawnedShowcaseNpcs[i] != null) Destroy(SpawnedShowcaseNpcs[i]);
            SpawnedShowcaseNpcs.Clear();
        }

        private void AddDebugChickpeas()
        {
            var run = RunManager.Instance;
            if (run != null && run.State != null)
            {
                run.Items.AddChickpeas(20);
                DialogueVoiceSynth.PlayReward();
            }
        }

        private void ResetEvents()
        {
            DialogueRunner.ResetSessionState();
            DialogueVoiceSynth.PlayConfirm();
            Close();
            Open(player);
        }

        // ------------------------------------------------------------------ Helpers UI

        private static RectTransform Box(string name, Transform parent, Vector2 pos, Vector2 size, Color color, int radius, bool shadow)
        {
            if (shadow)
            {
                var s = Rect(name + "_S", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos + new Vector2(4f, -6f), size);
                var si = s.gameObject.AddComponent<Image>();
                si.sprite = RoundedSprite.Fill(radius);
                si.type = Image.Type.Sliced;
                si.color = Tinta;
                si.raycastTarget = false;
            }
            var r = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = RoundedSprite.Fill(radius);
            img.type = Image.Type.Sliced;
            img.color = color;
            return r;
        }

        private static void Frame(RectTransform parent, Color color, int radius, int stroke)
        {
            var f = Rect("Frame", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var img = f.gameObject.AddComponent<Image>();
            img.sprite = RoundedSprite.Frame(radius, stroke);
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
        }

        private static TextMeshProUGUI Label(Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box, bool bold)
        {
            var r = Rect("Txt", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, box);
            var tmp = r.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? "";
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void Button(Transform parent, string text, Vector2 pos, Vector2 size, Color bg, Color fg, Action onClick, float fontSize)
        {
            var r = Box(text, parent, pos, size, bg, 10, shadow: true);
            Frame(r, Tinta, 10, 3);
            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = r.GetComponent<Image>();
            b.onClick.AddListener(() => onClick?.Invoke());
            Label(r, text, fontSize, fg, Vector2.zero, size, bold: true);
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = aMin;
            r.anchorMax = aMax;
            if (aMin == aMax) { r.anchoredPosition = pos; r.sizeDelta = size; }
            else { r.offsetMin = pos; r.offsetMax = size; }
            return r;
        }

        private static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}
