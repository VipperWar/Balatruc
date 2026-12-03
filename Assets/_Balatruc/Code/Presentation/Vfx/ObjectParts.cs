using System;
using System.Collections.Generic;
using UnityEngine;

namespace Balatruc.Presentation.Vfx
{
    /// <summary>
    /// Piezas sueltas que cuentan como parte de este objeto aunque no sean hijos suyos. Sirve cuando no se pueden
    /// emparentar: p. ej. la cama del menú, que en el FBX son varias piezas (estructura, colchón, manta y cojines) y,
    /// al ser hijos de una variante del modelo, Unity no deja moverlas debajo de otro objeto. Así las piezas no se
    /// mueven (ni la cinemática ni la luz horneada se enteran) y el grupo se comporta como un solo objeto:
    /// ObjectOutline dibuja el contorno de todas e InteractableObject las resalta y las hace clicables.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ObjectParts : MonoBehaviour
    {
        [Tooltip("Objetos de la escena que forman parte de este. Se incluyen también sus hijos.")]
        [SerializeField] private GameObject[] parts = Array.Empty<GameObject>();

        public IReadOnlyList<GameObject> Parts => parts;

        /// <summary>Lo usan las herramientas de editor al montar el grupo.</summary>
        public void SetParts(GameObject[] value) => parts = value ?? Array.Empty<GameObject>();

        // En el editor, que el contorno se actualice en cuanto se cambian las piezas.
        private void OnValidate()
        {
            if (TryGetComponent(out ObjectOutline outline) && outline.isActiveAndEnabled) outline.RefreshRenderers();
        }
    }
}
