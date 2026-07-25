using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aetherion.Core;

namespace Aetherion.Optimization
{
    /// <summary>
    /// Mobile optimizer: dynamically adjusts quality settings to maintain 60 FPS
    /// on mid-range Android devices. Monitors frame time and scales quality.
    /// </summary>
    public class MobileOptimizer : AetherionSystem<MobileOptimizer>
    {
        [Header("Target Performance")]
        [SerializeField] private float _targetFPS       = 60f;
        [SerializeField] private float _minFPS          = 45f;
        [SerializeField] private float _checkInterval   = 5f;

        [Header("Quality Levels")]
        [SerializeField] private int _currentQualityLevel = 1; // 0=Low, 1=Medium, 2=High

        [Header("URP Asset")]
        [SerializeField] private UniversalRenderPipelineAsset[] _urpAssets; // Low, Medium, High

        private float _fpsAccumulator;
        private int   _fpsFrameCount;
        private float _checkTimer;

        // ─── Quality Presets ──────────────────────────────────────────────────
        private static readonly int[] RenderDistances = { 4, 8, 12 };
        private static readonly int[] ShadowDistances = { 0, 30, 60 };
        private static readonly bool[] EnableFog      = { false, true, true };
        private static readonly bool[] EnableParticles = { false, true, true };
        private static readonly int[] MaxCreatures    = { 20, 50, 100 };

        protected override void Awake()
        {
            base.Awake();
            Application.targetFrameRate = (int)_targetFPS;
            QualitySettings.vSyncCount  = 0;

            // Android-specific optimizations
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        private void Start()
        {
            ApplyQualityLevel(_currentQualityLevel);
            StartCoroutine(MonitorPerformance());
        }

        private void Update()
        {
            _fpsAccumulator += Time.deltaTime;
            _fpsFrameCount++;
        }

        // ─── Performance Monitor ──────────────────────────────────────────────
        private IEnumerator MonitorPerformance()
        {
            while (true)
            {
                yield return new WaitForSeconds(_checkInterval);

                float avgFPS = _fpsFrameCount / _fpsAccumulator;
                _fpsAccumulator = 0f;
                _fpsFrameCount  = 0;

                if (avgFPS < _minFPS && _currentQualityLevel > 0)
                {
                    Debug.Log($"[MobileOptimizer] FPS {avgFPS:F0} < {_minFPS} — reducing quality.");
                    ApplyQualityLevel(_currentQualityLevel - 1);
                }
                else if (avgFPS > _targetFPS * 0.95f && _currentQualityLevel < 2)
                {
                    Debug.Log($"[MobileOptimizer] FPS {avgFPS:F0} stable — increasing quality.");
                    ApplyQualityLevel(_currentQualityLevel + 1);
                }
            }
        }

        // ─── Quality Application ──────────────────────────────────────────────
        public void ApplyQualityLevel(int level)
        {
            _currentQualityLevel = Mathf.Clamp(level, 0, 2);
            QualitySettings.SetQualityLevel(_currentQualityLevel, true);

            // URP Asset
            if (_urpAssets != null && _currentQualityLevel < _urpAssets.Length && _urpAssets[_currentQualityLevel] != null)
                GraphicsSettings.renderPipelineAsset = _urpAssets[_currentQualityLevel];

            // Chunk render distance
            var chunkLoader = ServiceLocator.Get<ChunkLoadManager>();
            if (chunkLoader != null)
                chunkLoader.SetRenderDistance(RenderDistances[_currentQualityLevel]);

            // Shadows
            QualitySettings.shadowDistance = ShadowDistances[_currentQualityLevel];

            // Creature limit
            var spawner = FindFirstObjectByType<AI.CreatureSpawner>();
            if (spawner != null)
                spawner.SetMaxCreatures(MaxCreatures[_currentQualityLevel]);

            Debug.Log($"[MobileOptimizer] Quality level: {_currentQualityLevel} ({new[]{"Low","Medium","High"}[_currentQualityLevel]})");
        }

        public int CurrentQualityLevel => _currentQualityLevel;
    }

    /// <summary>
    /// Chunk load manager: controls which chunks are loaded based on player position.
    /// Uses a spiral loading pattern for smooth streaming.
    /// </summary>
    public class ChunkLoadManager : AetherionSystem<ChunkLoadManager>
    {
        [SerializeField] private int _renderDistance = 8; // chunks
        [SerializeField] private int _unloadDistance = 12;

        private Voxel.VoxelEngine _voxelEngine;
        private Transform         _playerTransform;
        private Vector2Int        _lastPlayerChunk;

        protected override void Awake()
        {
            base.Awake();
        }

        private void Start()
        {
            _voxelEngine = ServiceLocator.Get<Voxel.VoxelEngine>();
            var player   = FindFirstObjectByType<Player.PlayerController>();
            if (player != null) _playerTransform = player.transform;
        }

        private void Update()
        {
            if (_playerTransform == null) return;

            var currentChunk = WorldToChunk(_playerTransform.position);
            if (currentChunk != _lastPlayerChunk)
            {
                _lastPlayerChunk = currentChunk;
                _voxelEngine?.UpdatePlayerPosition(_playerTransform.position);
            }
        }

        public void SetRenderDistance(int distance)
        {
            _renderDistance = distance;
            _voxelEngine?.SetRenderDistance(distance);
        }

        private Vector2Int WorldToChunk(Vector3 worldPos)
        {
            int chunkSize = Voxel.VoxelEngine.CHUNK_SIZE;
            return new Vector2Int(
                Mathf.FloorToInt(worldPos.x / chunkSize),
                Mathf.FloorToInt(worldPos.z / chunkSize));
        }
    }

}
