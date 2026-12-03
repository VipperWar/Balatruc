using Balatruc.Core.Common;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Lo que puede salir en una pool (LootTable): objetos (ItemDefinition) y cartas (CardDefinition).
    /// Aquí van los datos comunes; cada tipo añade lo suyo. Los ids son únicos entre objetos y cartas,
    /// porque la run guarda con ellos lo que ya no puede volver a salir (RunState.lostLootIds).
    /// </summary>
    public abstract class LootDefinition : ScriptableObject
    {
        [Tooltip("Identificador estable para el guardado. No lo cambies cuando haya partidas guardadas, " +
                 "y no lo repitas entre objetos ni cartas (Balatruc > Validar contenido lo comprueba).")]
        [SerializeField] private string id;

        [SerializeField] private string displayName;

        [TextArea(2, 5)]
        [SerializeField] private string description;

        [SerializeField] private Sprite icon;

        [SerializeField] private Rarity rarity;

        [Tooltip("Precio en garbanzos antes del multiplicador de la pool.")]
        [Min(0)] [SerializeField] private int basePrice;

        public string Id => id;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public Rarity Rarity => rarity;
        public int BasePrice => basePrice;
    }
}
