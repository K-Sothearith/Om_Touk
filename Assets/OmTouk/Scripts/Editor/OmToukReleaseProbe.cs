using System;
using System.Linq;
using OmTouk.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class OmToukReleaseProbe
{
    const string Running = "OmTouk.ReleaseProbe";
    static int step;
    static double next;
    static double deadline;
    static int errors;
    const string IsolatedKey = "OmTouk.ReleaseVerifier.20261227";

    public static void VerifyFreshSession()
    {
        var storage = new PlayerPrefsProgressStorage(IsolatedKey);
        var persisted = new CompetitiveProgressService(storage).Load();
        Require(persisted.HasBestTime && persisted.RacesCompleted == 1 &&
            persisted.LastPosition == 2 && persisted.TotalCoins == 9 &&
            persisted.RecentRuns.Count == 1 && persisted.BestTimeSeconds == 96.5f,
            "A fresh Unity process reloads the isolated PlayerPrefs record");
        storage.Clear();
        EditorApplication.Exit(0);
    }

    static OmToukReleaseProbe()
    {
        if (!SessionState.GetBool(Running, false)) return;
        EditorApplication.update += Tick;
        Application.logMessageReceived += Capture;
        deadline = EditorApplication.timeSinceStartup + 90;
    }

    public static void Begin()
    {
        VerifyClock();
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        Require(scenes.SequenceEqual(new[] {
            "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Racing.unity", "Assets/Scenes/PracticeTutorial.unity"
        }), "Build scenes and MainMenu-first order");
        foreach (string path in scenes)
        {
            var scene = EditorSceneManager.OpenScene(path);
            var objects = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true));
            Require(objects.All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0),
                scene.name + " has no missing MonoBehaviours");
            Require(objects.Where(t => t.TryGetComponent<MeshFilter>(out _))
                .All(t => t.GetComponent<MeshFilter>().sharedMesh != null ||
                    !t.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled),
                scene.name + " enabled mesh renderers have meshes");
        }
        var storage = new PlayerPrefsProgressStorage(IsolatedKey);
        storage.Clear();
        var stored = new CompetitiveProgressService(storage).TryCommitRaceResult(
            new RaceCompletionSubmission("phase6-probe", RaceMode.Competitive, 96.5f, 2, 4, 9));
        Require(stored.WasSaved, "One test record written to isolated PlayerPrefs");
        EditorSceneManager.OpenScene(scenes[0]);
        SessionState.SetBool(Running, true);
        EditorApplication.isPlaying = true;
    }

    static void VerifyClock()
    {
        const int calls = 12000;
        for (int i = 0; i < calls; i++)
        {
            float time = i * 0.625f;
            if (RaceManager.FormatRaceTime(time) != LegacyRaceTime(time))
                throw new InvalidOperationException("Clock format mismatch at " + time);
        }

        Require(true, $"Clock output matches the previous format across {calls} values");
    }

    static string LegacyRaceTime(float seconds)
    {
        int time = Mathf.FloorToInt(Mathf.Max(0f, seconds) * 100f + 0.0001f);
        return $"{time / 6000:00}:{(time / 100) % 60:00}.{time % 100:00}";
    }

    static void Capture(string message, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors++;
    }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup > deadline)
        {
            Finish(new TimeoutException("Scene flow step " + step));
            return;
        }
        if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;

        try
        {
            string target = new[] { "MainMenu", "Racing", "PracticeTutorial", "MainMenu", "PracticeTutorial", "PracticeTutorial", "MainMenu" }[step];
            if (SceneManager.GetActiveScene().name != target) return;
            var manager = UnityEngine.Object.FindFirstObjectByType<RaceManager>();
            var ui = UnityEngine.Object.FindFirstObjectByType<RaceCountdownFinishUI>();
            Require(manager != null && ui != null, target + " has race manager and UI");
            Require(Count<RaceManager>() == 1 && Count<Camera>() == 1 &&
                Count<AudioListener>() == 1 && Count<EventSystem>() == 1,
                target + " has one active manager, camera, listener and event system");

            switch (step)
            {
                case 0:
                    Require(ui.IsMainMenuVisible && manager.CurrentState == RaceState.PreRace, "Boot menu ready");
                    Require(GameObject.Find("MainMenuTitleEmblem") != null &&
                        !string.IsNullOrEmpty(ui.MainMenuRecordsSummaryText),
                        "Menu displays the title emblem and record stats");
                    ui.PlayButton.onClick.Invoke();
                    break;
                case 1:
                    Require(!manager.IsPracticeMode && manager.GetStandings().Count == 4 &&
                        (manager.CurrentState == RaceState.Countdown || manager.CurrentState == RaceState.Racing),
                        "Racing starts with one player and three rivals");
                    var crewRigs = UnityEngine.Object.FindObjectsByType<OmToukBoatCrewRig>(
                        FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                    Require(crewRigs.Length == 4, "All four racing boats have crew rigs");
                    Require(ui.HasGameplayHud && GameObject.Find("Input Indicators") == null,
                        "Gameplay HUD is rebuilt with the uncluttered visual layout");
                    manager.UpdateRaceStep(manager.countdownDuration + 1f);
                    manager.PauseRace();
                    Require(ui.IsPausePanelVisible && Time.timeScale == 0f, "Pause freezes time");
                    ui.PausePracticeButton.onClick.Invoke();
                    break;
                case 2:
                case 4:
                    Require(manager.IsPracticeMode && manager.GetStandings().Count == 1 &&
                        manager.CourseLengthMeters > 100f && manager.CourseLengthMeters < 1000f &&
                        Time.timeScale == 1f && !AudioListener.pause,
                        "Practice short course loads solo with time and audio resumed");
                    Require(GameObject.Find("Practice Obstacle") != null, "Practice obstacle is present");
                    Require(ui.HasGameplayHud && GameObject.Find("Practice Guide") != null,
                        "Practice retains its instructional HUD");
                    var records = new CompetitiveProgressService(new PlayerPrefsProgressStorage(IsolatedKey));
                    manager.ConfigureProgressService(records);
                    var before = manager.SavedProgress;
                    manager.UpdateRaceStep(manager.countdownDuration + 1f);
                    manager.UpdateRaceStep(5f);
                    manager.CompleteRace();
                    var after = manager.SavedProgress;
                    Require(manager.CurrentState == RaceState.Finished && ui.IsFinishPanelVisible &&
                        ui.FinishBestTimeText == "NOT RECORDED" && !ui.finishAttemptText.gameObject.activeSelf &&
                        before.RacesCompleted == 1 && after.RacesCompleted == before.RacesCompleted &&
                        after.TotalCoins == before.TotalCoins && after.BestTimeSeconds == before.BestTimeSeconds &&
                        after.RecentRuns.Count == before.RecentRuns.Count,
                        "Practice completion UI is shown and the isolated official record is unchanged");
                    if (step == 4) break;
                    ui.RestartButton.onClick.Invoke();
                    Require(manager.IsPracticeMode && manager.CurrentState == RaceState.Countdown &&
                        manager.GetStandings().Count == 1 && manager.ElapsedTime == 0f,
                        "Practice restart resets its clock and solo roster");
                    manager.UpdateRaceStep(manager.countdownDuration + 1f);
                    manager.PauseRace();
                    ui.PauseMainMenuButton.onClick.Invoke();
                    break;
                case 3:
                    Require(ui.IsMainMenuVisible, "Menu ready after returning from practice");
                    ui.PracticeButton.onClick.Invoke();
                    break;
                case 5:
                    Require(manager.CurrentState == RaceState.Finished, "Practice results remain open before submit");
                    var events = EventSystem.current;
                    events.SetSelectedGameObject(ui.FinishMainMenuButton.gameObject);
                    ExecuteEvents.Execute(events.currentSelectedGameObject, new BaseEventData(events),
                        ExecuteEvents.submitHandler);
                    break;
                case 6:
                    Require(ui.IsMainMenuVisible && Time.timeScale == 1f && !AudioListener.pause,
                        "Submit activates the selected Main Menu button on practice results");
                    Require(errors == 0, "No Unity runtime errors");
                    Finish(null);
                    return;
            }

            step++;
            next = EditorApplication.timeSinceStartup + (step == 5 ? 0.7 : 0.3);
        }
        catch (Exception e)
        {
            Finish(e);
        }
    }

    static int Count<T>() where T : UnityEngine.Object => UnityEngine.Object.FindObjectsByType<T>(
        FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;

    static void Require(bool pass, string label)
    {
        if (!pass) throw new InvalidOperationException(label);
        Debug.Log("[Phase6 PASS] " + label);
    }

    static void Finish(Exception failure)
    {
        Application.logMessageReceived -= Capture;
        EditorApplication.update -= Tick;
        SessionState.SetBool(Running, false);
        if (failure != null) Debug.LogException(failure);
        int exitCode = failure == null ? 0 : 1;
        EditorApplication.ExitPlaymode();
        EditorApplication.delayCall += () => EditorApplication.Exit(exitCode);
    }
}
