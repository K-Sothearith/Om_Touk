using UnityEngine;

public class FinishLine : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<OmTouk.Gameplay.Player_controller>() != null)
        {
            if (RaceManager.Instance != null)
            {
                RaceManager.Instance.FinishRace();
                Debug.Log("RACE FINISHED!");
            }
        }
    }
}