using UnityEngine;
using Aetherion.Core;
using Aetherion.Voxel;
using Aetherion.Inventory;

namespace Aetherion.Building
{
    /// <summary>
    /// Building system: handles block placement, breaking, and the build mode UI.
    /// Integrates with VoxelEngine and InventorySystem.
    /// </summary>
    public class BuildingSystem : AetherionSystem<BuildingSystem>
    {
        [Header("Build Settings")]
        [SerializeField] private float _breakTime = 1f;
        [SerializeField] private LayerMask _buildMask;

        [Header("Highlight")]
        [SerializeField] private GameObject _blockHighlightPrefab;
        [SerializeField] private GameObject _placePreviewPrefab;

        private VoxelEngine     _voxelEngine;
        private InventorySystem _inventory;
        private BlockRegistry   _blockRegistry;

        private bool       _isBuildMode;
        private int        _selectedBlockId = 1; // default: Grass
        private GameObject _highlightObj;
        private GameObject _previewObj;

        // Breaking state
        private Vector3Int _breakingBlock;
        private float      _breakProgress;
        private bool       _isBreaking;

        protected override void Awake()
        {
            base.Awake();
        }

        private void Start()
        {
            _voxelEngine   = ServiceLocator.Get<VoxelEngine>();
            _inventory     = ServiceLocator.Get<InventorySystem>();
            _blockRegistry = ServiceLocator.Get<BlockRegistry>();

            if (_blockHighlightPrefab != null)
                _highlightObj = Instantiate(_blockHighlightPrefab);
            if (_placePreviewPrefab != null)
                _previewObj = Instantiate(_placePreviewPrefab);

            SetBuildMode(false);
        }

        private void Update()
        {
            if (_isBreaking)
            {
                _breakProgress += Time.deltaTime;
                float hardness = _blockRegistry.GetById(_voxelEngine.GetBlock(
                    new Vector3(_breakingBlock.x + 0.5f, _breakingBlock.y + 0.5f, _breakingBlock.z + 0.5f)).Id)?.Hardness ?? 1f;

                if (_breakProgress >= _breakTime * hardness)
                {
                    FinishBreaking();
                }
            }
        }

        // ─── Build Mode ───────────────────────────────────────────────────────
        public void SetBuildMode(bool enabled)
        {
            _isBuildMode = enabled;
            _highlightObj?.SetActive(enabled);
            _previewObj?.SetActive(enabled);
        }

        public void SelectBlock(int blockId)
        {
            _selectedBlockId = blockId;
        }

        // ─── Highlight ────────────────────────────────────────────────────────
        public void UpdateBlockHighlight(VoxelRaycaster.VoxelHit hit)
        {
            if (!hit.Hit)
            {
                _highlightObj?.SetActive(false);
                _previewObj?.SetActive(false);
                return;
            }

            // Highlight existing block
            if (_highlightObj != null)
            {
                _highlightObj.SetActive(true);
                _highlightObj.transform.position = new Vector3(
                    hit.BlockPosition.x + 0.5f,
                    hit.BlockPosition.y + 0.5f,
                    hit.BlockPosition.z + 0.5f);
            }

            // Preview placement
            if (_previewObj != null && _isBuildMode)
            {
                _previewObj.SetActive(true);
                _previewObj.transform.position = new Vector3(
                    hit.PlacePosition.x + 0.5f,
                    hit.PlacePosition.y + 0.5f,
                    hit.PlacePosition.z + 0.5f);
            }
        }

        // ─── Place Block ──────────────────────────────────────────────────────
        public bool TryPlaceBlock(Vector3Int position, GameObject placer)
        {
            if (!_isBuildMode) return false;

            // Check inventory for block item
            var blockData = _blockRegistry.GetById(_selectedBlockId);
            if (blockData == null) return false;

            string blockItemId = $"Block_{blockData.Name}";
            if (!_inventory.HasItem(blockItemId)) return false;

            // Check position is not occupied by player
            var playerPos = placer.transform.position;
            if (Vector3Int.FloorToInt(playerPos) == position) return false;

            // Place block
            bool placed = _voxelEngine.SetBlock(
                new Vector3(position.x + 0.5f, position.y + 0.5f, position.z + 0.5f),
                _selectedBlockId);

            if (placed)
            {
                _inventory.RemoveItem(blockItemId, 1);
                ServiceLocator.Get<Audio.AudioManager>()?.PlaySFX(blockData.PlaceSound,
                    new Vector3(position.x, position.y, position.z));
            }

            return placed;
        }

        // ─── Break Block ──────────────────────────────────────────────────────
        public void TryBreakBlock(Vector3Int position, GameObject breaker)
        {
            if (_isBreaking && _breakingBlock == position) return;

            _breakingBlock = position;
            _breakProgress = 0f;
            _isBreaking    = true;
        }

        public void StopBreaking()
        {
            _isBreaking    = false;
            _breakProgress = 0f;
        }

        private void FinishBreaking()
        {
            _isBreaking = false;

            Vector3 worldPos = new Vector3(_breakingBlock.x + 0.5f, _breakingBlock.y + 0.5f, _breakingBlock.z + 0.5f);
            bool broken = _voxelEngine.BreakBlock(worldPos, out var brokenBlock);

            if (broken)
            {
                var blockData = _blockRegistry.GetById(brokenBlock.Id);
                if (blockData != null)
                {
                    // Drop items
                    if (blockData.DropItemIds != null)
                    {
                        for (int i = 0; i < blockData.DropItemIds.Length; i++)
                        {
                            if (Random.value <= blockData.DropChances[i])
                            {
                                int qty = Random.Range(blockData.DropQuantityMin[i], blockData.DropQuantityMax[i] + 1);
                                _inventory.AddItem(blockData.DropItemIds[i], qty);
                            }
                        }
                    }

                    ServiceLocator.Get<Audio.AudioManager>()?.PlaySFX(blockData.BreakSound, worldPos);
                }
            }
        }

        public float GetBreakProgress() => _isBreaking ? _breakProgress / _breakTime : 0f;
    }
}
