using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.Splines;
using OmTouk.Gameplay;
using OmTouk.World;

namespace OmTouk.GameplayEditor
{
    [InitializeOnLoad]
    public static class PhaseE4Validator
    {
        const string ScenePath = "Assets/Scenes/OmTouk.unity";
        const string SessionActiveKey = "OmTouk_E4_PlayModeActive";
        const string SessionBatchKey = "OmTouk_E4_PlayModeBatch";
        const string SessionLogPathKey = "OmTouk_E4_ResultPath";
        const string DefaultResultPath = "Docs/Integration/PhaseE4_ValidationLog.txt";

        static PhaseE4Validator()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem("Om Touk/Phase E4/Validate Full Integration (Play Mode)")]
        public static void RunMenu()
        {
            StartValidation(batch: false, resultPath: DefaultResultPath);
        }

        public static void RunBatch()
        {
            string outPath = GetArg("-e4ResultPath") ?? DefaultResultPath;
            StartValidation(batch: true, resultPath: outPath);
        }

        public static void RunSmokeBuildBatch()
        {
            string outExe = GetArg("-e4BuildPath") ?? "Builds/OmTouk_Smoke/OmTouk.exe";
            string dir = Path.GetDirectoryName(outExe);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outExe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            };

            var report = BuildPipeline.BuildPlayer(options);
            bool ok = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
            Debug.Log($"[PhaseE4Build] Result={report.summary.result}, Errors={report.summary.totalErrors}, Warnings={report.summary.totalWarnings}, Size={report.summary.totalSize}");
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static string GetArg(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == flag) return args[i + 1];
            }
            return null;
        }

        static void StartValidation(bool batch, string resultPath)
        {
            var sb = new StringBuilder();
            bool ok = true;

            void Check(string label, bool pass, string detail)
            {
                sb.AppendLine($"[{(pass ? "PASS" : "FAIL")}] {label}: {detail}");
                if (!pass) ok = false;
            }

            Check("Script compilation", !EditorUtility.scriptCompilationFailed, "no compile errors");

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var env = UnityEngine.Object.FindFirstObjectByType<RiverEnvironment>();
            var boat = UnityEngine.Object.FindFirstObjectByType<Player_controller>();
            var cam = UnityEngine.Object.FindFirstObjectByType<BoatFollowCamera>();
            var raceManager = UnityEngine.Object.FindFirstObjectByType<RaceManager>();
            var finishLine = UnityEngine.Object.FindFirstObjectByType<FinishLine>();
            var raceUi = UnityEngine.Object.FindFirstObjectByType<RaceCountdownFinishUI>();
            var eventSystem = UnityEngine.Object.FindFirstObjectByType<EventSystem>();

            Check("Scene & singletons present",
                scene.IsValid() && env != null && boat != null && cam != null && raceManager != null && finishLine != null && raceUi != null && eventSystem != null,
                $"scene={scene.IsValid()}, env={env != null}, boat={boat != null}, cam={cam != null}, rm={raceManager != null}, fl={finishLine != null}, ui={raceUi != null}, es={eventSystem != null}");

            if (!ok)
            {
                WriteResultAndMaybeExit(resultPath, sb.ToString(), false, batch);
                return;
            }

            // Check no duplicate cameras / audio listeners / event systems / managers
            int camCount = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;
            int listenerCount = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;
            int esCount = UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;
            int rmCount = UnityEngine.Object.FindObjectsByType<RaceManager>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;
            Check("No duplicate cameras, AudioListeners, EventSystems, or RaceManagers",
                camCount == 1 && listenerCount <= 1 && esCount == 1 && rmCount == 1,
                $"cameras={camCount}, listeners={listenerCount}, eventSystems={esCount}, raceManagers={rmCount}");

            // Check E3 environment counts
            Spline sp = env.riverSpline != null && env.riverSpline.Splines.Count > 0 ? env.riverSpline.Splines[0] : null;
            float splineLen = sp != null ? sp.GetLength() : 0f;
            Check("Expanded course spline (27 knots, ~6,631 m)",
                sp != null && sp.Count == 27 && Mathf.Abs(splineLen - 6631.1f) < 5f,
                $"knots={(sp != null ? sp.Count : 0)}, length={splineLen:F2} m");

            GameObject sceneryRoot = GameObject.Find("Scenery");
            int sceneryZones = sceneryRoot != null ? sceneryRoot.transform.childCount : 0;
            int sceneryColliders = sceneryRoot != null ? sceneryRoot.GetComponentsInChildren<Collider>(true).Length : -1;
            Check("E3 scenery zones preserved & collider-free",
                sceneryZones == 5 && sceneryColliders == 0,
                $"zones={sceneryZones}, colliders={sceneryColliders}");

            GameObject obstaclesRoot = GameObject.Find("Obstacles");
            int obstacleColliders = obstaclesRoot != null ? obstaclesRoot.GetComponentsInChildren<Collider>(true).Length : 0;
            Check("E2/E2.5 obstacles preserved (187 colliders)",
                obstacleColliders == 187,
                $"obstacleColliders={obstacleColliders}");

            Check("Boat scale 3x & spawn (-3,0,10)",
                Vector3.Distance(boat.transform.position, new Vector3(-3f, 0f, 10f)) < 0.2f && Vector3.Distance(boat.transform.localScale, Vector3.one * 3f) < 0.01f,
                $"pos={boat.transform.position}, scale={boat.transform.localScale}");

            Check("FinishLine at the extended finish",
                Vector3.Distance(finishLine.transform.position, new Vector3(68.8f, 0f, 6078.8f)) < 1.5f,
                $"finishPos={finishLine.transform.position}");

            var esModule = eventSystem.GetComponent<InputSystemUIInputModule>();
            Check("EventSystem input is configured",
                esModule != null && esModule.isActiveAndEnabled && esModule.actionsAsset != null,
                esModule != null && esModule.actionsAsset != null ? "actions assigned" : "missing module or actions");

            var finishTrigger = finishLine.GetComponent<BoxCollider>();
            Check("Saved race and menu references are complete",
                raceManager.playerBoat == boat && raceManager.followCamera == cam &&
                raceManager.finishLine == finishLine && raceManager.raceUi == raceUi && raceManager.riverEnvironment == env &&
                finishLine.raceManager == raceManager && finishLine.targetBoat == boat &&
                finishTrigger != null && finishTrigger.enabled && finishTrigger.isTrigger &&
                raceUi.raceManager == raceManager && raceUi.playerBoat == boat &&
                raceUi.finishTimeValueText != null && raceUi.pausePanelRoot != null && raceUi.mainMenuPanelRoot != null &&
                !raceManager.autoStartOnPlay &&
                raceUi.PlayButton != null && raceUi.PracticeButton != null && raceUi.QuitButton != null &&
                raceUi.RestartButton != null && raceUi.FinishMainMenuButton != null &&
                raceUi.ResumeButton != null && raceUi.pauseRestartButton != null &&
                raceUi.PausePracticeButton != null && raceUi.PauseMainMenuButton != null,
                "manager, boat, camera, spline, finish trigger, menus and buttons");
            int canvasCount = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            SerializedProperty debugHud = new SerializedObject(boat).FindProperty("showDebugHud");
            Check("Unified HUD is the only gameplay canvas",
                canvasCount == 1 && debugHud != null && !debugHud.boolValue,
                $"canvases={canvasCount}, debugHud={debugHud?.boolValue}");

            if (!ok)
            {
                WriteResultAndMaybeExit(resultPath, sb.ToString(), false, batch);
                return;
            }

            // Write pre-play header and enter Play Mode
            string dir = Path.GetDirectoryName(resultPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(resultPath, sb.ToString());

            SessionState.SetBool(SessionActiveKey, true);
            SessionState.SetBool(SessionBatchKey, batch);
            SessionState.SetString(SessionLogPathKey, resultPath);

            EditorApplication.EnterPlaymode();
        }

        static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            if (!SessionState.GetBool(SessionActiveKey, false)) return;

            bool batch = SessionState.GetBool(SessionBatchKey, false);
            string resultPath = SessionState.GetString(SessionLogPathKey, DefaultResultPath);

            var driverGo = new GameObject("PhaseE4PlayModeDriver");
            UnityEngine.Object.DontDestroyOnLoad(driverGo);
            var driver = driverGo.AddComponent<PhaseE4PlayModeDriver>();
            driver.Begin(batch, resultPath);
        }

        static void WriteResultAndMaybeExit(string path, string content, bool ok, bool batch)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path, content);
            Debug.Log(content);
            if (batch)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        internal static void FinishFromPlayMode(bool ok, string summary, bool batch, string resultPath)
        {
            SessionState.SetBool(SessionActiveKey, false);
            SessionState.SetBool(SessionBatchKey, false);

            string existing = File.Exists(resultPath) ? File.ReadAllText(resultPath) : string.Empty;
            string combined = existing + "\n" + summary + $"\nRESULT: {(ok ? "ALL CHECKS PASSED" : "FAILURES PRESENT")}\n";
            File.WriteAllText(resultPath, combined);
            Debug.Log("[PhaseE4Validation]\n" + combined);

            EditorApplication.ExitPlaymode();
            if (batch)
            {
                EditorApplication.delayCall += () => EditorApplication.Exit(ok ? 0 : 1);
            }
        }
    }

    internal class PhaseE4PlayModeDriver : MonoBehaviour
    {
        readonly StringBuilder _sb = new StringBuilder();
        readonly List<string> _runtimeErrors = new List<string>();
        bool _allOk = true;
        bool _batch;
        string _resultPath;
        Gamepad _virtualPad;
        Keyboard _virtualKb;

        public void Begin(bool batch, string resultPath)
        {
            _batch = batch;
            _resultPath = resultPath;
            Application.logMessageReceived += OnLog;
            StartCoroutine(RunRoutine());
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            if (_virtualPad != null)
            {
                InputSystem.RemoveDevice(_virtualPad);
                _virtualPad = null;
            }
            if (_virtualKb != null)
            {
                InputSystem.RemoveDevice(_virtualKb);
                _virtualKb = null;
            }
            Time.timeScale = 1f;
        }

        void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
            {
                _runtimeErrors.Add($"[{type}] {condition}");
            }
        }

        void Check(string label, bool pass, string detail)
        {
            _sb.AppendLine($"[{(pass ? "PASS" : "FAIL")}] {label}: {detail}");
            if (!pass) _allOk = false;
        }

        IEnumerator RunRoutine()
        {
            yield return null;

            RaceManager rm = FindFirstObjectByType<RaceManager>();
            Player_controller boat = rm != null ? rm.playerBoat : null;
            BoatFollowCamera cam = FindFirstObjectByType<BoatFollowCamera>();
            FinishLine finishLine = FindFirstObjectByType<FinishLine>();
            RaceCountdownFinishUI ui = FindFirstObjectByType<RaceCountdownFinishUI>();
            RiverEnvironment env = FindFirstObjectByType<RiverEnvironment>();
            CoinManager coinManager = FindFirstObjectByType<CoinManager>();

            if (rm == null || boat == null || cam == null || finishLine == null || ui == null || env == null)
            {
                Check("Play Mode scene references resolved", false, "missing core component");
                Finish();
                yield break;
            }

            var testStorage = new InMemoryProgressStorage();
            var testProgress = new CompetitiveProgressService(testStorage);
            rm.ConfigureProgressService(testProgress);

            Check("First launch displays default records and no invalid best time",
                !rm.SavedProgress.HasBestTime
                && rm.SavedProgress.RacesCompleted == 0
                && rm.SavedProgress.TotalCoins == 0
                && ui.MainMenuRecordsSummaryText.Contains("BEST=--:--.--")
                && ui.MainMenuRecordsSummaryText.Contains("LAST=--:--.--")
                && ui.MainMenuRecordsSummaryText.Contains("POS=—")
                && ui.MainMenuRecordsSummaryText.Contains("RACES=0")
                && ui.MainMenuRecordsSummaryText.Contains("COINS=0"),
                ui.MainMenuRecordsSummaryText);

            Check("Gameplay HUD references are complete after startup",
                ui.HasGameplayHud && ui.countdownNumberText != null && ui.timerClockText != null &&
                ui.progressPercentText != null && ui.speedValueText != null && ui.timerPanelRoot != null,
                "countdown, timer, course progress and speed are initialized");

            _virtualPad = InputSystem.AddDevice<Gamepad>();
            int finishEvents = 0;
            rm.OnRaceFinished += (_, _, _) => finishEvents++;
            var playerCheckpoints = new List<int>();
            rm.OnCheckpointReached += racer =>
            {
                if (racer.Boat == boat) playerCheckpoints.Add(racer.LastCheckpointIndex);
            };
            // 0. Verify Main Menu boot state, navigation links, Practice placeholder, and Quit listener
            Vector3 spawnPos = boat.transform.position;
            Check("Main menu shown on boot with HUD hidden and boat locked",
                rm.CurrentState == RaceState.PreRace
                && ui.IsMainMenuVisible
                && !ui.IsPausePanelVisible
                && !ui.IsFinishPanelVisible
                && !ui.IsGameplayHudVisible
                && !boat.ControlEnabled
                && Mathf.Abs(rm.ElapsedTime) < 0.001f,
                $"state={rm.CurrentState}, mainMenu={ui.IsMainMenuVisible}, hud={ui.IsGameplayHudVisible}, control={boat.ControlEnabled}");

            // Verify explicit keyboard/gamepad navigation cycle on Main Menu
            bool mainNavOk = EventSystem.current != null
                && EventSystem.current.currentSelectedGameObject == ui.PlayButton.gameObject
                && ui.PlayButton.navigation.selectOnDown == ui.PracticeButton
                && ui.PracticeButton.navigation.selectOnDown == ui.QuitButton
                && ui.QuitButton.navigation.selectOnDown == ui.PlayButton
                && ui.QuitButton.onClick.GetPersistentEventCount() > 0
                && ui.FinishMainMenuButton.onClick.GetPersistentEventCount() > 0;
            Check("Main menu keyboard/gamepad navigation and Quit binding ready",
                mainNavOk,
                $"selected='{EventSystem.current?.currentSelectedGameObject?.name}', quitListeners={ui.QuitButton.onClick.GetPersistentEventCount()}");

            // Verify R hotkey does not launch a race from Main Menu
            _virtualKb = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(_virtualKb, new KeyboardState(Key.R));
            yield return null;
            InputSystem.QueueStateEvent(_virtualKb, new KeyboardState());
            yield return null;
            Check("Reset hotkey ignored on Main Menu",
                rm.CurrentState == RaceState.PreRace && ui.IsMainMenuVisible,
                $"state={rm.CurrentState}, mainMenu={ui.IsMainMenuVisible}");

            ui.PracticeButton.onClick.Invoke();
            yield return null;
            Check("Main menu Practice button is unwired",
                ui.IsMainMenuVisible && rm.CurrentState == RaceState.PreRace
                    && ui.PracticeButton.onClick.GetPersistentEventCount() == 0,
                $"state={rm.CurrentState}, menu={ui.IsMainMenuVisible}");

            // Click PLAY on Main Menu to begin race countdown
            ui.PlayButton.onClick.Invoke();
            yield return null;

            Check("Four racers start at CP-0 with unique identities",
                rm.Racers.Count == 4 && rm.Racers.All(racer => racer.LastCheckpointIndex == 0)
                && rm.Racers.Select(racer => racer.RacerId).Distinct().Count() == 4,
                $"racers={rm.Racers.Count}");

            var opponentStarts = rm.Racers.Where(racer => racer.Opponent != null)
                .Select(racer => (Racer: racer, Start: racer.Boat.transform.position)).ToArray();

            // 1. Verify countdown locks boat
            Check("Countdown starts locked",
                rm.CurrentState == RaceState.Countdown && !boat.ControlEnabled && ui.IsCountdownVisible && ui.IsGameplayHudVisible && !ui.IsMainMenuVisible && Mathf.Abs(rm.ElapsedTime) < 0.001f,
                $"state={rm.CurrentState}, control={boat.ControlEnabled}, countdown='{ui.CountdownDisplayText}'");

            // Attempt steering/paddling during countdown — boat must not move
            QueuePadInput(1f, true);
            yield return new WaitForSecondsRealtime(0.4f);
            QueuePadInput(0f, false);
            float countdownDrift = Vector3.Distance(boat.transform.position, spawnPos);
            Check("Boat cannot race before countdown completes",
                countdownDrift < 0.1f && rm.CurrentState == RaceState.Countdown,
                $"drift={countdownDrift:F4} m, state={rm.CurrentState}");

            // 2. Wait for GO / Racing
            float waitTimeout = 5f;
            while (rm.CurrentState != RaceState.Racing && waitTimeout > 0f)
            {
                waitTimeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            Check("Race enters Racing and unlocks boat",
                rm.CurrentState == RaceState.Racing && boat.ControlEnabled && ui.CountdownDisplayText == "GO!",
                $"state={rm.CurrentState}, control={boat.ControlEnabled}, banner='{ui.CountdownDisplayText}'");

            // 3. Drive full course along spline with rhythmic paddling
            Time.timeScale = 3f; // 3x simulation speed matching E2.5/E3 automated validation runs
            SplineContainer container = env.riverSpline;
            Spline spline = container.Splines[0];
            float splineLen = spline.GetLength();
            RaceValidationRoute route = null;
            try
            {
                route = new RaceValidationRoute(env, container, spline);
            }
            catch (InvalidOperationException error)
            {
                Check("Virtual gamepad route can reach the finish", false, error.Message);
            }
            if (route == null)
            {
                Finish();
                yield break;
            }

            int paddleEvents = 0;
            int perfectCount = 0;
            int goodCount = 0;
            void OnPaddle(PaddleGrade g, int combo)
            {
                paddleEvents++;
                if (g == PaddleGrade.Perfect) perfectCount++;
                else if (g == PaddleGrade.Good) goodCount++;
            }
            boat.OnPaddleEvaluated += OnPaddle;

            float peakSpeed = 0f;
            float cruiseSamplesSum = 0f;
            int cruiseSamplesCount = 0;
            bool passedOldFinish890 = false;
            bool pauseTested = false;
            bool activeHudMatchesRace = false;
            bool old890DidNotFinish = true;
            float maxCamDist = 0f;
            int maxPaddleStreakCooldown = 0;
            bool wasOnBeatWindow = false;

            float simSafety = 220f; // simulated seconds cap
            float elapsedSim = 0f;

            while (rm.CurrentState == RaceState.Racing && elapsedSim < simSafety)
            {
                float dt = Time.fixedDeltaTime;
                elapsedSim += dt;

                // Test Pause & Resume around 15% progress
                if (!pauseTested && rm.RaceProgress >= 0.15f)
                {
                    pauseTested = true;
                    ui.UpdateBoatTelemetry();
                    activeHudMatchesRace = rm.ElapsedTime > 0f &&
                        ui.TimerDisplayText == RaceManager.FormatRaceTime(rm.ElapsedTime) &&
                        ui.ProgressDisplayText == $"{Mathf.RoundToInt(rm.RaceProgress * 100f)}%" &&
                        ui.SpeedDisplayText == $"{Mathf.Max(0f, boat.ForwardSpeed):F1} m/s";
                    float prePauseTime = rm.ElapsedTime;
                    InputSystem.QueueStateEvent(_virtualPad, new GamepadState().WithButton(GamepadButton.Start));
                    yield return null;
                    QueuePadInput(0f, false);
                    yield return new WaitForSecondsRealtime(0.35f);
                    bool pausedStateOk = rm.CurrentState == RaceState.Paused
                        && Time.timeScale == 0f
                        && !boat.ControlEnabled
                        && ui.IsPausePanelVisible
                        && Mathf.Abs(rm.ElapsedTime - prePauseTime) < 0.15f;
                    float pausedTime = rm.ElapsedTime;
                    Vector3 pausedPlayerPos = boat.Body.position;
                    Vector3 pausedPlayerVel = boat.Body.linearVelocity;
                    AiBoatController firstAi = rm.Racers.Select(r => r.Opponent).FirstOrDefault(o => o != null);
                    Vector3 pausedAiPos = firstAi != null ? firstAi.transform.position : Vector3.zero;
                    QueuePadInput(1f, true);
                    yield return new WaitForSecondsRealtime(0.25f);
                    QueuePadInput(0f, false);
                    float playerPauseDrift = Vector3.Distance(boat.Body.position, pausedPlayerPos);
                    float aiPauseDrift = firstAi != null ? Vector3.Distance(firstAi.transform.position, pausedAiPos) : 0f;
                    bool physicsFrozenOk = playerPauseDrift < 0.001f
                        && aiPauseDrift < 0.001f
                        && Vector3.Distance(boat.Body.linearVelocity, pausedPlayerVel) < 0.001f;
                    pausedStateOk &= physicsFrozenOk && Mathf.Abs(rm.ElapsedTime - pausedTime) < 0.001f;

                    ui.PausePracticeButton.onClick.Invoke();
                    bool pausePracticeOk = ui.IsPausePanelVisible && rm.CurrentState == RaceState.Paused
                        && ui.PausePracticeButton.onClick.GetPersistentEventCount() == 0
                        && Mathf.Abs(rm.ElapsedTime - pausedTime) < 0.001f;

                    ui.ResumeButton.onClick.Invoke();
                    Time.timeScale = 3f;
                    bool resumedOk = rm.CurrentState == RaceState.Racing
                        && boat.ControlEnabled
                        && !ui.IsPausePanelVisible;
                    Check("Pause freezes physics and timer, Practice is unwired, and Resume works",
                        pausedStateOk && pausePracticeOk && resumedOk,
                        $"pausedOk={pausedStateOk}, physFrozen={physicsFrozenOk}, pDrift={playerPauseDrift:F5}, aiDrift={aiPauseDrift:F5}, practiceUnwired={pausePracticeOk}, resumedOk={resumedOk}, time={rm.ElapsedTime:F2}s");
                }

                // Check old finish Z=890 doesn't prematurely end race
                if (!passedOldFinish890 && boat.transform.position.z >= 890f)
                {
                    passedOldFinish890 = true;
                    old890DidNotFinish = rm.CurrentState == RaceState.Racing;
                    Check("Old Z=890 finish does not prematurely finish race",
                        old890DidNotFinish && rm.RaceProgress > 0.08f && rm.RaceProgress < 0.25f,
                        $"z={boat.transform.position.z:F1}, progress={rm.RaceProgress:P1}, state={rm.CurrentState}");
                }

                // Aim down the planned route using the normal steering input.
                Vector3 localBoat = container.transform.InverseTransformPoint(boat.transform.position);
                SplineUtility.GetNearestPoint(spline, (float3)localBoat, out _, out float tNow, 12, 4);
                float distNow = spline.ConvertIndexUnit(tNow, PathIndexUnit.Normalized, PathIndexUnit.Distance);
                float lookDist = Mathf.Min(splineLen, distNow + 22f);
                Vector3 targetWorld = route.Evaluate(lookDist);
                Vector3 toTarget = targetWorld - boat.transform.position;
                toTarget.y = 0f;
                float signedAngle = Vector3.SignedAngle(boat.transform.forward, toTarget.normalized, Vector3.up);
                float steer = Mathf.Clamp((signedAngle - boat.CurrentYawRateDeg * .08f) / 22f, -1f, 1f);

                // Beat-timed paddle input
                bool inBeatWindow = boat.BeatPhase < 0.10f || boat.BeatPhase > 0.90f;
                bool pressPaddle = inBeatWindow && !wasOnBeatWindow && maxPaddleStreakCooldown <= 0;
                wasOnBeatWindow = inBeatWindow;
                if (pressPaddle) maxPaddleStreakCooldown = 8;
                if (maxPaddleStreakCooldown > 0) maxPaddleStreakCooldown--;

                QueuePadInput(steer, pressPaddle);

                peakSpeed = Mathf.Max(peakSpeed, boat.ForwardSpeed);
                if (boat.ForwardSpeed > 18f)
                {
                    cruiseSamplesSum += boat.ForwardSpeed;
                    cruiseSamplesCount++;
                }
                maxCamDist = Mathf.Max(maxCamDist, Vector3.Distance(cam.transform.position, boat.transform.position));

                yield return new WaitForFixedUpdate();
            }

            QueuePadInput(0f, false);
            boat.OnPaddleEvaluated -= OnPaddle;
            Time.timeScale = 1f;

            Check("Player physically reaches four downstream gates in order",
                playerCheckpoints.SequenceEqual(new[] { 1, 2, 3, 4 }),
                $"crossings={string.Join(",", playerCheckpoints)}");
            Check("Full course completed to FinishLine",
                rm.CurrentState == RaceState.Finished && finishLine.HasTriggered && !boat.ControlEnabled && finishEvents == 1,
                $"state={rm.CurrentState}, finishTriggered={finishLine.HasTriggered}, finishEvents={finishEvents}, simTime={rm.CompletionTime:F2}s, boatPos={boat.transform.position}");
            int movingOpponents = opponentStarts.Count(entry =>
                Vector3.Distance(entry.Racer.Boat.transform.position, entry.Start) > 100f);
            Check("All three AI opponents drive beyond the starting area",
                opponentStarts.Length == 3 && movingOpponents == 3,
                $"opponents={opponentStarts.Length}, moved more than 100 m={movingOpponents}");
            Check("Active HUD reflects live timer, spline progress and boat speed",
                activeHudMatchesRace, $"HUD matched the manager and controller at 15% progress={activeHudMatchesRace}");

            int expectedCoinsAfterLap = coinManager != null ? Mathf.Max(0, coinManager.CoinsCollected) : 0;
            CompetitiveProgressSnapshot afterFirstFinish = rm.SavedProgress;
            Check("HUD Finish Panel shows completion time and progress 100%",
                ui.IsFinishPanelVisible
                && ui.FinishCompletionTimeText == RaceManager.FormatRaceTime(rm.CompletionTime)
                && ui.FinishBestTimeText == RaceManager.FormatRaceTime(rm.CompletionTime)
                && ui.FinishRecordBadgeText == "FIRST TIME"
                && Mathf.Abs(rm.RaceProgress - 1f) < 0.001f
                && ui.ProgressDisplayText == "100%",
                $"finishTime='{ui.FinishCompletionTimeText}', best='{ui.FinishBestTimeText}', badge='{ui.FinishRecordBadgeText}', progress='{ui.ProgressDisplayText}'");

            rm.CompleteRace();
            ui.ShowFinishPanel(rm.CompletionTime, rm.BestTime, true, rm.AttemptNumber, true, true);
            CompetitiveProgressSnapshot afterDuplicateFinish = rm.SavedProgress;
            Check("Valid completion persists progress once and ignores repeated finish callbacks",
                afterFirstFinish.HasBestTime
                && Mathf.Abs(afterFirstFinish.BestTimeSeconds - rm.CompletionTime) < 0.001f
                && Mathf.Abs(afterFirstFinish.LastRaceTimeSeconds - rm.CompletionTime) < 0.001f
                && afterFirstFinish.LastPosition >= 1
                && afterFirstFinish.RacesCompleted == 1
                && afterFirstFinish.TotalCoins == expectedCoinsAfterLap
                && afterFirstFinish.RecentRuns.Count == 1
                && afterDuplicateFinish.RacesCompleted == 1
                && afterDuplicateFinish.TotalCoins == expectedCoinsAfterLap
                && afterDuplicateFinish.RecentRuns.Count == 1
                && finishEvents == 1
                && ui.FinishRecordsSummaryText.Contains($"RACES=1"),
                $"summary='{ui.FinishRecordsSummaryText}', coins={afterDuplicateFinish.TotalCoins}/{expectedCoinsAfterLap}, finishEvents={finishEvents}");

            float meanSpeed = cruiseSamplesCount > 0 ? cruiseSamplesSum / cruiseSamplesCount : 0f;
            Check("High-speed gameplay & rhythmic paddling active",
                peakSpeed > 40f && meanSpeed > 24f && paddleEvents > 15 && (perfectCount + goodCount) > 10,
                $"peak={peakSpeed:F2} m/s, mean={meanSpeed:F2} m/s, paddles={paddleEvents} (P={perfectCount}, G={goodCount})");

            Check("Follow camera stayed locked near boat",
                maxCamDist < 55f && !float.IsNaN(cam.transform.position.x),
                $"maxCamDist={maxCamDist:F2} m");

            // 4. Restart after finish, representative obstacle/bank collision checks, and mid-race restart
            ui.RestartButton.onClick.Invoke();
            yield return null;
            bool resetAfterFinishOk = rm.CurrentState == RaceState.Countdown
                && rm.Racers.Count == 4 && rm.Racers.All(racer => racer.LastCheckpointIndex == 0 && !racer.HasFinished)
                && rm.AttemptNumber == 2
                && Mathf.Abs(rm.ElapsedTime) < 0.001f
                && Mathf.Abs(rm.RaceProgress) < 0.001f
                && !finishLine.HasTriggered
                && !ui.IsFinishPanelVisible
                && Vector3.Distance(boat.transform.position, spawnPos) < 0.25f;
            Check("Restart after finish resets boat, timer, progress, finish trigger, and UI",
                resetAfterFinishOk,
                $"state={rm.CurrentState}, attempt={rm.AttemptNumber}, distFromSpawn={Vector3.Distance(boat.transform.position, spawnPos):F3}m");

            // Wait for racing
            Time.timeScale = 3f;
            float tWait = 4f;
            while (rm.CurrentState != RaceState.Racing && tWait > 0f)
            {
                tWait -= Time.unscaledDeltaTime;
                yield return null;
            }

            // Approach each hazard from the open channel and steer along the bank after contact.
            GameObject obstaclesRoot = GameObject.Find("Obstacles");
            var contactProbe = boat.gameObject.AddComponent<PhaseE4ContactProbe>();
            yield return CheckObstacle(boat, rm, container, spline, obstaclesRoot, contactProbe, "Rocks/River Rock 16");
            yield return CheckObstacle(boat, rm, container, spline, obstaclesRoot, contactProbe, "Logs/Floating Log 06");
            yield return CheckObstacle(boat, rm, container, spline, obstaclesRoot, contactProbe, "Mangroves/Eastern Wetland/Mangrove 01");

            // Test riverbank physical collision & recovery
            Vector3 bankStart = new Vector3(10f, 0f, 40f);
            Quaternion bankRot = Quaternion.Euler(0f, 65f, 0f);
            boat.transform.SetPositionAndRotation(bankStart, bankRot);
            boat.Body.position = bankStart;
            boat.Body.rotation = bankRot;
            boat.Body.linearVelocity = boat.transform.forward * 25f;
            boat.Body.angularVelocity = Vector3.zero;
            yield return new WaitForSeconds(1.0f);
            bool bankWaterlineOk = Mathf.Abs(boat.transform.position.y) < 0.05f && boat.transform.position.x < 35f;
            Check("Riverbank collision keeps boat inside course & on waterline",
                bankWaterlineOk,
                $"pos={boat.transform.position}, speed={boat.ForwardSpeed:F2} m/s");

            // Restart the active attempt from the pause menu.
            rm.PauseRace();
            ui.pauseRestartButton.onClick.Invoke();
            yield return null;
            Time.timeScale = 1f;
            Check("Restart during active race resets cleanly",
                rm.CurrentState == RaceState.Countdown
                && rm.AttemptNumber == 3
                && Vector3.Distance(boat.transform.position, spawnPos) < 0.25f
                && Mathf.Abs(rm.ElapsedTime) < 0.001f,
                $"state={rm.CurrentState}, attempt={rm.AttemptNumber}, dist={Vector3.Distance(boat.transform.position, spawnPos):F3}m");

            // Return to Main Menu from Pause Menu.
            Time.timeScale = 3f;
            float waitBack = 4f;
            while (rm.CurrentState != RaceState.Racing && waitBack > 0f)
            {
                waitBack -= Time.unscaledDeltaTime;
                yield return null;
            }
            rm.PauseRace();
            ui.PauseMainMenuButton.onClick.Invoke();
            yield return null;
            Check("Main Menu from Pause restores timeScale, resets race, and shows menu",
                rm.CurrentState == RaceState.PreRace
                && Mathf.Abs(Time.timeScale - 1f) < 0.001f
                && ui.IsMainMenuVisible
                && !ui.IsPausePanelVisible
                && !ui.IsGameplayHudVisible
                && !boat.ControlEnabled
                && Vector3.Distance(boat.transform.position, spawnPos) < 0.25f
                && Mathf.Abs(rm.ElapsedTime) < 0.001f,
                $"state={rm.CurrentState}, timeScale={Time.timeScale}, mainMenu={ui.IsMainMenuVisible}, hud={ui.IsGameplayHudVisible}");

            if (_virtualKb != null)
            {
                InputSystem.RemoveDevice(_virtualKb);
                _virtualKb = null;
            }

            Check("Zero runtime exceptions/errors during Play Mode",
                _runtimeErrors.Count == 0,
                _runtimeErrors.Count == 0 ? "0 errors" : string.Join(" | ", _runtimeErrors));

            Finish();
        }

        IEnumerator CheckObstacle(Player_controller boat, RaceManager raceManager, SplineContainer container,
            Spline spline, GameObject obstaclesRoot, PhaseE4ContactProbe probe, string path)
        {
            Transform obstacle = obstaclesRoot != null ? obstaclesRoot.transform.Find(path) : null;
            if (obstacle == null)
            {
                Check($"Obstacle contact and recovery ({path})", false, "test obstacle missing");
                yield break;
            }

            Vector3 localObstacle = container.transform.InverseTransformPoint(obstacle.position);
            SplineUtility.GetNearestPoint(spline, (float3)localObstacle, out float3 nearest, out float station, 12, 4);
            Vector3 channel = container.transform.TransformPoint((Vector3)nearest);
            Vector3 downstream = container.transform.TransformDirection((Vector3)SplineUtility.EvaluateTangent(spline, station));
            downstream.y = 0f;

            // For a mangrove, aim at the root nearest the channel rather than the trunk against the bank.
            Vector3 target = obstacle.position;
            float closest = float.PositiveInfinity;
            foreach (Collider collider in obstacle.GetComponentsInChildren<Collider>())
            {
                Vector3 center = collider.bounds.center;
                float distance = (center - channel).sqrMagnitude;
                if (distance >= closest) continue;
                closest = distance;
                target = center;
            }
            target.y = 0f;
            Vector3 approach = target - channel;
            approach.y = 0f;
            approach.Normalize();
            Vector3 start = target - approach * 14f;
            Quaternion rotation = Quaternion.LookRotation(approach);
            boat.transform.SetPositionAndRotation(start, rotation);
            boat.Body.position = start;
            boat.Body.rotation = rotation;
            boat.Body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
            boat.Body.linearVelocity = approach * 47f;

            probe.Target = obstacle;
            probe.Hit = null;
            QueuePadInput(0f, false);
            float remaining = 1.5f;
            while (probe.Hit == null && remaining > 0f)
            {
                yield return new WaitForFixedUpdate();
                remaining -= Time.fixedDeltaTime;
            }
            bool contacted = probe.Hit != null;

            if (contacted)
            {
                Vector3 recoveryTarget = channel + downstream.normalized * 18f;
                float recoverRemaining = 3.5f;
                while (recoverRemaining > 0f)
                {
                    Vector3 toChannel = recoveryTarget - boat.Body.position;
                    toChannel.y = 0f;
                    float angle = Vector3.SignedAngle(boat.transform.forward, toChannel, Vector3.up);
                    QueuePadInput(Mathf.Clamp(angle / 20f, -1f, 1f), false, Mathf.Abs(angle) > 35f);
                    yield return new WaitForFixedUpdate();
                    recoverRemaining -= Time.fixedDeltaTime;
                    if (Vector3.Distance(boat.Body.position, probe.ImpactPosition) > 8f && boat.ForwardSpeed > 5f)
                        break;
                }
            }

            QueuePadInput(0f, false);
            float separation = contacted ? Vector3.Distance(boat.Body.position, probe.ImpactPosition) : 0f;
            Check($"Obstacle contact and recovery ({obstacle.name})",
                contacted && separation > 8f && boat.ForwardSpeed > 5f &&
                Mathf.Abs(boat.transform.position.y) < 0.05f && raceManager.CurrentState == RaceState.Racing,
                $"contact={(contacted ? probe.Hit.name : "none")}, separation={separation:F2} m, speed={boat.ForwardSpeed:F2} m/s");
        }

        void QueuePadInput(float steerX, bool southPressed, bool brake = false)
        {
            if (_virtualPad == null) return;
            var state = new GamepadState
            {
                leftStick = new Vector2(steerX, 0f),
                leftTrigger = brake ? 1f : 0f,
                buttons = southPressed ? (uint)(1 << (int)GamepadButton.South) : 0u
            };
            InputSystem.QueueStateEvent(_virtualPad, state);
        }

        void Finish()
        {
            Time.timeScale = 1f;
            PhaseE4Validator.FinishFromPlayMode(_allOk, _sb.ToString(), _batch, _resultPath);
            Destroy(gameObject);
        }
    }

    internal sealed class PhaseE4ContactProbe : MonoBehaviour
    {
        public Transform Target;
        public Collider Hit;
        public Vector3 ImpactPosition;

        void OnCollisionEnter(Collision collision)
        {
            if (Hit != null || Target == null || !collision.collider.transform.IsChildOf(Target)) return;
            Hit = collision.collider;
            ImpactPosition = transform.position;
        }
    }

}
