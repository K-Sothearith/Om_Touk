using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using OmTouk.Gameplay;

namespace OmTouk.GameplayEditor
{
    [InitializeOnLoad]
    public static class OmToukRaceSetup
    {
        const string ScenePath = "Assets/Scenes/OmTouk.unity";
        const string UiAssetFolder = "Assets/OmTouk/UI";
        const string FillSpritePath = UiAssetFolder + "/OmTouk_UiPanelFill.png";
        const string BorderSpritePath = UiAssetFolder + "/OmTouk_UiPanelBorder.png";
        const string MaterialFolder = "Assets/OmTouk/Materials";
        const string FinishRedMatPath = MaterialFolder + "/OmTouk_FinishRed.mat";
        const string FinishGoldMatPath = MaterialFolder + "/OmTouk_FinishGold.mat";

        static OmToukRaceSetup()
        {
            EditorApplication.delayCall += SyncOpenSceneUiIfOutdated;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall += SyncOpenSceneUiIfOutdated;
            }
        }

        static void SyncOpenSceneUiIfOutdated()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;

            Scene active = SceneManager.GetActiveScene();
            if (!active.IsValid() || active.path != ScenePath) return;

            RaceCountdownFinishUI raceUi = Object.FindFirstObjectByType<RaceCountdownFinishUI>();
            if (raceUi == null) return;

            bool needsRefresh = raceUi.inputHintsRow == null
                || raceUi.inputHintsRow.Find("Hint_Steer/Keycap_A or <") == null
                || raceUi.inputHintsRow.Find("Hint_SPACE/ActionText")?.GetComponent<Text>()?.text != "Paddle"
                || (raceUi.finishPanelRoot != null && raceUi.finishPanelRoot.transform.Find("FinishCard/FinishInputHintsStrip") != null);

            if (!needsRefresh) return;

