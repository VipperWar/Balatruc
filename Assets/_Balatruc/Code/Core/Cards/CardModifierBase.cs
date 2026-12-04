using Balatruc.Core.Truc;

namespace Balatruc.Core.Cards
{
    /// <summary>
    /// Implementación base con comportamiento por defecto para modificadores y efectos de carta.
    /// </summary>
    public abstract class CardModifierBase : ICardModifier
    {
        protected CardModifierBase(string id, string name, string description)
        {
            Id = id;
            Name = name;
            Description = description;
        }

        public string Id { get; }
        public string Name { get; }
        public string Description { get; }

        public virtual int ModifyPower(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, int currentPower)
        {
            return currentPower;
        }

        public virtual int ModifyEnvitPoints(CardModel self, int selfSide, TrickContext context, int currentPoints)
        {
            return currentPoints;
        }

        public virtual void BeforeTrickComparison(CardModel self, CardModel opponentCard, int selfSide, TrickContext context)
        {
        }

        public virtual void OnTrickResolved(CardModel self, CardModel opponentCard, int selfSide, TrickContext context, ref TrickResult result)
        {
        }
    }
}
