using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.NPC
{
    public enum RelationshipLevel { Stranger=0, Acquaintance=1, Friend=2, CloseFriend=3, Companion=4, Rival=-1, Enemy=-2 }

    [Serializable]
    public class GiftRecord
    {
        public int itemId;
        public string itemName;
        public float affinityGained;
        public float timestamp;
    }

    public class NPCRelationship : MonoBehaviour
    {
        [Header("Identity")]
        public string npcId;
        public string npcName;

        [Header("Affinity")]
        [SerializeField] private float _affinity = 0f;       // -100 to 100
        [SerializeField] private float _maxAffinity = 100f;
        [SerializeField] private RelationshipLevel _level = RelationshipLevel.Stranger;

        [Header("Gift Preferences")]
        [SerializeField] private List<int> _lovedItemIds = new();
        [SerializeField] private List<int> _likedItemIds = new();
        [SerializeField] private List<int> _dislikedItemIds = new();
        [SerializeField] private List<int> _hatedItemIds = new();

        [Header("Gift History")]
        [SerializeField] private List<GiftRecord> _giftHistory = new();
        [SerializeField] private float _giftCooldown = 86400f; // 1 day
        private float _lastGiftTime = -999f;

        [Header("Relationship Quests")]
        [SerializeField] private List<string> _relationshipQuestIds = new();
        [SerializeField] private int _currentRelationshipQuestIndex = 0;

        public float Affinity => _affinity;
        public RelationshipLevel Level => _level;

        public event Action<RelationshipLevel, RelationshipLevel> OnLevelChanged;
        public event Action<string> OnRelationshipQuestUnlocked;

        // ─── Affinity Changes ────────────────────────────────────────────────

        public void AddAffinity(float amount, string reason = "")
        {
            var oldLevel = _level;
            _affinity = Mathf.Clamp(_affinity + amount, -_maxAffinity, _maxAffinity);
            UpdateLevel();
            if (_level != oldLevel)
            {
                OnLevelChanged?.Invoke(oldLevel, _level);
                CheckRelationshipQuests();
                Debug.Log($"[Relationship] {npcName}: {oldLevel} -> {_level} ({_affinity:F0})");
            }
        }

        public void LoseAffinity(float amount, string reason = "") => AddAffinity(-Mathf.Abs(amount), reason);

        private void UpdateLevel()
        {
            _level = _affinity switch
            {
                <= -60f => RelationshipLevel.Enemy,
                <= -20f => RelationshipLevel.Rival,
                <= 20f  => RelationshipLevel.Stranger,
                <= 40f  => RelationshipLevel.Acquaintance,
                <= 60f  => RelationshipLevel.Friend,
                <= 80f  => RelationshipLevel.CloseFriend,
                _       => RelationshipLevel.Companion
            };
        }

        // ─── Gifts ───────────────────────────────────────────────────────────

        public bool TryGiveGift(int itemId, string itemName)
        {
            if (Time.time - _lastGiftTime < _giftCooldown)
            {
                Debug.Log($"[Relationship] {npcName} already received a gift recently.");
                return false;
            }

            float affinityGain = CalculateGiftValue(itemId);
            _lastGiftTime = Time.time;

            _giftHistory.Add(new GiftRecord
            {
                itemId = itemId,
                itemName = itemName,
                affinityGained = affinityGain,
                timestamp = Time.time
            });

            AddAffinity(affinityGain, $"Gift: {itemName}");

            string reaction = affinityGain switch
            {
                >= 20f  => $"{npcName}: Que presente maravilhoso! Obrigado!",
                >= 10f  => $"{npcName}: Que gentileza! Obrigado.",
                >= 0f   => $"{npcName}: Obrigado pelo presente.",
                >= -10f => $"{npcName}: Hmm... não era bem o que eu queria.",
                _       => $"{npcName}: Isso é horrível! Por que me deu isso?"
            };
            Debug.Log(reaction);
            return true;
        }

        private float CalculateGiftValue(int itemId)
        {
            if (_lovedItemIds.Contains(itemId))    return 25f;
            if (_likedItemIds.Contains(itemId))    return 12f;
            if (_dislikedItemIds.Contains(itemId)) return -8f;
            if (_hatedItemIds.Contains(itemId))    return -20f;
            return 3f; // neutral gift
        }

        public bool CanReceiveGift() => Time.time - _lastGiftTime >= _giftCooldown;

        // ─── Relationship Quests ─────────────────────────────────────────────

        private void CheckRelationshipQuests()
        {
            if (_currentRelationshipQuestIndex >= _relationshipQuestIds.Count) return;

            // Unlock quests at certain affinity thresholds
            float[] thresholds = { 30f, 50f, 70f, 90f };
            if (_currentRelationshipQuestIndex < thresholds.Length &&
                _affinity >= thresholds[_currentRelationshipQuestIndex])
            {
                string questId = _relationshipQuestIds[_currentRelationshipQuestIndex];
                _currentRelationshipQuestIndex++;
                OnRelationshipQuestUnlocked?.Invoke(questId);
                Debug.Log($"[Relationship] Quest unlocked: {questId} from {npcName}");
            }
        }

        // ─── Dialogue Modifiers ──────────────────────────────────────────────

        public string GetGreeting() => _level switch
        {
            RelationshipLevel.Enemy       => "Saia da minha frente!",
            RelationshipLevel.Rival       => "O que você quer?",
            RelationshipLevel.Stranger    => "Olá, aventureiro.",
            RelationshipLevel.Acquaintance=> "Ah, você de novo. Bom dia.",
            RelationshipLevel.Friend      => "Que bom te ver, amigo!",
            RelationshipLevel.CloseFriend => "Meu amigo! Estava esperando por você!",
            RelationshipLevel.Companion   => "Você é como família para mim. Bem-vindo!",
            _ => "Olá."
        };

        public bool WillShareSecrets() => _level >= RelationshipLevel.Friend;
        public bool WillJoinParty()    => _level >= RelationshipLevel.CloseFriend;

        // ─── Serialization ───────────────────────────────────────────────────

        public (float affinity, List<GiftRecord> gifts, int questIdx) GetSaveData() =>
            (_affinity, _giftHistory, _currentRelationshipQuestIndex);

        public void LoadSaveData(float affinity, List<GiftRecord> gifts, int questIdx)
        {
            _affinity = affinity;
            _giftHistory = gifts ?? new List<GiftRecord>();
            _currentRelationshipQuestIndex = questIdx;
            UpdateLevel();
        }
    }
}
