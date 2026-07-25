using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace Aetherion.UI
{
    // ─── Virtual Joystick ────────────────────────────────────────────────────

    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Joystick Settings")]
        [SerializeField] private RectTransform _background;
        [SerializeField] private RectTransform _handle;
        [SerializeField] private float _handleRange = 1f;
        [SerializeField] private float _deadZone = 0.1f;
        [SerializeField] private bool _dynamicPosition = true;

        private Vector2 _input = Vector2.zero;
        private Canvas _canvas;
        private Camera _cam;
        private int _touchId = -1;

        public Vector2 Direction => _input;
        public float Horizontal => _input.x;
        public float Vertical   => _input.y;
        public bool  IsActive   => _touchId >= 0;

        private void Start()
        {
            _canvas = GetComponentInParent<Canvas>();
            _cam = _canvas.renderMode == RenderMode.ScreenSpaceCamera ? _canvas.worldCamera : null;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _touchId = eventData.pointerId;
            if (_dynamicPosition)
                MoveJoystickTo(eventData.position);
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _touchId) return;

            Vector2 pos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _background, eventData.position, _cam, out pos);

            pos /= _background.sizeDelta;
            _input = new Vector2(pos.x * 2f, pos.y * 2f);

            if (_input.magnitude > _handleRange)
                _input = _input.normalized * _handleRange;

            if (_input.magnitude < _deadZone)
                _input = Vector2.zero;

            _handle.anchoredPosition = new Vector2(
                _input.x * (_background.sizeDelta.x / 2f),
                _input.y * (_background.sizeDelta.y / 2f));
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _touchId) return;
            _touchId = -1;
            _input = Vector2.zero;
            _handle.anchoredPosition = Vector2.zero;
            if (_dynamicPosition) _background.gameObject.SetActive(false);
        }

        private void MoveJoystickTo(Vector2 screenPos)
        {
            _background.gameObject.SetActive(true);
            Vector2 pos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _background.parent as RectTransform, screenPos, _cam, out pos);
            _background.anchoredPosition = pos;
        }
    }

    // ─── Action Button ───────────────────────────────────────────────────────

    public class ActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private string _actionName;
        [SerializeField] private Image _buttonImage;
        [SerializeField] private Color _pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        [SerializeField] private float _cooldown;

        private Color _normalColor;
        private bool _isPressed;
        private float _cooldownTimer;

        public event Action<string> OnButtonPressed;
        public event Action<string> OnButtonReleased;

        private void Start()
        {
            if (_buttonImage != null) _normalColor = _buttonImage.color;
        }

        private void Update()
        {
            if (_cooldownTimer > 0f)
            {
                _cooldownTimer -= Time.deltaTime;
                if (_buttonImage != null)
                    _buttonImage.fillAmount = 1f - (_cooldownTimer / _cooldown);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_cooldownTimer > 0f) return;
            _isPressed = true;
            if (_buttonImage != null) _buttonImage.color = _pressedColor;
            OnButtonPressed?.Invoke(_actionName);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isPressed) return;
            _isPressed = false;
            if (_buttonImage != null) _buttonImage.color = _normalColor;
            OnButtonReleased?.Invoke(_actionName);
            if (_cooldown > 0f) _cooldownTimer = _cooldown;
        }

        public void SetCooldown(float cd) => _cooldown = cd;
        public bool IsOnCooldown => _cooldownTimer > 0f;
    }

    // ─── Mobile Controls Manager ─────────────────────────────────────────────

    public class MobileControls : MonoBehaviour
    {
        public static MobileControls Instance { get; private set; }

        [Header("Joystick")]
        [SerializeField] private VirtualJoystick _moveJoystick;

        [Header("Action Buttons")]
        [SerializeField] private ActionButton _attackButton;
        [SerializeField] private ActionButton _jumpButton;
        [SerializeField] private ActionButton _interactButton;
        [SerializeField] private ActionButton _inventoryButton;
        [SerializeField] private ActionButton _dodgeButton;
        [SerializeField] private ActionButton _spellButton;

        [Header("Camera Gesture")]
        [SerializeField] private RectTransform _cameraZone;
        [SerializeField] private float _cameraSensitivity = 2f;
        [SerializeField] private float _pinchZoomSensitivity = 0.1f;

        private Vector2 _cameraInput;
        private int _camTouchId = -1;
        private Vector2 _lastCamTouchPos;

        // Pinch zoom
        private float _lastPinchDist;
        private bool _isPinching;

        public Vector2 MoveInput    => _moveJoystick != null ? _moveJoystick.Direction : Vector2.zero;
        public Vector2 CameraInput  => _cameraInput;
        public bool    AttackPressed { get; private set; }
        public bool    JumpPressed   { get; private set; }
        public bool    InteractPressed { get; private set; }
        public float   PinchZoomDelta { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            if (_attackButton   != null) { _attackButton.OnButtonPressed   += _ => AttackPressed   = true; _attackButton.OnButtonReleased   += _ => AttackPressed   = false; }
            if (_jumpButton     != null) { _jumpButton.OnButtonPressed     += _ => JumpPressed     = true; _jumpButton.OnButtonReleased     += _ => JumpPressed     = false; }
            if (_interactButton != null) { _interactButton.OnButtonPressed += _ => InteractPressed = true; _interactButton.OnButtonReleased += _ => InteractPressed = false; }
            if (_inventoryButton!= null) _inventoryButton.OnButtonPressed  += _ => ToggleInventory();
            if (_dodgeButton    != null) _dodgeButton.OnButtonPressed      += _ => TriggerDodge();
            if (_spellButton    != null) _spellButton.OnButtonPressed      += _ => TriggerSpell();
        }

        private void Update()
        {
            HandleCameraTouch();
            HandlePinchZoom();
        }

        // ─── Camera Touch ────────────────────────────────────────────────────

        private void HandleCameraTouch()
        {
            _cameraInput = Vector2.zero;
            foreach (Touch touch in Input.touches)
            {
                if (_cameraZone == null) break;
                if (touch.phase == TouchPhase.Began)
                {
                    if (IsTouchInZone(touch.position, _cameraZone) && _camTouchId < 0)
                    {
                        _camTouchId = touch.fingerId;
                        _lastCamTouchPos = touch.position;
                    }
                }
                else if (touch.fingerId == _camTouchId)
                {
                    if (touch.phase == TouchPhase.Moved)
                    {
                        _cameraInput = (touch.position - _lastCamTouchPos) * _cameraSensitivity * Time.deltaTime;
                        _lastCamTouchPos = touch.position;
                    }
                    else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        _camTouchId = -1;
                        _cameraInput = Vector2.zero;
                    }
                }
            }
        }

        // ─── Pinch Zoom ──────────────────────────────────────────────────────

        private void HandlePinchZoom()
        {
            PinchZoomDelta = 0f;
            if (Input.touchCount == 2)
            {
                var t0 = Input.GetTouch(0);
                var t1 = Input.GetTouch(1);
                float dist = Vector2.Distance(t0.position, t1.position);

                if (!_isPinching) { _lastPinchDist = dist; _isPinching = true; return; }

                PinchZoomDelta = (dist - _lastPinchDist) * _pinchZoomSensitivity;
                _lastPinchDist = dist;
            }
            else { _isPinching = false; }
        }

        // ─── Helpers ─────────────────────────────────────────────────────────

        private bool IsTouchInZone(Vector2 screenPos, RectTransform zone)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(zone, screenPos);
        }

        private void ToggleInventory()
        {
            var invUI = FindObjectOfType<InventoryUI>();
            invUI?.ToggleInventory();
        }

        private void TriggerDodge()
        {
            var movement = FindObjectOfType<Aetherion.Player.PlayerMovement>();
            movement?.TriggerDodge();
        }

        private void TriggerSpell()
        {
            var magic = FindObjectOfType<Aetherion.Combat.MagicSystem>();
            magic?.CastEquippedSpell();
        }

        // ─── Visibility ──────────────────────────────────────────────────────

        public void SetControlsVisible(bool visible) => gameObject.SetActive(visible);
        public void SetAttackButtonCooldown(float cd) => _attackButton?.SetCooldown(cd);
        public void SetSpellButtonCooldown(float cd)  => _spellButton?.SetCooldown(cd);
    }
}
