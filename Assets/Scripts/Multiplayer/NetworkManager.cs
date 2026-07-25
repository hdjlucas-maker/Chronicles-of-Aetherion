// ============================================================
// MULTIPLAYER SYSTEM — PREPARED FOR FUTURE IMPLEMENTATION
// This file provides the interface and stub implementations
// for multiplayer functionality. Full implementation requires
// a networking backend (Unity Netcode for GameObjects, Mirror,
// or Photon Fusion).
// ============================================================

using System;
using System.Collections.Generic;
using UnityEngine;
using Aetherion.Core;

namespace Aetherion.Multiplayer
{
    public enum NetworkState { Offline, Connecting, Connected, Hosting, Disconnecting }

    /// <summary>
    /// Network Manager stub. Provides the interface for future multiplayer implementation.
    /// Currently operates in offline mode only.
    /// </summary>
    public class NetworkManager : AetherionSystem<NetworkManager>
    {
        [Header("Network Settings")]
        [SerializeField] private int    _maxPlayers    = 4;
        [SerializeField] private string _serverAddress = "localhost";
        [SerializeField] private int    _serverPort    = 7777;

        private NetworkState _state = NetworkState.Offline;
        private string       _localPlayerId;
        private List<NetworkPlayer> _connectedPlayers = new();

        public NetworkState State          => _state;
        public bool         IsOnline       => _state == NetworkState.Connected || _state == NetworkState.Hosting;
        public bool         IsHost         => _state == NetworkState.Hosting;
        public int          PlayerCount    => _connectedPlayers.Count;
        public string       LocalPlayerId  => _localPlayerId;

        public event Action<string>       OnPlayerConnected;
        public event Action<string>       OnPlayerDisconnected;
        public event Action<NetworkState> OnStateChanged;

        protected override void Awake()
        {
            base.Awake();
            _localPlayerId = Guid.NewGuid().ToString();
        }

        // ─── Connection ───────────────────────────────────────────────────────
        /// <summary>
        /// Host a multiplayer session. STUB — requires networking backend.
        /// </summary>
        public void HostGame()
        {
            Debug.Log("[NetworkManager] STUB: HostGame() — multiplayer not yet implemented.");
            // TODO: Initialize server, bind port, start accepting connections
            SetState(NetworkState.Hosting);
        }

        /// <summary>
        /// Join a multiplayer session. STUB — requires networking backend.
        /// </summary>
        public void JoinGame(string address, int port = 7777)
        {
            Debug.Log($"[NetworkManager] STUB: JoinGame({address}:{port}) — multiplayer not yet implemented.");
            // TODO: Connect to server, authenticate, receive world state
            SetState(NetworkState.Connecting);
        }

        public void Disconnect()
        {
            Debug.Log("[NetworkManager] STUB: Disconnect()");
            _connectedPlayers.Clear();
            SetState(NetworkState.Offline);
        }

        private void SetState(NetworkState newState)
        {
            _state = newState;
            OnStateChanged?.Invoke(newState);
        }

        // ─── Sync ─────────────────────────────────────────────────────────────
        /// <summary>
        /// Send a player position update to all connected peers. STUB.
        /// </summary>
        public void SyncPlayerPosition(Vector3 position, Quaternion rotation)
        {
            if (!IsOnline) return;
            // TODO: Serialize and send via network transport
        }

        /// <summary>
        /// Send a block change to all connected peers. STUB.
        /// </summary>
        public void SyncBlockChange(Vector3Int position, int blockId)
        {
            if (!IsOnline) return;
            // TODO: Serialize and broadcast block change
        }

        /// <summary>
        /// Send a chat message to all connected peers. STUB.
        /// </summary>
        public void SendChatMessage(string message)
        {
            if (!IsOnline) return;
            // TODO: Broadcast chat message
        }
    }

}
