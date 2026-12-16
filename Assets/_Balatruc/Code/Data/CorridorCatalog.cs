using System;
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

        [Tooltip("Opcional. Camino exterior desde un portillo del patio. Las formas fijas tienen prioridad.")]
        [SerializeField] private GameObject playgroundPath;

        public GameObject PlaygroundPath => playgroundPath;

        [Tooltip("Contenido de un pasillo con duelo (rival y barrera). Se coloca en su EncounterAnchor.")]
        [SerializeField] private GameObject combatContent;

        [Tooltip("Opcional: contenido del pasillo que lleva al guardián (subjefe). Si está vacío, el de duelo.")]
        [SerializeField] private GameObject guardianContent;

        [Tooltip("Opcional, para pisos hechos a mano (tutorial): forma fija por id de pasillo (orden de CorridorPlanner).")]
        [SerializeField] private List<FixedCorridor> fixedShapes = new List<FixedCorridor>();

        public IReadOnlyList<GameObject> Shapes => shapes;

        /// <summary>Forma fija del pasillo con ese id, o null.</summary>
        public GameObject FixedShapeFor(int corridorId)
        {
            foreach (var c in fixedShapes)
                if (c.corridorId == corridorId && c.shape != null) return c.shape;
            return null;
        }

        /// <summary>Lo usan las herramientas de editor para los pisos hechos a mano.</summary>
        public void SetFixedShapes(IEnumerable<FixedCorridor> corridors) => fixedShapes = corridors.ToList();

        [Serializable]
        public struct FixedCorridor
        {
            public int corridorId;
            public GameObject shape;

            public FixedCorridor(int corridorId, GameObject shape)
            {
                this.corridorId = corridorId;
                this.shape = shape;
            }
        }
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
