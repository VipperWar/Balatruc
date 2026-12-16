namespace Balatruc.Data
{
    /// <summary>
    /// Tipo de objeto, como en The Binding of Isaac. Los números no se cambian: los guardan los assets.
    /// </summary>
    public enum ItemKind
    {
        /// <summary>Se queda toda la expedición y se ve bajo el activo (si está activado en Opciones). Sus efectos, al conseguirlo.</summary>
        Passive = 0,

        /// <summary>Va al recuadro del HUD; se usa (Q / gatillo derecho) con la barra de carga llena. Solo cabe uno.</summary>
        Active = 1,

        /// <summary>Se aplica al cogerlo y desaparece, como las monedas de Isaac: no ocupa sitio y puede volver a salir.</summary>
        Instant = 2,

        /// <summary>
        /// Acompañante (GDD 9.4 y 9.6): interviene dentro del duelo, unas veces por duelo, o una sola vez si es de un
        /// solo uso. Solo cabe uno: cambiarlo pide confirmación y el anterior se pierde en la expedición.
        /// </summary>
        Companion = 3
    }
}
