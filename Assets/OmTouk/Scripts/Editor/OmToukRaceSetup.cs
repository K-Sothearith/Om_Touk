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
using OmTouk.World;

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

        static readonly Vector3 AcceptedFinishPosition = new Vector3(68.8f, 0f, 6078.8f);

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
                || raceUi.telemetryPanelRoot == null
                || raceUi.coinPanelRoot == null
                || raceUi.coinCountText == null
                || raceUi.coinPanelRoot.transform.Find("CoinLabelText") == null
                || raceUi.timerPanelRoot == null
                || raceUi.progressPanelRoot == null
                || raceUi.mainMenuPanelRoot == null
                || raceUi.mainMenuPanelRoot.transform.Find("MainMenuCard") != null
                || raceUi.mainMenuPanelRoot.transform.Find("MainMenuContent") == null
                || raceUi.mainMenuPanelRoot.transform.Find("MainMenuContent/MainMenuDivider") == null
                || raceUi.mainMenuPanelRoot.transform.Find("MainMenuContent/MainMenuDivider").GetComponent<RectTransform>().anchorMin.y < 0.60f
                || raceUi.howToPlayPanelRoot == null
                || raceUi.playButton == null
                || Mathf.Abs(raceUi.playButton.GetComponent<RectTransform>().anchorMin.y - 0.510f) > 0.005f
                || raceUi.howToPlayButton == null
                || raceUi.quitButton == null
                || raceUi.howToPlayBackButton == null
                || raceUi.howToPlayPlayButton == null
                || raceUi.pausePanelRoot == null
                || raceUi.pausePanelRoot.transform.Find("PauseCard") != null
                || raceUi.pausePanelRoot.transform.Find("PauseContent") == null
                || raceUi.resumeButton == null
                || raceUi.pauseRestartButton == null
                || raceUi.pauseHowToPlayButton == null
                || raceUi.pauseMainMenuButton == null
                || raceUi.finishMainMenuButton == null
                || (raceUi.finishPanelRoot != null && raceUi.finishPanelRoot.transform.Find("FinishCard") != null)
                || (raceUi.finishPanelRoot != null && raceUi.finishPanelRoot.transform.Find("FinishContent") == null)
                || raceUi.howToPlayPanelRoot.transform.Find("HowToPlayCard/Ctrl_Paddle/KeyBadge/KeyText")?.GetComponent<Text>()?.text != "SPACE"
                || raceUi.howToPlayPanelRoot.transform.Find("HowToPlayCard/Ctrl_Pause/KeyBadge/KeyText")?.GetComponent<Text>()?.text != "ESC"
                || raceUi.inputHintsRow.Find("Hint_Steer/Keycap_A or <") == null
                || raceUi.inputHintsRow.Find("Hint_ESC/ActionText")?.GetComponent<Text>()?.text != "Pause";

            if (!needsRefresh) return;

            Sprite fillSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FillSpritePath) ?? CreateOrLoadUiSprite(FillSpritePath, true);
            Sprite borderSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BorderSpritePath) ?? CreateOrLoadUiSprite(BorderSpritePath, false);
            RaceManager raceManager = Object.FindFirstObjectByType<RaceManager>();
            Player_controller playerBoat = FindPlayerBoat();

            raceUi.raceManager = raceManager;
            raceUi.playerBoat = playerBoat;
            raceUi.panelFillSprite = fillSprite;
            raceUi.panelBorderSprite = borderSprite;
            raceUi.coinIconSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/OmTouk/UI/OmTouk_CoinIcon.png");

            RebuildUiOnComponent(raceUi, raceManager);

            EditorSceneManager.MarkSceneDirty(active);
            EditorSceneManager.SaveScene(active);
        }

        [MenuItem("Om Touk/Race UI/Setup Countdown & Finish In Scene")]
        public static void SetupInSceneMenu()
        {
            if (!SetupScene())
            {
                Debug.LogError("[OmTouk] Failed to setup Race Systems & UI in scene.");
            }
        }

        public static void SetupInSceneBatch()
        {
            bool ok = SetupScene();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        [MenuItem("Om Touk/Race UI/Refresh Menu & HUD In Scene")]
        public static void RefreshUiInSceneMenu()
        {
            if (!RefreshUiInOpenScene())
            {
                Debug.LogError("[OmTouk] Failed to refresh Race UI in scene.");
            }
        }

        public static void RefreshUiInSceneBatch()
        {
            bool ok = RefreshUiInOpenScene();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        // Refreshes the existing Race UI in OmTouk.unity without destroying RaceManager, RaceFeedback, opponents, checkpoints, or FinishLine.
        public static bool RefreshUiInOpenScene()
        {
            EnsureFolder(UiAssetFolder);
            Sprite fillSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FillSpritePath) ?? CreateOrLoadUiSprite(FillSpritePath, filled: true);
            Sprite borderSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BorderSpritePath) ?? CreateOrLoadUiSprite(BorderSpritePath, filled: false);

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[OmTouk] Could not open scene: " + ScenePath);
                return false;
            }

            RaceCountdownFinishUI raceUi = Object.FindFirstObjectByType<RaceCountdownFinishUI>();
            RaceManager raceManager = Object.FindFirstObjectByType<RaceManager>();
            Player_controller playerBoat = FindPlayerBoat();
            if (raceUi == null || raceManager == null || playerBoat == null)
            {
                Debug.LogError($"[OmTouk] Missing required objects for UI refresh (ui={raceUi != null}, manager={raceManager != null}, boat={playerBoat != null}).");
                return false;
            }

            EnsureEventSystem();

            raceUi.raceManager = raceManager;
            raceUi.playerBoat = playerBoat;
            raceUi.panelFillSprite = fillSprite;
            raceUi.panelBorderSprite = borderSprite;

            RebuildUiOnComponent(raceUi, raceManager);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[OmTouk] Refreshed Menu/Tutorial/Pause/HUD UI in {ScenePath} (preserved RaceManager, AI, checkpoints, and audio).");
            return saved;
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

        // Creates/updates the UI sprites, finish gate at the E3 Finish Area, RaceManager, and unified HUD inside OmTouk.unity.
        public static bool SetupScene()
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

            Player_controller playerBoat = FindPlayerBoat();
            BoatFollowCamera followCamera = Object.FindFirstObjectByType<BoatFollowCamera>();
            RiverEnvironment riverEnv = Object.FindFirstObjectByType<RiverEnvironment>();
            if (playerBoat == null)
            {
                Debug.LogError("[OmTouk] Player_controller not found in scene.");
                return false;
            }

            // Disable legacy IMGUI debug box on the scene instance (remains available as Inspector debug toggle).
            SerializedObject boatSo = new SerializedObject(playerBoat);
            SerializedProperty debugHudProp = boatSo.FindProperty("showDebugHud");
            if (debugHudProp != null)
            {
                debugHudProp.boolValue = false;
                boatSo.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject markersRoot = GameObject.Find("Course Markers");
            GameObject envRoot = GameObject.Find("Environment");
            Transform finishParent = markersRoot != null
                ? markersRoot.transform
                : (envRoot != null ? envRoot.transform : null);

            Vector3 finishPos = AcceptedFinishPosition;
            GameObject finishArea = GameObject.Find("Finish Area");
            if (finishArea != null)
            {
                finishPos = new Vector3(finishArea.transform.position.x, 0f, finishArea.transform.position.z);
            }

            FinishLine finishLine = CreateOrReplaceFinishGate(finishParent, finishPos, redMat, goldMat);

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
            raceUi.playerBoat = playerBoat;
            raceUi.panelFillSprite = fillSprite;
            raceUi.panelBorderSprite = borderSprite;
            raceUi.coinIconSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/OmTouk/UI/OmTouk_CoinIcon.png");

            raceManager.playerBoat = playerBoat;
            raceManager.followCamera = followCamera;
            raceManager.finishLine = finishLine;
            raceManager.raceUi = raceUi;
            raceManager.riverEnvironment = riverEnv;
            finishLine.raceManager = raceManager;
            finishLine.targetBoat = playerBoat;

            RebuildUiOnComponent(raceUi, raceManager);

            raceManager.CacheCourseSplineMetrics();
            raceUi.UpdateProgressDisplay(0f, 0f, raceManager.CourseLengthMeters);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[OmTouk] Integrated RaceManager, FinishLine at {finishPos}, and HUD saved to {ScenePath}");
            return saved;
        }

        static void RebuildUiOnComponent(RaceCountdownFinishUI raceUi, RaceManager raceManager)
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
            raceUi.mainMenuPanelRoot = null;
            raceUi.howToPlayPanelRoot = null;
            raceUi.playButton = null;
            raceUi.howToPlayButton = null;
            raceUi.quitButton = null;
            raceUi.howToPlayBackButton = null;
            raceUi.howToPlayPlayButton = null;
            raceUi.finishPanelRoot = null;
            raceUi.pausePanelRoot = null;
            raceUi.telemetryPanelRoot = null;
            raceUi.coinPanelRoot = null;
            raceUi.coinCountText = null;
            raceUi.timerPanelRoot = null;
            raceUi.progressPanelRoot = null;
            raceUi.timerClockText = null;
            raceUi.restartButton = null;
            raceUi.finishMainMenuButton = null;
            raceUi.resumeButton = null;
            raceUi.pauseRestartButton = null;
            raceUi.pauseHowToPlayButton = null;
            raceUi.pauseMainMenuButton = null;
            raceUi.inputHintsRow = null;
            raceUi.BuildUiIfNeeded();

            BindButton(raceUi.PlayButton, raceUi.OnPlayButtonClicked);
            BindButton(raceUi.HowToPlayButton, raceUi.OnHowToPlayButtonClicked);
            BindButton(raceUi.QuitButton, raceUi.OnQuitButtonClicked);
            BindButton(raceUi.HowToPlayBackButton, raceUi.OnHowToPlayBackButtonClicked);
            BindButton(raceUi.HowToPlayPlayButton, raceUi.OnPlayButtonClicked);
            BindButton(raceUi.RestartButton, raceUi.OnRestartButtonClicked);
            BindButton(raceUi.FinishMainMenuButton, raceUi.OnMainMenuButtonClicked);
            BindButton(raceUi.ResumeButton, raceUi.OnResumeButtonClicked);
            BindButton(raceUi.pauseRestartButton, raceUi.OnRestartButtonClicked);
            BindButton(raceUi.PauseHowToPlayButton, raceUi.OnPauseHowToPlayButtonClicked);
            BindButton(raceUi.PauseMainMenuButton, raceUi.OnMainMenuButtonClicked);

            if (raceManager != null)
            {
                raceManager.raceUi = raceUi;
                raceManager.autoStartOnPlay = false;
                raceManager.CacheCourseSplineMetrics();
                raceUi.UpdateProgressDisplay(0f, 0f, raceManager.CourseLengthMeters);
            }

            raceUi.UpdateCountdownDisplay(RaceState.PreRace, 0, false);
            raceUi.UpdateTimerDisplay(RaceState.PreRace, 0f, 0f);
            raceUi.UpdateInputHints(RaceState.PreRace);
            raceUi.UpdateBoatTelemetry();
            CoinManager coinManager = Object.FindFirstObjectByType<CoinManager>();
            if (coinManager != null)
            {
                raceUi.coinManager = coinManager;
                coinManager.raceUi = raceUi;
                raceUi.UpdateCoinDisplay(coinManager.CoinsCollected, coinManager.TotalCoins);
            }
            else
            {
                raceUi.UpdateCoinDisplay(0, 0);
            }
            raceUi.ShowMainMenuPanel();
        }

        static void BindButton(Button btn, UnityAction callback)
        {
            if (btn == null) return;
            while (btn.onClick.GetPersistentEventCount() > 0)
            {
                UnityEventTools.RemovePersistentListener(btn.onClick, 0);
            }
            UnityEventTools.AddVoidPersistentListener(btn.onClick, callback);
            btn.onClick.SetPersistentListenerState(0, UnityEventCallState.EditorAndRuntime);
        }

        static FinishLine CreateOrReplaceFinishGate(Transform parent, Vector3 worldPos, Material redMat, Material goldMat)
        {
            GameObject oldGate = GameObject.Find("FinishLine");
            if (oldGate != null) Object.DestroyImmediate(oldGate);

            GameObject gate = new GameObject("FinishLine");
            if (parent != null) gate.transform.SetParent(parent, false);

            gate.transform.position = worldPos;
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
            Player_controller playerBoat = FindPlayerBoat();
            BoatFollowCamera followCamera = Object.FindFirstObjectByType<BoatFollowCamera>();
            RiverEnvironment riverEnv = Object.FindFirstObjectByType<RiverEnvironment>();
            EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();

            bool sceneReady = scene.IsValid() && raceManager != null && finishLine != null && raceUi != null && playerBoat != null && riverEnv != null;
            Check("Scene & core race components present", sceneReady,
                $"scene={scene.IsValid()}, manager={raceManager != null}, finish={finishLine != null}, ui={raceUi != null}, boat={playerBoat != null}, river={riverEnv != null}");

            if (!sceneReady)
            {
                FinishReport(sb, ok, batch);
                return;
            }

            Check("FinishLine placed at expanded E3 finish",
                Vector3.Distance(finishLine.transform.position, AcceptedFinishPosition) < 2f,
                $"pos={finishLine.transform.position}");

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
            raceManager.riverEnvironment = riverEnv;
            raceUi.raceManager = raceManager;
            raceUi.playerBoat = playerBoat;
            raceUi.BuildUiIfNeeded();

            raceManager.CacheCourseSplineMetrics();
            Check("Course distance ~6,537 m along spline",
                raceManager.CourseLengthMeters > 6500f && raceManager.CourseLengthMeters < 6600f,
                $"courseLength={raceManager.CourseLengthMeters:F2} m");

            // 0. Main menu and How to Play flows
            Check("Main menu configured as default entry (autoStartOnPlay=false)",
                !raceManager.autoStartOnPlay
                && raceUi.mainMenuPanelRoot != null
                && raceUi.howToPlayPanelRoot != null
                && raceUi.PlayButton != null
                && raceUi.HowToPlayButton != null
                && raceUi.QuitButton != null
                && raceUi.PauseHowToPlayButton != null
                && raceUi.PauseMainMenuButton != null
                && raceUi.FinishMainMenuButton != null,
                $"autoStart={raceManager.autoStartOnPlay}, mainMenu={raceUi.mainMenuPanelRoot != null}, howToPlay={raceUi.howToPlayPanelRoot != null}");

            raceManager.ReturnToMainMenu();
            bool mainMenuOk = raceManager.CurrentState == RaceState.PreRace
                && raceUi.IsMainMenuVisible
                && !raceUi.IsHowToPlayVisible
                && !raceUi.IsPausePanelVisible
                && !raceUi.IsFinishPanelVisible
                && !raceUi.IsGameplayHudVisible
                && !playerBoat.ControlEnabled;
            raceUi.ShowHowToPlayPanel(openedFromPause: false);
            bool tutorialFromMenuOk = raceUi.IsHowToPlayVisible
                && !raceUi.IsMainMenuVisible
                && raceUi.HowToPlayPlayButton.gameObject.activeSelf;
            raceUi.CloseHowToPlayToPrevious();
            bool tutorialBackToMenuOk = !raceUi.IsHowToPlayVisible && raceUi.IsMainMenuVisible;
            Check("Main Menu and How to Play toggle cleanly",
                mainMenuOk && tutorialFromMenuOk && tutorialBackToMenuOk,
                $"mainMenuOk={mainMenuOk}, tutorialOk={tutorialFromMenuOk}, backOk={tutorialBackToMenuOk}");

            // 1. Countdown matches state
            raceManager.StartRace();
            Check("Initial state is Countdown step 3",
                raceManager.CurrentState == RaceState.Countdown
                && raceManager.CurrentCountdownStep == 3
                && raceUi.IsCountdownVisible
                && raceUi.IsGameplayHudVisible
                && !raceUi.IsMainMenuVisible
                && raceUi.CountdownDisplayText == "3"
                && !playerBoat.ControlEnabled
                && !raceUi.IsFinishPanelVisible
                && !raceUi.IsPausePanelVisible,
                $"state={raceManager.CurrentState}, step={raceManager.CurrentCountdownStep}, ui='{raceUi.CountdownDisplayText}', control={playerBoat.ControlEnabled}");

            raceManager.UpdateRaceStep(3.0f);
            Check("Countdown finishes into Racing with GO! and unlocks boat",
                raceManager.CurrentState == RaceState.Racing
                && raceManager.IsShowingGoBanner
                && raceUi.IsCountdownVisible
                && raceUi.CountdownDisplayText == "GO!"
                && playerBoat.ControlEnabled,
                $"state={raceManager.CurrentState}, ui='{raceUi.CountdownDisplayText}', control={playerBoat.ControlEnabled}");

            raceManager.UpdateRaceStep(0.9f);

            // 2. Spline progress check at the retired 890m finish
            playerBoat.transform.position = new Vector3(22f, 0f, 890f);
            raceManager.UpdateRaceStep(1.0f);
            Check("Old 890m finish does not finish race and progress is partial",
                raceManager.CurrentState == RaceState.Racing
                && raceManager.RaceProgress > 0.08f && raceManager.RaceProgress < 0.25f,
                $"state={raceManager.CurrentState}, progress={raceManager.RaceProgress:P1}, covered={raceManager.DistanceCoveredMeters:F1}m");

            // 3. Pause, How to Play from Pause, and Resume timing check
            float timeBeforePause = raceManager.ElapsedTime;
            raceManager.PauseRace();
            raceManager.UpdateRaceStep(5.0f);
            bool pausedOk = raceManager.CurrentState == RaceState.Paused
                && !playerBoat.ControlEnabled
                && raceUi.IsPausePanelVisible
                && Mathf.Abs(Time.timeScale) < 0.001f
                && Mathf.Abs(raceManager.ElapsedTime - timeBeforePause) < 0.001f;
            raceUi.ShowHowToPlayPanel(openedFromPause: true);
            raceManager.UpdateRaceStep(3.0f);
            bool pauseTutorialOk = raceUi.IsHowToPlayVisible
                && !raceUi.IsPausePanelVisible
                && !raceUi.HowToPlayPlayButton.gameObject.activeSelf
                && raceManager.CurrentState == RaceState.Paused
                && Mathf.Abs(raceManager.ElapsedTime - timeBeforePause) < 0.001f;
            raceUi.CloseHowToPlayToPrevious();
            pausedOk &= pauseTutorialOk && raceUi.IsPausePanelVisible && !raceUi.IsHowToPlayVisible;
            raceManager.ResumeRace();
            bool resumedOk = raceManager.CurrentState == RaceState.Racing
                && playerBoat.ControlEnabled
                && Mathf.Abs(Time.timeScale - 1f) < 0.001f
                && !raceUi.IsPausePanelVisible;
            Check("Pause, Tutorial-from-Pause & Resume freeze timing and toggle controls cleanly",
                pausedOk && resumedOk,
                $"pausedOk={pausedOk}, pauseTutorialOk={pauseTutorialOk}, resumedOk={resumedOk}, elapsed={raceManager.ElapsedTime:F2}");

            // The physical gate sequence and results are exercised by the Play Mode validator.
            bool checkpointLayoutReady = raceManager.Checkpoints != null && raceManager.Checkpoints.Count == 5;
            Check("Five checkpoints configured and skipped checkpoints reject finish",
                checkpointLayoutReady && !finishLine.CheckBoatFinish(boatCollider)
                && !finishLine.HasTriggered && raceManager.CurrentState == RaceState.Racing,
                $"checkpoints={raceManager.Checkpoints?.Count ?? 0}, finish={finishLine.HasTriggered}");

            raceManager.RestartRace();
            float distFromStart = Vector3.Distance(playerBoat.transform.position, startPos);
            Check("Replay resets state, timer, progress, boat pose, finish trigger, and UI",
                raceManager.CurrentState == RaceState.Countdown
                && raceManager.AttemptNumber == 2
                && Mathf.Abs(raceManager.ElapsedTime) < 0.001f
                && Mathf.Abs(raceManager.RaceProgress) < 0.001f
                && !playerBoat.ControlEnabled
                && distFromStart < 0.01f
                && !finishLine.HasTriggered
                && !raceUi.IsFinishPanelVisible
                && !raceUi.IsPausePanelVisible,
                $"state={raceManager.CurrentState}, attempt={raceManager.AttemptNumber}, dist={distFromStart:F4}");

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

        static Player_controller FindPlayerBoat()
        {
            foreach (Player_controller boat in Object.FindObjectsByType<Player_controller>(FindObjectsSortMode.None))
            {
                if (!boat.TryGetComponent<AiBoatController>(out _)) return boat;
            }
            return null;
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
