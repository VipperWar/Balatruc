using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>El camino original tiene el portillo en Start y el colegio en End.</summary>
    [RequireComponent(typeof(CorridorController))]
    public sealed class ExteriorCorridorLayout : MonoBehaviour
    {
        [SerializeField] private Transform scenery;
        [SerializeField] private GameObject school;
        [SerializeField] private Transform gate;
        [SerializeField] private Transform courtyard;

        private Transform secondGate;

        internal void Arrange(bool gateAtStart, bool gateAtEnd)
        {
            // Solo se refleja el arte. Los triggers, el duelo y los puntos de aparición
            // siguen el convenio de CorridorController, incluso al volver de otra sala.
            scenery.localScale = new Vector3(gateAtStart ? 1f : -1f, 1f, 1f);

            // Un bucle puede unir dos patios que ya tienen su entrada por otro lado.
            bool twoGates = gateAtStart && gateAtEnd;
            school.SetActive(!twoGates);
            if (twoGates && !secondGate)
            {
                secondGate = new GameObject("Segundo portillo").transform;
                secondGate.SetParent(scenery, false);
                secondGate.localScale = new Vector3(-1f, 1f, 1f);
                Instantiate(gate, secondGate, false);
                // Las losas cubren el extremo del camino sin solaparse con el terreno.
                Instantiate(courtyard, secondGate, false).localPosition += Vector3.up * 0.015f;
            }
            if (secondGate) secondGate.gameObject.SetActive(twoGates);
        }
    }
}
