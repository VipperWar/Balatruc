using System;

namespace Balatruc.Data
{
    /// <summary>
    /// Muestra las salas secretas del piso (Lentes de la verdad).
    /// TODO: falta la funcionalidad. Las salas secretas aún no existen en el mapa (RoomType), y está por decidir
    /// si se ve todo el piso o solo lo cercano, y cuánto dura.
    /// </summary>
    [Serializable, TypeLabel("Revelar salas secretas")]
    public sealed class RevealSecretRoomsEffect : IItemEffect
    {
        public void Apply(IItemContext context) => context.RevealSecretRooms();
    }
}
