
using UnityEngine;
using TMPro;
using System;

public class RaceUIController : MonoBehaviour
{
    [Header("Timer")]
    [SerializeField] private TextMeshProUGUI timerText;

    [Header("Panels")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject finishPanel;

    [Header("Finish Screen")]
    [SerializeField] private TextMeshProUGUI finalTimeText;

    private RaceManager raceManager;

    private void Start()
    {
        raceManager = RaceManager.Instance;

        if (raceManager == null)
        {
            Debug.LogError("RaceManager not found!");
            return;
        }

        raceManager.OnStateChanged += HandleStateChanged;
        raceManager.OnTimerUpdated += UpdateTimer;

        UpdateTimer(raceManager.ElapsedTime);
        HandleStateChanged(raceManager.CurrentState);
    }

    private void OnDestroy()
    {
        if (raceManager != null)
        {
            raceManager.OnStateChanged -= HandleStateChanged;
            raceManager.OnTimerUpdated -= UpdateTimer;
        }
    }

    private void HandleStateChanged(RaceState state)
    {
        pausePanel.SetActive(state == RaceState.Pause);

        finishPanel.SetActive(state == RaceState.Finished);

        timerText.gameObject.SetActive(
            state == RaceState.Racing ||
            state == RaceState.Pause
        );

        if (state == RaceState.Finished)
        {
            finalTimeText.text = FormatTime(raceManager.ElapsedTime);
        }
    }

    private void UpdateTimer(float time)
    {
        timerText.text = FormatTime(time);
    }

    private string FormatTime(float time)
    {
        int minutes = Mathf.FloorToInt(time / 60f);
        int seconds = Mathf.FloorToInt(time % 60f);
        int centiseconds = Mathf.FloorToInt((time * 100f) % 100f);

        return $"{minutes:00}:{seconds:00}.{centiseconds:00}";
    }

    public void ResumeButton()
    {
        raceManager.ResumeRace();
    }

    public void RestartButton()
    {
        raceManager.RestartRace();
    }
}
