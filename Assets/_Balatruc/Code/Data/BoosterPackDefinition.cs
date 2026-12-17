using System.Collections.Generic;
using Balatruc.Core.Cards;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Sobre de cartas para las pools (tienda, cofres...). Al conseguirlo se abre en la escena Recompensa y las cartas
    /// van a la colección del jugador. Lo entrega ItemPickup.Offer, como los objetos.
    /// </summary>
    [CreateAssetMenu(fileName = "Pack_", menuName = "Balatruc/Objetos/Sobre de cartas")]
    public sealed class BoosterPackDefinition : LootDefinition
    {
        [Tooltip("Familias de las que puede ser el sobre. Vacío = cualquiera de las cuatro principales.")]
        [SerializeField] private List<CardFamily> families = new List<CardFamily>();

        [Tooltip("Cartas que trae el sobre.")]
        [Min(1)] [SerializeField] private int cardCount = 3;

        [Tooltip("Cartas que se queda el jugador. 0 = todas.")]
        [Min(0)] [SerializeField] private int cardsToKeep = 1;

        [Tooltip("Enseña la familia. Apagado, es un sobre misterioso.")]
        [SerializeField] private bool showFamily = true;

        public IReadOnlyList<CardFamily> Families => families;
        public int CardCount => Mathf.Max(1, cardCount);

        /// <summary>Cartas que se queda el jugador (todas si cardsToKeep es 0 o pasa de las que trae).</summary>
        public int CardsToKeep => cardsToKeep <= 0 || cardsToKeep >= CardCount ? CardCount : cardsToKeep;

        public bool KeepsAll => CardsToKeep == CardCount;
        public bool ShowFamily => showFamily;
    }
}
