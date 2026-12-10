using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OmTouk.BoatEditor
{
    /// <summary>
    /// Imports and configures the Cambodian racing boat FBX, URP material, collider-ready prefab,
    /// verification diagnostics, and multi-view URP preview render.
    /// Menu: Om Touk / Boat / Setup And Verify Boat Asset
    /// </summary>
    public static class OmToukBoatAssetSetup
    {
        const string FbxPath = "Assets/OmTouk/Models/Boat/OmTouk_RacingBoat.fbx";
        const string AlbedoPath = "Assets/OmTouk/Models/Boat/Textures/OmTouk_Boat_Albedo.png";
        const string MetalSmoothPath = "Assets/OmTouk/Models/Boat/Textures/OmTouk_Boat_MetallicSmoothness.png";
        const string MaterialFolder = "Assets/OmTouk/Materials";
        const string MaterialPath = MaterialFolder + "/OmTouk_Boat_Main.mat";
        const string PrefabFolder = "Assets/OmTouk/Prefabs";
        const string PrefabPath = PrefabFolder + "/OmTouk_PlayerBoat.prefab";
        const string PreviewPath = "Assets/OmTouk/Models/Boat/OmTouk_Boat_Preview.png";

        [MenuItem("Om Touk/Boat/Setup And Verify Boat Asset")]
        public static void RunMenu()
        {
            RunAll(batch: false);
        }

        public static void RunBatch()
        {
            bool ok = RunAll(batch: true);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool RunAll(bool batch)
        {
            EnsureFolder(MaterialFolder);
            EnsureFolder(PrefabFolder);

            ConfigureTextures();
            Material mat = CreateOrUpdateMaterial();
            if (mat == null) return false;

            ConfigureFbxImporter(mat);

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError("[OmTouk Boat] Failed to load FBX at " + FbxPath);
                return false;
            }

            GameObject prefab = BuildPlayerBoatPrefab(fbxAsset, mat);
            if (prefab == null) return false;

            bool verified = VerifyBoatAsset(prefab);
            RenderMultiViewPreview(prefab);
            AssetDatabase.Refresh();
            return verified;
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        static void ConfigureTextures()
        {
            AssetDatabase.ImportAsset(AlbedoPath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(MetalSmoothPath, ImportAssetOptions.ForceSynchronousImport);

            var albedoImp = AssetImporter.GetAtPath(AlbedoPath) as TextureImporter;
            if (albedoImp != null)
            {
                albedoImp.sRGBTexture = true;
                albedoImp.mipmapEnabled = true;
                albedoImp.wrapMode = TextureWrapMode.Clamp;
                albedoImp.filterMode = FilterMode.Bilinear;
                albedoImp.maxTextureSize = 2048;
                albedoImp.textureCompression = TextureImporterCompression.CompressedHQ;
                albedoImp.SaveAndReimport();
            }

            var msImp = AssetImporter.GetAtPath(MetalSmoothPath) as TextureImporter;
            if (msImp != null)
            {
                msImp.sRGBTexture = false;
                msImp.mipmapEnabled = true;
                msImp.wrapMode = TextureWrapMode.Clamp;
                msImp.filterMode = FilterMode.Bilinear;
                msImp.maxTextureSize = 2048;
                msImp.textureCompression = TextureImporterCompression.CompressedHQ;
                msImp.SaveAndReimport();
            }
        }

        static Material CreateOrUpdateMaterial()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogError("[OmTouk Boat] Universal Render Pipeline/Lit shader not found.");
                return null;
            }

            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(AlbedoPath);
            Texture2D metalSmooth = AssetDatabase.LoadAssetAtPath<Texture2D>(MetalSmoothPath);

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                mat = new Material(urpLit) { name = "OmTouk_Boat_Main" };
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }
            else
            {
                mat.shader = urpLit;
            }

            mat.SetTexture("_BaseMap", albedo);
            mat.SetTexture("_MainTex", albedo);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_Color", Color.white);
            mat.SetTexture("_MetallicGlossMap", metalSmooth);
            mat.SetFloat("_Metallic", 1.0f);
            mat.SetFloat("_Smoothness", 1.0f);
            mat.SetFloat("_SmoothnessTextureChannel", 0f); // Metallic Alpha
            mat.SetFloat("_SpecularHighlights", 1f);
            mat.SetFloat("_EnvironmentReflections", 1f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");

            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        static void ConfigureFbxImporter(Material mat)
        {
            AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (imp == null) return;

            imp.globalScale = 1f;
            imp.useFileScale = true;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importTangents = ModelImporterTangents.CalculateMikk;
            imp.importAnimation = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.isReadable = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "OmTouk_Boat_Main"), mat);
            imp.SaveAndReimport();
        }

        static GameObject BuildPlayerBoatPrefab(GameObject fbxAsset, Material mat)
        {
            GameObject instance = null;
            try
            {
                instance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
                instance.name = "OmTouk_PlayerBoat";
                instance.transform.position = Vector3.zero;
                instance.transform.rotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;

                // Ensure URP material is assigned on all visual renderers
                foreach (var mr in instance.GetComponentsInChildren<MeshRenderer>(true))
                    mr.sharedMaterial = mat;

                // Remove any prior colliders if rebuilding, then attach the 3 spec BoxColliders on root
                foreach (var oldCol in instance.GetComponents<Collider>())
                    UnityEngine.Object.DestroyImmediate(oldCol);

                AddBoxCollider(instance, new Vector3(0f, 0.02f, 0f), new Vector3(0.66f, 0.30f, 1.60f));     // Main
                AddBoxCollider(instance, new Vector3(0f, 0.02f, 1.05f), new Vector3(0.38f, 0.30f, 0.65f));  // Bow
                AddBoxCollider(instance, new Vector3(0f, 0.02f, -1.05f), new Vector3(0.44f, 0.30f, 0.65f)); // Stern

                // Single Rigidbody on root with explicit centre of mass per Shared Boat Spec
                var rb = instance.GetComponent<Rigidbody>();
                if (rb == null) rb = instance.AddComponent<Rigidbody>();
                rb.mass = 120f;
                rb.linearDamping = 1.2f;
                rb.angularDamping = 3.5f;
                rb.automaticCenterOfMass = false;
                rb.centerOfMass = new Vector3(0f, -0.10f, 0f);
                rb.useGravity = false;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                rb.constraints = RigidbodyConstraints.FreezePositionY
                               | RigidbodyConstraints.FreezeRotationX
                               | RigidbodyConstraints.FreezeRotationZ;

                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
                AssetDatabase.SaveAssets();
                return savedPrefab;
            }
            finally
            {
                if (instance != null) UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        static void AddBoxCollider(GameObject root, Vector3 center, Vector3 size)
        {
            var box = root.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        static bool VerifyBoatAsset(GameObject prefab)
        {
            var sb = new StringBuilder();
            bool ok = true;
            void Check(string label, bool pass, string detail)
            {
                sb.AppendLine($"[{(pass ? "PASS" : "FAIL")}] {label}: {detail}");
                if (!pass) ok = false;
            }

            GameObject inst = null;
            try
            {
                inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.transform.position = Vector3.zero;
                inst.transform.rotation = Quaternion.identity;

                Bounds bodyBounds = new Bounds();
                Bounds fullBounds = new Bounds();
                bool hasBody = false, hasFull = false;
                int visualTris = 0;

                sb.AppendLine("=== Om Touk Boat Unity Import Verification (Shared Spec) ===");
                foreach (Transform child in inst.transform)
                {
                    var mf = child.GetComponent<MeshFilter>();
                    var mr = child.GetComponent<MeshRenderer>();
                    int tris = mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0;
                    if (mf != null && mf.sharedMesh != null)
                    {
                        visualTris += tris;
                        Bounds worldB = TransformMeshBounds(child, mf.sharedMesh.bounds);
                        if (!hasFull) { fullBounds = worldB; hasFull = true; } else fullBounds.Encapsulate(worldB);
                        if (!child.name.StartsWith("Paddle_"))
                        {
                            if (!hasBody) { bodyBounds = worldB; hasBody = true; } else bodyBounds.Encapsulate(worldB);
                        }
                    }

                    string matInfo = mr != null && mr.sharedMaterial != null ? mr.sharedMaterial.shader.name : "none";
                    sb.AppendLine($"  Part {child.name,-16} | pos={child.localPosition:F3} | rot={child.localEulerAngles:F1} | tris={tris,4} | shader={matInfo}");
                }

                Check("Length 3.0 m", Mathf.Abs(bodyBounds.size.z - 3.0f) < 0.03f, $"Z=[{bodyBounds.min.z:F3}, {bodyBounds.max.z:F3}], len={bodyBounds.size.z:F3}m");
                Check("Width 0.7 m", Mathf.Abs(bodyBounds.size.x - 0.70f) < 0.02f, $"X=[{bodyBounds.min.x:F3}, {bodyBounds.max.x:F3}], width={bodyBounds.size.x:F3}m");
                Check("Height 0.4 m (Y in [-0.15, +0.25])", Mathf.Abs(bodyBounds.min.y - (-0.15f)) < 0.01f && Mathf.Abs(bodyBounds.max.y - 0.25f) < 0.01f,
                    $"Y=[{bodyBounds.min.y:F3}, {bodyBounds.max.y:F3}], height={bodyBounds.size.y:F3}m");

                Transform naga = inst.transform.Find("Boat_NagaHead");
                Transform stern = inst.transform.Find("Boat_SternTail");
                Check("Forward is +Z (Naga at +Z, Stern at -Z)", naga != null && stern != null && naga.localPosition.z > 1.0f && stern.localPosition.z < -1.0f,
                    $"Naga Z={naga?.localPosition.z:F2}m, Stern Z={stern?.localPosition.z:F2}m");

                Transform s1 = inst.transform.Find("CrewSeat_01");
                Transform s2 = inst.transform.Find("CrewSeat_02");
                Transform s3 = inst.transform.Find("CrewSeat_03");
                bool seatsOk = s1 != null && s2 != null && s3 != null
                    && Vector3.Distance(s1.localPosition, new Vector3(0f, 0.12f, 0.75f)) < 1e-3f
                    && Vector3.Distance(s2.localPosition, new Vector3(0f, 0.12f, 0f)) < 1e-3f
                    && Vector3.Distance(s3.localPosition, new Vector3(0f, 0.12f, -0.75f)) < 1e-3f
                    && Quaternion.Angle(s1.localRotation, Quaternion.identity) < 0.1f
                    && Quaternion.Angle(s2.localRotation, Quaternion.identity) < 0.1f
                    && Quaternion.Angle(s3.localRotation, Quaternion.identity) < 0.1f;
                Check("CrewAnchors CrewSeat_01..03 exact pos & +Z facing", seatsOk,
                    $"01={s1?.localPosition:F2}, 02={s2?.localPosition:F2}, 03={s3?.localPosition:F2}");

                Transform p1 = inst.transform.Find("Paddle_01_Front");
                Transform p2 = inst.transform.Find("Paddle_02_Mid");
                Transform p3 = inst.transform.Find("Paddle_03_Rear");
                Check("3 separate paddles", p1 != null && p2 != null && p3 != null, "Paddle_01_Front, Paddle_02_Mid, Paddle_03_Rear present");

                var boxes = inst.GetComponents<BoxCollider>();
                bool colOk = boxes.Length == 3
                    && MatchBox(boxes[0], new Vector3(0f, 0.02f, 0f), new Vector3(0.66f, 0.30f, 1.60f))
                    && MatchBox(boxes[1], new Vector3(0f, 0.02f, 1.05f), new Vector3(0.38f, 0.30f, 0.65f))
                    && MatchBox(boxes[2], new Vector3(0f, 0.02f, -1.05f), new Vector3(0.44f, 0.30f, 0.65f));
                Check("3 root BoxColliders (Main, Bow, Stern)", colOk, $"count={boxes.Length}");

                var rbs = inst.GetComponentsInChildren<Rigidbody>(true);
                var rb = inst.GetComponent<Rigidbody>();
                bool rbOk = rbs.Length == 1 && rb != null && !rb.automaticCenterOfMass
                    && Vector3.Distance(rb.centerOfMass, new Vector3(0f, -0.10f, 0f)) < 1e-4f;
                Check("Single root Rigidbody with COM (0, -0.10, 0)", rbOk,
                    $"rbs={rbs.Length}, autoCOM={rb?.automaticCenterOfMass}, COM={rb?.centerOfMass:F2}");

                Check("Moderate stylized low-poly count", visualTris > 800 && visualTris < 6000, $"{visualTris} visual triangles (full bounds with paddles: {fullBounds.size:F3}m)");
                sb.AppendLine(ok ? "VERIFICATION RESULT: PASS" : "VERIFICATION RESULT: FAIL");
                Debug.Log(sb.ToString());
                return ok;
            }
            finally
            {
                if (inst != null) UnityEngine.Object.DestroyImmediate(inst);
            }
        }

        static bool MatchBox(BoxCollider b, Vector3 c, Vector3 s)
        {
            return Vector3.Distance(b.center, c) < 1e-4f && Vector3.Distance(b.size, s) < 1e-4f;
        }

        static Bounds TransformMeshBounds(Transform t, Bounds localBounds)
        {
            Vector3 c = localBounds.center;
            Vector3 e = localBounds.extents;
            Bounds wb = new Bounds(t.TransformPoint(c), Vector3.zero);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        wb.Encapsulate(t.TransformPoint(c + new Vector3(e.x * sx, e.y * sy, e.z * sz)));
            return wb;
        }

        // ====================================================================
        // MULTI-VIEW URP PREVIEW RENDERING (FRONT, SIDE, TOP, 3/4 HERO)
        // ====================================================================

        static void RenderMultiViewPreview(GameObject prefab)
        {
            string previousScenePath = EditorSceneManager.GetActiveScene().path;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("[OmTouk Boat] Preview render cancelled by user.");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject boat = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            boat.transform.position = Vector3.zero;
            boat.transform.rotation = Quaternion.identity;

            // Studio lighting matching Om Touk's warm outdoor URP palette
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.82f, 0.94f);
            RenderSettings.ambientEquatorColor = new Color(0.76f, 0.78f, 0.80f);
            RenderSettings.ambientGroundColor = new Color(0.45f, 0.42f, 0.38f);
            RenderSettings.ambientIntensity = 1.05f;

            var keyLightGO = new GameObject("KeyLight");
            var keyLight = keyLightGO.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1.0f, 0.96f, 0.88f);
            keyLight.intensity = 1.35f;
            keyLight.shadows = LightShadows.Soft;
            keyLightGO.transform.rotation = Quaternion.Euler(48f, -38f, 0f);

            var fillLightGO = new GameObject("FillLight");
            var fillLight = fillLightGO.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.74f, 0.86f, 1.0f);
            fillLight.intensity = 0.55f;
            fillLightGO.transform.rotation = Quaternion.Euler(35f, 145f, 0f);

            var camGO = new GameObject("PreviewCamera");
            var cam = camGO.AddComponent<Camera>();
            camGO.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.91f, 0.94f, 0.96f, 1f);
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 50f;

            const int pw = 1200, ph = 800;

            // 1. FRONT VIEW (+Z bow facing camera)
            cam.orthographic = true;
            cam.orthographicSize = 0.38f;
            camGO.transform.position = new Vector3(0f, 0.05f, 4.0f);
            camGO.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            Texture2D frontTex = CapturePanel(cam, pw, ph);

            // 2. SIDE VIEW (Starboard +X facing camera, +Z bow to the right)
            cam.orthographic = true;
            cam.orthographicSize = 1.00f;
            camGO.transform.position = new Vector3(4.0f, 0.05f, 0f);
            camGO.transform.rotation = Quaternion.LookRotation(Vector3.left, Vector3.up);
            Texture2D sideTex = CapturePanel(cam, pw, ph);

            // 3. TOP VIEW (+Y looking down, +Z bow to the right for alignment with Side View!)
            cam.orthographic = true;
            cam.orthographicSize = 1.00f;
            camGO.transform.position = new Vector3(0f, 4.0f, 0f);
            camGO.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.left);
            Texture2D topTex = CapturePanel(cam, pw, ph);

            // 4. 3/4 PERSPECTIVE VIEW (Front-Starboard elevated hero angle)
            cam.orthographic = false;
            cam.fieldOfView = 30f;
            Vector3 pPos = new Vector3(2.45f, 1.28f, 2.55f);
            camGO.transform.position = pPos;
            camGO.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0.04f, 0.08f) - pPos, Vector3.up);
            Texture2D perspTex = CapturePanel(cam, pw, ph);

            // Composite into 2400x1600 quad-view PNG with borders, waterline guides & crisp labels
            var composite = new Texture2D(pw * 2, ph * 2, TextureFormat.RGB24, false);
            CopyPanel(composite, frontTex, 0, ph);     // Top-Left
            CopyPanel(composite, sideTex, pw, ph);     // Top-Right
            CopyPanel(composite, topTex, 0, 0);        // Bottom-Left
            CopyPanel(composite, perspTex, pw, 0);     // Bottom-Right

            // Subtle waterline indicator line (Y=0) on Front & Side panels
            DrawHorizontalLine(composite, 40, pw - 40, ph + ph / 2 - Mathf.RoundToInt(0.05f / 0.76f * ph), new Color(0.15f, 0.62f, 0.72f, 0.65f));
            DrawHorizontalLine(composite, pw + 40, pw * 2 - 40, ph + ph / 2 - Mathf.RoundToInt(0.05f / 2.00f * ph), new Color(0.15f, 0.62f, 0.72f, 0.65f));

            // Panel divider borders
            Color border = new Color(0.72f, 0.77f, 0.82f);
            DrawRect(composite, pw - 2, 0, 4, ph * 2, border);
            DrawRect(composite, 0, ph - 2, pw * 2, 4, border);

            // Crisp bitmap text headers
            Color labelBg = new Color(0.13f, 0.16f, 0.21f, 0.90f);
            Color labelFg = new Color(0.98f, 0.94f, 0.82f);
            DrawLabel(composite, 24, ph * 2 - 64, "FRONT VIEW (+Z BOW)", labelBg, labelFg, 3);
            DrawLabel(composite, pw + 24, ph * 2 - 64, "SIDE VIEW (3.00M X 0.40M)", labelBg, labelFg, 3);
            DrawLabel(composite, 24, ph - 64, "TOP VIEW (3.00M X 0.70M - 3 SEATS)", labelBg, labelFg, 3);
            DrawLabel(composite, pw + 24, ph - 64, "3/4 PERSPECTIVE (UNITY URP)", labelBg, labelFg, 3);

            composite.Apply();
            File.WriteAllBytes(PreviewPath, composite.EncodeToPNG());

            UnityEngine.Object.DestroyImmediate(frontTex);
            UnityEngine.Object.DestroyImmediate(sideTex);
            UnityEngine.Object.DestroyImmediate(topTex);
            UnityEngine.Object.DestroyImmediate(perspTex);
            UnityEngine.Object.DestroyImmediate(composite);
            Debug.Log("[OmTouk Boat] Multi-view preview saved to " + PreviewPath);

            if (!Application.isBatchMode && !string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath))
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
        }

        static Texture2D CapturePanel(Camera cam, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);
            return tex;
        }

        static void CopyPanel(Texture2D dst, Texture2D src, int xOff, int yOff)
        {
            dst.SetPixels(xOff, yOff, src.width, src.height, src.GetPixels());
        }

        static void DrawRect(Texture2D tex, int x, int y, int w, int h, Color c)
        {
            int x0 = Mathf.Clamp(x, 0, tex.width), x1 = Mathf.Clamp(x + w, 0, tex.width);
            int y0 = Mathf.Clamp(y, 0, tex.height), y1 = Mathf.Clamp(y + h, 0, tex.height);
            for (int py = y0; py < y1; py++)
                for (int px = x0; px < x1; px++)
                    tex.SetPixel(px, py, c);
        }

        static void DrawHorizontalLine(Texture2D tex, int x0, int x1, int y, Color c)
        {
            if (y < 1 || y >= tex.height - 1) return;
            for (int px = Mathf.Max(0, x0); px < Mathf.Min(tex.width, x1); px++)
            {
                if ((px / 12) % 2 == 0)
                {
                    tex.SetPixel(px, y, Color.Lerp(tex.GetPixel(px, y), c, c.a));
                    tex.SetPixel(px, y + 1, Color.Lerp(tex.GetPixel(px, y + 1), c, c.a));
                }
            }
        }

        // Minimal 5x7 uppercase bitmap font for clean self-contained preview labels
        static void DrawLabel(Texture2D tex, int x, int y, string text, Color bg, Color fg, int scale)
        {
            int padX = 12, padY = 8;
            int w = text.Length * 6 * scale + padX * 2;
            int h = 7 * scale + padY * 2;
            DrawRect(tex, x, y, w, h, bg);
            int cx = x + padX;
            int cy = y + padY;
            foreach (char ch in text)
            {
                byte[] glyph = GetGlyph(ch);
                for (int row = 0; row < 7; row++)
                {
                    byte bits = glyph[row];
                    for (int col = 0; col < 5; col++)
                    {
                        if ((bits & (1 << (4 - col))) != 0)
                            DrawRect(tex, cx + col * scale, cy + (6 - row) * scale, scale, scale, fg);
                    }
                }
                cx += 6 * scale;
            }
        }

        static byte[] GetGlyph(char ch) => ch switch
        {
            'A' => new byte[] { 0b01110, 0b10001, 0b10001, 0b11111, 0b10001, 0b10001, 0b10001 },
            'B' => new byte[] { 0b11110, 0b10001, 0b10001, 0b11110, 0b10001, 0b10001, 0b11110 },
            'C' => new byte[] { 0b01110, 0b10001, 0b10000, 0b10000, 0b10000, 0b10001, 0b01110 },
            'D' => new byte[] { 0b11100, 0b10010, 0b10001, 0b10001, 0b10001, 0b10010, 0b11100 },
            'E' => new byte[] { 0b11111, 0b10000, 0b10000, 0b11110, 0b10000, 0b10000, 0b11111 },
            'F' => new byte[] { 0b11111, 0b10000, 0b10000, 0b11110, 0b10000, 0b10000, 0b10000 },
            'I' => new byte[] { 0b11111, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100, 0b11111 },
            'M' => new byte[] { 0b10001, 0b11011, 0b10101, 0b10101, 0b10001, 0b10001, 0b10001 },
            'N' => new byte[] { 0b10001, 0b11001, 0b10101, 0b10011, 0b10001, 0b10001, 0b10001 },
            'O' => new byte[] { 0b01110, 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b01110 },
            'P' => new byte[] { 0b11110, 0b10001, 0b10001, 0b11110, 0b10000, 0b10000, 0b10000 },
            'R' => new byte[] { 0b11110, 0b10001, 0b10001, 0b11110, 0b10100, 0b10010, 0b10001 },
            'S' => new byte[] { 0b01111, 0b10000, 0b10000, 0b01110, 0b00001, 0b00001, 0b11110 },
            'T' => new byte[] { 0b11111, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100 },
            'U' => new byte[] { 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b01110 },
            'V' => new byte[] { 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b01010, 0b00100 },
            'W' => new byte[] { 0b10001, 0b10001, 0b10001, 0b10101, 0b10101, 0b11011, 0b10001 },
            'X' => new byte[] { 0b10001, 0b10001, 0b01010, 0b00100, 0b01010, 0b10001, 0b10001 },
            'Y' => new byte[] { 0b10001, 0b10001, 0b01010, 0b00100, 0b00100, 0b00100, 0b00100 },
            'Z' => new byte[] { 0b11111, 0b00001, 0b00010, 0b00100, 0b01000, 0b10000, 0b11111 },
            '0' => new byte[] { 0b01110, 0b10001, 0b10011, 0b10101, 0b11001, 0b10001, 0b01110 },
            '3' => new byte[] { 0b11110, 0b00001, 0b00001, 0b01110, 0b00001, 0b00001, 0b11110 },
            '4' => new byte[] { 0b00010, 0b00110, 0b01010, 0b10010, 0b11111, 0b00010, 0b00010 },
            '7' => new byte[] { 0b11111, 0b00001, 0b00010, 0b00100, 0b01000, 0b01000, 0b01000 },
            '.' => new byte[] { 0b00000, 0b00000, 0b00000, 0b00000, 0b00000, 0b01100, 0b01100 },
            '-' => new byte[] { 0b00000, 0b00000, 0b00000, 0b11111, 0b00000, 0b00000, 0b00000 },
            '+' => new byte[] { 0b00000, 0b00100, 0b00100, 0b11111, 0b00100, 0b00100, 0b00000 },
            '/' => new byte[] { 0b00001, 0b00010, 0b00010, 0b00100, 0b01000, 0b01000, 0b10000 },
            '(' => new byte[] { 0b00010, 0b00100, 0b01000, 0b01000, 0b01000, 0b00100, 0b00010 },
            ')' => new byte[] { 0b01000, 0b00100, 0b00010, 0b00010, 0b00010, 0b00100, 0b01000 },
            _   => new byte[] { 0, 0, 0, 0, 0, 0, 0 },
        };
    }
}
