using System.Collections.Generic;
using Balatruc.Core.Common;
using Balatruc.Data;
using Balatruc.Map;
using Balatruc.Run;
using UnityEngine;

namespace Balatruc.Dialogue
{
    /// <summary>
    /// Director de las salas de Evento (RoomType.Event, prefab Content_Event).
    /// Elige de forma determinista con la semilla de la run uno de los eventos narrativos del colegio
    /// (Pau, Trufa, Marta la Coleccionista, Nico el vigía...) y configura el DialogueNpc de la sala
    /// con sus bloques provisionales, bocadillo 3D y consecuencias reales.
    /// </summary>
    [RequireComponent(typeof(DialogueNpc))]
    public sealed class EventRoomDirector : MonoBehaviour
    {
        [Tooltip("Opcional: tabla de botín para eventos con caja misteriosa (Pool_Eventos).")]
        [SerializeField] private LootTable eventPool;

        [Tooltip("Opcional: fuerza un diálogo concreto en vez de sortear del catálogo.")]
        [SerializeField] private DialogueSequence fixedDialogue;

        private void Start()
        {
            var npcComp = GetComponent<DialogueNpc>();
            if (npcComp == null) return;

            var sequence = fixedDialogue != null ? fixedDialogue : PickDialogueForRoom(npcComp);
            if (sequence == null) return;

            var speaker = sequence.RightSpeaker;
            bool alreadyDone = !sequence.Repeatable && DialogueRunner.IsCompleted(sequence.Id);
            npcComp.Configure(speaker, sequence, eventPool, alreadyDone);
        }

        private static DialogueSequence PickDialogueForRoom(DialogueNpc npcComp)
        {
            var catalog = DialogueCatalog.Instance;
            if (catalog == null || catalog.EventDialogues == null || catalog.EventDialogues.Count == 0)
                return null;

            var candidates = new List<DialogueSequence>();
            for (int i = 0; i < catalog.EventDialogues.Count; i++)
            {
                var seq = catalog.EventDialogues[i];
                if (seq != null && !DialogueRunner.IsCompleted(seq.Id))
                    candidates.Add(seq);
            }
            if (candidates.Count == 0)
            {
                for (int i = 0; i < catalog.EventDialogues.Count; i++)
                    if (catalog.EventDialogues[i] != null) candidates.Add(catalog.EventDialogues[i]);
            }
            if (candidates.Count == 0) return null;

            var run = RunManager.Instance;
            int floor = run != null && run.State != null ? run.State.floorIndex : 0;
            int roomId = npcComp.Room != null && npcComp.Room.Node != null ? npcComp.Room.Node.id : Mathf.Abs(npcComp.GetInstanceID());

            int index;
            if (run != null && run.Seeds != null)
            {
                var rng = run.Seeds.Create(RngSystem.Loot, SeededRng.Derive(floor + 71, roomId));
                index = rng.Next(0, candidates.Count);
            }
            else
            {
                index = Mathf.Abs(roomId) % candidates.Count;
            }

            return candidates[index];
        }

        public void SetUp(LootTable pool) => eventPool = pool;
    }
}
