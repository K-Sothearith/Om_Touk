
using UnityEngine;
using OmTouk.Gameplay;

public class RaceBoatController : MonoBehaviour
{
    private Player_controller boat;

    private void Start()
    {
        boat = GetComponent<Player_controller>();

        if (RaceManager.Instance == null)
        {
            Debug.LogError("RaceManager not found!");
            return;
        }

        // Listen for race state changes
        RaceManager.Instance.OnStateChanged += HandleRaceStateChanged;

        // Apply the current state immediately
        HandleRaceStateChanged(RaceManager.Instance.CurrentState);
    }

    private void OnDestroy()
    {
        if (RaceManager.Instance != null)
        {
            RaceManager.Instance.OnStateChanged -= HandleRaceStateChanged;
        }
    }

    private void HandleRaceStateChanged(RaceState state)
    {
        bool canMove = state == RaceState.Racing;

        boat.SetControlEnabled(canMove);

        Debug.Log("Boat Control: " + canMove + " | State: " + state);
    }
}
