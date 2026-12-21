using System.Collections.Generic;
using Balatruc.Combat;
using Balatruc.Core.Cards;
using Balatruc.Data;
using Balatruc.Deck;
using Balatruc.Presentation.Hud;
using CraftCards;
using UnityEngine;

namespace Balatruc.Run
{
    /// <summary>
    /// Rotulador permanente: abre la gestión de mazo para elegir una carta del mazo activo y después el palo con el que
    /// cuenta para el envit (RunManager.PaintCard). Solo se pueden pintar las cartas con palo que cuentan para el envit.
    /// </summary>
    public static class DeckPaintFlow
    {
        private static readonly Suit[] Suits = SuitExtensions.All;

        public static void Begin()
        {
            var run = RunManager.Instance;
            if (run == null || run.State == null)
            {
                Debug.LogWarning("[Objetos] Rotulador permanente: no hay ninguna run en marcha.");
                return;
            }
            if (DeckManagementLauncher.IsActive)
            {
                Debug.LogWarning("[Objetos] Rotulador permanente: la gestión de mazo ya está abierta.");
                return;
            }

            var pick = new DeckCardPick
            {
                Prompt = "Rotulador permanente: elige una carta de tu mazo para cambiarle el palo en el envit.",
                NothingToPick = "Ninguna carta de tu mazo se puede pintar.",
                Done = "¡Carta pintada!",
                ExitWarning = "¿Salir sin pintar ninguna carta? Perderás el rotulador.",
                CanPick = CanPaint,
                Choose = ChooseSuit,
                Abandoned = () => Debug.Log("[Objetos] Rotulador permanente: se ha salido sin pintar ninguna carta."),
            };
            DeckManagementLauncher.LaunchToPick(pick);
        }

        /// <summary>Se puede pintar: carta con palo que cuenta para el envit.</summary>
        public static bool CanPaint(CardData card) =>
            PartidaCartasManager.TryConvertirCardDataAModelo(card, out CardModel model) && model.HasSuit && model.CountsForEnvit;

        /// <summary>Palo con el que cuenta ahora para el envit: el pintado o el real.</summary>
        public static Suit EnvitSuitOf(CardData card, CardModel model)
        {
            var run = RunManager.Instance;
            var paints = run != null && run.State != null ? run.State.cardPaints : null;
            return CardPaints.TryGet(paints, CardDataCatalog.GetCardKey(card), out Suit painted) ? painted : model.Suit;
        }

        private static void ChooseSuit(CardData card, int slot, System.Action<bool> done)
        {
            if (!PartidaCartasManager.TryConvertirCardDataAModelo(card, out CardModel model))
            {
                done(false);
                return;
            }

            Suit current = EnvitSuitOf(card, model);
            var options = new List<string>();
            var suits = new List<Suit>();
            foreach (var suit in Suits)
            {
                if (suit == current) continue;
                suits.Add(suit);
                string label = suit.DisplayName();
                options.Add(suit == model.Suit ? $"{label} (el suyo)" : label);
            }
            options.Add("Otra carta");
            int cancel = options.Count - 1;

            string message = $"¿De qué palo pintas {CardNames.WithArticle(model)}?\n" +
                             $"<size=80%>Solo cuenta para el envit: en las bazas sigue siendo {CardNames.WithArticle(model)}.</size>";
            ConfirmDialog.Choose(message, options.ToArray(), index =>
            {
                if (index < 0 || index >= suits.Count)
                {
                    done(false);
                    return;
                }
                var run = RunManager.Instance;
                if (run == null || run.State == null)
                {
                    done(false);
                    return;
                }
                run.PaintCard(CardDataCatalog.GetCardKey(card), suits[index], model.Suit);
                done(true);
            }, cancelIndex: cancel);
        }
    }
}
