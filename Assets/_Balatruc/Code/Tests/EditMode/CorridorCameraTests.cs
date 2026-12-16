using Balatruc.Data;
using Balatruc.Map;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Balatruc.Tests
{
    /// <summary>En el pasillo interior no se ve el vacío por encima del techo ni por debajo del suelo.</summary>
    public sealed class CorridorCameraTests
    {
        private const string Catalog = "Assets/_Balatruc/Content/Map/CorridorCatalog_School_Test.asset";
        private GameObject corridorObject;
        private GameObject cameraObject;

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(corridorObject);
            Object.DestroyImmediate(cameraObject);
        }

        private Camera Frame(CorridorController corridor, float aspect, bool orthographic, Transform follow = null)
        {
            cameraObject = new GameObject("Corridor camera test", typeof(Camera));
            var cam = cameraObject.GetComponent<Camera>();
            cam.aspect = aspect;
            var corridorCamera = cameraObject.AddComponent<CorridorCamera>();
            // Los valores de Sandbox_Map.
            var so = new SerializedObject(corridorCamera);
            so.FindProperty("pitch").floatValue = 3.75f;
            so.FindProperty("orthographic").boolValue = orthographic;
            so.FindProperty("fieldOfView").floatValue = 26f;
            so.FindProperty("visibleWidth").floatValue = 8.2f;
            so.FindProperty("offset").vector3Value = new Vector3(0f, 1.38f, 0f);
            so.ApplyModifiedPropertiesWithoutUndo();
            corridorCamera.Begin(corridor, follow);
            return cam;
        }

        private static float HeightAt(Camera cam, float viewportY, float z)
        {
            var ray = cam.ViewportPointToRay(new Vector3(0.5f, viewportY, 0f));
            return ray.GetPoint((z - ray.origin.z) / ray.direction.z).y;
        }

        [Test]
        public void IndoorCorridorNeverShowsTheVoid(
            [Values(1.25f, 4f / 3f, 1.6f, 16f / 9f, 21f / 9f, 32f / 9f)] float aspect, [Values] bool orthographic)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<CorridorCatalog>(Catalog).Shapes[0];
            corridorObject = Object.Instantiate(prefab, new Vector3(40f, 3f, -20f), Quaternion.identity);
            var corridor = corridorObject.GetComponent<CorridorController>();
            Assert.IsTrue(corridor.TryGetViewOpening(out float floorY, out float ceilingY, out float frontZ));

            var cam = Frame(corridor, aspect, orthographic);
            Assert.LessOrEqual(HeightAt(cam, 1f, frontZ), ceilingY + 0.001f);
            Assert.GreaterOrEqual(HeightAt(cam, 0f, frontZ), floorY - 0.001f);
        }

        [Test]
        public void FirstFrameStaysInsideTheCorridorEnds([Values(4f / 3f, 16f / 9f, 32f / 9f)] float aspect)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<CorridorCatalog>(Catalog).Shapes[0];
            corridorObject = Object.Instantiate(prefab);
            var corridor = corridorObject.GetComponent<CorridorController>();
            var cam = Frame(corridor, aspect, false, corridor.SpawnAt(CorridorEnd.Start));

            var ray = cam.ViewportPointToRay(new Vector3(0f, 0.5f, 0f));
            float left = ray.GetPoint((corridor.CameraFocus.position.z - ray.origin.z) / ray.direction.z).x;
            Assert.GreaterOrEqual(left, corridor.MinX - 0.05f);
        }

        [Test]
        public void OpenCorridorKeepsItsVisibleWidth()
        {
            corridorObject = new GameObject("Open corridor", typeof(CorridorController));
            var cam = Frame(corridorObject.GetComponent<CorridorController>(), 4f / 3f, true);
            Assert.AreEqual(8.2f, cam.orthographicSize * 2f * cam.aspect, 0.001f);
        }
    }
}
