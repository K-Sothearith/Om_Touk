
using UnityEngine;
using System;
using System.Collections;
using OmTouk.Gameplay;

public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance;

    [Header("References")]
    [SerializeField] private Player_controller boat;

    public RaceState CurrentState { get; private set; }
        = RaceState.Ready;

    public float ElapsedTime { get; private set; }

    public event Action<RaceState> OnStateChanged;
    public event Action<float> OnTimerUpdated;
    public event Action<string> OnCountdownUpdated;

    private bool timerStarted = false;
    private bool timerStopped = false;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        // Find the boat if it wasn't assigned in the Inspector.
        if (boat == null)
            boat = FindObjectOfType<Player_controller>();

        if (boat == null)
        {
            Debug.LogError("RaceManager: Player_controller not found!");
            return;
        }

        // Boat cannot move before GO.
        boat.SetControlEnabled(false);
    }

    private void Update()
    {
        if (CurrentState == RaceState.Racing && !timerStopped)
        {
            ElapsedTime += Time.deltaTime;
            OnTimerUpdated?.Invoke(ElapsedTime);
        }
    }

    private void ChangeState(RaceState newState)
    {
        CurrentState = newState;
        OnStateChanged?.Invoke(CurrentState);
    }

    public void StartCountdown()
    {
        if (CurrentState != RaceState.Ready)
            return;

        if (boat == null)
            return;

        ChangeState(RaceState.Countdown);
        StartCoroutine(CountdownRoutine());
    }

    private IEnumerator CountdownRoutine()
    {
        for (int i = 3; i >= 1; i--)
        {
            OnCountdownUpdated?.Invoke(i.ToString());

            Debug.Log("Countdown sent: " + i);
            yield return new WaitForSeconds(1f);
        }

        OnCountdownUpdated?.Invoke("GO!");

        StartRace();
    }

    private void StartRace()
    {
        if (CurrentState != RaceState.Countdown)
            return;

        if (timerStarted)
            return;

        timerStarted = true;

        boat.SetControlEnabled(true);

        ChangeState(RaceState.Racing);
    }

    public void PauseRace()
    {
        if (CurrentState != RaceState.Racing)
            return;

        boat.SetControlEnabled(false);

        Time.timeScale = 0f;

        ChangeState(RaceState.Pause);
    }

    public void ResumeRace()
    {
        if (CurrentState != RaceState.Pause)
            return;

        Time.timeScale = 1f;

        boat.SetControlEnabled(true);

        ChangeState(RaceState.Racing);
    }

    public void FinishRace()
    {
        if (CurrentState != RaceState.Racing)
            return;

        if (timerStopped)
            return;

        timerStopped = true;

        boat.SetControlEnabled(false);

        ChangeState(RaceState.Finished);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Time.timeScale = 1f;
            Instance = null;
        }
    }
    public void RestartRace()
    {
        if (CurrentState != RaceState.Finished)
            return;

        Time.timeScale = 1f;

        ElapsedTime = 0f;
        timerStarted = false;
        timerStopped = false;

        boat.SetControlEnabled(false);

        OnTimerUpdated?.Invoke(ElapsedTime);

        ChangeState(RaceState.Ready);
    }
}

