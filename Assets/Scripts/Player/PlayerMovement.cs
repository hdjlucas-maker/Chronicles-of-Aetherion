using UnityEngine;
using UnityEngine.InputSystem;
using Aetherion.Core;

namespace Aetherion.Player
{
    /// <summary>
    /// Handles player movement: walk, sprint, jump, crouch, swim, climb.
    /// Uses Unity's new Input System with mobile touch joystick support.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerStats))]
    public class PlayerMovement : MonoBehaviour
    {
        // ─── Settings ─────────────────────────────────────────────────────────
        [Header("Movement")]
        [SerializeField] private float _walkSpeed    = 5f;
        [SerializeField] private float _sprintSpeed  = 9f;
        [SerializeField] private float _crouchSpeed  = 2.5f;
        [SerializeField] private float _swimSpeed    = 3f;
        [SerializeField] private float _climbSpeed   = 2f;
        [SerializeField] private float _jumpForce    = 8f;
        [SerializeField] private float _gravity      = -20f;
        [SerializeField] private float _groundDrag   = 8f;
        [SerializeField] private float _airDrag      = 2f;

        [Header("Stamina")]
        [SerializeField] private float _sprintStaminaCost = 15f; // per second
        [SerializeField] private float _jumpStaminaCost   = 10f;

        [Header("Ground Check")]
        [SerializeField] private Transform _groundCheck;
        [SerializeField] private float     _groundRadius = 0.3f;
        [SerializeField] private LayerMask _groundMask;

        // ─── State ────────────────────────────────────────────────────────────
        private CharacterController _cc;
        private PlayerStats         _stats;
        private Camera              _camera;

        private Vector3 _velocity;
        private Vector2 _moveInput;
        private bool    _jumpPressed;
        private bool    _isSprinting;
        private bool    _isCrouching;
        private bool    _isGrounded;
        private bool    _isSwimming;
        private bool    _isClimbing;

        public bool IsGrounded  => _isGrounded;
        public bool IsSprinting => _isSprinting;
        public bool IsMoving    => _moveInput.magnitude > 0.1f;
        public float CurrentSpeed => _cc.velocity.magnitude;

        // ─── Input (set by PlayerController) ─────────────────────────────────
        public void SetMoveInput(Vector2 input) => _moveInput = input;
        public void SetJumpPressed(bool pressed) => _jumpPressed = pressed;
        public void SetSprinting(bool sprinting) => _isSprinting = sprinting;
        public void SetCrouching(bool crouching) => _isCrouching = crouching;

        // ─── Init ─────────────────────────────────────────────────────────────
        private void Awake()
        {
            _cc    = GetComponent<CharacterController>();
            _stats = GetComponent<PlayerStats>();
        }

        private void Start()
        {
            _camera = Camera.main;
        }

        // ─── Update ───────────────────────────────────────────────────────────
        private void Update()
        {
            if (_stats.IsDead) return;

            CheckGround();
            HandleMovement();
            HandleJump();
            ApplyGravity();
        }

        private void CheckGround()
        {
            _isGrounded = Physics.CheckSphere(
                _groundCheck != null ? _groundCheck.position : transform.position - Vector3.up * 0.9f,
                _groundRadius, _groundMask);

            if (_isGrounded && _velocity.y < 0f)
                _velocity.y = -2f;
        }

        private void HandleMovement()
        {
            // Camera-relative movement
            Vector3 camForward = _camera != null
                ? Vector3.ProjectOnPlane(_camera.transform.forward, Vector3.up).normalized
                : transform.forward;
            Vector3 camRight = _camera != null
                ? Vector3.ProjectOnPlane(_camera.transform.right, Vector3.up).normalized
                : transform.right;

            Vector3 moveDir = camForward * _moveInput.y + camRight * _moveInput.x;

            // Speed selection
            float speed;
            if (_isSwimming)
                speed = _swimSpeed;
            else if (_isClimbing)
                speed = _climbSpeed;
            else if (_isCrouching)
                speed = _crouchSpeed;
            else if (_isSprinting && _stats.HasStamina(0.1f) && _moveInput.magnitude > 0.5f)
            {
                speed = _sprintSpeed;
                _stats.UseStamina(_sprintStaminaCost * Time.deltaTime);
            }
            else
            {
                speed = _walkSpeed;
                _stats.RegenerateStamina(5f * Time.deltaTime);
            }

            // Apply drag
            float drag = _isGrounded ? _groundDrag : _airDrag;
            Vector3 move = moveDir * speed;

            _cc.Move(move * Time.deltaTime);

            // Rotate toward movement direction
            if (moveDir.magnitude > 0.1f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 15f * Time.deltaTime);
            }
        }

        private void HandleJump()
        {
            if (_jumpPressed && _isGrounded && _stats.HasStamina(_jumpStaminaCost))
            {
                _velocity.y = Mathf.Sqrt(_jumpForce * -2f * _gravity);
                _stats.UseStamina(_jumpStaminaCost);
                _jumpPressed = false;
            }
        }

        private void ApplyGravity()
        {
            if (_isSwimming || _isClimbing) return;

            _velocity.y += _gravity * Time.deltaTime;
            _cc.Move(_velocity * Time.deltaTime);
        }

        // ─── Swimming / Climbing ──────────────────────────────────────────────
        public void SetSwimming(bool swimming)
        {
            _isSwimming = swimming;
            if (swimming) _velocity.y = 0f;
        }

        public void SetClimbing(bool climbing)
        {
            _isClimbing = climbing;
            if (climbing) _velocity.y = 0f;
        }

        // ─── Knockback ────────────────────────────────────────────────────────
        public void ApplyKnockback(Vector3 direction, float force)
        {
            _velocity += direction.normalized * force;
        }

        // ─── Teleport ─────────────────────────────────────────────────────────
        public void TeleportTo(Vector3 position)
        {
            _cc.enabled = false;
            transform.position = position;
            _cc.enabled = true;
            _velocity = Vector3.zero;
        }
    }
}
