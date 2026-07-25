// ============================================================
// NetworkSync.cs — World state synchronization stub
// Chronicles of Aetherion | Lucas.dev
// ============================================================

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.Multiplayer
{
    [Serializable]
    public struct ChunkSyncData
    {
        public Vector2Int chunkCoord;
        public byte[] blockData;
        public double timestamp;
    }

    [Serializable]
    public struct EntitySyncData
    {
        public string entityId;
        public string entityType;
        public Vector3 position;
        public float health;
        public int stateId;
        public double timestamp;
    }

    [Serializable]
    public struct WorldTimeSyncData
    {
        public float gameHour;
        public int gameSeason;
        public string weatherType;
        public double timestamp;
    }

    public interface INetworkSyncHandler
    {
        void OnChunkReceived(ChunkSyncData data);
        void OnEntityReceived(EntitySyncData data);
        void OnWorldTimeReceived(WorldTimeSyncData data);
    }

    public class NetworkSync : MonoBehaviour, INetworkSyncHandler
    {
        public static NetworkSync Instance { get; private set; }

        [Header("Sync Rates")]
        [SerializeField] private float _chunkSyncRate    = 5f;   // every 5s
        [SerializeField] private float _entitySyncRate   = 0.1f; // 10 Hz
        [SerializeField] private float _worldTimeSyncRate= 10f;  // every 10s

        [Header("Pending Chunks")]
        [SerializeField] private List<Vector2Int> _dirtyChunks = new();

        private float _chunkTimer, _entityTimer, _worldTimeTimer;
        private bool _isServer;

        public event Action<ChunkSyncData>    OnChunkSyncReceived;
        public event Action<EntitySyncData>   OnEntitySyncReceived;
        public event Action<WorldTimeSyncData>OnWorldTimeSyncReceived;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Update()
        {
            if (!_isServer) return;

            _chunkTimer     += Time.deltaTime;
            _entityTimer    += Time.deltaTime;
            _worldTimeTimer += Time.deltaTime;

            if (_chunkTimer >= _chunkSyncRate)     { _chunkTimer = 0f;     SyncDirtyChunks(); }
            if (_entityTimer >= _entitySyncRate)   { _entityTimer = 0f;    SyncEntities(); }
            if (_worldTimeTimer >= _worldTimeSyncRate) { _worldTimeTimer = 0f; SyncWorldTime(); }
        }

        // ─── Mark Dirty ──────────────────────────────────────────────────────

        public void MarkChunkDirty(Vector2Int coord)
        {
            if (!_dirtyChunks.Contains(coord))
                _dirtyChunks.Add(coord);
        }

        // ─── Sync Methods (stubs) ────────────────────────────────────────────

        private void SyncDirtyChunks()
        {
            foreach (var coord in _dirtyChunks)
            {
                // TODO: Serialize chunk data and broadcast to all clients
                // var data = new ChunkSyncData { chunkCoord = coord, blockData = ..., timestamp = Time.timeAsDouble };
                // NetworkManager.Instance.BroadcastToAll(data);
                Debug.Log($"[NetworkSync] Chunk sync (stub): {coord}");
            }
            _dirtyChunks.Clear();
        }

        private void SyncEntities()
        {
            // TODO: Collect all networked entities and broadcast their states
            Debug.Log("[NetworkSync] Entity sync tick (stub)");
        }

        private void SyncWorldTime()
        {
            var dnc = FindObjectOfType<Aetherion.World.DayNightCycle>();
            var weather = FindObjectOfType<Aetherion.World.WeatherSystem>();
            if (dnc == null) return;

            var data = new WorldTimeSyncData
            {
                gameHour    = dnc.CurrentHour,
                gameSeason  = 0, // TODO: get from SeasonManager
                weatherType = weather?.CurrentWeather.ToString() ?? "Clear",
                timestamp   = Time.timeAsDouble
            };
            // TODO: NetworkManager.Instance.BroadcastToAll(data);
            Debug.Log($"[NetworkSync] World time sync (stub): Hour {data.gameHour}");
        }

        // ─── Receive Handlers ────────────────────────────────────────────────

        public void OnChunkReceived(ChunkSyncData data)
        {
            OnChunkSyncReceived?.Invoke(data);
            // TODO: Apply chunk data to VoxelEngine
        }

        public void OnEntityReceived(EntitySyncData data)
        {
            OnEntitySyncReceived?.Invoke(data);
            // TODO: Update entity state
        }

        public void OnWorldTimeReceived(WorldTimeSyncData data)
        {
            OnWorldTimeSyncReceived?.Invoke(data);
            var dnc = FindObjectOfType<Aetherion.World.DayNightCycle>();
            dnc?.SetHour(data.gameHour);
        }

        public void SetIsServer(bool isServer) => _isServer = isServer;
    }
}
