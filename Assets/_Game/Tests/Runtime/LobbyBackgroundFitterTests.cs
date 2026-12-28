using NUnit.Framework;
using UnityEngine;

namespace Game.Runtime.Tests
{
    public class LobbyBackgroundFitterTests
    {
        [TestCase(16f / 9f)]
        [TestCase(4f / 3f)]
        [TestCase(21f / 9f)]
        [TestCase(9f / 16f)]
        public void Background_CoversTheWholeView_EvenWithATiltedCamera(float aspect)
        {
            var cameraObject = new GameObject("cam");
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            try
            {
                var cam = cameraObject.AddComponent<Camera>();
                cam.transform.position = new Vector3(0f, 1.95f, 6.8f);
                cam.transform.LookAt(new Vector3(0f, 1.46f, 0f));
                cam.aspect = aspect;
                quad.transform.SetPositionAndRotation(new Vector3(0f, 1.46f, -3f), Quaternion.Euler(0f, 180f, 0f));
                var fitter = quad.AddComponent<LobbyBackgroundFitter>();
                fitter.targetCamera = cam;
                fitter.Fit();

                float left = Corner(cam, quad, -0.5f, -0.5f).x, bottom = Corner(cam, quad, -0.5f, -0.5f).y;
                float right = Corner(cam, quad, 0.5f, 0.5f).x, top = Corner(cam, quad, 0.5f, 0.5f).y;
                Assert.LessOrEqual(left, 0.001f, "gauche");
                Assert.LessOrEqual(bottom, 0.001f, "bas");
                Assert.GreaterOrEqual(right, 0.999f, "droite");
                Assert.GreaterOrEqual(top, 0.999f, "haut");
                Assert.AreEqual(left, Corner(cam, quad, -0.5f, 0.5f).x, 0.001f, "pas de trapèze");
            }
            finally { Object.DestroyImmediate(quad); Object.DestroyImmediate(cameraObject); }
        }

        static Vector3 Corner(Camera cam, GameObject quad, float x, float y) =>
            cam.WorldToViewportPoint(quad.transform.TransformPoint(new Vector3(x, y, 0f)));
    }
}
