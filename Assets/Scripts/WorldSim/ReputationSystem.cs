using System;
using System.Collections.Generic;
using UnityEngine;
using Aetherion.WorldSim;

namespace Aetherion.WorldSim
{
    [Serializable]
    public class ReputationEvent
    {
        public string eventId;
        public string description;
        public string factionId;
        public int reputationChange;
        public float timestamp;
    }

    public class ReputationSystem : MonoBehaviour
    {
        public static ReputationSystem Instance { get; private set; }

        [Header("Decay Settings")]
        [SerializeField] private bool _enableDecay = true;
        [SerializeField] private float _decayInterval = 86400f; // 1 real day
        [SerializeField] private float _decayAmount = 50f;      // points lost per interval
        [SerializeField] private int   _decayThreshold = 3000;  // only decays above this

        [Header("Event Log")]
        [SerializeField] private List<ReputationEvent> _eventLog = new();
        [SerializeField] private int _maxLogEntries = 100;

        private float _decayTimer;

        public event Action<string, int> OnReputationChanged; // factionId, delta

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Update()
        {
            if (!_enableDecay) return;
            _decayTimer += Time.deltaTime;
            if (_decayTimer >= _decayInterval)
            {
                _decayTimer = 0f;
                ApplyDecay();
            }
        }

        // ─── Reputation Changes ──────────────────────────────────────────────

        public void GainReputation(string factionId, int amount, string reason = "")
        {
            if (FactionSystem.Instance == null) return;
            FactionSystem.Instance.AddReputation(factionId, amount);
            LogEvent(factionId, amount, reason);
            OnReputationChanged?.Invoke(factionId, amount);
        }

        public void LoseReputation(string factionId, int amount, string reason = "")
        {
            GainReputation(factionId, -Mathf.Abs(amount), reason);
        }

        // ─── Decay ───────────────────────────────────────────────────────────

        private void ApplyDecay()
        {
            if (FactionSystem.Instance == null) return;
            foreach (var faction in FactionSystem.Instance.GetAllFactions())
            {
                int pts = FactionSystem.Instance.GetReputationPoints(faction.factionId);
                if (pts > _decayThreshold)
                {
                    int decay = Mathf.Min((int)_decayAmount, pts - _decayThreshold);
                    FactionSystem.Instance.AddReputation(faction.factionId, -decay);
                }
            }
        }

        // ─── Consequences ────────────────────────────────────────────────────

        /// <summary>Returns price multiplier for a shop belonging to factionId (0.5 = 50% off)</summary>
        public float GetShopPriceMultiplier(string factionId)
        {
            if (FactionSystem.Instance == null) return 1f;
            var rank = FactionSystem.Instance.GetRank(factionId);
            return rank switch
            {
                ReputationRank.Hostile    => 1.5f,
                ReputationRank.Unfriendly => 1.2f,
                ReputationRank.Neutral    => 1.0f,
                ReputationRank.Friendly   => 0.95f,
                ReputationRank.Honored    => 0.90f,
                ReputationRank.Revered    => 0.85f,
                ReputationRank.Exalted    => 0.75f,
                _ => 1f
            };
        }

        /// <summary>Returns whether the player can enter a faction-controlled area</summary>
        public bool CanEnterArea(string factionId, ReputationRank minimumRank)
        {
            if (FactionSystem.Instance == null) return true;
            return FactionSystem.Instance.GetRank(factionId) >= minimumRank;
        }

        /// <summary>Returns dialogue tone modifier based on reputation</summary>
        public string GetDialogueTone(string factionId)
        {
            if (FactionSystem.Instance == null) return "neutral";
            return FactionSystem.Instance.GetRank(factionId) switch
            {
                ReputationRank.Hostile    => "hostile",
                ReputationRank.Unfriendly => "cold",
                ReputationRank.Neutral    => "neutral",
                ReputationRank.Friendly   => "warm",
                ReputationRank.Honored    => "respectful",
                ReputationRank.Revered    => "reverent",
                ReputationRank.Exalted    => "exalted",
                _ => "neutral"
            };
        }

        // ─── Event Log ───────────────────────────────────────────────────────

        private void LogEvent(string factionId, int amount, string reason)
        {
            _eventLog.Add(new ReputationEvent
            {
                eventId = Guid.NewGuid().ToString(),
                factionId = factionId,
                reputationChange = amount,
                description = reason,
                timestamp = Time.time
            });
            if (_eventLog.Count > _maxLogEntries)
                _eventLog.RemoveAt(0);
        }

        public List<ReputationEvent> GetRecentEvents(int count = 10)
        {
            int start = Mathf.Max(0, _eventLog.Count - count);
            return _eventLog.GetRange(start, _eventLog.Count - start);
        }

        // ─── Serialization ───────────────────────────────────────────────────

        public List<ReputationEvent> GetSaveData() => new List<ReputationEvent>(_eventLog);
        public void LoadSaveData(List<ReputationEvent> data) { _eventLog = data ?? new List<ReputationEvent>(); }
    }
}
