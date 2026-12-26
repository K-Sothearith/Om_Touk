using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using OmTouk.Gameplay;

namespace OmTouk.BoatEditor
{
    /// <summary>
    /// Builds reusable URP crew materials, a procedural boat surface normal map,
    /// the reusable OmTouk_CrewRower.prefab, and attaches 3 synchronized Mini Chibi
    /// rowers + OmToukBoatCrewRig to OmTouk_PlayerBoat.prefab (inherited by AI variants)
    /// WITHOUT changing boat dimensions, seats, colliders, or Rigidbody setup.
    ///
    /// Menu: Om Touk / Boat / Setup Crew, Surface Details & Feedback
    /// </summary>
    [InitializeOnLoad]
    public static class OmToukBoatCrewSetup
    {
        const string MiniChibiPrefabPath = "Assets/Mini Chibi Free Demo/Prefabs/mini chibi kid animations.prefab";
        const string MiniChibiTexPath = "Assets/Mini Chibi Free Demo/Materials/mini_chibi_texture_256.png";

        const string BoatAlbedoPath = "Assets/OmTouk/Models/Boat/Textures/OmTouk_Boat_Albedo.png";
        const string BoatNormalPath = "Assets/OmTouk/Models/Boat/Textures/OmTouk_Boat_Normal.png";
        const string BoatMatPath = "Assets/OmTouk/Materials/OmTouk_Boat_Main.mat";

        const string CrewMatBasePath = "Assets/OmTouk/Materials/OmTouk_Crew_Base.mat";
        const string CrewMatCapPath = "Assets/OmTouk/Materials/OmTouk_Crew_Cap.mat";
        const string CrewPrefabPath = "Assets/OmTouk/Prefabs/OmTouk_CrewRower.prefab";
        const string PlayerBoatPrefabPath = "Assets/OmTouk/Prefabs/OmTouk_PlayerBoat.prefab";
        const string AiBoatPrefabPath = "Assets/OmTouk/Prefabs/OmTouk_AiBoat.prefab";

        static readonly string[] SeatNames = { "CrewSeat_01", "CrewSeat_02", "CrewSeat_03" };
        static readonly string[] PaddleNames = { "Paddle_01_Front", "Paddle_02_Mid", "Paddle_03_Rear" };
        static readonly int[] PaddleSides = { +1, -1, +1 };

        // Seated Mini Chibi transform relative to each CrewSeat cushion top (local Y = 0).
        static readonly Vector3 CrewLocalPosition = new Vector3(0f, -0.092f, -0.015f);
        const float CrewLocalScale = 0.50f;

        static OmToukBoatCrewSetup()
        {
            EditorApplication.delayCall += AutoSetupIfMissing;
        }

        static void AutoSetupIfMissing()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(MiniChibiPrefabPath) || !File.Exists(PlayerBoatPrefabPath)) return;

