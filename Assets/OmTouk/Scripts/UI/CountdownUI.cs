
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;




public class CountdownUI : MonoBehaviour
{

    
    [SerializeField] private TextMeshProUGUI countdownText;

    private RaceManager raceManager;

    private void Start()
    {
        raceManager = RaceManager.Instance;

        if (raceManager == null)
        {
            Debug.LogError("RaceManager not found!");
            return;
        }
        

        raceManager.OnCountdownUpdated += UpdateCountdown;
        raceManager.OnStateChanged += HandleStateChanged;

        countdownText.text = "PRESS SPACE TO START";
        countdownText.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (raceManager == null)
            return;

        if (raceManager.CurrentState == RaceState.Ready &&
            Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            countdownText.gameObject.SetActive(false);
        }
    }

    private void UpdateCountdown(string message)
    {
        countdownText.text = message;
        countdownText.gameObject.SetActive(true);
    }

    private void HandleStateChanged(RaceState state)
    {
        if (state == RaceState.Racing)
        {
            countdownText.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (raceManager != null)
        {
            raceManager.OnCountdownUpdated -= UpdateCountdown;
            raceManager.OnStateChanged -= HandleStateChanged;
        }
    }
}
