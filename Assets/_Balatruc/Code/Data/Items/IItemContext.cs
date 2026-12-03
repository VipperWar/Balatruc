namespace Balatruc.Data
{
    /// <summary>
    /// Lo que un efecto de objeto puede tocar de la partida. Lo implementará Game, porque Data no ve RunState ni el mapa.
    /// Así los efectos no dependen de escenas ni de singletons, y se pueden probar con un contexto falso.
    /// TODO: implementarlo en Game cuando existan la bolsa de garbanzos (RunState) y las salas secretas.
    /// </summary>
    public interface IItemContext
    {
        /// <summary>Suma garbanzos a la bolsa de la run (resta si es negativo; la bolsa no baja de 0).</summary>
        void AddChickpeas(int amount);

        /// <summary>Hace visibles las salas secretas del piso actual.</summary>
        void RevealSecretRooms();
    }
}
