using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Prefabs del modo salas y pasillos: formas de pasillo y contenido del duelo de pasillo.
    /// Las formas son prefabs con un CorridorController (Game); aquí van como GameObject porque Data no ve Game.
    /// El modo sala a sala no lo usa.
    /// </summary>
    [CreateAssetMenu(fileName = "CorridorCatalog", menuName = "Balatruc/Mapa/Catálogo de pasillos")]
    public sealed class CorridorCatalog : ScriptableObject
    {
        [Tooltip("Formas de pasillo. Para cada pasillo se elige una al azar con la semilla visual del piso.")]
        [SerializeField] private List<GameObject> shapes = new List<GameObject>();

        [Tooltip("Contenido de un pasillo con duelo (rival y barrera). Se coloca en su EncounterAnchor.")]
        [SerializeField] private GameObject combatContent;

        [Tooltip("Opcional: contenido del pasillo que lleva al guardián (subjefe). Si está vacío, el de duelo.")]
        [SerializeField] private GameObject guardianContent;

        public IReadOnlyList<GameObject> Shapes => shapes;
        public GameObject CombatContent => combatContent;
        public GameObject GuardianContent => guardianContent != null ? guardianContent : combatContent;

        /// <summary>Lo usan las herramientas de editor para rellenar el catálogo.</summary>
        public void SetUp(IEnumerable<GameObject> corridorShapes, GameObject combat, GameObject guardian = null)
        {
            shapes = corridorShapes.ToList();
            combatContent = combat;
            guardianContent = guardian;
        }
    }
}
