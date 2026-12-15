using System.Collections.Generic;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Catálogo central de personajes y conversaciones del colegio. Vive en Resources/DialogueCatalog.asset.
    /// Si aún no se ha creado el asset en disco, construye al vuelo el repertorio base de BuiltInSchoolDialogues
    /// para que el sistema de diálogos funcione siempre desde el primer Play.
    /// </summary>
    [CreateAssetMenu(fileName = "DialogueCatalog", menuName = "Balatruc/Diálogos/Catálogo de diálogos")]
    public sealed class DialogueCatalog : ScriptableObject
    {
        public const string ResourcePath = "DialogueCatalog";

        [Header("Protagonista")]
        [SerializeField] private NpcDefinition playerNpc;

        [Header("Personajes del colegio")]
        [SerializeField] private List<NpcDefinition> npcs = new List<NpcDefinition>();

        [Header("Eventos aleatorios de sala (RoomType.Event)")]
        [SerializeField] private List<DialogueSequence> eventDialogues = new List<DialogueSequence>();

        [Header("Diálogos narrativos, jefe y tienda")]
        [SerializeField] private List<DialogueSequence> specialDialogues = new List<DialogueSequence>();

        private static DialogueCatalog loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => loaded = null;

        public static DialogueCatalog Instance
        {
            get
            {
                if (loaded == null) loaded = Resources.Load<DialogueCatalog>(ResourcePath);
                if (loaded == null) loaded = BuiltInSchoolDialogues.CreateRuntimeCatalog();
                return loaded;
            }
        }

        public NpcDefinition PlayerNpc => playerNpc;
        public IReadOnlyList<NpcDefinition> Npcs => npcs;
        public IReadOnlyList<DialogueSequence> EventDialogues => eventDialogues;
        public IReadOnlyList<DialogueSequence> SpecialDialogues => specialDialogues;

        public List<DialogueSequence> AllDialogues()
        {
            var all = new List<DialogueSequence>();
            if (eventDialogues != null)
                foreach (var d in eventDialogues)
                    if (d != null && !all.Contains(d)) all.Add(d);
            if (specialDialogues != null)
                foreach (var d in specialDialogues)
                    if (d != null && !all.Contains(d)) all.Add(d);
            return all;
        }

        public DialogueSequence FindById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var d in AllDialogues())
                if (d.Id == id) return d;
            return null;
        }

        public NpcDefinition FindNpc(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (playerNpc != null && playerNpc.Id == id) return playerNpc;
            if (npcs != null)
            {
                for (int i = 0; i < npcs.Count; i++)
                    if (npcs[i] != null && npcs[i].Id == id) return npcs[i];
            }
            return null;
        }

        public void SetUp(
            NpcDefinition player,
            List<NpcDefinition> allNpcs,
            List<DialogueSequence> eventsList,
            List<DialogueSequence> specialsList)
        {
            playerNpc = player;
            npcs = allNpcs ?? new List<NpcDefinition>();
            eventDialogues = eventsList ?? new List<DialogueSequence>();
            specialDialogues = specialsList ?? new List<DialogueSequence>();
        }
    }
}
