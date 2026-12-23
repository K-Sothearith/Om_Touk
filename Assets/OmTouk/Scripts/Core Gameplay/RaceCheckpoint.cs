using UnityEngine;

namespace OmTouk.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class RaceCheckpoint : MonoBehaviour
    {
        [SerializeField] RaceManager raceManager;
        [SerializeField, Range(0, 4)] int index;

        public int Index => index;

        void Awake() => GetComponent<BoxCollider>().isTrigger = true;

        void OnTriggerEnter(Collider other) => TryCross(other);
        void OnTriggerStay(Collider other) => TryCross(other);

        void TryCross(Collider other)
        {
            if (index == 0 || raceManager == null) return;
            Rigidbody body = other.attachedRigidbody;
            if (body != null && Vector3.Dot(body.linearVelocity, transform.forward) > 0.1f)
                raceManager.TryReachCheckpoint(this, body);
        }

        void OnDrawGizmos()
        {
            BoxCollider volume = GetComponent<BoxCollider>();
            if (volume == null) return;

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.13f);
            Gizmos.DrawCube(volume.center, volume.size);
            Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.95f);
            Gizmos.DrawWireCube(volume.center, volume.size);
            Gizmos.DrawRay(volume.center, Vector3.forward * (volume.size.z * 0.5f + 4f));
#if UNITY_EDITOR
            UnityEditor.Handles.Label(transform.TransformPoint(volume.center) + Vector3.up * 8f, gameObject.name);
#endif
        }
    }
}