            GameObject boatPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerBoatPrefabPath);
            if (boatPrefab != null && boatPrefab.GetComponent<OmToukBoatCrewRig>() != null
                && File.Exists(CrewPrefabPath) && File.Exists(BoatNormalPath))
            {
                return;
            }

            RunSetup(interactive: false);
        }

        [MenuItem("Om Touk/Boat/Setup Crew, Surface Details & Feedback")]
        public static void SetupMenu()
        {
            RunSetup(interactive: true);
        }

        public static void SetupBatch()
        {
            bool ok = RunSetup(interactive: false);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool RunSetup(bool interactive)
        {
            try
            {
                EnsureFolder("Assets/OmTouk/Materials");
                EnsureFolder("Assets/OmTouk/Prefabs");

                // 1. Improve boat surface detail with a Sobel normal map derived from existing albedo.
                Texture2D normalTex = GenerateBoatNormalMap();
                ApplyNormalMapToBoatMaterial(normalTex);

                // 2. Build reusable URP Lit materials for Mini Chibi crew (fixes pink Built-in shaders).
                Material crewBaseMat = CreateOrUpdateCrewMaterial(CrewMatBasePath, "OmTouk_Crew_Base", Color.white, smoothness: 0.22f, metallic: 0f);
                Material crewCapMat = CreateOrUpdateCrewMaterial(CrewMatCapPath, "OmTouk_Crew_Cap", new Color(0.95f, 0.78f, 0.30f, 1f), smoothness: 0.28f, metallic: 0.08f);
                if (crewBaseMat == null || crewCapMat == null)
                {
                    Debug.LogError("[OmTouk Crew] Failed to create URP crew materials.");
                    return false;
                }

                // 3. Build reusable CrewRower prefab with URP materials, zero colliders/Rigidbodies.
                GameObject crewPrefab = BuildCrewRowerPrefab(crewBaseMat, crewCapMat);
                if (crewPrefab == null) return false;

                // 4. Attach 3 seated crew + OmToukBoatCrewRig onto OmTouk_PlayerBoat.prefab (preserving GUID & spec).
                bool attached = AttachCrewToPlayerBoatPrefab(crewPrefab);
                if (!attached) return false;

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                // 5. Verify all acceptance criteria on both Player and AI boat prefabs.
                bool verified = VerifyAll();
                if (interactive && verified)
                {
                    Debug.Log("[OmTouk Crew] Crew setup, URP materials, surface normal map, and verification complete.");
                }
                return verified;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                return false;
            }
        }

        static Texture2D GenerateBoatNormalMap()
        {
            if (!File.Exists(BoatAlbedoPath)) return null;

            byte[] pngBytes = File.ReadAllBytes(BoatAlbedoPath);
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!src.LoadImage(pngBytes))
            {
                UnityEngine.Object.DestroyImmediate(src);
                return null;
            }

            int w = src.width;
            int h = src.height;
            Color32[] pixels = src.GetPixels32();
            float[] lum = new float[w * h];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 p = pixels[i];
                lum[i] = (0.299f * p.r + 0.587f * p.g + 0.114f * p.b) / 255f;
            }

            Texture2D norm = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] outPx = new Color32[w * h];
            const float strength = 2.6f;

            for (int y = 0; y < h; y++)
            {
                int ym = Mathf.Max(0, y - 1);
                int yp = Mathf.Min(h - 1, y + 1);
                for (int x = 0; x < w; x++)
                {
                    int xm = Mathf.Max(0, x - 1);
                    int xp = Mathf.Min(w - 1, x + 1);

                    float tl = lum[yp * w + xm];
                    float tc = lum[yp * w + x];
                    float tr = lum[yp * w + xp];
                    float ml = lum[y * w + xm];
                    float mr = lum[y * w + xp];
                    float bl = lum[ym * w + xm];
                    float bc = lum[ym * w + x];
                    float br = lum[ym * w + xp];

                    float dx = (tr + 2f * mr + br) - (tl + 2f * ml + bl);
                    float dy = (tl + 2f * tc + tr) - (bl + 2f * bc + br);

                    Vector3 n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                    outPx[y * w + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f), 0, 255),
                        255);
                }
            }

            norm.SetPixels32(outPx);
            norm.Apply();
            File.WriteAllBytes(BoatNormalPath, norm.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(src);
            UnityEngine.Object.DestroyImmediate(norm);

            AssetDatabase.ImportAsset(BoatNormalPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter imp = AssetImporter.GetAtPath(BoatNormalPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.NormalMap;
                imp.sRGBTexture = false;
                imp.mipmapEnabled = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.filterMode = FilterMode.Bilinear;
                imp.maxTextureSize = 2048;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(BoatNormalPath);
        }

        static void ApplyNormalMapToBoatMaterial(Texture2D normalTex)
        {
            Material boatMat = AssetDatabase.LoadAssetAtPath<Material>(BoatMatPath);
            if (boatMat == null || normalTex == null) return;

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit != null) boatMat.shader = urpLit;

            boatMat.SetTexture("_BumpMap", normalTex);
            boatMat.SetFloat("_BumpScale", 0.52f);
            boatMat.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(boatMat);
        }

        static Material CreateOrUpdateCrewMaterial(string matPath, string name, Color baseColor, float smoothness, float metallic)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogError("[OmTouk Crew] Universal Render Pipeline/Lit shader not found.");
                return null;
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(MiniChibiTexPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(urpLit) { name = name };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = urpLit;
            }

            mat.SetTexture("_BaseMap", tex);
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_Color", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_SpecularHighlights", 1f);
            mat.SetFloat("_EnvironmentReflections", 1f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static GameObject BuildCrewRowerPrefab(Material baseMat, Material capMat)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(MiniChibiPrefabPath);
            if (source == null)
            {
                Debug.LogError("[OmTouk Crew] Could not load Mini Chibi prefab at " + MiniChibiPrefabPath);
                return null;
            }

            GameObject instance = UnityEngine.Object.Instantiate(source);
            try
            {
                instance.name = "OmTouk_CrewRower";
                instance.transform.position = Vector3.zero;
                instance.transform.rotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;

                // Disable Animator so procedural synchronized rowing drives the rig cleanly with zero idle overhead.
                foreach (Animator anim in instance.GetComponentsInChildren<Animator>(true))
                {
                    anim.applyRootMotion = false;
                    anim.enabled = false;
                }

                // Guarantee zero physics interference.
                foreach (Collider col in instance.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(col);
                foreach (Rigidbody rb in instance.GetComponentsInChildren<Rigidbody>(true))
                    UnityEngine.Object.DestroyImmediate(rb);

                // Assign URP Lit materials consistently (no pink Built-in shaders).
                foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
                {
                    int slotCount = r.sharedMaterials.Length;
                    Material[] mats = new Material[Mathf.Max(1, slotCount)];
                    bool isCap = string.Equals(r.gameObject.name, "cap", StringComparison.OrdinalIgnoreCase);
                    for (int i = 0; i < mats.Length; i++)
                    {
                        mats[i] = isCap && i == 0 ? capMat : baseMat;
                    }
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    r.receiveShadows = true;
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, CrewPrefabPath);
                return saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        static bool AttachCrewToPlayerBoatPrefab(GameObject crewPrefab)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerBoatPrefabPath);
            if (root == null)
            {
                Debug.LogError("[OmTouk Crew] Failed to load prefab contents for " + PlayerBoatPrefabPath);
                return false;
            }

            try
            {
                var bindings = new OmToukBoatCrewRig.CrewSeatBinding[SeatNames.Length];
                for (int i = 0; i < SeatNames.Length; i++)
                {
                    Transform seat = root.transform.Find(SeatNames[i]);
                    Transform paddle = root.transform.Find(PaddleNames[i]);
                    if (seat == null || paddle == null)
                    {
                        Debug.LogError($"[OmTouk Crew] Missing {SeatNames[i]} or {PaddleNames[i]} on {PlayerBoatPrefabPath}");
                        return false;
                    }

                    // Replace any previous rower instance cleanly (idempotent).
                    string rowerName = $"CrewRower_0{i + 1}";
                    Transform existing = seat.Find(rowerName);
                    if (existing != null)
                        UnityEngine.Object.DestroyImmediate(existing.gameObject);

                    GameObject rower = (GameObject)PrefabUtility.InstantiatePrefab(crewPrefab, seat);
                    rower.name = rowerName;
                    rower.transform.localPosition = CrewLocalPosition;
                    rower.transform.localRotation = Quaternion.identity;
                    rower.transform.localScale = Vector3.one * CrewLocalScale;

                    bindings[i] = new OmToukBoatCrewRig.CrewSeatBinding
                    {
                        label = rowerName,
                        seatAnchor = seat,
                        crewRoot = rower.transform,
                        paddle = paddle,
                        side = PaddleSides[i]
                    };
                }

                OmToukBoatCrewRig rig = root.GetComponent<OmToukBoatCrewRig>();
                if (rig == null) rig = root.AddComponent<OmToukBoatCrewRig>();
                rig.ConfigureBindings(bindings);

                PrefabUtility.SaveAsPrefabAsset(root, PlayerBoatPrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static bool VerifyAll()
        {
            var sb = new StringBuilder();
            bool ok = true;
            void Check(string label, bool pass, string detail)
            {
                sb.AppendLine($"[{(pass ? "PASS" : "FAIL")}] {label}: {detail}");
                if (!pass) ok = false;
            }

            sb.AppendLine("=== Om Touk Crew & Surface Verification ===");
            Check("Reusable Crew Prefab exists", AssetDatabase.LoadAssetAtPath<GameObject>(CrewPrefabPath) != null, CrewPrefabPath);
            Check("Boat normal map generated", AssetDatabase.LoadAssetAtPath<Texture2D>(BoatNormalPath) != null, BoatNormalPath);

            CheckBoatPrefab(PlayerBoatPrefabPath, Check);
            CheckBoatPrefab(AiBoatPrefabPath, Check);

            sb.AppendLine(ok ? "RESULT: ALL ACCEPTANCE CHECKS PASSED" : "RESULT: FAILURES PRESENT");
            Debug.Log(sb.ToString());
            return ok;
        }

        static void CheckBoatPrefab(string path, Action<string, bool, string> check)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                check($"{path} loaded", false, "missing prefab");
                return;
            }

            string label = Path.GetFileNameWithoutExtension(path);
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                inst.transform.localScale = Vector3.one;

                OmToukBoatCrewRig rig = inst.GetComponent<OmToukBoatCrewRig>();
                int visibleCrew = rig != null ? rig.CountVisibleCrew() : 0;
                check($"{label}: 3 crew visible & wired", visibleCrew == 3, $"visibleCrew={visibleCrew}");

                int rootCols = inst.GetComponents<BoxCollider>().Length;
                int childCols = 0;
                foreach (Collider c in inst.GetComponentsInChildren<Collider>(true))
                {
                    if (c.gameObject != inst) childCols++;
                }
                check($"{label}: collisions unaltered (3 root BoxColliders, 0 child colliders)",
                    rootCols == 3 && childCols == 0, $"rootBoxColliders={rootCols}, childColliders={childCols}");

                int rbs = inst.GetComponentsInChildren<Rigidbody>(true).Length;
                check($"{label}: single root Rigidbody", rbs == 1, $"rigidbodies={rbs}");

                bool allUrp = true;
                string badShader = string.Empty;
                foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (Material m in r.sharedMaterials)
                    {
                        if (m == null || m.shader == null || !m.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal))
                        {
                            allUrp = false;
                            badShader = m?.shader?.name ?? "null";
                        }
                    }
                }
                check($"{label}: all renderers use URP shaders", allUrp, allUrp ? "consistent URP/Lit" : $"bad={badShader}");

                // Verify hull bounds remain 3.0 x 0.70 x 0.40 m (excluding paddles & crew).
                Bounds hullBounds = new Bounds();
                bool hasBounds = false;
                foreach (Transform child in inst.transform)
                {
                    if (child.name.StartsWith("Paddle_")) continue;
                    MeshFilter mf = child.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    Bounds b = TransformBounds(child, mf.sharedMesh.bounds);
                    if (!hasBounds) { hullBounds = b; hasBounds = true; } else hullBounds.Encapsulate(b);
                }
                bool dimsOk = hasBounds
                    && Mathf.Abs(hullBounds.size.z - 3.0f) < 0.04f
                    && Mathf.Abs(hullBounds.size.x - 0.70f) < 0.03f
                    && Mathf.Abs(hullBounds.size.y - 0.40f) < 0.02f;
                check($"{label}: hull dimensions unchanged (3.00 x 0.70 x 0.40m)", dimsOk, $"size={hullBounds.size:F3}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(inst);
            }
        }

        static Bounds TransformBounds(Transform t, Bounds localBounds)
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

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
