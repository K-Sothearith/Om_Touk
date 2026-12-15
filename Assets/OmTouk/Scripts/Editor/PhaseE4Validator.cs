using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
            Check("E3 spline preserved (27 knots, ~4,144.44 m)",
                sp != null && sp.Count == 27 && Mathf.Abs(splineLen - 4144.44f) < 5f,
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

            Check("Boat scale 3x & spawn (0,0,10)",
                Vector3.Distance(boat.transform.position, new Vector3(0f, 0f, 10f)) < 0.2f && Vector3.Distance(boat.transform.localScale, Vector3.one * 3f) < 0.01f,
                $"pos={boat.transform.position}, scale={boat.transform.localScale}");

            Check("FinishLine at E3 finish (43,0,3803)",
                Vector3.Distance(finishLine.transform.position, new Vector3(43f, 0f, 3803f)) < 1.5f,
                $"finishPos={finishLine.transform.position}");

            var esModule = eventSystem.GetComponent<InputSystemUIInputModule>();
            Check("InputSystemUIInputModule present", esModule != null, esModule != null ? "ok" : "missing");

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
            Player_controller boat = FindFirstObjectByType<Player_controller>();
            BoatFollowCamera cam = FindFirstObjectByType<BoatFollowCamera>();
            FinishLine finishLine = FindFirstObjectByType<FinishLine>();
            RaceCountdownFinishUI ui = FindFirstObjectByType<RaceCountdownFinishUI>();
            RiverEnvironment env = FindFirstObjectByType<RiverEnvironment>();

            if (rm == null || boat == null || cam == null || finishLine == null || ui == null || env == null)
            {
                Check("Play Mode scene references resolved", false, "missing core component");
                Finish();
                yield break;
            }

            _virtualPad = InputSystem.AddDevice<Gamepad>();

            // 1. Verify countdown locks boat
            Vector3 spawnPos = boat.transform.position;
            Check("Countdown starts locked",
                rm.CurrentState == RaceState.Countdown && !boat.ControlEnabled && ui.IsCountdownVisible && Mathf.Abs(rm.ElapsedTime) < 0.001f,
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
                    float prePauseTime = rm.ElapsedTime;
                    rm.PauseRace();
                    yield return new WaitForSecondsRealtime(0.35f);
                    bool pausedStateOk = rm.CurrentState == RaceState.Paused
                        && Time.timeScale == 0f
                        && !boat.ControlEnabled
                        && ui.IsPausePanelVisible
                        && Mathf.Abs(rm.ElapsedTime - prePauseTime) < 0.001f;
                    rm.ResumeRace();
                    Time.timeScale = 3f;
                    bool resumedOk = rm.CurrentState == RaceState.Racing
                        && boat.ControlEnabled
                        && !ui.IsPausePanelVisible;
                    Check("Pause & Resume mid-race preserve timer and toggle UI/controls",
                        pausedStateOk && resumedOk,
                        $"pausedOk={pausedStateOk}, resumedOk={resumedOk}, time={rm.ElapsedTime:F2}s");
                }

                // Check old finish Z=890 doesn't prematurely end race
                if (!passedOldFinish890 && boat.transform.position.z >= 890f)
                {
                    passedOldFinish890 = true;
                    old890DidNotFinish = rm.CurrentState == RaceState.Racing;
                    Check("Old Z=890 finish does not prematurely finish race",
                        old890DidNotFinish && rm.RaceProgress > 0.15f && rm.RaceProgress < 0.35f,
                        $"z={boat.transform.position.z:F1}, progress={rm.RaceProgress:P1}, state={rm.CurrentState}");
                }

                // Follow spline lookahead
                Vector3 localBoat = container.transform.InverseTransformPoint(boat.transform.position);
                SplineUtility.GetNearestPoint(spline, (float3)localBoat, out _, out float tNow, 12, 4);
                float distNow = spline.ConvertIndexUnit(tNow, PathIndexUnit.Normalized, PathIndexUnit.Distance);
                float lookDist = Mathf.Min(splineLen, distNow + 36f);
                float tLook = spline.ConvertIndexUnit(lookDist, PathIndexUnit.Distance, PathIndexUnit.Normalized);
                Vector3 targetWorld = container.transform.TransformPoint((Vector3)SplineUtility.EvaluatePosition(spline, tLook));
                Vector3 toTarget = targetWorld - boat.transform.position;
                toTarget.y = 0f;
                float signedAngle = Vector3.SignedAngle(boat.transform.forward, toTarget.normalized, Vector3.up);
                float steer = Mathf.Clamp(signedAngle / 28f, -1f, 1f);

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

            Check("Full course completed to FinishLine",
                rm.CurrentState == RaceState.Finished && finishLine.HasTriggered && !boat.ControlEnabled,
                $"state={rm.CurrentState}, finishTriggered={finishLine.HasTriggered}, simTime={rm.CompletionTime:F2}s, boatPos={boat.transform.position}");

            Check("HUD Finish Panel shows completion time and progress 100%",
                ui.IsFinishPanelVisible
                && ui.FinishCompletionTimeText == RaceManager.FormatRaceTime(rm.CompletionTime)
                && Mathf.Abs(rm.RaceProgress - 1f) < 0.001f
                && ui.ProgressDisplayText == "100%",
                $"finishTime='{ui.FinishCompletionTimeText}', progress='{ui.ProgressDisplayText}'");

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

            // Test physical obstacle contacts (Rock, Log, Mangrove) + recovery
            GameObject obstaclesRoot = GameObject.Find("Obstacles");
            if (obstaclesRoot != null)
            {
                foreach (string groupName in new[] { "Rocks", "Logs", "Mangroves" })
                {
                    Transform grp = obstaclesRoot.transform.Find(groupName);
                    Collider targetCol = grp != null ? grp.GetComponentInChildren<Collider>() : null;
                    if (targetCol == null) continue;

                    Vector3 targetPos = targetCol.bounds.center;
                    Vector3 approachStart = new Vector3(targetPos.x, 0f, targetPos.z - 16f);
                    Quaternion look = Quaternion.LookRotation(new Vector3(0f, 0f, 1f), Vector3.up);
                    boat.transform.SetPositionAndRotation(approachStart, look);
                    boat.Body.position = approachStart;
                    boat.Body.rotation = look;
                    boat.Body.linearVelocity = boat.transform.forward * 25f;
                    boat.Body.angularVelocity = Vector3.zero;
                    QueuePadInput(0f, true);
                    yield return new WaitForSeconds(0.9f);
                    QueuePadInput(0f, false);

                    bool waterlineOk = Mathf.Abs(boat.transform.position.y) < 0.05f;
                    bool movingOk = boat.ForwardSpeed > 1f;
                    Check($"Obstacle collision & recovery ({groupName}: {targetCol.name})",
                        waterlineOk && movingOk && rm.CurrentState == RaceState.Racing,
                        $"boatY={boat.transform.position.y:F4}, speed={boat.ForwardSpeed:F2} m/s");
                }
            }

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

            // Mid-race restart
            rm.RestartRace();
            yield return null;
            Time.timeScale = 1f;
            Check("Restart during active race resets cleanly",
                rm.CurrentState == RaceState.Countdown
                && rm.AttemptNumber == 3
                && Vector3.Distance(boat.transform.position, spawnPos) < 0.25f
                && Mathf.Abs(rm.ElapsedTime) < 0.001f,
                $"state={rm.CurrentState}, attempt={rm.AttemptNumber}, dist={Vector3.Distance(boat.transform.position, spawnPos):F3}m");

            Check("Zero runtime exceptions/errors during Play Mode",
                _runtimeErrors.Count == 0,
                _runtimeErrors.Count == 0 ? "0 errors" : string.Join(" | ", _runtimeErrors));

            Finish();
        }

        void QueuePadInput(float steerX, bool southPressed)
        {
            if (_virtualPad == null) return;
            var state = new GamepadState
            {
                leftStick = new Vector2(steerX, 0f),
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
}
