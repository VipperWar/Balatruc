using System.Collections.Generic;
using System.Linq;
using Balatruc.Data;
using UnityEditor;
using UnityEngine;

namespace Balatruc.EditorTools
{
    /// <summary>
    /// Validaciones de contenido. Cada aviso va a la consola con el asset enlazado (clic = seleccionarlo).
    /// </summary>
    public static class ContentValidator
    {
        [MenuItem("Balatruc/Validar contenido")]
        private static void Validate()
        {
            int problems = ValidateItems() + ValidatePools();
            // TODO: cartas (22, sin duplicados...).

            if (problems == 0) Debug.Log("Validar contenido: todo correcto.");
            else Debug.LogWarning($"Validar contenido: {problems} aviso(s), mira los mensajes de arriba.");
        }

        private static int ValidateItems()
        {
            int problems = 0;

            // Ids únicos entre objetos y cartas: comparten las pools y la lista de perdidos de la run.
            var ids = new Dictionary<string, LootDefinition>();
            foreach (var loot in LoadAll<LootDefinition>())
            {
                if (string.IsNullOrWhiteSpace(loot.Id)) Warn(loot, "no tiene id.", ref problems);
                else if (ids.TryGetValue(loot.Id, out var other)) Warn(loot, $"tiene el mismo id que {other.name} ({loot.Id}).", ref problems);
                else ids.Add(loot.Id, loot);
            }

            foreach (var item in LoadAll<ItemDefinition>())
            {
                if (item.Effects.Count == 0) Warn(item, "no tiene efectos.", ref problems);
                for (int i = 0; i < item.Effects.Count; i++)
                    if (item.Effects[i] == null) Warn(item, $"el efecto {i} está vacío: elige su tipo en el desplegable.", ref problems);
            }
            return problems;
        }

        private static int ValidatePools()
        {
            int problems = 0;
            foreach (var pool in LoadAll<LootTable>())
            {
                if (pool.Entries.Count == 0) Warn(pool, "está vacía.", ref problems);

                var seen = new HashSet<LootDefinition>();
                for (int i = 0; i < pool.Entries.Count; i++)
                {
                    var entry = pool.Entries[i];
                    if (entry.loot == null) Warn(pool, $"la entrada {i} no tiene objeto ni carta.", ref problems);
                    else if (!seen.Add(entry.loot)) Warn(pool, $"{entry.loot.name} aparece más de una vez (sus pesos se suman).", ref problems);
                    if (entry.weight <= 0f) Warn(pool, $"la entrada {i} tiene peso 0: nunca saldrá.", ref problems);
                }
            }
            return problems;
        }

        private static IEnumerable<T> LoadAll<T>() where T : Object =>
            AssetDatabase.FindAssets($"t:{typeof(T).Name}")
                .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(asset => asset != null);

        private static void Warn(Object asset, string message, ref int problems)
        {
            Debug.LogWarning($"{asset.name}: {message}", asset);
            problems++;
        }
    }
}
