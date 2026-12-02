using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Definición inmutable de una carta base (palo y número). Hereda de LootDefinition (id, nombre, icono, rareza,
    /// precio) para que algunas cartas puedan salir en las pools de objetos (LootTable).
    /// </summary>
    [CreateAssetMenu(fileName = "NewCardDefinition", menuName = "Balatruc/Card Definition")]
    public sealed class CardDefinition : LootDefinition
    {
        // TODO: implementar (palo, número, familia, efecto...).
    }
}