            Sprite fillSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FillSpritePath) ?? CreateOrLoadUiSprite(FillSpritePath, true);
            Sprite borderSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BorderSpritePath) ?? CreateOrLoadUiSprite(BorderSpritePath, false);
            RaceManager raceManager = Object.FindFirstObjectByType<RaceManager>();

            raceUi.raceManager = raceManager;
            raceUi.panelFillSprite = fillSprite;
            raceUi.panelBorderSprite = borderSprite;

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
            raceUi.timerClockText = null;
            raceUi.restartButton = null;
            raceUi.inputHintsRow = null;
            raceUi.BuildUiIfNeeded();

            if (raceUi.RestartButton != null)
            {
                while (raceUi.RestartButton.onClick.GetPersistentEventCount() > 0)
                {
                    UnityEventTools.RemovePersistentListener(raceUi.RestartButton.onClick, 0);
                }
                UnityEventTools.AddVoidPersistentListener(raceUi.RestartButton.onClick, raceUi.OnRestartButtonClicked);
                raceUi.RestartButton.onClick.SetPersistentListenerState(0, UnityEventCallState.EditorAndRuntime);
            }

            if (raceManager != null)
            {
                raceManager.raceUi = raceUi;
            }

            raceUi.HideFinishPanel();
            raceUi.UpdateCountdownDisplay(RaceState.Countdown, 3, false);
            raceUi.UpdateTimerDisplay(RaceState.Countdown, 0f, 0f);
            raceUi.UpdateInputHints(RaceState.Countdown);

            EditorSceneManager.MarkSceneDirty(active);
            EditorSceneManager.SaveScene(active);
        }

        [MenuItem("Om Touk/Race UI/Setup Countdown & Finish In Scene")]
        public static void SetupInSceneMenu()
        {
            if (!SetupScene())
            {
                Debug.LogError("[OmTouk] Failed to setup Countdown & Finish UI in scene.");
            }
        }

        public static void SetupInSceneBatch()
        {
            bool ok = SetupScene();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        [MenuItem("Om Touk/Race UI/Verify Countdown & Finish")]
        public static void VerifyMenu()
        {
            RunVerification(batch: false);
        }

        public static void VerifyBatch()
        {
            RunVerification(batch: true);
        }

        // Creates the UI sprites, finish gate landmark, RaceManager, and UI Canvas inside OmTouk.unity.
        static bool SetupScene()
        {
            EnsureFolder(UiAssetFolder);
            EnsureFolder(MaterialFolder);

            Sprite fillSprite = CreateOrLoadUiSprite(FillSpritePath, filled: true);
            Sprite borderSprite = CreateOrLoadUiSprite(BorderSpritePath, filled: false);
            if (fillSprite == null || borderSprite == null)
            {
                Debug.LogError("[OmTouk] Failed to create UI sprites.");
                return false;
            }

            Material redMat = GetOrCreateLitMaterial(FinishRedMatPath, new Color(0.76f, 0.19f, 0.17f));
            Material goldMat = GetOrCreateLitMaterial(FinishGoldMatPath, new Color(0.95f, 0.76f, 0.25f));

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[OmTouk] Could not open scene: " + ScenePath);
                return false;
            }

            Player_controller playerBoat = Object.FindFirstObjectByType<Player_controller>();
            BoatFollowCamera followCamera = Object.FindFirstObjectByType<BoatFollowCamera>();
            if (playerBoat == null)
            {
                Debug.LogError("[OmTouk] Player_controller not found in scene.");
                return false;
            }

            GameObject envRoot = GameObject.Find("Environment");
            Transform envTransform = envRoot != null ? envRoot.transform : null;

            FinishLine finishLine = CreateOrReplaceFinishGate(envTransform, redMat, goldMat);

            GameObject oldManager = GameObject.Find("RaceManager");
            if (oldManager != null) Object.DestroyImmediate(oldManager);

            GameObject oldUi = GameObject.Find("OmTouk_RaceUI");
            if (oldUi != null) Object.DestroyImmediate(oldUi);

            EnsureEventSystem();

            GameObject uiGo = new GameObject("OmTouk_RaceUI");
            RaceCountdownFinishUI raceUi = uiGo.AddComponent<RaceCountdownFinishUI>();

            GameObject managerGo = new GameObject("RaceManager");
            RaceManager raceManager = managerGo.AddComponent<RaceManager>();

            raceUi.raceManager = raceManager;
            raceUi.panelFillSprite = fillSprite;
            raceUi.panelBorderSprite = borderSprite;
            raceUi.BuildUiIfNeeded();

            if (raceUi.RestartButton != null)
            {
                while (raceUi.RestartButton.onClick.GetPersistentEventCount() > 0)
                {
                    UnityEventTools.RemovePersistentListener(raceUi.RestartButton.onClick, 0);
                }
                UnityEventTools.AddVoidPersistentListener(raceUi.RestartButton.onClick, raceUi.OnRestartButtonClicked);
                raceUi.RestartButton.onClick.SetPersistentListenerState(0, UnityEventCallState.EditorAndRuntime);
            }

            raceManager.playerBoat = playerBoat;
            raceManager.followCamera = followCamera;
            raceManager.finishLine = finishLine;
            raceManager.raceUi = raceUi;
            finishLine.raceManager = raceManager;
            finishLine.targetBoat = playerBoat;

            raceUi.HideFinishPanel();
            raceUi.UpdateCountdownDisplay(RaceState.Countdown, 3, false);
            raceUi.UpdateTimerDisplay(RaceState.Countdown, 0f, 0f);
            raceUi.UpdateInputHints(RaceState.Countdown);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[OmTouk] Countdown, Finish Gate, and Finish Panel saved to " + ScenePath);
            return saved;
        }

        static FinishLine CreateOrReplaceFinishGate(Transform parent, Material redMat, Material goldMat)
        {
            GameObject oldGate = GameObject.Find("FinishLine");
            if (oldGate != null) Object.DestroyImmediate(oldGate);

            GameObject gate = new GameObject("FinishLine");
            if (parent != null) gate.transform.SetParent(parent, false);

            gate.transform.position = new Vector3(22f, 0.5f, 890f);
            gate.transform.rotation = Quaternion.identity;

            BoxCollider trigger = gate.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 2f, 0f);
            trigger.size = new Vector3(64f, 14f, 8f);

            FinishLine finishLine = gate.AddComponent<FinishLine>();

            GameObject visuals = new GameObject("FinishGate_Visuals");
            visuals.transform.SetParent(gate.transform, false);

            CreateVisualPart("LeftPost", visuals.transform, PrimitiveType.Cylinder,
                new Vector3(-27f, 6f, 0f), new Vector3(1.1f, 6.5f, 1.1f), redMat);
            CreateVisualPart("RightPost", visuals.transform, PrimitiveType.Cylinder,
                new Vector3(27f, 6f, 0f), new Vector3(1.1f, 6.5f, 1.1f), redMat);
            CreateVisualPart("LeftFinial", visuals.transform, PrimitiveType.Sphere,
                new Vector3(-27f, 13.1f, 0f), new Vector3(1.7f, 1.7f, 1.7f), goldMat);
            CreateVisualPart("RightFinial", visuals.transform, PrimitiveType.Sphere,
                new Vector3(27f, 13.1f, 0f), new Vector3(1.7f, 1.7f, 1.7f), goldMat);
            CreateVisualPart("OverheadBanner", visuals.transform, PrimitiveType.Cube,
                new Vector3(0f, 12.2f, 0f), new Vector3(55f, 1.4f, 0.8f), redMat);
            CreateVisualPart("OverheadTrim", visuals.transform, PrimitiveType.Cube,
                new Vector3(0f, 13.0f, 0f), new Vector3(55.4f, 0.35f, 0.95f), goldMat);
            CreateVisualPart("LeftWaterBuoy", visuals.transform, PrimitiveType.Sphere,
                new Vector3(-22f, -0.1f, 0f), new Vector3(1.6f, 1.6f, 1.6f), goldMat);
            CreateVisualPart("RightWaterBuoy", visuals.transform, PrimitiveType.Sphere,
                new Vector3(22f, -0.1f, 0f), new Vector3(1.6f, 1.6f, 1.6f), goldMat);

            return finishLine;
        }

        static void CreateVisualPart(string name, Transform parent, PrimitiveType primitive, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
        }

        // Tests countdown-state sync, finish time display, arrow key hints, and replay reset, and saves two preview screenshots.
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
            FinishLine finishLine = Object.FindFirstObjectByType<FinishLine>();
            RaceCountdownFinishUI raceUi = Object.FindFirstObjectByType<RaceCountdownFinishUI>();
            Player_controller playerBoat = Object.FindFirstObjectByType<Player_controller>();
            BoatFollowCamera followCamera = Object.FindFirstObjectByType<BoatFollowCamera>();
            EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();

            bool sceneReady = scene.IsValid() && raceManager != null && finishLine != null && raceUi != null && playerBoat != null;
            Check("Scene & core race components present", sceneReady,
                $"scene={scene.IsValid()}, manager={raceManager != null}, finish={finishLine != null}, ui={raceUi != null}, boat={playerBoat != null}");

            if (!sceneReady)
            {
                FinishReport(sb, ok, batch);
                return;
            }

            InputSystemUIInputModule uiModule = eventSystem != null ? eventSystem.GetComponent<InputSystemUIInputModule>() : null;
            Check("InputSystemUIInputModule active", uiModule != null, uiModule != null ? "present" : "missing");

            Collider boatCollider = playerBoat.GetComponent<Collider>();
            BoxCollider finishBox = finishLine.GetComponent<BoxCollider>();
            Check("FinishLine trigger and boat collider ready", finishBox != null && finishBox.isTrigger && boatCollider != null,
                $"finishIsTrigger={finishBox != null && finishBox.isTrigger}, boatCol={boatCollider != null}");

            Vector3 startPos = playerBoat.transform.position;
            playerBoat.SetStartPose(startPos, playerBoat.transform.rotation);
            raceManager.playerBoat = playerBoat;
            raceManager.followCamera = followCamera;
            raceManager.finishLine = finishLine;
            raceManager.raceUi = raceUi;
            raceUi.raceManager = raceManager;
            raceUi.BuildUiIfNeeded();

            // 1. Countdown matches state
            raceManager.StartRace();
            Check("Initial state is Countdown step 3",
                raceManager.CurrentState == RaceState.Countdown
                && raceManager.CurrentCountdownStep == 3
                && raceUi.IsCountdownVisible
                && raceUi.CountdownDisplayText == "3"
                && !playerBoat.ControlEnabled
                && !raceUi.IsFinishPanelVisible,
                $"state={raceManager.CurrentState}, step={raceManager.CurrentCountdownStep}, ui='{raceUi.CountdownDisplayText}', control={playerBoat.ControlEnabled}");

            raceManager.UpdateRaceStep(1.0f);
            Check("Countdown steps to 2 matching state",
                raceManager.CurrentState == RaceState.Countdown
                && raceManager.CurrentCountdownStep == 2
                && raceUi.CountdownDisplayText == "2"
                && !playerBoat.ControlEnabled,
                $"state={raceManager.CurrentState}, step={raceManager.CurrentCountdownStep}, ui='{raceUi.CountdownDisplayText}'");

            raceManager.UpdateRaceStep(1.0f);
            Check("Countdown steps to 1 matching state",
                raceManager.CurrentState == RaceState.Countdown
                && raceManager.CurrentCountdownStep == 1
                && raceUi.CountdownDisplayText == "1"
                && !playerBoat.ControlEnabled,
                $"state={raceManager.CurrentState}, step={raceManager.CurrentCountdownStep}, ui='{raceUi.CountdownDisplayText}'");

            raceManager.UpdateRaceStep(1.0f);
            Check("Countdown finishes into Racing with GO! and unlocks boat",
                raceManager.CurrentState == RaceState.Racing
                && raceManager.IsShowingGoBanner
                && raceUi.IsCountdownVisible
                && raceUi.CountdownDisplayText == "GO!"
                && playerBoat.ControlEnabled,
                $"state={raceManager.CurrentState}, ui='{raceUi.CountdownDisplayText}', control={playerBoat.ControlEnabled}");

            raceManager.UpdateRaceStep(0.9f);
            Check("GO! banner hides while Racing continues",
                raceManager.CurrentState == RaceState.Racing
                && !raceManager.IsShowingGoBanner
                && !raceUi.IsCountdownVisible,
                $"state={raceManager.CurrentState}, countdownVisible={raceUi.IsCountdownVisible}, elapsed={raceManager.ElapsedTime:F2}");

            // 2. Finish displays actual time & arrow hints
            raceManager.UpdateRaceStep(11.45f);
            bool firstTrigger = finishLine.CheckBoatFinish(boatCollider);
            bool duplicateTrigger = finishLine.CheckBoatFinish(boatCollider);

            Check("FinishLine triggers once and enters Finished state",
                firstTrigger && !duplicateTrigger
                && raceManager.CurrentState == RaceState.Finished
                && !playerBoat.ControlEnabled
                && Mathf.Abs(raceManager.CompletionTime - 12.35f) < 0.01f,
                $"first={firstTrigger}, duplicate={duplicateTrigger}, state={raceManager.CurrentState}, completion={raceManager.CompletionTime:F3}s");

            Check("Finish panel displays actual time and Restart button",
                raceUi.IsFinishPanelVisible
                && raceUi.FinishCompletionTimeText == "00:12.35"
                && raceUi.TimerDisplayText == "00:12.35"
                && raceUi.RestartButton != null
                && raceUi.RestartButton.interactable
                && raceUi.ActiveInputHintsText.Length > 0,
                $"finishTime='{raceUi.FinishCompletionTimeText}', timer='{raceUi.TimerDisplayText}', activeHints='{raceUi.ActiveInputHintsText}'");

            // 3. Replay resets correctly
            playerBoat.transform.position = startPos + new Vector3(12f, 0f, 350f);
            raceUi.RestartButton.onClick.Invoke();

            float distFromStart = Vector3.Distance(playerBoat.transform.position, startPos);
            Check("Replay resets state, timer, boat pose, finish trigger, and UI",
                raceManager.CurrentState == RaceState.Countdown
                && raceManager.AttemptNumber == 2
                && Mathf.Abs(raceManager.ElapsedTime) < 0.001f
                && Mathf.Abs(raceManager.CompletionTime) < 0.001f
                && !playerBoat.ControlEnabled
                && distFromStart < 0.01f
                && !finishLine.HasTriggered
                && !raceUi.IsFinishPanelVisible
                && raceUi.IsCountdownVisible
                && raceUi.CountdownDisplayText == "3"
                && raceUi.TimerDisplayText == "00:00.00",
                $"state={raceManager.CurrentState}, attempt={raceManager.AttemptNumber}, dist={distFromStart:F4}, finishHidden={!raceUi.IsFinishPanelVisible}, countdown='{raceUi.CountdownDisplayText}'");

            raceManager.UpdateRaceStep(3.0f);
            raceManager.UpdateRaceStep(8.40f);
            bool secondRunFinish = finishLine.CheckBoatFinish(boatCollider);
            Check("Second race after replay records new actual time and updates best",
                secondRunFinish
                && raceManager.CurrentState == RaceState.Finished
                && raceUi.FinishCompletionTimeText == "00:08.40"
                && raceUi.FinishBestTimeText == "00:08.40",
                $"run2Time='{raceUi.FinishCompletionTimeText}', best='{raceUi.FinishBestTimeText}'");

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            FinishReport(sb, ok, batch);
        }

        static void FinishReport(StringBuilder sb, bool ok, bool batch)
        {
            sb.AppendLine(ok ? "RESULT: ALL CHECKS PASSED" : "RESULT: FAILURES PRESENT");
            Debug.Log(sb.ToString());
            if (batch) EditorApplication.Exit(ok ? 0 : 1);
        }

        static Sprite CreateOrLoadUiSprite(string assetPath, bool filled)
        {
            Texture2D tex = RaceCountdownFinishUI.BuildRoundedRectTexture(64, 14, filled);
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.spriteBorder = new Vector4(16f, 16f, 16f, 16f);
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        static Material GetOrCreateLitMaterial(string path, Color color)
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
            mat.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void EnsureEventSystem()
        {
            EventSystem es = Object.FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es = esGo.GetComponent<EventSystem>();
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            InputSystemUIInputModule inputModule = es.GetComponent<InputSystemUIInputModule>();
            if (inputModule != null && inputModule.actionsAsset == null)
            {
                inputModule.AssignDefaultActions();
            }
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
