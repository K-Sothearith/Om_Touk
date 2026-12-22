using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using OmTouk.Gameplay;
using OmTouk.World;

namespace OmTouk.GameplayEditor
{
    public static class OmToukCoinSetup
    {
        const string ScenePath = "Assets/Scenes/OmTouk.unity";
        const string CoinModelFolder = "Assets/OmTouk/Models/Coin";
        const string CoinMeshPath = CoinModelFolder + "/OmTouk_PlaceholderCoin.asset";
        const string MaterialFolder = "Assets/OmTouk/Materials";
        const string CoinGoldMatPath = MaterialFolder + "/OmTouk_CoinGold.mat";
        const string CoinInnerMatPath = MaterialFolder + "/OmTouk_CoinGoldInner.mat";
        const string UiFolder = "Assets/OmTouk/UI";
        const string CoinIconPath = UiFolder + "/OmTouk_CoinIcon.png";
        const string PrefabFolder = "Assets/OmTouk/Prefabs";
        const string CoinPrefabPath = PrefabFolder + "/OmTouk_Coin.prefab";

        const int ClusterCount = 12;
        const int CoinsPerCluster = 3;
        const float CoinSpacingMeters = 18f;
        const float HeightAboveWater = 1.35f;

        [MenuItem("Om Touk/Coins/Setup Coins & HUD In Scene")]
        public static void SetupInSceneMenu()
        {
            if (!SetupScene())
            {
                Debug.LogError("[OmTouk] Failed to set up coins and HUD in scene.");
            }
        }

