using UnityEngine;

namespace Balatruc.Map
{
    /// <summary>Teletransporte del jugador que comparten RoomNavigator y CorridorNavigator.</summary>
    public static class PlayerTeleport
    {
        public static void Move(Transform target, Vector3 position, Quaternion rotation)
        {
            var controller = target.GetComponent<CharacterController>();
            if (controller) controller.enabled = false; // si no, el CharacterController deshace el cambio de posición
            target.SetPositionAndRotation(position, rotation);
            if (controller) controller.enabled = true;
            Physics.SyncTransforms(); // que la física vea ya la posición nueva (y lo recién activado)

            var chibi = target.GetComponent<ChibiController>();
            if (chibi) chibi.ResetMotion();

            var body = target.GetComponent<Rigidbody>();
            if (body)
            {
                body.position = position;
                body.linearVelocity = Vector3.zero;
            }
        }
    }
}
