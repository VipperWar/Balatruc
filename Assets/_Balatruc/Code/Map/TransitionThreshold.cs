using UnityEngine;

namespace Balatruc.Map
{
    internal static class TransitionThreshold
    {
        // Si el primer contacto ocurrió durante el bloqueo, reintentar solo al seguir saliendo.
        internal static bool WantsExit(Collider other, Vector3 outward)
        {
            return other.TryGetComponent<ChibiController>(out var player)
                && !player.InputLocked && Vector3.Dot(player.MoveIntent, outward) > 0.01f;
        }

        // El jugador toca primero el trigger. La mitad exterior impide que lo atraviese
        // durante el bloqueo, incluso si un fotograma tarda más que un paso de física.
        internal static BoxCollider CreateStop(BoxCollider zone, Vector3 outward)
        {
            if (!zone || !zone.isTrigger) return null;
            var local = zone.transform.InverseTransformDirection(outward);
            int axis = Mathf.Abs(local.x) > Mathf.Abs(local.z) ? 0 : 2;
            var size = zone.size;
            var center = zone.center;
            center[axis] += Mathf.Sign(local[axis]) * size[axis] * 0.25f;
            size[axis] *= 0.5f;

            var stop = new GameObject("TransitionStop") { layer = zone.gameObject.layer };
            stop.transform.SetParent(zone.transform, false);
            var box = stop.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            return box;
        }
    }
}
