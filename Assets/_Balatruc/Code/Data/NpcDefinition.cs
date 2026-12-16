using System;
using System.Collections.Generic;
using Balatruc.Core.Dialogue;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>Silueta provisional del bloque NPC mientras se decide el modelado definitivo.</summary>
    public enum NpcPlaceholderArchetype
    {
        Student = 0,
        Champion = 1,
        Dog = 2,
        Collector = 3,
        Merchant = 4,
        Grandma = 5
    }

    /// <summary>Retrato específico de un personaje para una emoción concreta.</summary>
    [Serializable]
    public struct EmotionPortrait
    {
        public DialogueEmotion emotion;
        public Sprite sprite;
    }

    /// <summary>
    /// Ficha de personaje (protagonista, acompañante, rival o NPC de evento): nombre, rol,
    /// color del Design System, retratos por emoción, timbre vocal y silueta provisional de bloque.
    /// Cuando el equipo añada el modelo 3D final, basta arrastrarlo a <see cref="visualPrefab"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "NPC_Nuevo", menuName = "Balatruc/Diálogos/Personaje (NPC)")]
    public sealed class NpcDefinition : ScriptableObject
    {
        [Header("Identidad")]
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "Compañero";
        [SerializeField] private string roleTitle = "Alumnado del colegio";

        [Header("Estilo visual (Design System §3)")]
        [Tooltip("Color principal del personaje (ej. Mostaza #C59E49 para el niño, Azul #0085D4 para el Campeón).")]
        [SerializeField] private Color accentColor = new Color32(0x0C, 0x7F, 0xC7, 0xFF);
        [SerializeField] private Sprite defaultPortrait;
        [SerializeField] private List<EmotionPortrait> emotionPortraits = new List<EmotionPortrait>();

        [Header("Voz procedural en diálogos")]
        [SerializeField] private DialogueVoiceStyle voiceStyle = DialogueVoiceStyle.Soft;
        [Range(0.55f, 1.85f)] [SerializeField] private float voicePitch = 1.0f;

        [Header("Representación 3D (bloque provisional o modelo final)")]
        [Tooltip("Si está vacío, DialogueNpc construye un bloque estilizado temporal. Al asignar el modelo final, lo reemplaza al instante.")]
        [SerializeField] private GameObject visualPrefab;
        [SerializeField] private NpcPlaceholderArchetype placeholderArchetype = NpcPlaceholderArchetype.Student;
        [SerializeField] private Color placeholderSecondaryColor = new Color32(0xFB, 0xEB, 0xC9, 0xFF);
        [Range(0.5f, 2.2f)] [SerializeField] private float placeholderHeight = 1.30f;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public string RoleTitle => roleTitle ?? "";
        public Color AccentColor => accentColor;
        public Sprite DefaultPortrait => defaultPortrait;
        public DialogueVoiceStyle VoiceStyle => voiceStyle;
        public float VoicePitch => voicePitch;
        public GameObject VisualPrefab => visualPrefab;
        public NpcPlaceholderArchetype PlaceholderArchetype => placeholderArchetype;
        public Color PlaceholderSecondaryColor => placeholderSecondaryColor;
        public float PlaceholderHeight => placeholderHeight;

        public Sprite GetPortrait(DialogueEmotion emotion)
        {
            if (emotionPortraits != null)
            {
                for (int i = 0; i < emotionPortraits.Count; i++)
                {
                    if (emotionPortraits[i].emotion == emotion && emotionPortraits[i].sprite != null)
                        return emotionPortraits[i].sprite;
                }
            }
            return defaultPortrait;
        }

        public DialogueSpeakerInfo ToSpeakerInfo()
        {
            var c32 = (Color32)accentColor;
            uint hex = ((uint)c32.r << 16) | ((uint)c32.g << 8) | c32.b;
            return new DialogueSpeakerInfo(Id, DisplayName, RoleTitle, hex, voiceStyle, voicePitch);
        }

        /// <summary>Configuración rápida desde herramientas de editor o factoría runtime.</summary>
        public void Configure(
            string npcId,
            string npcName,
            string role,
            Color accent,
            Color secondary,
            DialogueVoiceStyle style,
            float pitch,
            NpcPlaceholderArchetype archetype,
            float height,
            Sprite portrait = null)
        {
            id = npcId ?? "";
            displayName = npcName ?? "";
            roleTitle = role ?? "";
            accentColor = accent;
            placeholderSecondaryColor = secondary;
            voiceStyle = style;
            voicePitch = pitch;
            placeholderArchetype = archetype;
            placeholderHeight = height;
            if (portrait != null) defaultPortrait = portrait;
        }
    }
}
