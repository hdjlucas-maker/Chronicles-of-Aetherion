// ============================================================
// NetworkPlayer.cs — Multiplayer stub (ready for future implementation)
// Chronicles of Aetherion | Lucas.dev
// ============================================================
// This file provides the interface and data structures for
// multiplayer player synchronization. Actual network transport
// (Netcode for GameObjects, Mirror, Photon, etc.) to be
// integrated in a future update.
// ============================================================

using System;
using UnityEngine;

namespace Aetherion.Multiplayer
{
    public interface INetworkSyncable
    {
        void OnNetworkSpawn();
        void OnNetworkDespawn();
        bool IsOwner { get; }
        ulong NetworkObjectId { get; }
    }

    [Serializable]
    public struct NetworkPlayerState
    {
        public ulong playerId;
        public string playerName;
        public Vector3 position;
        public Quaternion rotation;
        public float health;
        public float mana;
        public int level;
        public int classId;
        public bool isInCombat;
        public double timestamp;
    }

    [Serializable]
    public struct NetworkInputState
    {
        public Vector2 moveInput;
        public Vector2 lookInput;
        public bool attackPressed;
        public bool jumpPressed;
        public bool interactPressed;
        public double timestamp;
    }

    public class NetworkPlayer : MonoBehaviour, INetworkSyncable
    {
        [Header("Network Identity")]
        [SerializeField] private ulong _networkObjectId;
        [SerializeField] private bool _isOwner;
        [SerializeField] private string _playerName;

        [Header("Sync Settings")]
        [SerializeField] private float _positionSyncRate = 0.05f;  // 20 Hz
        [SerializeField] private float _statsSyncRate    = 0.5f;   // 2 Hz
        [SerializeField] private float _interpolationSpeed = 15f;

        // Interpolation targets
        private Vector3 _targetPosition;
        private Quaternion _targetRotation;
        private float _positionTimer;
        private float _statsTimer;

        // Cached components
        private Aetherion.Player.PlayerController _playerController;
        private Aetherion.Player.PlayerStats _playerStats;

        public bool IsOwner => _isOwner;
        public ulong NetworkObjectId => _networkObjectId;

        public event Action<NetworkPlayerState> OnStateReceived;

        private void Awake()
        {
            _playerController = GetComponent<Aetherion.Player.PlayerController>();
            _playerStats      = GetComponent<Aetherion.Player.PlayerStats>();
            _targetPosition   = transform.position;
            _targetRotation   = transform.rotation;
        }

        private void Update()
        {
            if (_isOwner)
            {
                // Owner: send state to server
                _positionTimer += Time.deltaTime;
                _statsTimer    += Time.deltaTime;

                if (_positionTimer >= _positionSyncRate)
                {
                    _positionTimer = 0f;
                    SendPositionUpdate();
                }
                if (_statsTimer >= _statsSyncRate)
                {
                    _statsTimer = 0f;
                    SendStatsUpdate();
                }
            }
            else
            {
                // Non-owner: interpolate to received state
                transform.position = Vector3.Lerp(transform.position, _targetPosition, Time.deltaTime * _interpolationSpeed);
                transform.rotation = Quaternion.Slerp(transform.rotation, _targetRotation, Time.deltaTime * _interpolationSpeed);
            }
        }

        // ─── Send (stub — replace with actual RPC calls) ─────────────────────

        private void SendPositionUpdate()
        {
            // TODO: NetworkManager.Instance.SendToServer(new NetworkPlayerState { ... });
            Debug.Log($"[NetworkPlayer] Position update sent (stub): {transform.position}");
        }

        private void SendStatsUpdate()
        {
            // TODO: NetworkManager.Instance.SendToServer(stats);
        }

        // ─── Receive ─────────────────────────────────────────────────────────

        public void ReceiveState(NetworkPlayerState state)
        {
            if (_isOwner) return; // Don't override owner's own state
            _targetPosition = state.position;
            _targetRotation = state.rotation;
            OnStateReceived?.Invoke(state);
        }

        public void ReceiveInput(NetworkInputState input)
        {
            if (!_isOwner) return; // Only owner processes input
            // Apply input to player controller
        }

        // ─── Lifecycle ───────────────────────────────────────────────────────

        public void OnNetworkSpawn()
        {
            Debug.Log($"[NetworkPlayer] Spawned: {_playerName} (ID: {_networkObjectId}, Owner: {_isOwner})");
        }

        public void OnNetworkDespawn()
        {
            Debug.Log($"[NetworkPlayer] Despawned: {_playerName}");
        }

        public void SetOwner(bool isOwner, ulong id, string name)
        {
            _isOwner = isOwner;
            _networkObjectId = id;
            _playerName = name;
        }

        public NetworkPlayerState GetCurrentState() => new NetworkPlayerState
        {
            playerId   = _networkObjectId,
            playerName = _playerName,
            position   = transform.position,
            rotation   = transform.rotation,
            health     = _playerStats?.CurrentHealth ?? 100f,
            mana       = _playerStats?.CurrentMana ?? 100f,
            level      = _playerStats?.Level ?? 1,
            timestamp  = Time.timeAsDouble
        };
    }
}
