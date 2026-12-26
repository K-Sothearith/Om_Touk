using UnityEngine;

namespace OmTouk.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public class CoinCollectible : MonoBehaviour
    {
        [Header("Links")]
        [SerializeField] CoinManager coinManager;
        [SerializeField] Transform visualTransform;

        [Header("Animation")]
        [SerializeField] float rotationSpeedDeg = 120f;
        [SerializeField] float bobAmplitude = 0.16f;
        [SerializeField] float bobFrequency = 2.0f;
        [SerializeField] bool randomizePhase = true;

        Collider _triggerCollider;
        Vector3 _baseVisualLocalPos;
        Quaternion _baseVisualLocalRot;
        float _phaseOffset;
        bool _collected;

        public bool IsCollected => _collected;
        public Transform VisualTransform => visualTransform;

        void Awake()
        {
            _triggerCollider = GetComponent<Collider>();
            if (_triggerCollider != null)
            {
                _triggerCollider.isTrigger = true;
            }

            if (visualTransform == null)
            {
                Transform found = transform.Find("CoinVisual");
                visualTransform = found != null ? found : transform;
            }

            _baseVisualLocalPos = visualTransform.localPosition;
            _baseVisualLocalRot = visualTransform.localRotation;

            if (randomizePhase)
            {
                _phaseOffset = (transform.position.x * 0.37f + transform.position.z * 0.19f) % (Mathf.PI * 2f);
            }

            if (coinManager == null)
            {
                coinManager = FindFirstObjectByType<CoinManager>();
            }
        }

        void OnValidate()
        {
            Collider col = GetComponent<Collider>();
            if (col != null && !col.isTrigger)
            {
                col.isTrigger = true;
            }
        }

        void Update()
        {
            if (_collected || visualTransform == null) return;

            if (rotationSpeedDeg != 0f)
            {
                visualTransform.Rotate(Vector3.up, rotationSpeedDeg * Time.deltaTime, Space.World);
            }

            if (bobAmplitude > 0f && bobFrequency > 0f && visualTransform != transform)
            {
                float bobY = Mathf.Sin(Time.time * bobFrequency * Mathf.PI * 2f + _phaseOffset) * bobAmplitude;
                visualTransform.localPosition = _baseVisualLocalPos + new Vector3(0f, bobY, 0f);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            TryCollect(other);
        }

        public bool TryCollect(Collider other)
        {
            if (_collected || other == null) return false;

            if (coinManager == null)
            {
                coinManager = FindFirstObjectByType<CoinManager>();
            }
            if (coinManager != null && coinManager.IsPracticeMode) return false;

            Player_controller hitBoat = other.GetComponentInParent<Player_controller>();
            if (hitBoat == null) return false;

            if (coinManager != null && !coinManager.IsPlayerBoat(hitBoat))
            {
                return false;
            }

            _collected = true;
            if (_triggerCollider != null)
            {
                _triggerCollider.enabled = false;
            }

            if (coinManager != null)
            {
                coinManager.CollectCoin(this);
            }

            gameObject.SetActive(false);
            return true;
        }

        public void SetCoinManager(CoinManager manager)
        {
            coinManager = manager;
        }

        public void ResetCoin()
        {
            _collected = false;

            if (_triggerCollider == null)
            {
                _triggerCollider = GetComponent<Collider>();
            }

            if (_triggerCollider != null)
            {
                _triggerCollider.isTrigger = true;
                _triggerCollider.enabled = true;
            }

            if (visualTransform == null)
            {
                Transform found = transform.Find("CoinVisual");
                visualTransform = found != null ? found : transform;
            }

            if (visualTransform != null && visualTransform != transform)
            {
                visualTransform.localPosition = _baseVisualLocalPos;
                visualTransform.localRotation = _baseVisualLocalRot;
            }

            gameObject.SetActive(true);
        }
    }
}
