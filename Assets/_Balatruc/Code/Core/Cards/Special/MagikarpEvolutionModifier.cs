using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards.Special
{
    /// <summary>
    /// TGC_MAGIKARP_GYARADOS: Magikarp · Potencial escondido.
    /// Tras perder dos bazas con Magikarp durante el mismo duelo, evoluciona a Gyarados para el resto del duelo,
    /// elevando su fuerza a nivel máximo (99, equivalente al As de Bastos).
    /// </summary>
    public sealed class MagikarpEvolutionModifier : CardModifierBase
    {
        public const string CardId = "TGC_MAGIKARP_GYARADOS";
        public const int DefeatsToEvolve = 2;
        public const int GyaradosPower = 99;

        public MagikarpEvolutionModifier() : base(
            CardId,
            "Magikarp · Potencial escondido",
            "Empieza débil. Tras perder dos bazas con Magikarp en el mismo duelo, evoluciona a Gyarados con fuerza 99 para el resto del duelo.")
        {
        }

        public int DefeatsInDuel { get; private set; }
        public bool IsGyarados => DefeatsInDuel >= DefeatsToEvolve;

        public void ResetForNewDuel() => DefeatsInDuel = 0;

        public override int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            return IsGyarados ? GyaradosPower : currentPower;
        }

        public override void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
            if (IsGyarados)
            {
                result = new TrickResult(result.Winner, result.IsTie, "Gyarados: ¡hiperrayo devastador! (Fuerza 99).");
                return;
            }

            if (!result.IsTie && result.Winner == (1 - selfSide))
            {
                DefeatsInDuel++;
                if (IsGyarados)
                {
                    result = new TrickResult(result.Winner, result.IsTie, "¡Magikarp ha evolucionado en Gyarados para el resto del duelo!");
                }
            }
        }
    }
}
