using System;

namespace Balatruc.Data
{
    /// <summary>
    /// Revelar la sala secreta (Lentes de la verdad): si el jugador está en una sala con entrada directa a una sala
    /// secreta aún sin descubrir, la descubre: su pared falsa se abre, sale en el mapa y queda así al guardar. En
    /// cualquier otro sitio (otra sala, un pasillo) no se puede usar: no pasa nada y no gasta la carga.
    /// </summary>
    [Serializable, TypeLabel("Revelar salas secretas")]
    public sealed class RevealSecretRoomsEffect : IItemEffect, IItemUseCondition
    {
        public bool CanApply(IItemContext context) => context.ConcealedSecretRoomsNextToPlayer > 0;

        public void Apply(IItemContext context) => context.RevealSecretRoomsNextToPlayer();
    }
}
