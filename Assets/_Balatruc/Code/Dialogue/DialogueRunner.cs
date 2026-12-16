using System;
using System.Collections.Generic;
using Balatruc.Combat;
using Balatruc.Core.AI;
using Balatruc.Core.Common;
using Balatruc.Core.Dialogue;
using Balatruc.Core.Map;
using Balatruc.Data;
using Balatruc.Map;
using Balatruc.Run;
using UnityEngine;

namespace Balatruc.Dialogue
{
    /// <summary>
    /// Punto único para abrir cualquier diálogo en Balatruc: bloquea al jugador, conecta los efectos
    /// reales de juego (garbanzos, llaves, objetos/acompañantes con ItemPickup.Offer, duelos con RunDuel)
    /// y devuelve siempre el control al cerrar (incluso ante errores).
    /// </summary>
    public static class DialogueRunner
    {
        private static readonly HashSet<string> SessionFlags = new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<string> CompletedDialogues = new HashSet<string>(StringComparer.Ordinal);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            SessionFlags.Clear();
            CompletedDialogues.Clear();
        }

        /// <summary>Limpia banderas y eventos completados (p. ej. al empezar una run nueva).</summary>
        public static void ResetSessionState()
        {
            SessionFlags.Clear();
            CompletedDialogues.Clear();
        }

        public static bool IsCompleted(string dialogueId) =>
            !string.IsNullOrEmpty(dialogueId) && CompletedDialogues.Contains(dialogueId);

        public static void MarkCompleted(string dialogueId)
        {
            if (!string.IsNullOrEmpty(dialogueId)) CompletedDialogues.Add(dialogueId);
        }

        /// <summary>Abre una secuencia de diálogo completa y ejecuta sus consecuencias reales.</summary>
        public static void Play(
            DialogueSequence sequence,
            PlayerInteractor player = null,
            LootTable fallbackEventPool = null,
            Action onFinished = null)
        {
            if (sequence == null || DialogueView.IsOpen)
            {
                onFinished?.Invoke();
                return;
            }

            var catalog = DialogueCatalog.Instance;
            var fallbackPlayer = catalog != null ? catalog.PlayerNpc : null;
            var graph = sequence.ToGraphModel(fallbackPlayer);
            if (graph.Nodes.Count == 0)
            {
                Debug.LogWarning($"[Diálogos] La secuencia «{sequence.name}» no tiene nodos.");
                onFinished?.Invoke();
                return;
            }

            bool duelPendingAfterClose = false;
            string pendingDuelKey = "";

            if (player != null) player.LockControls(true);

            var session = new DialogueSession();
            var context = new GameDialogueContext(
                player,
                sequence,
                session,
                fallbackEventPool,
                duelId =>
                {
                    duelPendingAfterClose = true;
                    pendingDuelKey = string.IsNullOrEmpty(duelId) ? $"dialogue:{sequence.Id}" : $"dialogue:{duelId}";
                });

            void Finish()
            {
                if (!sequence.Repeatable) MarkCompleted(sequence.Id);

                if (duelPendingAfterClose)
                {
                    try
                    {
                        RunDuel.Launch(
                            DuelKind.Normal,
                            pendingDuelKey,
                            new ParticipantDeckConfig(),
                            new ParticipantDeckConfig(),
                            won =>
                            {
                                if (player != null) player.LockControls(false);
                                onFinished?.Invoke();
                            },
                            NpcPersonality.Standard);
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                        if (player != null) player.LockControls(false);
                        onFinished?.Invoke();
                    }
                    return;
                }

                if (player != null) player.LockControls(false);
                onFinished?.Invoke();
            }

            try
            {
                session.Start(graph, context);
                DialogueView.Open(session, sequence, fallbackPlayer, context, Finish);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (player != null) player.LockControls(false);
                onFinished?.Invoke();
            }
        }

