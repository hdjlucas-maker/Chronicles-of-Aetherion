using UnityEngine;

namespace Aetherion.Player
{
    /// <summary>
    /// Third-person camera with orbit, zoom, and collision avoidance.
    /// Supports both touch (pinch-to-zoom, swipe-to-orbit) and mouse input.
    /// </summary>
    public class PlayerCamera : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform _target;
        [SerializeField] private Vector3   _targetOffset = new Vector3(0f, 1.5f, 0f);

        [Header("Orbit")]
        [SerializeField] private float _sensitivity  = 3f;
        [SerializeField] private float _minPitch     = -20f;
        [SerializeField] private float _maxPitch     = 70f;
        [SerializeField] private float _smoothing    = 10f;

        [Header("Zoom")]
        [SerializeField] private float _minDistance  = 2f;
        [SerializeField] private float _maxDistance  = 15f;
        [SerializeField] private float _currentDist  = 6f;
        [SerializeField] private float _zoomSpeed    = 3f;
        [SerializeField] private float _zoomSmoothing = 8f;

        [Header("Collision")]
        [SerializeField] private LayerMask _collisionMask;
        [SerializeField] private float     _collisionRadius = 0.3f;

        private float _yaw;
        private float _pitch;
        private float _targetDist;
        private Vector2 _lookDelta;

        // Touch state
        private float _lastPinchDist;
        private bool  _isPinching;

        private void Start()
        {
            _targetDist = _currentDist;
            if (_target == null && Camera.main != null)
                _target = Camera.main.transform.parent;
        }

        public void AddLookInput(Vector2 delta)
        {
            _lookDelta += delta;
        }

        private void LateUpdate()
        {
            if (_target == null) return;

            HandleTouchInput();

            // Apply look delta
            _yaw   += _lookDelta.x * _sensitivity;
            _pitch -= _lookDelta.y * _sensitivity;
            _pitch  = Mathf.Clamp(_pitch, _minPitch, _maxPitch);
            _lookDelta = Vector2.zero;

            // Smooth zoom
            _currentDist = Mathf.Lerp(_currentDist, _targetDist, _zoomSmoothing * Time.deltaTime);

            // Calculate desired position
            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 targetPos   = _target.position + _targetOffset;
            Vector3 desiredPos  = targetPos - rotation * Vector3.forward * _currentDist;

            // Collision avoidance
            float actualDist = _currentDist;
            if (Physics.SphereCast(targetPos, _collisionRadius, desiredPos - targetPos,
                out var hit, _currentDist, _collisionMask))
            {
                actualDist = hit.distance - _collisionRadius;
            }

            Vector3 finalPos = targetPos - rotation * Vector3.forward * actualDist;

            // Smooth position
            transform.position = Vector3.Lerp(transform.position, finalPos, _smoothing * Time.deltaTime);
            transform.LookAt(targetPos);
        }

        private void HandleTouchInput()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (Input.touchCount == 2)
            {
                var t0 = Input.GetTouch(0);
                var t1 = Input.GetTouch(1);
                float pinchDist = Vector2.Distance(t0.position, t1.position);

                if (!_isPinching)
                {
                    _lastPinchDist = pinchDist;
                    _isPinching = true;
                }
                else
                {
                    float delta = _lastPinchDist - pinchDist;
                    _targetDist = Mathf.Clamp(_targetDist + delta * 0.02f, _minDistance, _maxDistance);
                    _lastPinchDist = pinchDist;
                }
            }
            else
            {
                _isPinching = false;
            }
#else
            // Mouse scroll zoom
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            _targetDist = Mathf.Clamp(_targetDist - scroll * _zoomSpeed, _minDistance, _maxDistance);
#endif
        }

        public void SetTarget(Transform target) => _target = target;
        public void SetDistance(float dist) => _targetDist = Mathf.Clamp(dist, _minDistance, _maxDistance);
    }
}
