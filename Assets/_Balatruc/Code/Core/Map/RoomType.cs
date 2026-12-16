namespace Balatruc.Core.Map
{
    /// <summary>
    /// Tipos de sala del mapa (GDD 7.1). Start y Exit/Boss son fijas; el resto se reparte con RoomRule.
    /// </summary>
    public enum RoomType
    {
        /// <summary>Entrada del piso.</summary>
        Start,
        /// <summary>
        /// Antigua sala de duelo. Los pisos generados ya no la tienen (los duelos van en los pasillos); solo la usa el
        /// piso fijo del tutorial, como sala de paso tras su pasillo de duelo. Se mantiene el valor para no mover los demás.
        /// </summary>
        Combat,
        /// <summary>Conversación con opciones y una consecuencia.</summary>
        Event,
        /// <summary>Tesoro: elegir una recompensa sin duelo.</summary>
        Chest,
        /// <summary>Tienda: gastar la bolsa.</summary>
        Shop,
        /// <summary>Salida de un piso intermedio.</summary>
        Exit,
        /// <summary>Salida del último piso: el jefe (la única sala con duelo).</summary>
        Boss,
        /// <summary>Sala vacía: sin contenido, solo de paso. Rellena los huecos que no reciben otro tipo.</summary>
        Empty
    }
}
