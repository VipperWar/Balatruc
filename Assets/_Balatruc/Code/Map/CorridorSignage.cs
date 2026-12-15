using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>Se monta una vez al generar el pasillo. Izquierda y derecha son lados físicos de la cámara.</summary>
    [DisallowMultipleComponent]
    public sealed class CorridorSignage : MonoBehaviour
    {
        [System.Serializable]
        private struct SignPair
        {
            public GameObject left;
            public GameObject right;
        }

        [Header("Anclajes de la pared del fondo")]
        [SerializeField] private Transform leftArrow;
        [SerializeField] private Transform rightArrow;
        [Header("Anclajes junto a las puertas")]
        [SerializeField] private Transform leftPlate;
        [SerializeField] private Transform rightPlate;
        [SerializeField] private Transform leftExit;
        [SerializeField] private Transform rightExit;
        [SerializeField] private GameObject exitSign;
        [Tooltip("Placas numeradas desde el aula 01, por orden de generación de las aulas genéricas.")]
        [SerializeField] private GameObject[] classroomPlates;
        [SerializeField] private TMPro.TextMeshPro extraClassroomPlate;
        [Header("Prefabs de orientación")]
        [SerializeField] private SignPair neutral;
        [SerializeField] private SignPair classroom;
        [SerializeField] private SignPair playground;
        [SerializeField] private SignPair library;

        internal void Place(RoomController left, RoomController right)
        {
            Mount(SignsFor(left).left ?? neutral.left, leftArrow);
            Mount(SignsFor(right).right ?? neutral.right, rightArrow);
            PlaceDoor(left, leftPlate, leftExit);
            PlaceDoor(right, rightPlate, rightExit);
        }

        private void PlaceDoor(RoomController room, Transform plate, Transform exit)
        {
            if (!room) return;
            if (room.Destination == SignDestination.Playground) Mount(exitSign, exit);
            if (room.CorridorPlate)
            {
                Mount(room.CorridorPlate, plate);
                return;
            }

            int number = room.ClassroomNumber;
            if (!plate || number <= 0) return;
            if (classroomPlates != null && number <= classroomPlates.Length && classroomPlates[number - 1])
                Mount(classroomPlates[number - 1], plate);
            else if (extraClassroomPlate)
            {
                var label = Instantiate(extraClassroomPlate, plate, false);
                label.text = $"AULA  {number:00}";
            }
        }

        private SignPair SignsFor(RoomController room)
        {
            if (!room) return neutral;
            switch (room.Destination)
            {
                case SignDestination.Classroom: return classroom;
                case SignDestination.Playground: return playground;
                case SignDestination.Library: return library;
                default: return neutral;
            }
        }

        private static void Mount(GameObject prefab, Transform anchor)
        {
            if (!prefab || !anchor) return;
            var sign = Instantiate(prefab, anchor, false);
            sign.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }
    }
}
