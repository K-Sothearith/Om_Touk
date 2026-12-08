using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using OmTouk.World;

namespace OmTouk.WorldEditor
{
    /// <summary>
    /// Renders still images of the scene (demo camera plus inspection views) into Docs/Images.
    /// Menu: Om Touk / Phase 0 / Capture Review Images. Batch: ...OmToukCapture.RunBatch
    /// </summary>
    public static class OmToukCapture
    {
        const string OutputFolder = "Docs/Images";

        [MenuItem("Om Touk/Phase 0/Capture Review Images")]
        public static void RunMenu() { CaptureAll(); }

        public static void RunBatch()
        {
            CaptureAll();
            EditorApplication.Exit(0);
        }

        static void CaptureAll()
        {
            EditorSceneManager.OpenScene(OmToukSceneBuilder.ScenePath, OpenSceneMode.Single);
            var env = Object.FindFirstObjectByType<RiverEnvironment>();
            Directory.CreateDirectory(OutputFolder);

            Camera demo = GameObject.Find("Demo_Camera").GetComponent<Camera>();
            Render(demo, "01_DemoCamera.png", 1920, 1080);

            float len = env.lastCenterlineLength > 0 ? env.lastCenterlineLength : 930f;
            var go = new GameObject("TempCapture");
            var cam = go.AddComponent<Camera>();
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 4000f;

            // 2) Complete top-down layout (fog off for crisp full-course inspection)
            bool fogWas = RenderSettings.fog;
            RenderSettings.fog = false;
            cam.fieldOfView = 38f;
            go.transform.position = new Vector3(0f, 1550f, len * 0.48f);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 90f);
            Render(cam, "02_TopDown.png", 1920, 1080);
            RenderSettings.fog = fogWas;

            // 3) Overall terrain footprint from finish oblique angle
            cam.fieldOfView = 48f;
            go.transform.position = new Vector3(310f, 380f, len + 110f);
            go.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0f, len * 0.45f) - go.transform.position, Vector3.up);
            Render(cam, "03_TerrainFootprint.png", 1920, 1080);

            // 4) Close-up of a curved section, 5) low-angle riverbank elevation, 6) starting section
            Centerline cl = RiverEnvironmentGenerator.BuildCenterline(env, 4f);
            View(cam, cl, 0.56f, 26f, -26f, "04_BendClose.png");
            View(cam, cl, 0.25f, 7f, -10f, "05_BankLevel.png");
            View(cam, cl, 0.08f, 32f, -22f, "06_StraightStart.png");

            Object.DestroyImmediate(go);
            Debug.Log("[OmTouk] Review images written to " + OutputFolder);
        }

        static void View(Camera cam, Centerline cl, float fraction, float height, float pitch, string file)
        {
            int i = Mathf.Clamp(Mathf.RoundToInt(fraction * (cl.Points.Length - 1)), 1, cl.Points.Length - 2);
            Vector2 p = cl.Points[i], t = (cl.Points[i + 1] - cl.Points[i - 1]).normalized;
            Vector2 back = p - t * 55f;
            cam.transform.position = new Vector3(back.x, height, back.y);
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(t.x, 0f, t.y), Vector3.up) * Quaternion.Euler(-pitch, 0f, 0f);
            cam.fieldOfView = 60f;
            Render(cam, file, 1920, 1080);
        }

        static void Render(Camera cam, string file, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutputFolder, file), tex.EncodeToPNG());
            cam.targetTexture = previous;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
