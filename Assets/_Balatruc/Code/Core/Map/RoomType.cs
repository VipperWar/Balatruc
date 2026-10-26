namespace Balatruc.Core.Map
{
    /// <summary>
    /// Tipos de sala del mapa (GDD 7.1). Start y Exit/Boss son fijas; el resto se reparte con RoomRule.
    /// </summary>
    public enum RoomType
    {
        /// <summary>Entrada del piso.</summary>
        Start,
        /// <summary>Duelo de Truc contra un NPC.</summary>
        Combat,
        /// <summary>Conversación con opciones y una consecuencia.</summary>
        Event,
        /// <summary>Tesoro: elegir una recompensa sin duelo.</summary>
        Chest,
        /// <summary>Tienda: gastar la bolsa.</summary>
        Shop,
        /// <summary>Salida de un piso intermedio.</summary>
        Exit,
        /// <summary>Salida del último piso: el jefe.</summary>
        Boss
    }
}
