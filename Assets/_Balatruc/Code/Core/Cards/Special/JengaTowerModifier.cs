using System;
using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// KING_JENGA: Rey pasivo. Cada mano ganada añade un bloque a la torre (máximo 5).
    /// Puedes cobrar 3 o más bloques para preparar +20 de fuerza (+2 escalones) para la primera carta de la próxima mano.
    /// Si pierdes una mano antes de cobrar, la torre se derrumba y vuelves a 0 bloques.
    /// </summary>
    public sealed class JengaTowerModifier : CardModifierBase
    {
        public const string CardId = "KING_JENGA";
        public const int MaxBlocks = 5;
        public const int BlocksToCashOut = 3;
        public const int CashOutBonus = 20;

        public JengaTowerModifier() : base(
            CardId,
            "Jenga · Una planta más",
            "Rey pasivo: cada mano ganada apila 1 bloque (máx. 5). Cobra 3 o más bloques para que tu próxima carta suba 2 niveles; si pierdes antes, la torre cae a 0.")
        {
        }

        public int CurrentBlocks { get; private set; }

        public void OnHandWon()
        {
            CurrentBlocks = Math.Min(MaxBlocks, CurrentBlocks + 1);
        }

        public void OnHandLost()
        {
            CurrentBlocks = 0;
        }

        public bool TryCashOut(int selfSide, TrucContext context)
        {
            if (CurrentBlocks < BlocksToCashOut) return false;

            CurrentBlocks = 0;
            context?.SetPendingPowerBonus(selfSide, CashOutBonus);
            return true;
        }

        public void ResetForNewDuel() => CurrentBlocks = 0;
    }
}
