using System;
using System.Collections.Generic;

namespace Balatruc.Core.Dialogue
{
    /// <summary>
    /// Máquina de estados pura de una conversación (sin dependencias de Unity).
    /// Soporta nodos lineales, ramificaciones con condiciones, consecuencias asíncronas y
    /// registro de historial para tests y depuración.
    /// </summary>
    public sealed class DialogueSession
    {
        private readonly List<string> visitedNodeIds = new List<string>();
        private IDialogueContext context;
        private bool awaitingEffect;

        public DialogueGraphModel Graph { get; private set; }
        public DialogueNodeModel CurrentNode { get; private set; }
        public bool IsActive => CurrentNode != null;
        public bool IsAwaitingEffect => awaitingEffect;
        public IReadOnlyList<string> VisitedNodeIds => visitedNodeIds;

        public event Action<DialogueNodeModel> NodeEntered;
        public event Action<DialogueChoiceModel> ChoiceSelected;
        public event Action<DialogueEffectResult> EffectApplied;
        public event Action Finished;

        public bool Start(DialogueGraphModel graph, IDialogueContext dialogueContext = null)
        {
            Graph = graph;
            context = dialogueContext ?? new MemoryDialogueContext();
            visitedNodeIds.Clear();
            awaitingEffect = false;
            CurrentNode = null;

            if (graph == null || !graph.TryGetNode(graph.StartNodeId, out var start))
            {
                Finished?.Invoke();
                return false;
            }

            EnterNode(start);
            return true;
        }

        /// <summary>Evalúa si una condición se cumple en el contexto actual.</summary>
        public DialogueChoiceEvaluation EvaluateCondition(DialogueCondition condition)
        {
            switch (condition.kind)
            {
                case DialogueConditionKind.None:
                    return DialogueChoiceEvaluation.Ok;

                case DialogueConditionKind.MinChickpeas:
                    if (context.Chickpeas >= condition.intValue) return DialogueChoiceEvaluation.Ok;
                    return new DialogueChoiceEvaluation(false, condition.kind, condition.intValue - context.Chickpeas);

                case DialogueConditionKind.MinKeys:
                    if (context.Keys >= condition.intValue) return DialogueChoiceEvaluation.Ok;
                    return new DialogueChoiceEvaluation(false, condition.kind, condition.intValue - context.Keys);

                case DialogueConditionKind.HasNoCompanion:
                    return !context.HasCompanion
                        ? DialogueChoiceEvaluation.Ok
                        : new DialogueChoiceEvaluation(false, condition.kind);

                case DialogueConditionKind.HasCompanion:
                    return context.HasCompanion
                        ? DialogueChoiceEvaluation.Ok
                        : new DialogueChoiceEvaluation(false, condition.kind);

                case DialogueConditionKind.FlagSet:
                    return context.HasFlag(condition.flagKey)
                        ? DialogueChoiceEvaluation.Ok
                        : new DialogueChoiceEvaluation(false, condition.kind);

                case DialogueConditionKind.FlagNotSet:
                    return !context.HasFlag(condition.flagKey)
                        ? DialogueChoiceEvaluation.Ok
                        : new DialogueChoiceEvaluation(false, condition.kind);

                default:
                    return DialogueChoiceEvaluation.Ok;
            }
        }

        /// <summary>Avanza desde un nodo sin decisiones hacia NextNodeId o termina la conversación.</summary>
        public bool Advance()
        {
            if (!IsActive || awaitingEffect || CurrentNode.HasChoices) return false;
            MoveTo(CurrentNode.NextNodeId);
            return true;
        }

        /// <summary>Elige una opción por índice, aplica su efecto y pasa al nodo destino.</summary>
        public bool Choose(int choiceIndex)
        {
            if (!IsActive || awaitingEffect || !CurrentNode.HasChoices) return false;
            if (choiceIndex < 0 || choiceIndex >= CurrentNode.Choices.Count) return false;

            var choice = CurrentNode.Choices[choiceIndex];
            if (!EvaluateCondition(choice.Condition).Available) return false;

            ChoiceSelected?.Invoke(choice);

            if (choice.Effect.kind != DialogueEffectKind.None)
            {
                awaitingEffect = true;
                context.ApplyEffect(choice.Effect, result =>
                {
                    awaitingEffect = false;
                    if (result.Applied || !string.IsNullOrEmpty(result.Summary))
                        EffectApplied?.Invoke(result);
                    MoveTo(choice.NextNodeId);
                });
            }
            else
            {
                MoveTo(choice.NextNodeId);
            }

            return true;
        }

        /// <summary>Cierra la conversación inmediatamente (por ejemplo, si la escena se descarga).</summary>
        public void ForceClose()
        {
            if (!IsActive && !awaitingEffect) return;
            awaitingEffect = false;
            CurrentNode = null;
            Finished?.Invoke();
        }

        private void EnterNode(DialogueNodeModel node)
        {
            CurrentNode = node;
            visitedNodeIds.Add(node.Id);
            NodeEntered?.Invoke(node);

            if (node.OnEnterEffect.kind != DialogueEffectKind.None)
            {
                awaitingEffect = true;
                context.ApplyEffect(node.OnEnterEffect, result =>
                {
                    awaitingEffect = false;
                    if (result.Applied || !string.IsNullOrEmpty(result.Summary))
                        EffectApplied?.Invoke(result);
                });
            }
        }

        private void MoveTo(string nextNodeId)
        {
            if (string.IsNullOrEmpty(nextNodeId) || !Graph.TryGetNode(nextNodeId, out var next))
            {
                CurrentNode = null;
                Finished?.Invoke();
                return;
            }

            EnterNode(next);
        }
    }
}