        public static void SetupInSceneBatch()
        {
            bool ok = SetupScene();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        [MenuItem("Om Touk/Coins/Swap Visual With Selected Asset")]
        public static void SwapCoinVisualMenu()
        {
            GameObject selected = Selection.activeGameObject;
            if (selected == null)
            {
                Debug.LogWarning("[OmTouk] Select a coin prefab or FBX model in the Project window first.");
                return;
            }

            if (!AssetDatabase.Contains(selected))
            {
                Debug.LogWarning("[OmTouk] Selected object must be a Project asset (prefab or model).");
                return;
            }

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(CoinPrefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError("[OmTouk] Could not load " + CoinPrefabPath);
                return;
            }

            try
            {
                Transform oldVisual = prefabRoot.transform.Find("CoinVisual");
                if (oldVisual != null)
                {
                    Object.DestroyImmediate(oldVisual.gameObject);
                }

                GameObject newVisual = PrefabUtility.InstantiatePrefab(selected, prefabRoot.transform) as GameObject;
                if (newVisual == null)
                {
                    newVisual = Object.Instantiate(selected, prefabRoot.transform);
                }

                newVisual.name = "CoinVisual";
                newVisual.transform.localPosition = Vector3.zero;
                newVisual.transform.localRotation = Quaternion.identity;

                Collider[] visualColliders = newVisual.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < visualColliders.Length; i++)
                {
                    Object.DestroyImmediate(visualColliders[i]);
                }

                NormalizeVisualSize(newVisual, targetDiameter: 1.7f);

                CoinCollectible collectible = prefabRoot.GetComponent<CoinCollectible>();
                if (collectible != null)
                {
                    SerializedObject so = new SerializedObject(collectible);
                    SerializedProperty visProp = so.FindProperty("visualTransform");
                    if (visProp != null)
                    {
                        visProp.objectReferenceValue = newVisual.transform;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, CoinPrefabPath);
                Debug.Log($"[OmTouk] Swapped coin visual in {CoinPrefabPath} to '{selected.name}'.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        [MenuItem("Om Touk/Coins/Verify Coins & HUD")]
        public static void VerifyMenu()
        {
            RunVerification(batch: false);
        }

        public static void VerifyBatch()
        {
            RunVerification(batch: true);
        }

        public static bool SetupScene()
        {
            EnsureFolder(CoinModelFolder);
            EnsureFolder(MaterialFolder);
            EnsureFolder(UiFolder);
            EnsureFolder(PrefabFolder);

            Sprite coinIcon = CreateOrLoadCoinIconSprite(CoinIconPath);
            Material goldMat = GetOrCreateGoldMaterial(CoinGoldMatPath, new Color(1.0f, 0.78f, 0.16f), 0.85f, 0.72f);
            Material innerMat = GetOrCreateGoldMaterial(CoinInnerMatPath, new Color(0.90f, 0.60f, 0.08f), 0.88f, 0.62f);
            Mesh coinMesh = CreateOrLoadPlaceholderCoinMesh(CoinMeshPath);
            GameObject coinPrefab = CreateOrUpdateCoinPrefab(coinMesh, goldMat, innerMat);

            if (coinIcon == null || coinPrefab == null)
            {
                Debug.LogError("[OmTouk] Failed to generate coin icon or prefab.");
                return false;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[OmTouk] Could not open scene: " + ScenePath);
                return false;
            }

            RaceManager raceManager = Object.FindFirstObjectByType<RaceManager>();
            RaceCountdownFinishUI raceUi = Object.FindFirstObjectByType<RaceCountdownFinishUI>();
            Player_controller playerBoat = Object.FindFirstObjectByType<Player_controller>();
            RiverEnvironment riverEnv = Object.FindFirstObjectByType<RiverEnvironment>();

            if (raceManager == null || raceUi == null || playerBoat == null || riverEnv == null)
            {
                Debug.LogError("[OmTouk] Missing core race/scene components in " + ScenePath);
                return false;
            }

            GameObject oldManager = GameObject.Find("CoinManager");
            if (oldManager != null) Object.DestroyImmediate(oldManager);

            GameObject managerGo = new GameObject("CoinManager");
            CoinManager coinManager = managerGo.AddComponent<CoinManager>();
            coinManager.raceManager = raceManager;
            coinManager.targetBoat = playerBoat;
            coinManager.raceUi = raceUi;
            raceManager.coinManager = coinManager;

            GameObject oldCoinsRoot = GameObject.Find("Course Coins");
            if (oldCoinsRoot != null) Object.DestroyImmediate(oldCoinsRoot);

            GameObject coinsRoot = new GameObject("Course Coins");
            GameObject envRoot = GameObject.Find("Environment");
            if (envRoot != null)
            {
                coinsRoot.transform.SetParent(envRoot.transform, false);
            }
            coinManager.coinsRoot = coinsRoot.transform;

            int placed = PlaceCoinsAlongRiver(coinsRoot.transform, coinPrefab, coinManager, riverEnv, raceManager);

            raceUi.coinManager = coinManager;
            raceUi.coinIconSprite = coinIcon;
            RebuildHudWithCoinCounter(raceUi, raceManager, coinManager);

            coinManager.CacheCoins();
            raceUi.UpdateCoinDisplay(0, coinManager.TotalCoins);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[OmTouk] Placed {placed} coins, wired CoinManager & CoinCounterPanel in {ScenePath}");
            return saved;
        }

        static void RebuildHudWithCoinCounter(RaceCountdownFinishUI raceUi, RaceManager raceManager, CoinManager coinManager)
        {
            Canvas canvas = raceUi.GetComponentInChildren<Canvas>(true);
            if (canvas != null)
            {
                for (int i = canvas.transform.childCount - 1; i >= 0; i--)
                {
                    Object.DestroyImmediate(canvas.transform.GetChild(i).gameObject);
                }
            }

            raceUi.countdownRoot = null;
            raceUi.finishPanelRoot = null;
            raceUi.pausePanelRoot = null;
            raceUi.telemetryPanelRoot = null;
            raceUi.coinPanelRoot = null;
            raceUi.coinIconImage = null;
            raceUi.coinIconRect = null;
            raceUi.coinCountText = null;
            raceUi.progressPanelRoot = null;
            raceUi.timerClockText = null;
            raceUi.restartButton = null;
            raceUi.resumeButton = null;
            raceUi.pauseRestartButton = null;
            raceUi.inputHintsRow = null;
            raceUi.BuildUiIfNeeded();

            raceManager.raceUi = raceUi;
            raceManager.CacheCourseSplineMetrics();
            raceUi.UpdateProgressDisplay(0f, 0f, raceManager.CourseLengthMeters);
            raceUi.HideFinishPanel();
            raceUi.HidePausePanel();
            raceUi.UpdateCountdownDisplay(RaceState.Countdown, 3, false);
            raceUi.UpdateTimerDisplay(RaceState.Countdown, 0f, 0f);
            raceUi.UpdateInputHints(RaceState.Countdown);
            raceUi.UpdateBoatTelemetry();
            raceUi.UpdateCoinDisplay(0, coinManager != null ? coinManager.TotalCoins : 0);
        }

        static int PlaceCoinsAlongRiver(
            Transform parent,
            GameObject coinPrefab,
            CoinManager coinManager,
            RiverEnvironment riverEnv,
            RaceManager raceManager)
        {
            if (riverEnv == null || riverEnv.riverSpline == null || riverEnv.riverSpline.Splines.Count == 0)
            {
                return 0;
            }

            SplineContainer container = riverEnv.riverSpline;
            Spline spline = container.Splines[0];
            float splineLength = Mathf.Max(1f, spline.GetLength());

            Vector3 startPos = raceManager.playerBoat != null
                ? raceManager.playerBoat.transform.position
                : new Vector3(0f, 0f, 17f);
            Vector3 finishPos = raceManager.finishLine != null
                ? raceManager.finishLine.transform.position
                : new Vector3(43f, 0f, 3803f);

            float startDist = ProjectWorldPointToSplineMeters(container, spline, splineLength, startPos);
            float finishDist = ProjectWorldPointToSplineMeters(container, spline, splineLength, finishPos);
            if (finishDist <= startDist + 100f)
            {
                startDist = 0f;
                finishDist = splineLength;
            }

            float minDist = startDist + 75f;
            float maxDist = finishDist - 140f;
            float waterY = riverEnv.waterLevel;

            List<Vector3> obstaclePositions = CollectObstaclePositions();
            float[] lateralPattern = { 0f, -8.5f, 8.5f, 0f, 7.5f, -7.5f, -10f, 0f, 10f, -6f, 6f, 0f };

            int coinIndex = 0;
            for (int c = 0; c < ClusterCount; c++)
            {
                float clusterT = ClusterCount > 1 ? c / (float)(ClusterCount - 1) : 0.5f;
                float clusterBaseDist = Mathf.Lerp(minDist, maxDist, clusterT);
                float lateral = lateralPattern[c % lateralPattern.Length];

                for (int k = 0; k < CoinsPerCluster; k++)
                {
                    float d = Mathf.Clamp(clusterBaseDist + (k - 1) * CoinSpacingMeters, minDist, maxDist);
                    float normT = spline.ConvertIndexUnit(d, PathIndexUnit.Distance, PathIndexUnit.Normalized);
                    spline.Evaluate(normT, out float3 localP, out float3 localTan, out _);

                    Vector3 worldP = container.transform.TransformPoint((Vector3)localP);
                    Vector3 worldForward = container.transform.TransformDirection((Vector3)localTan).normalized;
                    Vector3 worldRight = Vector3.Cross(Vector3.up, worldForward).normalized;

                    Vector3 chosenPos = new Vector3(worldP.x, waterY + HeightAboveWater, worldP.z) + worldRight * lateral;
                    chosenPos = NudgeAwayFromObstacles(chosenPos, new Vector3(worldP.x, waterY + HeightAboveWater, worldP.z), worldRight, obstaclePositions);

                    GameObject instance = PrefabUtility.InstantiatePrefab(coinPrefab, parent) as GameObject;
                    if (instance == null) continue;

                    coinIndex++;
                    instance.name = $"Coin_{coinIndex:00}";
                    instance.transform.position = chosenPos;
                    instance.transform.rotation = Quaternion.LookRotation(worldForward, Vector3.up);

                    CoinCollectible collectible = instance.GetComponent<CoinCollectible>();
                    if (collectible != null)
                    {
                        collectible.SetCoinManager(coinManager);
                        SerializedObject so = new SerializedObject(collectible);
                        SerializedProperty mgrProp = so.FindProperty("coinManager");
                        if (mgrProp != null)
                        {
                            mgrProp.objectReferenceValue = coinManager;
                            so.ApplyModifiedPropertiesWithoutUndo();
                        }
                    }
                }
            }

            return coinIndex;
        }

        static List<Vector3> CollectObstaclePositions()
        {
            var list = new List<Vector3>();
            GameObject obstaclesRoot = GameObject.Find("Obstacles");
            if (obstaclesRoot == null) return list;

            Transform root = obstaclesRoot.transform;
            for (int i = 0; i < root.childCount; i++)
            {
                list.Add(root.GetChild(i).position);
            }
            return list;
        }

        static Vector3 NudgeAwayFromObstacles(Vector3 candidate, Vector3 center, Vector3 right, List<Vector3> obstacles)
        {
            const float clearance = 6.5f;
            float sqClear = clearance * clearance;

            if (!IsBlocked(candidate, obstacles, sqClear)) return candidate;

            float[] offsets = { 0f, -6f, 6f, -12f, 12f };
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 test = center + right * offsets[i];
                if (!IsBlocked(test, obstacles, sqClear)) return test;
            }
            return center;
        }

        static bool IsBlocked(Vector3 pos, List<Vector3> obstacles, float sqClear)
        {
            for (int i = 0; i < obstacles.Count; i++)
            {
                float dx = pos.x - obstacles[i].x;
                float dz = pos.z - obstacles[i].z;
                if (dx * dx + dz * dz < sqClear) return true;
            }
            return false;
        }

        static float ProjectWorldPointToSplineMeters(SplineContainer container, Spline spline, float splineLength, Vector3 worldPos)
        {
            Vector3 localPos = container.transform.InverseTransformPoint(worldPos);
            SplineUtility.GetNearestPoint(spline, (float3)localPos, out _, out float t, 12, 4);
            float dist = spline.ConvertIndexUnit(t, PathIndexUnit.Normalized, PathIndexUnit.Distance);
            return Mathf.Clamp(dist, 0f, splineLength);
        }

        static GameObject CreateOrUpdateCoinPrefab(Mesh coinMesh, Material goldMat, Material innerMat)
        {
            GameObject root = new GameObject("OmTouk_Coin");

            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, -0.25f, 0f);
            trigger.radius = 2.0f;

            GameObject visual = new GameObject("CoinVisual");
            visual.transform.SetParent(root.transform, false);

            MeshFilter mf = visual.AddComponent<MeshFilter>();
            mf.sharedMesh = coinMesh;

            MeshRenderer mr = visual.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { goldMat, innerMat };
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;

            CoinCollectible collectible = root.AddComponent<CoinCollectible>();
            SerializedObject so = new SerializedObject(collectible);
            so.FindProperty("visualTransform").objectReferenceValue = visual.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, CoinPrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        static void NormalizeVisualSize(GameObject visual, float targetDiameter)
        {
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

            float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (maxDim > 0.0001f)
            {
                float s = targetDiameter / maxDim;
                visual.transform.localScale = Vector3.one * s;
            }
        }

        static Mesh CreateOrLoadPlaceholderCoinMesh(string assetPath)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (mesh != null) return mesh;

            mesh = BuildStylizedCoinMesh(outerRadius: 0.85f, innerRadius: 0.64f, halfThickness: 0.13f, rimExtra: 0.05f, segments: 24);
            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        static Mesh BuildStylizedCoinMesh(float outerRadius, float innerRadius, float halfThickness, float rimExtra, int segments)
        {
            var verts = new List<Vector3>();
            var outerTris = new List<int>();
            var innerTris = new List<int>();

            float tOuter = halfThickness + rimExtra;
            float tInner = halfThickness * 0.72f;

            void AddQuad(List<int> list, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                list.Add(i); list.Add(i + 1); list.Add(i + 2);
                list.Add(i); list.Add(i + 2); list.Add(i + 3);
            }

            void AddTri(List<int> list, Vector3 a, Vector3 b, Vector3 c)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                list.Add(i); list.Add(i + 1); list.Add(i + 2);
            }

            for (int s = 0; s < segments; s++)
            {
                float a0 = (s / (float)segments) * Mathf.PI * 2f;
                float a1 = ((s + 1) / (float)segments) * Mathf.PI * 2f;

                Vector3 dir0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f);
                Vector3 dir1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);

                // Outer edge band
                AddQuad(outerTris,
                    dir0 * outerRadius + Vector3.back * tOuter,
                    dir0 * outerRadius + Vector3.forward * tOuter,
                    dir1 * outerRadius + Vector3.forward * tOuter,
                    dir1 * outerRadius + Vector3.back * tOuter);

                // Front face (+Z) rim + recessed center
                AddQuad(outerTris,
                    dir0 * innerRadius + Vector3.forward * tOuter,
                    dir1 * innerRadius + Vector3.forward * tOuter,
                    dir1 * outerRadius + Vector3.forward * tOuter,
                    dir0 * outerRadius + Vector3.forward * tOuter);
                AddQuad(innerTris,
                    dir0 * innerRadius + Vector3.forward * tInner,
                    dir1 * innerRadius + Vector3.forward * tInner,
                    dir1 * innerRadius + Vector3.forward * tOuter,
                    dir0 * innerRadius + Vector3.forward * tOuter);
                AddTri(innerTris,
                    Vector3.forward * tInner,
                    dir1 * innerRadius + Vector3.forward * tInner,
                    dir0 * innerRadius + Vector3.forward * tInner);

                // Back face (-Z) rim + recessed center
                AddQuad(outerTris,
                    dir0 * outerRadius + Vector3.back * tOuter,
                    dir1 * outerRadius + Vector3.back * tOuter,
                    dir1 * innerRadius + Vector3.back * tOuter,
                    dir0 * innerRadius + Vector3.back * tOuter);
                AddQuad(innerTris,
                    dir0 * innerRadius + Vector3.back * tOuter,
                    dir1 * innerRadius + Vector3.back * tOuter,
                    dir1 * innerRadius + Vector3.back * tInner,
                    dir0 * innerRadius + Vector3.back * tInner);
                AddTri(innerTris,
                    Vector3.back * tInner,
                    dir0 * innerRadius + Vector3.back * tInner,
                    dir1 * innerRadius + Vector3.back * tInner);
            }

            // Embossed diamond medallion on both faces
            float dSize = innerRadius * 0.50f;
            float zEmb = tOuter * 0.96f;
            Vector3[] diamond =
            {
                new Vector3(0f, dSize, 0f),
                new Vector3(dSize * 0.72f, 0f, 0f),
                new Vector3(0f, -dSize, 0f),
                new Vector3(-dSize * 0.72f, 0f, 0f),
            };
            AddQuad(outerTris,
                diamond[0] + Vector3.forward * zEmb,
                diamond[3] + Vector3.forward * zEmb,
                diamond[2] + Vector3.forward * zEmb,
                diamond[1] + Vector3.forward * zEmb);
            AddQuad(outerTris,
                diamond[0] + Vector3.back * zEmb,
                diamond[1] + Vector3.back * zEmb,
                diamond[2] + Vector3.back * zEmb,
                diamond[3] + Vector3.back * zEmb);

            Mesh mesh = new Mesh
            {
                name = "OmTouk_PlaceholderCoin",
                subMeshCount = 2
            };
            mesh.SetVertices(verts);
            mesh.SetTriangles(outerTris, 0);
            mesh.SetTriangles(innerTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Sprite CreateOrLoadCoinIconSprite(string assetPath)
        {
            Texture2D tex = RaceCountdownFinishUI.BuildCoinIconTexture(128);
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        static Material GetOrCreateGoldMaterial(string path, Color color, float metallic, float smoothness)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (lit != null)
            {
                mat.shader = lit;
            }

            mat.SetColor("_BaseColor", color);
            mat.SetColor("_Color", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void RunVerification(bool batch)
        {
            var sb = new StringBuilder();
            bool ok = true;

            void Check(string label, bool pass, string detail)
            {
                sb.AppendLine($"[{(pass ? "PASS" : "FAIL")}] {label}: {detail}");
                if (!pass) ok = false;
            }

            Check("Script compilation", !EditorUtility.scriptCompilationFailed, "no compile errors reported");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            RaceManager raceManager = Object.FindFirstObjectByType<RaceManager>();
            RaceCountdownFinishUI raceUi = Object.FindFirstObjectByType<RaceCountdownFinishUI>();
            CoinManager coinManager = Object.FindFirstObjectByType<CoinManager>();
            Player_controller playerBoat = Object.FindFirstObjectByType<Player_controller>();
            RiverEnvironment riverEnv = Object.FindFirstObjectByType<RiverEnvironment>();
            CoinCollectible[] coins = Object.FindObjectsByType<CoinCollectible>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            bool ready = scene.IsValid() && raceManager != null && raceUi != null && coinManager != null && playerBoat != null && riverEnv != null;
            Check("Scene and coin managers present", ready,
                $"scene={scene.IsValid()}, raceManager={raceManager != null}, raceUi={raceUi != null}, coinManager={coinManager != null}, boat={playerBoat != null}, coins={coins.Length}");

            if (!ready || coins.Length == 0)
            {
                FinishReport(sb, ok, batch);
                return;
            }

            coinManager.raceManager = raceManager;
            coinManager.targetBoat = playerBoat;
            coinManager.raceUi = raceUi;
            raceManager.coinManager = coinManager;
            raceUi.coinManager = coinManager;
            raceUi.BuildUiIfNeeded();
            coinManager.CacheCoins();

            int invalidTriggers = 0;
            int submergedCoins = 0;
            int missingRenderers = 0;
            for (int i = 0; i < coins.Length; i++)
            {
                Collider col = coins[i].GetComponent<Collider>();
                if (col == null || !col.isTrigger) invalidTriggers++;
                if (coins[i].transform.position.y <= riverEnv.waterLevel + 0.5f) submergedCoins++;
                if (coins[i].GetComponentInChildren<Renderer>(true) == null) missingRenderers++;
            }

            Check("All coins have trigger colliders, renderers, and sit above water",
                coins.Length >= 30 && invalidTriggers == 0 && submergedCoins == 0 && missingRenderers == 0,
                $"count={coins.Length}, invalidTriggers={invalidTriggers}, submerged={submergedCoins}, missingRenderers={missingRenderers}");

            raceManager.StartRace();
            coinManager.ResetCoins();

            Check("Initial HUD displays coin icon and 00 at race start",
                coinManager.CoinsCollected == 0
                && raceUi.IsCoinPanelVisible
                && raceUi.CoinDisplayText == "00"
                && raceUi.coinIconImage != null
                && raceUi.coinIconImage.sprite != null,
                $"collected={coinManager.CoinsCollected}, visible={raceUi.IsCoinPanelVisible}, text='{raceUi.CoinDisplayText}', icon={raceUi.coinIconImage != null && raceUi.coinIconImage.sprite != null}");

            // Non-player object rejection (obstacle + decoy boat)
            GameObject rockGo = new GameObject("TempObstacle");
            BoxCollider rockCol = rockGo.AddComponent<BoxCollider>();
            GameObject decoyBoatGo = new GameObject("TempDecoyBoat");
            BoxCollider decoyCol = decoyBoatGo.AddComponent<BoxCollider>();
            decoyBoatGo.AddComponent<Player_controller>();

            bool rockCollected = coins[0].TryCollect(rockCol);
            bool decoyCollected = coins[0].TryCollect(decoyCol);
            Check("Non-player objects cannot collect coins",
                !rockCollected && !decoyCollected && !coins[0].IsCollected && coins[0].gameObject.activeSelf && coinManager.CoinsCollected == 0,
                $"rock={rockCollected}, decoy={decoyCollected}, count={coinManager.CoinsCollected}");

            Object.DestroyImmediate(rockGo);
            Object.DestroyImmediate(decoyBoatGo);

            // Player collection & duplicate prevention
            Collider playerCol = playerBoat.GetComponent<Collider>();
            bool firstCollect = coins[0].TryCollect(playerCol);
            bool dupCollect = coins[0].TryCollect(playerCol);
            bool dupManagerCall = coinManager.CollectCoin(coins[0]);
            Check("Player collects coin once, coin hides, duplicate blocked",
                firstCollect && !dupCollect && !dupManagerCall
                && coins[0].IsCollected
                && !coins[0].gameObject.activeSelf
                && coinManager.CoinsCollected == 1
                && raceUi.CoinDisplayText == "01",
                $"first={firstCollect}, dup={dupCollect}, dupMgr={dupManagerCall}, active={coins[0].gameObject.activeSelf}, count={coinManager.CoinsCollected}, hud='{raceUi.CoinDisplayText}'");

            // Collect 4 more coins -> expect "05"
            for (int i = 1; i <= 4; i++)
            {
                coins[i].TryCollect(playerCol);
            }
            Check("Collecting 5 coins updates HUD immediately to 05",
                coinManager.CoinsCollected == 5 && raceUi.CoinDisplayText == "05",
                $"count={coinManager.CoinsCollected}, hud='{raceUi.CoinDisplayText}'");

            // Race reset restores counter to 00 and reactivates all coins
            raceManager.RestartRace();
            int activeAfterReset = 0;
            int collectedAfterReset = 0;
            for (int i = 0; i < coins.Length; i++)
            {
                if (coins[i].gameObject.activeSelf) activeAfterReset++;
                if (coins[i].IsCollected) collectedAfterReset++;
            }
            Check("Race restart resets counter to 00 and respawns all coins",
                coinManager.CoinsCollected == 0
                && raceUi.CoinDisplayText == "00"
                && activeAfterReset == coins.Length
                && collectedAfterReset == 0,
                $"count={coinManager.CoinsCollected}, hud='{raceUi.CoinDisplayText}', active={activeAfterReset}/{coins.Length}, stillCollected={collectedAfterReset}");

            Time.timeScale = 1f;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            FinishReport(sb, ok, batch);
        }

        static void FinishReport(StringBuilder sb, bool ok, bool batch)
        {
            sb.AppendLine(ok ? "RESULT: ALL CHECKS PASSED" : "RESULT: FAILURES PRESENT");
            Debug.Log(sb.ToString());
            if (batch) EditorApplication.Exit(ok ? 0 : 1);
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
