using UnityEngine;
using UnityEngine.InputSystem;
using Aetherion.Core;
using Aetherion.Voxel;
using Aetherion.Inventory;
using Aetherion.Building;

namespace Aetherion.Player
{
    /// <summary>
    /// Top-level player controller. Reads input (keyboard/gamepad/mobile touch),
    /// coordinates all player subsystems, and handles block interaction.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        // ─── Subsystems ───────────────────────────────────────────────────────
        private PlayerMovement  _movement;
        private PlayerStats     _stats;
        private PlayerCombat    _combat;
        private PlayerCamera    _playerCamera;
        private InventorySystem _inventory;

        // ─── Input ────────────────────────────────────────────────────────────
        private AetherionInputActions _input;
        private Vector2 _moveInput;
        private Vector2 _lookInput;

        [Header("Interaction")]
        [SerializeField] private float _interactRange = 5f;
        [SerializeField] private LayerMask _interactMask;

        [Header("Block Interaction")]
        [SerializeField] private float _blockBreakRange = 5f;
        [SerializeField] private float _blockPlaceRange = 5f;

        // ─── State ────────────────────────────────────────────────────────────
        private bool _isBuildMode = false;
        private VoxelEngine _voxelEngine;
        private BuildingSystem _buildingSystem;

        // ─── Mobile Controls ──────────────────────────────────────────────────
        [Header("Mobile")]
        [SerializeField] private UI.MobileControls _mobileControls;

        // ─── Init ─────────────────────────────────────────────────────────────
        private void Awake()
        {
            _movement     = GetComponent<PlayerMovement>();
            _stats        = GetComponent<PlayerStats>();
            _combat       = GetComponent<PlayerCombat>();
            _playerCamera = GetComponentInChildren<PlayerCamera>();
            _inventory    = ServiceLocator.Get<InventorySystem>();

            _input = new AetherionInputActions();
        }

        private void OnEnable()
        {
            _input.Enable();
            BindInputActions();

            // Mobile controls
            if (_mobileControls != null)
            {
                _mobileControls.OnMoveInput    += OnMoveInput;
                _mobileControls.OnLookInput    += OnLookInput;
                _mobileControls.OnJumpPressed  += OnJump;
                _mobileControls.OnAttackPressed += OnAttack;
                _mobileControls.OnSprintToggle += OnSprint;
            }
        }

        private void OnDisable()
        {
            _input.Disable();

            if (_mobileControls != null)
            {
                _mobileControls.OnMoveInput    -= OnMoveInput;
                _mobileControls.OnLookInput    -= OnLookInput;
                _mobileControls.OnJumpPressed  -= OnJump;
                _mobileControls.OnAttackPressed -= OnAttack;
                _mobileControls.OnSprintToggle -= OnSprint;
            }
        }

        private void Start()
        {
            _voxelEngine    = ServiceLocator.Get<VoxelEngine>();
            _buildingSystem = ServiceLocator.Get<BuildingSystem>();

            _voxelEngine?.SetPlayerTransform(transform);
        }

        // ─── Input Binding ────────────────────────────────────────────────────
        private void BindInputActions()
        {
            _input.Player.Move.performed  += ctx => OnMoveInput(ctx.ReadValue<Vector2>());
            _input.Player.Move.canceled   += ctx => OnMoveInput(Vector2.zero);
            _input.Player.Look.performed  += ctx => OnLookInput(ctx.ReadValue<Vector2>());
            _input.Player.Jump.performed  += ctx => OnJump();
            _input.Player.Sprint.started  += ctx => OnSprint(true);
            _input.Player.Sprint.canceled += ctx => OnSprint(false);
            _input.Player.Crouch.started  += ctx => OnCrouch(true);
            _input.Player.Crouch.canceled += ctx => OnCrouch(false);
            _input.Player.Attack.performed += ctx => OnAttack();
            _input.Player.Interact.performed += ctx => OnInteract();
            _input.Player.Inventory.performed += ctx => OnToggleInventory();
            _input.Player.BuildMode.performed += ctx => OnToggleBuildMode();
            _input.Player.PlaceBlock.performed += ctx => OnPlaceBlock();
            _input.Player.BreakBlock.performed += ctx => OnBreakBlock();
            _input.Player.Pause.performed += ctx => OnPause();
        }

        // ─── Input Handlers ───────────────────────────────────────────────────
        private void OnMoveInput(Vector2 input)
        {
            _moveInput = input;
            _movement?.SetMoveInput(input);
        }

        private void OnLookInput(Vector2 input)
        {
            _lookInput = input;
            _playerCamera?.AddLookInput(input);
        }

        private void OnJump()
        {
            _movement?.SetJumpPressed(true);
        }

        private void OnSprint(bool sprinting)
        {
            _movement?.SetSprinting(sprinting);
        }

        private void OnCrouch(bool crouching)
        {
            _movement?.SetCrouching(crouching);
        }

        private void OnAttack()
        {
            if (_isBuildMode) return;
            _combat?.TryAttack();
        }

        private void OnInteract()
        {
            // Raycast for interactable objects
            var ray = Camera.main.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f));
            if (Physics.Raycast(ray, out var hit, _interactRange, _interactMask))
            {
                var interactable = hit.collider.GetComponent<IInteractable>();
                interactable?.Interact(gameObject);
            }
        }

        private void OnToggleInventory()
        {
            ServiceLocator.Get<UI.UIManager>()?.ToggleInventory();
        }

        private void OnToggleBuildMode()
        {
            _isBuildMode = !_isBuildMode;
            _buildingSystem?.SetBuildMode(_isBuildMode);
            ServiceLocator.Get<UI.UIManager>()?.SetBuildModeIndicator(_isBuildMode);
        }

        private void OnPlaceBlock()
        {
            if (!_isBuildMode) return;
            var ray = Camera.main.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f));
            var hit = VoxelRaycaster.Cast(_voxelEngine, ray, _blockPlaceRange);
            if (hit.Hit)
                _buildingSystem?.TryPlaceBlock(hit.PlacePosition, gameObject);
        }

        private void OnBreakBlock()
        {
            var ray = Camera.main.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f));
            var hit = VoxelRaycaster.Cast(_voxelEngine, ray, _blockBreakRange);
            if (hit.Hit)
                _buildingSystem?.TryBreakBlock(hit.BlockPosition, gameObject);
        }

        private void OnPause()
        {
            GameManager.Instance?.PauseGame();
        }

        // ─── Update ───────────────────────────────────────────────────────────
        private void Update()
        {
            if (_stats.IsDead) return;

            // Highlight block under crosshair
            if (_voxelEngine != null)
            {
                var ray = Camera.main.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f));
                var hit = VoxelRaycaster.Cast(_voxelEngine, ray, _blockBreakRange);
                _buildingSystem?.UpdateBlockHighlight(hit);
            }
        }
    }

    /// <summary>
    /// Interface for any object the player can interact with.
    /// </summary>
    public interface IInteractable
    {
        void Interact(GameObject interactor);
        string GetInteractPrompt();
    }
}
