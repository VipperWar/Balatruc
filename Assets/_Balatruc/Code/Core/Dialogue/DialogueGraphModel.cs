using System;
using System.Collections.Generic;

namespace Balatruc.Core.Dialogue
{
    /// <summary>Identidad visual y sonora mínima de un hablante en Core (sin depender de UnityEngine).</summary>
    public sealed class DialogueSpeakerInfo
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string RoleTitle { get; }
        public uint AccentHex { get; }
        public DialogueVoiceStyle VoiceStyle { get; }
        public float VoicePitch { get; }

        public DialogueSpeakerInfo(
            string id,
            string displayName,
            string roleTitle = "",
            uint accentHex = 0xF9AC13,
            DialogueVoiceStyle voiceStyle = DialogueVoiceStyle.Soft,
            float voicePitch = 1f)
        {
            Id = id ?? "";
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? "???" : displayName;
            RoleTitle = roleTitle ?? "";
            AccentHex = accentHex;
            VoiceStyle = voiceStyle;
            VoicePitch = voicePitch <= 0f ? 1f : voicePitch;
        }
    }

    /// <summary>Una opción elegible por el jugador al final de un nodo de diálogo.</summary>
    public sealed class DialogueChoiceModel
    {
        public string Label { get; }
        public string ConsequenceHint { get; }
        public string NextNodeId { get; }
        public DialogueCondition Condition { get; }
        public DialogueEffect Effect { get; }
        public bool IsPrimary { get; }
        public bool IsDanger { get; }

        public DialogueChoiceModel(
            string label,
            string consequenceHint = "",
            string nextNodeId = "",
            DialogueCondition condition = default,
            DialogueEffect effect = default,
            bool isPrimary = false,
            bool isDanger = false)
        {
            Label = label ?? "";
            ConsequenceHint = consequenceHint ?? "";
            NextNodeId = nextNodeId ?? "";
            Condition = condition;
            Effect = effect;
            IsPrimary = isPrimary;
            IsDanger = isDanger;
        }
    }

    /// <summary>Una intervención individual dentro de una conversación.</summary>
    public sealed class DialogueNodeModel
    {
        public string Id { get; }
        public DialogueSpeakerInfo Speaker { get; }
        public DialogueEmotion Emotion { get; }
        public DialogueSide Side { get; }
        public string Text { get; }
        public string NextNodeId { get; }
        public DialogueEffect OnEnterEffect { get; }
        public IReadOnlyList<DialogueChoiceModel> Choices { get; }

        public bool HasChoices => Choices != null && Choices.Count > 0;

        public DialogueNodeModel(
            string id,
            DialogueSpeakerInfo speaker,
            string text,
            DialogueEmotion emotion = DialogueEmotion.Neutral,
            DialogueSide side = DialogueSide.Right,
            string nextNodeId = "",
            DialogueEffect onEnterEffect = default,
            IReadOnlyList<DialogueChoiceModel> choices = null)
        {
            Id = id ?? "";
            Speaker = speaker ?? new DialogueSpeakerInfo("narrator", "", "", 0xF9AC13, DialogueVoiceStyle.Narrator, 1f);
            Text = text ?? "";
            Emotion = emotion;
            Side = side;
            NextNodeId = nextNodeId ?? "";
            OnEnterEffect = onEnterEffect;
            Choices = choices ?? Array.Empty<DialogueChoiceModel>();
        }
    }

    /// <summary>Grafo completo de una conversación ramificada, listo para ejecutarse en DialogueSession.</summary>
    public sealed class DialogueGraphModel
    {
        private readonly Dictionary<string, DialogueNodeModel> byId = new Dictionary<string, DialogueNodeModel>(StringComparer.Ordinal);
        private readonly List<DialogueNodeModel> ordered = new List<DialogueNodeModel>();

        public string Id { get; }
        public string Title { get; }
        public string StartNodeId { get; }
        public DialogueSpeakerInfo DefaultLeftSpeaker { get; }
        public DialogueSpeakerInfo DefaultRightSpeaker { get; }
        public IReadOnlyList<DialogueNodeModel> Nodes => ordered;

        public DialogueGraphModel(
            string id,
            string title,
            IEnumerable<DialogueNodeModel> nodes,
            string startNodeId = "",
            DialogueSpeakerInfo defaultLeftSpeaker = null,
            DialogueSpeakerInfo defaultRightSpeaker = null)
        {
            Id = id ?? "";
            Title = title ?? "";
            DefaultLeftSpeaker = defaultLeftSpeaker;
            DefaultRightSpeaker = defaultRightSpeaker;

            if (nodes != null)
            {
                foreach (var node in nodes)
                {
                    if (node == null || string.IsNullOrEmpty(node.Id)) continue;
                    if (!byId.ContainsKey(node.Id))
                    {
                        byId[node.Id] = node;
                        ordered.Add(node);
                    }
                }
            }

            if (!string.IsNullOrEmpty(startNodeId) && byId.ContainsKey(startNodeId))
                StartNodeId = startNodeId;
            else
                StartNodeId = ordered.Count > 0 ? ordered[0].Id : "";
        }

        public bool TryGetNode(string nodeId, out DialogueNodeModel node)
        {
            if (string.IsNullOrEmpty(nodeId))
            {
                node = null;
                return false;
            }
            return byId.TryGetValue(nodeId, out node);
        }

        /// <summary>Comprueba que el grafo no tenga destinos rotos, nodos vacíos ni falta de inicio.</summary>
        public List<string> Validate()
        {
            var issues = new List<string>();
            if (ordered.Count == 0)
            {
                issues.Add($"El diálogo «{Id}» no tiene ningún nodo.");
                return issues;
            }
            if (!byId.ContainsKey(StartNodeId))
                issues.Add($"El nodo inicial «{StartNodeId}» no existe en «{Id}».");

            foreach (var node in ordered)
            {
                if (string.IsNullOrWhiteSpace(node.Text))
                    issues.Add($"El nodo «{node.Id}» de «{Id}» tiene el texto vacío.");

                if (!string.IsNullOrEmpty(node.NextNodeId) && !byId.ContainsKey(node.NextNodeId))
                    issues.Add($"El nodo «{node.Id}» apunta a un destino inexistente: «{node.NextNodeId}».");

                for (int i = 0; i < node.Choices.Count; i++)
                {
                    var c = node.Choices[i];
                    if (string.IsNullOrWhiteSpace(c.Label))
                        issues.Add($"La opción {i} del nodo «{node.Id}» no tiene texto.");
                    if (!string.IsNullOrEmpty(c.NextNodeId) && !byId.ContainsKey(c.NextNodeId))
                        issues.Add($"La opción «{c.Label}» de «{node.Id}» apunta a un destino inexistente: «{c.NextNodeId}».");
                }
            }

            return issues;
        }
    }
}
