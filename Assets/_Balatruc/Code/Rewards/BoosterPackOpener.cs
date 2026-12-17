using System;
using System.Collections.Generic;
using Balatruc.Core.Cards;
using Balatruc.Data;
using Balatruc.Presentation.Cards;
using UnityEngine;
using UnityEngine.Localization;

namespace Balatruc.Rewards
{
    /// <summary>
    /// Abre un sobre (BoosterPackDefinition) en la escena Recompensa y da sus textos y su aspecto para enseñarlo antes
    /// de abrirlo (tienda). Las cartas las guarda Recompensa en la colección del jugador.
    /// </summary>
    public static class BoosterPackOpener
    {
        /// <param name="seed">Misma semilla, mismas cartas. null = al azar.</param>
        /// <param name="onDone">true si el sobre se ha abierto y ha dado alguna carta.</param>
        public static void Open(BoosterPackDefinition pack, int? seed, Action<bool> onDone)
        {
            if (pack == null || RewardSceneLauncher.IsActive)
            {
                onDone?.Invoke(false);
                return;
            }

            RewardSceneLauncher.Launch(RewardSetup.CreateBoosterChoice(
                packsToOffer: 1,
                cardsPerPack: pack.CardCount,
                showPackSuit: pack.ShowFamily,
                allowedFamilies: pack.Families,
                cardsToPickFromPack: pack.KeepsAll ? 0 : pack.CardsToKeep,
                seed: seed,
                onCompleted: cards => onDone?.Invoke(cards != null && cards.Count > 0),
                packGrouping: RewardPackGrouping.BySpecialFamily));
        }

        /// <summary>Nombre en el idioma del juego («pack.{id}» de la tabla UI).</summary>
        public static string NameOf(BoosterPackDefinition pack) =>
            new LocalizedString("UI", $"pack.{pack.Id}").GetLocalizedString();

        /// <summary>«3 cartas: te quedas 1» o «3 cartas: te las quedas todas».</summary>
        public static string DescriptionOf(BoosterPackDefinition pack) => pack.KeepsAll
            ? new LocalizedString("UI", "pack.keep.all").GetLocalizedString(pack.CardCount)
            : new LocalizedString("UI", "pack.keep.some").GetLocalizedString(pack.CardCount, pack.CardsToKeep);

        /// <summary>El sobre tal como se verá en Recompensa, pero cerrado y sin cartas dentro.</summary>
        public static RewardPackOffer Preview(BoosterPackDefinition pack)
        {
            bool known = pack.ShowFamily && pack.Families.Count == 1;
            CardFamily family = known ? pack.Families[0] : CardFamily.Clasica;
            var assets = CardTooltipAssets.Instance;
            return new RewardPackOffer(
                known,
                spanishSuit: null,
                specialFamily: family,
                displayLabel: NameOf(pack),
                accentColor: known ? RewardCardPool.GetFamilyColor(family) : RewardCardPool.GetMysteryColor(),
                emblemSprite: known && assets != null ? assets.GetSpecialFamilySprite(family) : null,
                cards: new List<CraftCards.CardData>());
        }
    }
}
