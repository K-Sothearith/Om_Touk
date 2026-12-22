using UnityEngine;

namespace OmTouk.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public class BoatFollowCamera : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] Transform target = null;
        
        [Header("Shared Boat Technical Specification")]
        [SerializeField] Vector3 followOffset = new Vector3(0f, 3.2f, -5.5f);
        [SerializeField] Vector3 lookTargetOffset = new Vector3(0f, 0.6f, 0.7f);
        [Range(35f, 90f)] [SerializeField] float verticalFov = 65f;
        [Range(0f, 15f)] [SerializeField] float speedFovBoost = 6f;
        [SerializeField] bool scaleOffsetsWithTarget = true;

        [Header("Smoothing")]
        [Min(0.01f)] [SerializeField] float positionSmoothTime = 0.12f;
        [Min(0.5f)] [SerializeField] float rotationSmoothSpeed = 10f;

        Camera _cam;
        Player_controller _targetController;
        Vector3 _posVelocity;
        float _smoothedYaw;
        bool _hasMenuFocus;
        Vector3 _menuFocusPosition;
        float _menuFocusYaw;

        public Transform Target
        {
            get => target;
            set
            {
                if (_targetController != null)
                {
                    _targetController.OnBoatReset -= SnapToTarget;
                }

                target = value;
                _targetController = target != null ? target.GetComponent<Player_controller>() : null;

                if (_targetController != null && isActiveAndEnabled)
                {
                    _targetController.OnBoatReset += SnapToTarget;
                }

                SnapToTarget();
            }
        }

        void Awake()
        {
            _cam = GetComponent<Camera>();
            ResolveTargetIfNeeded();
        }

        void OnEnable()
        {
            ResolveTargetIfNeeded();
            if (_targetController != null)
            {
                _targetController.OnBoatReset -= SnapToTarget;
                _targetController.OnBoatReset += SnapToTarget;
            }
        }

        void OnDisable()
        {
            if (_targetController != null)
            {
                _targetController.OnBoatReset -= SnapToTarget;
            }
        }

        void Start()
        {
            ApplyFieldOfView(Time.deltaTime > 0f ? Time.deltaTime : 1f);
            SnapToTarget();
        }

        void LateUpdate()
        {
            StepCamera(Time.deltaTime);
        }

        public void SetMenuFocus(Vector3 worldPosition, float yawDeg)
        {
            _hasMenuFocus = true;
            _menuFocusPosition = worldPosition;
            _menuFocusYaw = yawDeg;
            SnapToTarget();
        }

        public void ClearMenuFocus()
        {
            if (!_hasMenuFocus) return;
            _hasMenuFocus = false;
        }

        public void StepCamera(float dt)
        {
            if (target == null && !_hasMenuFocus) return;

            if (dt <= 0f)
            {
                ApplyFieldOfView(1f);
                return;
            }

            Vector3 focusPos = _hasMenuFocus ? _menuFocusPosition : target.position;
            float targetYaw = _hasMenuFocus ? _menuFocusYaw : target.eulerAngles.y;
            _smoothedYaw = Mathf.LerpAngle(_smoothedYaw, targetYaw, 1f - Mathf.Exp(-rotationSmoothSpeed * dt));

            Quaternion yawRot = Quaternion.Euler(0f, _smoothedYaw, 0f);
            Vector3 desiredPos = focusPos + yawRot * GetScaledOffset(followOffset);

            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _posVelocity, positionSmoothTime, Mathf.Infinity, dt);

            Vector3 lookPoint = focusPos + yawRot * GetScaledOffset(lookTargetOffset);
            Vector3 lookDir = lookPoint - transform.position;
            if (lookDir.sqrMagnitude > 0.0001f)
            {
                Quaternion desiredLook = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredLook, 1f - Mathf.Exp(-rotationSmoothSpeed * dt));
            }

            ApplyFieldOfView(dt);
        }

        public void SnapToTarget()
        {
            if (target == null && !_hasMenuFocus) return;

            Vector3 focusPos = _hasMenuFocus ? _menuFocusPosition : target.position;
            _smoothedYaw = _hasMenuFocus ? _menuFocusYaw : target.eulerAngles.y;
            _posVelocity = Vector3.zero;

            Quaternion yawRot = Quaternion.Euler(0f, _smoothedYaw, 0f);
            transform.position = focusPos + yawRot * GetScaledOffset(followOffset);

            Vector3 lookPoint = focusPos + yawRot * GetScaledOffset(lookTargetOffset);
            Vector3 lookDir = lookPoint - transform.position;
            if (lookDir.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
            }

            ApplyFieldOfView(1f);
        }

        void ResolveTargetIfNeeded()
        {
            if (target == null)
            {
                Player_controller found = Player_controller.FindPlayerBoat();
                if (found != null)
                {
                    target = found.transform;
                    _targetController = found;
                }
            }
            else if (_targetController == null)
            {
                _targetController = target.GetComponent<Player_controller>();
            }
        }

        Vector3 GetScaledOffset(Vector3 baseOffset)
        {
            if (!scaleOffsetsWithTarget || target == null)
            {
                return baseOffset;
            }

            Vector3 s = target.lossyScale;
            return new Vector3(
                baseOffset.x * Mathf.Max(1f, Mathf.Abs(s.x)),
                baseOffset.y * Mathf.Max(1f, Mathf.Abs(s.y)),
                baseOffset.z * Mathf.Max(1f, Mathf.Abs(s.z))
            );
        }

        void ApplyFieldOfView(float dt)
        {
            if (_cam == null) return;

            float boostRatio = 0f;
            if (_targetController != null && _targetController.MaxSpeed > 0.01f)
            {
                boostRatio = Mathf.Clamp01(_targetController.CurrentBoost / (_targetController.MaxSpeed * 0.65f));
            }

            float targetFov = verticalFov + speedFovBoost * boostRatio;
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Mathf.Clamp01(6f * dt));
        }
    }
}
