using Balatruc.Map;
using Balatruc.Presentation.Rendering;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Balatruc.Tests
{
    /// <summary>Luz y sombras de las salas y los pasillos (Rendering, fase 1).</summary>
    public sealed class MapLightingTests
    {
        private GameObject created;

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(created);

        [Test]
        public void HiddenCameraSideWallCastsNoShadowAndComesBack()
        {
            created = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Balatruc/Prefabs/Rooms/Greybox/Room_Greybox_4Doors.prefab"));
            var room = created.GetComponent<RoomController>();
            room.DetectCameraSideRenderers();

            room.SetCameraSideVisible(false);
            var hidden = System.Array.FindAll(created.GetComponentsInChildren<Renderer>(true), r => r.forceRenderingOff);
            Assert.IsNotEmpty(hidden);
            foreach (var r in hidden)
                if (r.TryGetComponent<Collider>(out var wall)) Assert.IsTrue(wall.enabled);

            room.SetCameraSideVisible(true);
            foreach (var r in hidden) Assert.IsFalse(r.forceRenderingOff);
        }

        [TestCase(9f, 4f / 3f)]
        [TestCase(9f, 32f / 9f)]
        [TestCase(34f, 16f / 9f)]
        public void CorridorShadowsReachEverythingVisible(float cameraDistance, float aspect)
        {
            created = new GameObject("Shadow distance test", typeof(Camera));
            var cam = created.GetComponent<Camera>();
            cam.fieldOfView = 26f;
            cam.aspect = aspect;
            cam.transform.SetPositionAndRotation(new Vector3(0f, 2f, -cameraDistance), Quaternion.Euler(3.75f, 0f, 0f));

            const float farZ = 8f;
            float distance = ShadowDistanceController.CorridorDistance(cam, farZ, 1000f);

            // Con la cámara mirando hacia abajo, lo más lejano del plano del fondo está en una esquina inferior.
            var corner = cam.ViewportPointToRay(new Vector3(1f, 0f, 0f));
            var point = corner.GetPoint((farZ - corner.origin.z) / corner.direction.z);
            float visible = Vector3.Distance(cam.transform.position, point);
            Assert.GreaterOrEqual(distance, visible * 1.1f - 0.01f);
            Assert.LessOrEqual(distance, visible * 1.1f + 5.01f);
            Assert.LessOrEqual(ShadowDistanceController.CorridorDistance(cam, farZ, 20f), 20f);
        }
    }
}
