using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using OmTouk.World;

namespace OmTouk.WorldEditor
{
    /// <summary>
    /// One-click (re)builder for the Phase 0 scene: materials, skybox, lighting, volume, demo camera,
    /// river spline and generated meshes. Safe to run again; it rebuilds Assets/Scenes/OmTouk.unity.
    /// Menu: Om Touk / Phase 0 / Build OmTouk Scene
    /// </summary>
    public static class OmToukSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/OmTouk.unity";
        const string MaterialFolder = "Assets/OmTouk/Materials";
        const string SettingsFolder = "Assets/OmTouk/Settings";
        const string WaterShaderPath = "Assets/OmTouk/Shaders/OmTouk_StylizedWater.shader";

        // Demonstration camera pose (static, elevated overview framing the compact ~968 m river).
        static readonly Vector3 DemoCameraPosition = new Vector3(-365f, 450f, 50f);
        static readonly Vector3 DemoCameraTarget = new Vector3(0f, 0f, 445f);
        const float DemoCameraFov = 48f;

        [MenuItem("Om Touk/Phase 0/Build OmTouk Scene")]
        public static void BuildScene()
        {
            EnsureFolder("Assets/Scenes");
            EnsureFolder(MaterialFolder);
            EnsureFolder(SettingsFolder);
            EnsureFolder(RiverEnvironmentGenerator.MeshFolder);

            AssetDatabase.ImportAsset(WaterShaderPath, ImportAssetOptions.ForceSynchronousImport);
            Shader waterShader = AssetDatabase.LoadAssetAtPath<Shader>(WaterShaderPath);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader sky = Shader.Find("Skybox/Procedural");
            if (waterShader == null || lit == null || sky == null)
            {
                Debug.LogError("[OmTouk] Missing shader (water/lit/skybox). Aborting scene build.");
                return;
            }

            // ---- materials -------------------------------------------------------------------
            Material water = GetMaterial("OmTouk_Water", waterShader);
            Material grassLight = SetupLit(GetMaterial("OmTouk_Grass_Light", lit), new Color(0.41f, 0.67f, 0.26f));
            Material grassDark = SetupLit(GetMaterial("OmTouk_Grass_Dark", lit), new Color(0.38f, 0.63f, 0.24f));
            Material sand = SetupLit(GetMaterial("OmTouk_Riverbank_Sand", lit), new Color(0.82f, 0.72f, 0.50f));
            Material soil = SetupLit(GetMaterial("OmTouk_Riverbank_Soil", lit), new Color(0.56f, 0.43f, 0.27f));
            Material skybox = GetMaterial("OmTouk_Skybox", sky);
            skybox.SetFloat("_SunSize", 0.045f);
            skybox.SetFloat("_SunSizeConvergence", 5f);
            skybox.SetFloat("_AtmosphereThickness", 0.9f);
            skybox.SetColor("_SkyTint", new Color(0.50f, 0.56f, 0.70f));
            skybox.SetColor("_GroundColor", new Color(0.62f, 0.68f, 0.60f));
            skybox.SetFloat("_Exposure", 1.2f);
            EditorUtility.SetDirty(skybox);
            VolumeProfile profile = GetVolumeProfile();

            // ---- scene -----------------------------------------------------------------------
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var environmentRoot = new GameObject("Environment");
            var riverGO = new GameObject("River");
            riverGO.transform.SetParent(environmentRoot.transform, false);
            var env = riverGO.AddComponent<RiverEnvironment>();

            var splineGO = new GameObject("River_Spline");
            splineGO.transform.SetParent(riverGO.transform, false);
            var container = splineGO.AddComponent<SplineContainer>();
            RiverEnvironmentGenerator.CreateDefaultSpline(container);

            env.riverSpline = container;
            env.waterMaterial = water;
            env.grassLightMaterial = grassLight;
            env.grassDarkMaterial = grassDark;
            env.sandMaterial = sand;
            env.soilMaterial = soil;

            // Lighting ----------------------------------------------------------------------
            var lightingRoot = new GameObject("Lighting");
            var sunGO = new GameObject("Sun");
            sunGO.transform.SetParent(lightingRoot.transform, false);
            sunGO.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            var sun = sunGO.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.86f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;

            var volGO = new GameObject("Global Volume");
            volGO.transform.SetParent(lightingRoot.transform, false);
            var volume = volGO.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            RenderSettings.skybox = skybox;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.66f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.66f, 0.74f, 0.76f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.42f, 0.30f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.83f, 0.88f);
            RenderSettings.fogStartDistance = 900f;
            RenderSettings.fogEndDistance = 4000f;

            // Camera ------------------------------------------------------------------------
            var camerasRoot = new GameObject("Cameras");
            var camGO = new GameObject("Demo_Camera");
            camGO.tag = "MainCamera";
            camGO.transform.SetParent(camerasRoot.transform, false);
            camGO.transform.position = DemoCameraPosition;
            camGO.transform.rotation = Quaternion.LookRotation(DemoCameraTarget - DemoCameraPosition, Vector3.up);
            var cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = DemoCameraFov;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 6000f;
            var camData = camGO.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            // Geometry ----------------------------------------------------------------------
            RiverEnvironmentGenerator.Generate(env);

            EditorSceneManager.SaveScene(scene, ScenePath, true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[OmTouk] Scene saved to " + ScenePath);
        }

        // ------------------------------------------------------------------ helpers

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static Material GetMaterial(string name, Shader shader)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                m.shader = shader;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material SetupLit(Material m, Color baseColor)
        {
            m.SetColor("_BaseColor", baseColor);
            m.SetColor("_Color", baseColor);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.05f);
            m.SetFloat("_SpecularHighlights", 0f);
            m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(m);
            return m;
        }

        static VolumeProfile GetVolumeProfile()
        {
            string path = SettingsFolder + "/OmTouk_VolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.Neutral);
            AssetDatabase.AddObjectToAsset(tonemapping, profile);

            var colour = profile.Add<ColorAdjustments>(true);
            colour.saturation.Override(12f);
            colour.contrast.Override(6f);
            AssetDatabase.AddObjectToAsset(colour, profile);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }
    }
}
