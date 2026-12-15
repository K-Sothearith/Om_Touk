using UnityEngine;
using UnityEngine.InputSystem;

public class RaceTest : MonoBehaviour
{
    void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            Debug.Log("SPACE PRESSED!");

            if (RaceManager.Instance != null)
            {
                Debug.Log("RaceManager Found!");
                RaceManager.Instance.StartCountdown();
            }
            else
            {
                Debug.LogError("RaceManager Instance is NULL!");
            }
        }
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (RaceManager.Instance.CurrentState == RaceState.Racing)
            {
                RaceManager.Instance.PauseRace();
            }
            else if (RaceManager.Instance.CurrentState == RaceState.Pause)
            {
                RaceManager.Instance.ResumeRace();
            }
        }
    }
}