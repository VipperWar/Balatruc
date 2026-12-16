using Balatruc.Core.Dialogue;
using Balatruc.Data;
using Balatruc.Map;
using Balatruc.Presentation.Hud;
using Balatruc.Presentation.Vfx;
using Balatruc.Run;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace Balatruc.Dialogue
{
    /// <summary>
    /// Personaje interactuable en el mundo 3D con el que hablar pulsando [E].
    ///
    /// Pensado para iteración rápida mientras el equipo define el modelado final de NPCs:
    ///   · Si <see cref="customModelOverride"/> o <see cref="NpcDefinition.VisualPrefab"/> están vacíos,
    ///     genera un maniquí estilizado de bloques con la paleta y silueta del personaje (gorra, orejas de perrito,
    ///     corona de papel, mochila...) dentro de <c>VisualRoot</c>.
    ///   · Cuando exista el modelo 3D final, basta asignarlo en <c>NpcDefinition.VisualPrefab</c> o colocarlo
    ///     bajo <c>VisualRoot</c>: el bloque provisional se sustituye al instante y todo lo demás (contorno dorado,
    ///     bocadillo flotante 3D, giro hacia el jugador y diálogo) sigue funcionando sin tocar código.
    /// </summary>
    public sealed class DialogueNpc : Interactable
    {
        [Header("Datos del personaje y diálogo")]
        [SerializeField] private NpcDefinition npc;
        [SerializeField] private DialogueSequence dialogue;
        [SerializeField] private LootTable eventLootPool;

        [Header("Sustitución futura de modelo 3D")]
        [Tooltip("Opcional: prefab 3D definitivo para este NPC concreto. Vacío = usa NpcDefinition.VisualPrefab o bloques provisionales.")]
        [SerializeField] private GameObject customModelOverride;
        [Tooltip("Contenedor del modelo 3D (bloques o modelo definitivo).")]
        [SerializeField] private Transform visualRoot;
        [Tooltip("Ocultar el antiguo cubo Marker del greybox al construir el bloque estilizado.")]
        [SerializeField] private bool hideGreyboxMarker = true;

        [Header("Presentación en mundo")]
        [SerializeField] private LocalizedString talkPrompt = new LocalizedString("UI", "map.dialogue.prompt");
        [SerializeField] private bool showSpeechBeacon = true;
        [SerializeField] private bool facePlayerWhenTalking = true;

        private ObjectOutline outline;
        private Transform beaconRoot;
        private TextMeshProUGUI beaconText;
        private Image beaconBg;
        private Transform lookTarget;
        private float hopTimer;
        private bool resolvedLocally;
        private Vector3 visualRestLocalPos;
        private bool builtVisual;

        public NpcDefinition Npc => npc;
        public DialogueSequence Dialogue => dialogue;
        public bool IsResolved => resolvedLocally || (dialogue != null && !dialogue.Repeatable && DialogueRunner.IsCompleted(dialogue.Id));

        public override LocalizedString Prompt => talkPrompt;
        public override bool CanInteract => !DialogueView.IsOpen && !DialogueView.ClosedThisFrame && !DialogueShowcaseOverlay.IsOpen && (dialogue != null || npc != null);

        private void Start()
        {
            EnsureTriggerCollider();
            if (!builtVisual && (npc != null || dialogue != null))
                RebuildVisual();
        }

        /// <summary>Configura el personaje y la conversación en tiempo de ejecución (p. ej. desde EventRoomDirector).</summary>
        public void Configure(NpcDefinition npcDef, DialogueSequence sequence, LootTable lootPool = null, bool alreadyResolved = false)
        {
            npc = npcDef != null ? npcDef : (sequence != null ? sequence.RightSpeaker : null);
            dialogue = sequence;
            if (lootPool != null) eventLootPool = lootPool;
            resolvedLocally = alreadyResolved;
            EnsureTriggerCollider();
            RebuildVisual();
            UpdateBeaconState();
        }

        public override void Interact(PlayerInteractor player)
        {
            if (!CanInteract) return;

            lookTarget = player != null ? player.transform : null;
            hopTimer = 0.28f;

            if (dialogue == null)
            {
                DialogueRunner.PlaySingleLine(npc, "¡Hola! Qué buena pinta tiene tu mazo hoy.", DialogueEmotion.Happy, player);
                return;
            }

            if (IsResolved && !dialogue.Repeatable)
            {
                string farewell = string.IsNullOrWhiteSpace(dialogue.FarewellLine)
                    ? "¡Suerte en el resto del colegio!"
                    : dialogue.FarewellLine;
                DialogueRunner.PlaySingleLine(npc != null ? npc : dialogue.RightSpeaker, farewell, DialogueEmotion.Happy, player);
                return;
            }

            DialogueRunner.Play(dialogue, player, eventLootPool, () =>
            {
                if (!dialogue.Repeatable) resolvedLocally = true;
                UpdateBeaconState();
            });
        }

        protected override void OnTriggerEnter(Collider other)
        {
            base.OnTriggerEnter(other);
            if (outline != null && other.GetComponentInParent<PlayerInteractor>() != null)
                outline.Highlighted = true;
        }

        protected override void OnTriggerExit(Collider other)
        {
            base.OnTriggerExit(other);
            if (outline != null && other.GetComponentInParent<PlayerInteractor>() != null)
                outline.Highlighted = false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            bool reduceMotion = GameplaySettings.ReduceMotion;

            // Salto simpático de saludo al hablar.
            if (visualRoot != null && hopTimer > 0f)
            {
                hopTimer = Mathf.Max(0f, hopTimer - dt);
                float t = 1f - (hopTimer / 0.28f);
                float y = reduceMotion ? 0f : Mathf.Sin(t * Mathf.PI) * 0.22f;
                visualRoot.localPosition = visualRestLocalPos + new Vector3(0f, y, 0f);
            }

            // Giro suave hacia el niño mientras hablan.
            if (facePlayerWhenTalking && lookTarget != null && visualRoot != null)
            {
                Vector3 dir = lookTarget.position - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    var targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                    visualRoot.rotation = Quaternion.Slerp(visualRoot.rotation, targetRot, Mathf.Clamp01(dt * 8f));
                }
            }

            // Bocadillo 3D flotante mirando siempre a la cámara.
            if (beaconRoot != null && beaconRoot.gameObject.activeSelf)
            {
                var cam = Camera.main;
                if (cam != null)
                    beaconRoot.rotation = Quaternion.LookRotation(beaconRoot.position - cam.transform.position, Vector3.up);

                float baseHeight = (npc != null ? npc.PlaceholderHeight : 1.3f) + 0.62f;
                float bob = reduceMotion ? 0f : Mathf.Sin(Time.time * 3.1f + transform.position.x) * 0.06f;
                beaconRoot.localPosition = new Vector3(0f, baseHeight + bob, 0f);
            }
        }

        // ------------------------------------------------------------------ Bloques provisionales / Modelo 3D

        public void RebuildVisual()
        {
            builtVisual = true;

            if (hideGreyboxMarker)
            {
                var marker = transform.Find("Marker");
                if (marker != null) marker.gameObject.SetActive(false);
            }

            if (visualRoot == null)
            {
                var existing = transform.Find("VisualRoot");
                if (existing != null)
                {
                    visualRoot = existing;
                }
                else
                {
                    var go = new GameObject("VisualRoot");
                    go.transform.SetParent(transform, false);
                    visualRoot = go.transform;
                }
            }

            visualRestLocalPos = visualRoot.localPosition;
            for (int i = visualRoot.childCount - 1; i >= 0; i--)
                Destroy(visualRoot.GetChild(i).gameObject);

            var modelPrefab = customModelOverride != null ? customModelOverride : (npc != null ? npc.VisualPrefab : null);
            if (modelPrefab != null)
            {
                var instance = Instantiate(modelPrefab, visualRoot, false);
                instance.name = modelPrefab.name;
            }
            else
            {
                BuildStylizedBlockNpc(visualRoot, npc);
            }

            SetupOutline();
            if (showSpeechBeacon) EnsureSpeechBeacon();
            UpdateBeaconState();
        }

        /// <summary>
        /// Construye un muñeco de bloques limpio y carismático con los colores del Design System
        /// para identificar de un vistazo el rol de cada NPC hasta que entren los modelos finales.
        /// </summary>
        private static void BuildStylizedBlockNpc(Transform parent, NpcDefinition def)
        {
            Color primary = def != null ? def.AccentColor : new Color32(0x8A, 0x5B, 0xC4, 0xFF);
            Color secondary = def != null ? def.PlaceholderSecondaryColor : new Color32(0xFB, 0xEB, 0xC9, 0xFF);
            Color skin = new Color32(0xDD, 0xB4, 0x98, 0xFF);
            Color tinta = new Color32(0x03, 0x20, 0x27, 0xFF);
            Color oro = new Color32(0xF9, 0xAC, 0x13, 0xFF);

            var archetype = def != null ? def.PlaceholderArchetype : NpcPlaceholderArchetype.Student;
            float h = def != null ? def.PlaceholderHeight : 1.30f;

            // Peana circular discreta para anclar bien al suelo del aula.
            Part(PrimitiveType.Cylinder, "BasePedestal", parent, new Vector3(0f, 0.03f, 0f), new Vector3(0.72f, 0.03f, 0.72f), tinta, withCollider: false);

            if (archetype == NpcPlaceholderArchetype.Dog)
            {
                // Silueta simpática de perrito bloque (Trufa) con collar rojo y naipe de oros en la boca.
                Part(PrimitiveType.Cube, "Body", parent, new Vector3(0f, 0.34f, 0f), new Vector3(0.42f, 0.32f, 0.64f), primary, withCollider: true);
                Part(PrimitiveType.Cube, "Head", parent, new Vector3(0f, 0.56f, 0.30f), new Vector3(0.34f, 0.30f, 0.32f), primary, withCollider: false);
                Part(PrimitiveType.Cube, "EarL", parent, new Vector3(-0.18f, 0.56f, 0.28f), new Vector3(0.08f, 0.22f, 0.14f), tinta, withCollider: false);
                Part(PrimitiveType.Cube, "EarR", parent, new Vector3( 0.18f, 0.56f, 0.28f), new Vector3(0.08f, 0.22f, 0.14f), tinta, withCollider: false);
                Part(PrimitiveType.Cube, "Collar", parent, new Vector3(0f, 0.44f, 0.22f), new Vector3(0.36f, 0.08f, 0.12f), secondary, withCollider: false);
                Part(PrimitiveType.Cube, "CardInMouth", parent, new Vector3(0f, 0.48f, 0.50f), new Vector3(0.18f, 0.03f, 0.24f), oro, withCollider: false);
                Part(PrimitiveType.Cube, "Tail", parent, new Vector3(0f, 0.48f, -0.36f), new Vector3(0.10f, 0.22f, 0.10f), primary, withCollider: false);
                return;
            }

            float legH = h * 0.26f;
            float torsoH = h * 0.40f;
            float headSize = h * 0.28f;

            // Piernas + torso + cabeza + ojos simples orientados a +Z.
            Part(PrimitiveType.Cube, "LegL", parent, new Vector3(-0.13f, legH * 0.5f + 0.04f, 0f), new Vector3(0.18f, legH, 0.22f), tinta, withCollider: false);
            Part(PrimitiveType.Cube, "LegR", parent, new Vector3( 0.13f, legH * 0.5f + 0.04f, 0f), new Vector3(0.18f, legH, 0.22f), tinta, withCollider: false);
            Part(PrimitiveType.Cube, "Torso", parent, new Vector3(0f, legH + torsoH * 0.5f + 0.04f, 0f), new Vector3(0.54f, torsoH, 0.34f), primary, withCollider: true);
            Part(PrimitiveType.Cube, "ArmL", parent, new Vector3(-0.34f, legH + torsoH * 0.52f, 0f), new Vector3(0.14f, torsoH * 0.85f, 0.18f), primary, withCollider: false);
            Part(PrimitiveType.Cube, "ArmR", parent, new Vector3( 0.34f, legH + torsoH * 0.52f, 0f), new Vector3(0.14f, torsoH * 0.85f, 0.18f), primary, withCollider: false);

            float headY = legH + torsoH + headSize * 0.52f + 0.04f;
            Part(PrimitiveType.Cube, "Head", parent, new Vector3(0f, headY, 0f), new Vector3(headSize, headSize, headSize), skin, withCollider: false);
            Part(PrimitiveType.Cube, "EyeL", parent, new Vector3(-headSize * 0.22f, headY + 0.02f, headSize * 0.51f), new Vector3(0.06f, 0.07f, 0.03f), tinta, withCollider: false);
            Part(PrimitiveType.Cube, "EyeR", parent, new Vector3( headSize * 0.22f, headY + 0.02f, headSize * 0.51f), new Vector3(0.06f, 0.07f, 0.03f), tinta, withCollider: false);
            Part(PrimitiveType.Cube, "HairCap", parent, new Vector3(0f, headY + headSize * 0.44f, -0.02f), new Vector3(headSize * 1.06f, headSize * 0.28f, headSize * 1.06f), secondary, withCollider: false);

            // Accesorio distintivo por arquetipo.
            switch (archetype)
            {
                case NpcPlaceholderArchetype.Champion:
                    // Corona de papel dorada del Rey del Patio.
                    Part(PrimitiveType.Cube, "Crown", parent, new Vector3(0f, headY + headSize * 0.70f, 0f), new Vector3(headSize * 0.92f, 0.18f, headSize * 0.92f), oro, withCollider: false);
                    break;
                case NpcPlaceholderArchetype.Collector:
                    // Estuche de cartas gigante en la mano derecha.
                    Part(PrimitiveType.Cube, "CardDeck", parent, new Vector3(0.42f, legH + torsoH * 0.45f, 0.16f), new Vector3(0.16f, 0.24f, 0.10f), oro, withCollider: false);
                    break;
                case NpcPlaceholderArchetype.Merchant:
                    // Mochila cargada a la espalda.
                    Part(PrimitiveType.Cube, "Backpack", parent, new Vector3(0f, legH + torsoH * 0.54f, -0.24f), new Vector3(0.42f, torsoH * 0.78f, 0.20f), secondary, withCollider: false);
                    break;
                case NpcPlaceholderArchetype.Grandma:
                    // Moño blanco encima de la cabeza + gafas.
                    Part(PrimitiveType.Sphere, "Bun", parent, new Vector3(0f, headY + headSize * 0.65f, -0.06f), new Vector3(0.22f, 0.18f, 0.22f), secondary, withCollider: false);
                    break;
                default:
                    // Visera escolar delantera.
                    Part(PrimitiveType.Cube, "Visor", parent, new Vector3(0f, headY + headSize * 0.36f, headSize * 0.48f), new Vector3(headSize * 0.95f, 0.06f, 0.18f), primary, withCollider: false);
                    break;
            }
        }

        private static GameObject Part(PrimitiveType type, string partName, Transform parent, Vector3 localPos, Vector3 scale, Color color, bool withCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = partName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;

            if (!withCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                var mat = new Material(shader);
                mat.color = color;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
                renderer.sharedMaterial = mat;
            }
            return go;
        }

        private void EnsureSpeechBeacon()
        {
            if (beaconRoot != null) return;

            var go = new GameObject("SpeechBeacon", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(transform, false);
            beaconRoot = go.transform;
            beaconRoot.localScale = Vector3.one * 0.0058f;

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 25;

            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(120f, 78f);

            // Sombra dura + burbuja Crema con contorno Tinta.
            var shadow = new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            shadow.transform.SetParent(rect, false);
            var shRect = (RectTransform)shadow.transform;
            shRect.anchoredPosition = new Vector2(4f, -6f);
            shRect.sizeDelta = new Vector2(108f, 64f);
            var shImg = shadow.GetComponent<Image>();
            shImg.sprite = RoundedSprite.Fill(18);
            shImg.type = Image.Type.Sliced;
            shImg.color = new Color32(0x03, 0x20, 0x27, 0xFF);

            var bubble = new GameObject("Bubble", typeof(RectTransform), typeof(Image));
            bubble.transform.SetParent(rect, false);
            var bRect = (RectTransform)bubble.transform;
            bRect.sizeDelta = new Vector2(108f, 64f);
            beaconBg = bubble.GetComponent<Image>();
            beaconBg.sprite = RoundedSprite.Fill(18);
            beaconBg.type = Image.Type.Sliced;
            beaconBg.color = new Color32(0xFB, 0xEB, 0xC9, 0xFF);

            var frame = new GameObject("Frame", typeof(RectTransform), typeof(Image));
            frame.transform.SetParent(bRect, false);
            var fRect = (RectTransform)frame.transform;
            fRect.anchorMin = Vector2.zero;
            fRect.anchorMax = Vector2.one;
            fRect.offsetMin = fRect.offsetMax = Vector2.zero;
            var fImg = frame.GetComponent<Image>();
            fImg.sprite = RoundedSprite.Frame(18, 4);
            fImg.type = Image.Type.Sliced;
            fImg.color = new Color32(0x03, 0x20, 0x27, 0xFF);

            var txtGo = new GameObject("Dots", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(bRect, false);
            var tRect = (RectTransform)txtGo.transform;
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = tRect.offsetMax = Vector2.zero;
            beaconText = txtGo.GetComponent<TextMeshProUGUI>();
            beaconText.text = "• • •";
            beaconText.fontSize = 24f;
            beaconText.fontStyle = FontStyles.Bold;
            beaconText.alignment = TextAlignmentOptions.Center;
            beaconText.color = new Color32(0x8A, 0x5B, 0xC4, 0xFF);
        }

        private void UpdateBeaconState()
        {
            if (beaconRoot == null) return;
            bool done = IsResolved;
            beaconBg.color = done ? new Color32(0xE5, 0xDE, 0xCE, 0xD0) : new Color32(0xFB, 0xEB, 0xC9, 0xFF);
            beaconText.text = done ? "OK" : "• • •";
            beaconText.color = done
                ? new Color32(0x4E, 0x8A, 0x3A, 0xFF)
                : (npc != null ? npc.AccentColor : new Color32(0x8A, 0x5B, 0xC4, 0xFF));
        }

        private void SetupOutline()
        {
            if (visualRoot == null) return;
            outline = visualRoot.GetComponent<ObjectOutline>();
            if (outline == null) outline = visualRoot.gameObject.AddComponent<ObjectOutline>();
            outline.Color = new Color32(0xF9, 0xAC, 0x13, 0xFF);
            outline.HighlightColor = Color.white;
            outline.Width = 2.2f;
            outline.HighlightWidth = 4.0f;
            outline.RefreshRenderers();
        }

        private void EnsureTriggerCollider()
        {
            foreach (var col in GetComponents<Collider>())
                if (col.isTrigger) return;
            var area = gameObject.AddComponent<SphereCollider>();
            area.isTrigger = true;
            area.radius = 2.6f;
            area.center = Vector3.up;
        }
    }
}
