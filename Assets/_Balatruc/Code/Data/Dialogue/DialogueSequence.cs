using System;
using System.Collections.Generic;
using Balatruc.Core.Dialogue;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>Opción editable en el Inspector dentro de un nodo de conversación.</summary>
    [Serializable]
    public sealed class DialogueChoiceAsset
    {
        [Tooltip("Texto del botón de decisión.")]
        public string label = "";

        [Tooltip("Segunda línea clara con la consecuencia (GDD 10.2, ej. «-5 garbanzos · Reclutas a Trufa»).")]
        public string consequenceHint = "";

        [Tooltip("Id del nodo al que salta esta opción. Vacío = termina la conversación.")]
        public string nextNodeId = "";

        [Header("Condición y consecuencia")]
        public DialogueCondition condition;
        public DialogueEffect effect;

        [Tooltip("Opcional: objeto concreto para OfferSpecificLoot (si está vacío se busca por effect.stringValue en ItemCatalog).")]
        public LootDefinition specificLoot;

        [Tooltip("Opcional: tabla de botín para OfferPoolLoot (ej. Pool_Eventos).")]
        public LootTable lootPool;

        [Header("Énfasis visual")]
        [Tooltip("Resalta el botón en oro (acción principal / aceptar).")]
        public bool isPrimary;
        [Tooltip("Resalta el botón en rojo envit (riesgo / duelo).")]
        public bool isDanger;

        public DialogueChoiceModel ToModel()
        {
            var resolvedEffect = effect;
            if (resolvedEffect.kind == DialogueEffectKind.OfferSpecificLoot &&
                string.IsNullOrEmpty(resolvedEffect.stringValue) && specificLoot != null)
            {
                resolvedEffect.stringValue = specificLoot.Id;
            }

            return new DialogueChoiceModel(
                label,
                consequenceHint,
                nextNodeId,
                condition,
                resolvedEffect,
                isPrimary,
                isDanger);
        }
    }

    /// <summary>Una línea/intervención editable en el Inspector dentro de una conversación.</summary>
    [Serializable]
    public sealed class DialogueNodeAsset
    {
        [Tooltip("Identificador único del nodo dentro de esta conversación (ej. n1, acepta, rechaza).")]
        public string id = "n1";

        [Tooltip("Personaje que habla. Si está vacío usa el protagonista o el NPC principal según el lado.")]
        public NpcDefinition speaker;

        [Tooltip("Nombre alternativo si no se asigna NpcDefinition.")]
        public string speakerOverrideName = "";

        public DialogueSide side = DialogueSide.Right;
        public DialogueEmotion emotion = DialogueEmotion.Neutral;

        [TextArea(2, 5)]
        public string text = "";

        [Tooltip("Siguiente nodo al pulsar continuar (si no hay choices). Vacío = cierra el diálogo.")]
        public string nextNodeId = "";

        [Tooltip("Efecto opcional que se aplica al entrar en este nodo.")]
        public DialogueEffect onEnterEffect;

        [Tooltip("Opciones al final de la intervención. Vacío = botón continuar [E].")]
        public List<DialogueChoiceAsset> choices = new List<DialogueChoiceAsset>();

        public DialogueNodeModel ToModel(DialogueSpeakerInfo fallbackLeft, DialogueSpeakerInfo fallbackRight)
        {
            DialogueSpeakerInfo speakerInfo;
            if (speaker != null)
            {
                speakerInfo = speaker.ToSpeakerInfo();
            }
            else if (!string.IsNullOrWhiteSpace(speakerOverrideName))
            {
                speakerInfo = new DialogueSpeakerInfo(speakerOverrideName, speakerOverrideName);
            }
            else
            {
                speakerInfo = side == DialogueSide.Left ? fallbackLeft : fallbackRight;
            }

            var choiceModels = new List<DialogueChoiceModel>(choices != null ? choices.Count : 0);
            if (choices != null)
            {
                for (int i = 0; i < choices.Count; i++)
                    if (choices[i] != null) choiceModels.Add(choices[i].ToModel());
            }

            return new DialogueNodeModel(id, speakerInfo, text, emotion, side, nextNodeId, onEnterEffect, choiceModels);
        }
    }

    /// <summary>
    /// Conversación completa editable como ScriptableObject en Unity.
    /// Soporta ramificaciones, condiciones (garbanzos, llaves, acompañante), efectos reales y retratos por emoción.
    /// </summary>
    [CreateAssetMenu(fileName = "DLG_NuevaConversacion", menuName = "Balatruc/Diálogos/Conversación")]
    public sealed class DialogueSequence : ScriptableObject
    {
        [Header("Ficha")]
        [SerializeField] private string id = "";
        [SerializeField] private string title = "Conversación";
        [Tooltip("Si está desactivado, tras completarse una vez el NPC pasa a su frase de despedida.")]
        [SerializeField] private bool repeatable;
        [TextArea(1, 3)]
        [SerializeField] private string farewellLine = "¡Suerte en el recreo! Nos vemos en la próxima partida.";

        [Header("Participantes por defecto")]
        [SerializeField] private NpcDefinition leftSpeaker;
        [SerializeField] private NpcDefinition rightSpeaker;

        [Header("Nodos del diálogo")]
        [SerializeField] private string startNodeId = "n1";
        [SerializeField] private List<DialogueNodeAsset> nodes = new List<DialogueNodeAsset>();

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string Title => string.IsNullOrWhiteSpace(title) ? name : title;
        public bool Repeatable => repeatable;
        public string FarewellLine => farewellLine;
        public NpcDefinition LeftSpeaker => leftSpeaker;
        public NpcDefinition RightSpeaker => rightSpeaker;
        public IReadOnlyList<DialogueNodeAsset> Nodes => nodes;

        /// <summary>Construye el grafo puro para DialogueSession.</summary>
        public DialogueGraphModel ToGraphModel(NpcDefinition fallbackPlayer = null)
        {
            var leftNpc = leftSpeaker != null ? leftSpeaker : fallbackPlayer;
            var leftInfo = leftNpc != null
                ? leftNpc.ToSpeakerInfo()
                : new DialogueSpeakerInfo("nino", "El niño", "Protagonista", 0xC59E49, DialogueVoiceStyle.Soft, 1.15f);
            var rightInfo = rightSpeaker != null
                ? rightSpeaker.ToSpeakerInfo()
                : new DialogueSpeakerInfo("npc", "Compañero", "Colegio", 0x0C7FC7, DialogueVoiceStyle.Energetic, 1.0f);

            var builtNodes = new List<DialogueNodeModel>(nodes != null ? nodes.Count : 0);
            if (nodes != null)
            {
                for (int i = 0; i < nodes.Count; i++)
                    if (nodes[i] != null) builtNodes.Add(nodes[i].ToModel(leftInfo, rightInfo));
            }

            return new DialogueGraphModel(Id, Title, builtNodes, startNodeId, leftInfo, rightInfo);
        }

        /// <summary>Devuelve el NpcDefinition real correspondiente a un nodo (para retratos y voz).</summary>
        public NpcDefinition ResolveSpeakerNpc(string nodeId, DialogueSide side, NpcDefinition fallbackPlayer = null)
        {
            var node = FindNodeAsset(nodeId);
            if (node != null && node.speaker != null) return node.speaker;
            if (side == DialogueSide.Left) return leftSpeaker != null ? leftSpeaker : fallbackPlayer;
            return rightSpeaker;
        }

        /// <summary>Devuelve el ChoiceAsset original para resolver referencias a LootDefinition / LootTable.</summary>
        public DialogueChoiceAsset FindChoiceAsset(string nodeId, int choiceIndex)
        {
            var node = FindNodeAsset(nodeId);
            if (node == null || node.choices == null) return null;
            if (choiceIndex < 0 || choiceIndex >= node.choices.Count) return null;
            return node.choices[choiceIndex];
        }

        public DialogueNodeAsset FindNodeAsset(string nodeId)
        {
            if (nodes == null || string.IsNullOrEmpty(nodeId)) return null;
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i] != null && nodes[i].id == nodeId) return nodes[i];
            return null;
        }

        /// <summary>Configura la secuencia completa desde herramientas de editor o factoría integrada.</summary>
        public void Configure(
            string seqId,
            string seqTitle,
            bool isRepeatable,
            string farewell,
            NpcDefinition left,
            NpcDefinition right,
            List<DialogueNodeAsset> seqNodes,
            string startId = "n1")
        {
            id = seqId ?? "";
            title = seqTitle ?? "";
            repeatable = isRepeatable;
            farewellLine = farewell ?? "";
            leftSpeaker = left;
            rightSpeaker = right;
            nodes = seqNodes ?? new List<DialogueNodeAsset>();
            startNodeId = string.IsNullOrEmpty(startId) ? "n1" : startId;
        }
    }
}
