using System.Collections.Generic;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Todos los objetos del juego, para encontrar un ItemDefinition a partir del id que guarda la partida.
    /// Vive en Resources/ItemCatalog.asset y se rellena solo (ItemCatalogUpdater, Editor) al crear, mover
    /// o borrar objetos. A mano: Balatruc > Objetos > Actualizar catálogo.
    /// </summary>
    [CreateAssetMenu(fileName = "ItemCatalog", menuName = "Balatruc/Objetos/Catálogo de objetos")]
    public sealed class ItemCatalog : ScriptableObject
    {
        /// <summary>Ruta dentro de Resources.</summary>
        public const string ResourcePath = "ItemCatalog";

        [Tooltip("Se rellena solo con todos los ItemDefinition del proyecto.")]
        [SerializeField] private List<ItemDefinition> items = new List<ItemDefinition>();

        private static ItemCatalog loaded;
        private Dictionary<string, ItemDefinition> byId;

        /// <summary>El catálogo de Resources (null si falta).</summary>
        public static ItemCatalog Instance
        {
            get
            {
                if (loaded == null) loaded = Resources.Load<ItemCatalog>(ResourcePath);
                return loaded;
            }
        }

        public IReadOnlyList<ItemDefinition> Items => items;

        /// <summary>El objeto con ese id, o null.</summary>
        public ItemDefinition Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (byId == null)
            {
                byId = new Dictionary<string, ItemDefinition>();
                foreach (var item in items)
                    if (item != null && !string.IsNullOrEmpty(item.Id) && !byId.ContainsKey(item.Id))
                        byId.Add(item.Id, item);
            }
            return byId.TryGetValue(id, out var found) ? found : null;
        }

        /// <summary>Lo usan las herramientas de editor.</summary>
        public void SetItems(IEnumerable<ItemDefinition> all)
        {
            items = new List<ItemDefinition>(all);
            byId = null;
        }

        private void OnValidate() => byId = null;
    }
}
