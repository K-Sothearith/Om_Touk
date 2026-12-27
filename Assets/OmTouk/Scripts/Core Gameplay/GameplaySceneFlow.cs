using UnityEngine;
using UnityEngine.SceneManagement;

namespace OmTouk.Gameplay
{
    public static class GameplaySceneFlow
    {
        public const string MainMenuScene = "MainMenu";
        public const string RacingScene = "Racing";
        public const string PracticeScene = "PracticeTutorial";

        public static void LoadMainMenu() => LoadScene(MainMenuScene);
        public static void LoadRacing() => LoadScene(RacingScene);
        public static void LoadPractice() => LoadScene(PracticeScene);

        static void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"Cannot load scene '{sceneName}': it is not included in the build settings.");
                return;
            }
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        }
    }
}
