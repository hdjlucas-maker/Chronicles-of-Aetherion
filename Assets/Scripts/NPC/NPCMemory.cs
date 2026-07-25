using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.NPC
{
    [Serializable]
    public class MemoryEntry
    {
        public string Description;
        public float  Timestamp;
        public float  Importance; // 0-1
        public string RelatedEntityId;
    }

    /// <summary>
    /// NPC memory system. NPCs remember events, player actions, and world changes.
    /// Memories fade over time based on importance.
    /// </summary>
    public class NPCMemory : MonoBehaviour
    {
        [SerializeField] private int   _maxMemories = 50;
        [SerializeField] private float _memoryDecayRate = 0.01f; // per hour

        private List<MemoryEntry> _memories = new();

        public void RecordEvent(string description, float importance = 0.5f, string entityId = "")
        {
            var entry = new MemoryEntry
            {
                Description     = description,
                Timestamp       = Time.time,
                Importance      = importance,
                RelatedEntityId = entityId
            };

            _memories.Add(entry);

            // Prune if over limit (remove least important)
            if (_memories.Count > _maxMemories)
            {
                _memories.Sort((a, b) => a.Importance.CompareTo(b.Importance));
                _memories.RemoveAt(0);
            }
        }

        public bool RemembersEntity(string entityId)
            => _memories.Exists(m => m.RelatedEntityId == entityId);

        public List<MemoryEntry> GetMemoriesAbout(string entityId)
            => _memories.FindAll(m => m.RelatedEntityId == entityId);

        public void PruneOldMemories()
        {
            float cutoff = Time.time - 3600f * 24f; // 24 in-game hours
            _memories.RemoveAll(m => m.Timestamp < cutoff && m.Importance < 0.5f);
        }

        public List<MemoryEntry> GetRecentMemories(int count = 5)
        {
            var sorted = new List<MemoryEntry>(_memories);
            sorted.Sort((a, b) => b.Timestamp.CompareTo(a.Timestamp));
            return sorted.GetRange(0, Mathf.Min(count, sorted.Count));
        }
    }

}
