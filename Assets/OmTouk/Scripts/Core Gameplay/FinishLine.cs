using UnityEngine;

namespace OmTouk.Gameplay
{
    [RequireComponent(typeof(BoxCollider))]
    public class FinishLine : MonoBehaviour
    {
        public RaceManager raceManager;
        public Player_controller targetBoat;

        bool _hasTriggered;

        public bool HasTriggered => _hasTriggered;

        void Awake()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box != null) box.isTrigger = true;

            if (raceManager == null) raceManager = FindFirstObjectByType<RaceManager>();
            if (targetBoat == null && raceManager != null) targetBoat = raceManager.playerBoat;
        }

        // Runs when any collider enters the finish gate trigger and passes it to CheckBoatFinish so it only counts once.
        void OnTriggerEnter(Collider other)
        {
            AiBoatController opponent = other.GetComponentInParent<AiBoatController>();
            if (opponent != null)
            {
                raceManager?.FinishOpponent(opponent);
                return;
            }

            CheckBoatFinish(other);
        }

        // Checks if the object crossing the gate is the player boat during active Racing, then tells RaceManager to finish the race.
        public bool CheckBoatFinish(Collider other)
        {
            if (_hasTriggered || other == null || other.GetComponentInParent<AiBoatController>() != null) return false;

            if (raceManager == null) raceManager = FindFirstObjectByType<RaceManager>();
            if (raceManager == null || raceManager.CurrentState != RaceState.Racing) return false;

            Player_controller hitBoat = other.GetComponentInParent<Player_controller>();
            if (hitBoat == null) return false;

            Player_controller expected = targetBoat != null ? targetBoat : raceManager.playerBoat;
            if (expected != null && hitBoat != expected) return false;

            raceManager.CompleteRace();
            return _hasTriggered;
        }

        internal void MarkPlayerFinished() => _hasTriggered = true;

        // Clears the triggered lock so the finish line works again after clicking Restart.
        public void ResetTrigger()
        {
            _hasTriggered = false;
        }

        void OnDrawGizmos()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box == null) return;

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.95f, 0.76f, 0.22f, 0.25f);
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(0.95f, 0.76f, 0.22f, 0.95f);
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}