        /// <summary>Muestra una breve línea suelta (ej. despedida tras completar un evento).</summary>
        public static void PlaySingleLine(
            NpcDefinition speaker,
            string line,
            DialogueEmotion emotion = DialogueEmotion.Happy,
            PlayerInteractor player = null,
            Action onFinished = null)
        {
            if (string.IsNullOrWhiteSpace(line) || DialogueView.IsOpen)
            {
                onFinished?.Invoke();
                return;
            }

            var temp = ScriptableObject.CreateInstance<DialogueSequence>();
            temp.hideFlags = HideFlags.DontSave;
            var catalog = DialogueCatalog.Instance;
            temp.Configure(
                "dlg_single",
                speaker != null ? speaker.DisplayName : "",
                isRepeatable: true,
                farewell: "",
                left: catalog != null ? catalog.PlayerNpc : null,
                right: speaker,
                seqNodes: new List<DialogueNodeAsset>
                {
                    new DialogueNodeAsset
                    {
                        id = "n1",
                        speaker = speaker,
                        side = DialogueSide.Right,
                        emotion = emotion,
                        text = line,
                        nextNodeId = ""
                    }
                });

            Play(temp, player, null, () =>
            {
                UnityEngine.Object.Destroy(temp);
                onFinished?.Invoke();
            });
        }

        // ------------------------------------------------------------------ Contexto real de juego

        private sealed class GameDialogueContext : IDialogueContext
        {
            private readonly PlayerInteractor player;
            private readonly DialogueSequence sequence;
            private readonly DialogueSession session;
            private readonly LootTable fallbackPool;
            private readonly Action<string> onDuelRequested;
            private readonly MemoryDialogueContext fallbackMemory = new MemoryDialogueContext(chickpeas: 20, keys: 0);

            private int lastChoiceIndex = -1;
            private string lastChoiceNodeId = "";

            public GameDialogueContext(
                PlayerInteractor player,
                DialogueSequence sequence,
                DialogueSession session,
                LootTable fallbackPool,
                Action<string> onDuelRequested)
            {
                this.player = player;
                this.sequence = sequence;
                this.session = session;
                this.fallbackPool = fallbackPool;
                this.onDuelRequested = onDuelRequested;
                if (session != null)
                {
                    session.ChoiceSelected += choice =>
                    {
                        if (session.CurrentNode == null) return;
                        lastChoiceNodeId = session.CurrentNode.Id;
                        lastChoiceIndex = -1;
                        for (int i = 0; i < session.CurrentNode.Choices.Count; i++)
                        {
                            if (ReferenceEquals(session.CurrentNode.Choices[i], choice))
                            {
                                lastChoiceIndex = i;
                                break;
                            }
                        }
                    };
                }
            }

            private static RunManager Run => RunManager.Instance;
            private static bool HasRun => Run != null && Run.State != null;

            public int Chickpeas => HasRun ? Run.State.chickpeas : fallbackMemory.Chickpeas;
            public int Keys => HasRun ? Run.State.keys : fallbackMemory.Keys;
            public bool HasCompanion => HasRun ? Run.Items.CompanionItem != null : fallbackMemory.HasCompanion;

            public bool HasFlag(string key) => !string.IsNullOrEmpty(key) && SessionFlags.Contains(key);

            public void ApplyEffect(DialogueEffect effect, Action<DialogueEffectResult> onCompleted)
            {
                if (!HasRun)
                {
                    // Modo preview sin RunManager (escena de pruebas aislada).
                    if (effect.kind == DialogueEffectKind.StartDuel)
                        onDuelRequested?.Invoke(effect.stringValue);
                    fallbackMemory.ApplyEffect(effect, onCompleted);
                    return;
                }

                switch (effect.kind)
                {
                    case DialogueEffectKind.GiveChickpeas:
                        Run.Items.AddChickpeas(effect.intValue);
                        Run.Save();
                        onCompleted?.Invoke(new DialogueEffectResult(true, effect.kind, $"+{effect.intValue} garbanzos"));
                        return;

                    case DialogueEffectKind.SpendChickpeas:
                        if (Run.State.chickpeas < effect.intValue)
                        {
                            onCompleted?.Invoke(new DialogueEffectResult(false, effect.kind, "Sin garbanzos suficientes"));
                            return;
                        }
                        Run.Items.AddChickpeas(-effect.intValue);
                        Run.Save();
                        onCompleted?.Invoke(new DialogueEffectResult(true, effect.kind, $"-{effect.intValue} garbanzos"));
                        return;

                    case DialogueEffectKind.GiveKeys:
                        Run.Items.AddKeys(effect.intValue);
                        Run.Save();
                        onCompleted?.Invoke(new DialogueEffectResult(true, effect.kind,
                            effect.intValue == 1 ? "+1 llave" : $"+{effect.intValue} llaves"));
                        return;

                    case DialogueEffectKind.OfferSpecificLoot:
                        OfferSpecific(effect, onCompleted);
                        return;

                    case DialogueEffectKind.OfferPoolLoot:
                        OfferFromPool(effect, onCompleted);
                        return;

                    case DialogueEffectKind.StartDuel:
                        onDuelRequested?.Invoke(effect.stringValue);
                        onCompleted?.Invoke(new DialogueEffectResult(true, effect.kind, "¡Prepárate para el duelo!"));
                        return;

                    case DialogueEffectKind.RevealSecretHint:
                        SessionFlags.Add("secret_hint");
                        int revealed = Run.Items.RevealSecretRoomsNextToPlayer();
                        string msg = revealed > 0
                            ? "¡Sala secreta descubierta en esta sala!"
                            : "Pista: busca la pared falsa en las salas vecinas";
                        onCompleted?.Invoke(new DialogueEffectResult(true, effect.kind, msg));
                        return;

                    case DialogueEffectKind.SetFlag:
                        if (!string.IsNullOrEmpty(effect.stringValue)) SessionFlags.Add(effect.stringValue);
                        onCompleted?.Invoke(new DialogueEffectResult(true, effect.kind, ""));
                        return;

                    default:
                        onCompleted?.Invoke(DialogueEffectResult.Empty);
                        return;
                }
            }

