namespace Balatruc.Data
{
    /// <summary>
    /// Lo que un efecto de objeto puede leer y tocar de la expedición. Lo implementa RunInventory (Game), porque Data
    /// no ve RunState ni el mapa. Así los efectos no dependen de escenas ni de singletons, y se pueden probar con un
    /// contexto falso. Son capacidades generales del juego: la lógica de cada objeto va en su efecto.
    /// </summary>
    public interface IItemContext
    {
        /// <summary>Garbanzos de la bolsa de la expedición.</summary>
        int Chickpeas { get; }

        /// <summary>Suma garbanzos a la bolsa de la run (resta si es negativo; la bolsa no baja de 0).</summary>
        void AddChickpeas(int amount);

        /// <summary>Llaves de la expedición (Llave). Cada una abrirá una cerradura y se gastará.</summary>
        int Keys { get; }

        /// <summary>Suma llaves a la expedición (resta si es negativo; nunca bajan de 0).</summary>
        void AddKeys(int amount);

        /// <summary>Piso actual (0 = el primero).</summary>
        int FloorIndex { get; }

        /// <summary>La run es la del tutorial («El sueño del Truc»).</summary>
        bool IsTutorial { get; }

        /// <summary>Duelo pendiente junto al jugador (rival del pasillo o jefe de la sala), o null.</summary>
        IDuelEncounter CurrentEncounter { get; }

        /// <summary>La partida de Truc en curso (para los acompañantes), o null fuera de un duelo.</summary>
        IDuelSession CurrentDuel { get; }

        /// <summary>
        /// El acompañante no ha llegado a intervenir (el jugador canceló lo que le pedía): devuelve el uso gastado.
        /// No sirve para los de un solo uso, que ya se han marchado.
        /// </summary>
        void RefundCompanionUse();

        /// <summary>
        /// Salas secretas aún sin descubrir con entrada directa desde la sala en la que está el jugador. 0 en un
        /// pasillo, cambiando de sala, en un duelo o sin piso.
        /// </summary>
        int ConcealedSecretRoomsNextToPlayer { get; }

        /// <summary>
        /// Descubre esas salas: la pared falsa se abre, salen en el mapa y se guarda con la partida. Devuelve cuántas.
        /// </summary>
        int RevealSecretRoomsNextToPlayer();

        /// <summary>
        /// Abre la gestión de mazo para pintar una carta (Rotulador permanente): el jugador elige una carta de su mazo y
        /// un palo, con el que cuenta para el envit hasta el final de la expedición. Fuera de una run no hace nada.
        /// </summary>
        void ChooseDeckCardToPaint();
    }
}