            private void OfferSpecific(DialogueEffect effect, Action<DialogueEffectResult> onCompleted)
            {
                LootDefinition loot = null;
                var choiceAsset = sequence != null ? sequence.FindChoiceAsset(lastChoiceNodeId, lastChoiceIndex) : null;
                if (choiceAsset != null && choiceAsset.specificLoot != null)
                    loot = choiceAsset.specificLoot;

                if (loot == null && !string.IsNullOrEmpty(effect.stringValue) && ItemCatalog.Instance != null)
                    loot = ItemCatalog.Instance.Find(effect.stringValue);

                if (loot == null)
                {
                    Debug.LogWarning($"[Diálogos] No se encontró el objeto «{effect.stringValue}» en ItemCatalog.");
                    onCompleted?.Invoke(new DialogueEffectResult(false, effect.kind, "Objeto no encontrado"));
                    return;
                }

                ItemPickup.Offer(loot, player: null, given =>
                {
                    string summary = given ? $"¡Conseguido: {loot.DisplayName}!" : $"Dejaste pasar a {loot.DisplayName}";
                    onCompleted?.Invoke(new DialogueEffectResult(given, effect.kind, summary));
                });
            }

            private void OfferFromPool(DialogueEffect effect, Action<DialogueEffectResult> onCompleted)
            {
                LootTable table = null;
                var choiceAsset = sequence != null ? sequence.FindChoiceAsset(lastChoiceNodeId, lastChoiceIndex) : null;
                if (choiceAsset != null && choiceAsset.lootPool != null)
                    table = choiceAsset.lootPool;
                if (table == null) table = fallbackPool;

                LootDefinition picked = null;
                if (table != null && Run.Seeds != null)
                {
                    var rng = Run.Seeds.Create(RngSystem.Loot, SeededRng.Derive(Run.State.floorIndex, Time.frameCount));
                    var list = table.Roll(rng, 1, Run.Items.CanAppear);
                    if (list.Count > 0) picked = list[0];
                }

                if (picked == null && ItemCatalog.Instance != null)
                {
                    foreach (var item in ItemCatalog.Instance.Items)
                    {
                        if (item != null && Run.Items.CanAppear(item))
                        {
                            picked = item;
                            break;
                        }
                    }
                }

                if (picked == null)
                {
                    Run.Items.AddChickpeas(12);
                    Run.Save();
                    onCompleted?.Invoke(new DialogueEffectResult(true, DialogueEffectKind.GiveChickpeas, "+12 garbanzos (bolsa llena)"));
                    return;
                }

                ItemPickup.Offer(picked, player: null, given =>
                {
                    string summary = given ? $"¡Recompensa: {picked.DisplayName}!" : "Recompensa rechazada";
                    onCompleted?.Invoke(new DialogueEffectResult(given, effect.kind, summary));
                });
            }
        }
    }
}
