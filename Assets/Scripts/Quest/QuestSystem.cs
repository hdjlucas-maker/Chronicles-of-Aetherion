using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;
using Aetherion.Core;

namespace Aetherion.Quest
{
    public enum QuestStatus { NotStarted, Active, Completed, Failed }
    public enum QuestCategory { Main, Side, Daily, World, Faction, Hidden, Unknown }
    public enum ObjectiveType { Kill, Collect, Reach, Talk, Craft, Build, Survive, Escort, Defend }

    [Serializable]
    public class QuestObjective
    {
        public string        Id;
        public string        Description;
        public ObjectiveType Type;
        public string        TargetId;    // creature/item/location/npc ID
        public int           RequiredCount;
        public int           CurrentCount;
        public bool          IsOptional;
        public bool          IsCompleted => CurrentCount >= RequiredCount;
    }

    [Serializable]
    public class QuestData
    {
        public string   Id;
        public string   Title;
        public string   Description;
        public string   Category;    // "Main","Side","World","Faction","Daily","Hidden"
        public string   GiverId;     // NPC ID
        public string[] PrerequisiteQuestIds;
        public int      RequiredLevel;
        public QuestObjective[] Objectives;
        public string[] RewardItemIds;
        public int[]    RewardQuantities;
        public int      RewardXP;
        public int      RewardGold;
        public float    RewardReputation;
        public string   RewardFactionId;
        public string   NextQuestId;  // chain quest
        public bool     IsRepeatable;
        public float    TimeLimit;    // 0 = no limit
        public string   FailCondition;

        public string questId => Id;
        public string questName => Title;
        public QuestStatus status => QuestSystem.Instance?.GetStatus(Id) ?? QuestStatus.NotStarted;
        public QuestCategory questCategory => ParseCategory(Category);
        public IReadOnlyList<string> rewardItems => RewardItemIds != null ? new List<string>(RewardItemIds) : new List<string>();

        public string GetCurrentObjectiveText()
        {
            if (Objectives == null || Objectives.Length == 0) return "Sem objetivos";
            foreach (var objective in Objectives)
            {
                if (!objective.IsCompleted)
                    return $"{objective.description} ({objective.CurrentCount}/{objective.RequiredCount})";
            }
            return "Todos os objetivos concluídos";
        }

        private static QuestCategory ParseCategory(string category)
        {
            if (string.IsNullOrEmpty(category)) return QuestCategory.Unknown;
            if (Enum.TryParse(category, true, out QuestCategory result))
                return result;
            return QuestCategory.Unknown;
        }
    }

    /// <summary>
    /// Quest system: manages 500+ quests, tracks objectives, and handles rewards.
    /// </summary>
    public class QuestSystem : AetherionSystem<QuestSystem>
    {
        private Dictionary<string, QuestData>   _allQuests    = new();
        private Dictionary<string, QuestStatus> _questStatus  = new();
        private Dictionary<string, QuestData>   _activeQuests = new();

        public event Action<string> OnQuestStarted;
        public event Action<string> OnQuestCompleted;
        public event Action<string> OnQuestFailed;

        protected override void Awake()
        {
            base.Awake();
            LoadQuests();
            SubscribeToEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        private void LoadQuests()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Data", "quests.json");
            if (!File.Exists(path)) { Debug.LogWarning("[QuestSystem] quests.json not found."); return; }

            var list = JsonConvert.DeserializeObject<List<QuestData>>(File.ReadAllText(path));
            foreach (var q in list)
            {
                _allQuests[q.Id]   = q;
                _questStatus[q.Id] = QuestStatus.NotStarted;
            }
            Debug.Log($"[QuestSystem] Loaded {_allQuests.Count} quests.");
        }

        // ─── Event Subscriptions ──────────────────────────────────────────────
        private void SubscribeToEvents()
        {
            GameEvents.Subscribe<CreatureDiedEvent>(OnCreatureDied);
            GameEvents.Subscribe<ItemPickedUpEvent>(OnItemPickedUp);
            GameEvents.Subscribe<ItemCraftedEvent>(OnItemCrafted);
            GameEvents.Subscribe<DialogueEndedEvent>(OnDialogueEnded);
        }

        private void UnsubscribeFromEvents()
        {
            GameEvents.Unsubscribe<CreatureDiedEvent>(OnCreatureDied);
            GameEvents.Unsubscribe<ItemPickedUpEvent>(OnItemPickedUp);
            GameEvents.Unsubscribe<ItemCraftedEvent>(OnItemCrafted);
            GameEvents.Unsubscribe<DialogueEndedEvent>(OnDialogueEnded);
        }

        // ─── Quest Management ─────────────────────────────────────────────────
        public bool StartQuest(string questId)
        {
            if (!_allQuests.TryGetValue(questId, out var quest)) return false;
            if (_questStatus[questId] == QuestStatus.Active) return false;
            if (_questStatus[questId] == QuestStatus.Completed && !quest.IsRepeatable) return false;

            // Check prerequisites
            if (quest.PrerequisiteQuestIds != null)
            {
                foreach (var prereq in quest.PrerequisiteQuestIds)
                    if (_questStatus.TryGetValue(prereq, out var s) && s != QuestStatus.Completed)
                        return false;
            }

            // Check level
            var levelSystem = ServiceLocator.Get<RPG.LevelSystem>();
            if (levelSystem != null && levelSystem.CurrentLevel < quest.RequiredLevel) return false;

            _questStatus[questId] = QuestStatus.Active;
            _activeQuests[questId] = quest;

            // Reset objectives
            foreach (var obj in quest.Objectives)
                obj.CurrentCount = 0;

            OnQuestStarted?.Invoke(questId);
            GameEvents.Publish(new QuestStartedEvent { QuestId = questId });
            Debug.Log($"[QuestSystem] Quest started: {quest.Title}");
            return true;
        }

        public void CompleteQuest(string questId)
        {
            if (!_activeQuests.TryGetValue(questId, out var quest)) return;

            _questStatus[questId] = QuestStatus.Completed;
            _activeQuests.Remove(questId);

            // Give rewards
            GiveRewards(quest);

            // Start chain quest
            if (!string.IsNullOrEmpty(quest.NextQuestId))
                StartQuest(quest.NextQuestId);

            OnQuestCompleted?.Invoke(questId);
            GameEvents.Publish(new QuestCompletedEvent { QuestId = questId, XPReward = quest.RewardXP });
            Debug.Log($"[QuestSystem] Quest completed: {quest.Title}");
        }

        public void FailQuest(string questId)
        {
            if (!_activeQuests.ContainsKey(questId)) return;
            _questStatus[questId] = QuestStatus.Failed;
            _activeQuests.Remove(questId);
            OnQuestFailed?.Invoke(questId);
            GameEvents.Publish(new QuestFailedEvent { QuestId = questId });
        }

        private void GiveRewards(QuestData quest)
        {
            var inventory = ServiceLocator.Get<Inventory.InventorySystem>();
            var levelSys  = ServiceLocator.Get<RPG.LevelSystem>();

            // Items
            if (quest.RewardItemIds != null)
                for (int i = 0; i < quest.RewardItemIds.Length; i++)
                    inventory?.AddItem(quest.RewardItemIds[i], quest.RewardQuantities[i]);

            // Gold
            if (quest.RewardGold > 0)
                inventory?.AddItem("Gold", quest.RewardGold);

            // XP
            levelSys?.AddXP(quest.RewardXP);

            // Reputation
            if (quest.RewardReputation != 0f && !string.IsNullOrEmpty(quest.RewardFactionId))
                ServiceLocator.Get<WorldSim.FactionSystem>()?.ModifyReputation(quest.RewardFactionId, quest.RewardReputation);
        }

        // ─── Objective Tracking ───────────────────────────────────────────────
        private void UpdateObjective(ObjectiveType type, string targetId, int count = 1)
        {
            foreach (var kv in _activeQuests)
            {
                var quest = kv.Value;
                bool anyUpdated = false;

                foreach (var obj in quest.Objectives)
                {
                    if (obj.IsCompleted) continue;
                    if (obj.Type != type) continue;
                    if (obj.TargetId != targetId && obj.TargetId != "*") continue;

                    obj.CurrentCount = Mathf.Min(obj.RequiredCount, obj.CurrentCount + count);
                    anyUpdated = true;

                    GameEvents.Publish(new QuestObjectiveUpdatedEvent
                    {
                        QuestId     = kv.Key,
                        ObjectiveId = obj.Id,
                        Current     = obj.CurrentCount,
                        Target      = obj.RequiredCount
                    });
                }

                if (anyUpdated && AreAllObjectivesComplete(quest))
                    CompleteQuest(kv.Key);
            }
        }

        private bool AreAllObjectivesComplete(QuestData quest)
        {
            foreach (var obj in quest.Objectives)
                if (!obj.IsOptional && !obj.IsCompleted) return false;
            return true;
        }

        // ─── Event Handlers ───────────────────────────────────────────────────
        private void OnCreatureDied(CreatureDiedEvent evt)
            => UpdateObjective(ObjectiveType.Kill, evt.CreatureId);

        private void OnItemPickedUp(ItemPickedUpEvent evt)
            => UpdateObjective(ObjectiveType.Collect, evt.ItemId, evt.Quantity);

        private void OnItemCrafted(ItemCraftedEvent evt)
            => UpdateObjective(ObjectiveType.Craft, evt.ItemId);

        private void OnDialogueEnded(DialogueEndedEvent evt)
            => UpdateObjective(ObjectiveType.Talk, evt.NpcId);

        // ─── Query ────────────────────────────────────────────────────────────
        public bool IsQuestActive(string id)    => _questStatus.TryGetValue(id, out var s) && s == QuestStatus.Active;
        public bool IsQuestCompleted(string id) => _questStatus.TryGetValue(id, out var s) && s == QuestStatus.Completed;
        public QuestStatus GetStatus(string id) => _questStatus.TryGetValue(id, out var s) ? s : QuestStatus.NotStarted;
        public IEnumerable<QuestData> ActiveQuests => _activeQuests.Values;
        public QuestData GetQuest(string id) => _allQuests.TryGetValue(id, out var q) ? q : null;

        public event Action<QuestData> OnActiveQuestChanged;
        private string _trackedQuestId;

        public IEnumerable<QuestData> GetQuestsByCategory(QuestCategory category)
        {
            var results = new List<QuestData>();
            foreach (var quest in _allQuests.Values)
            {
                if (quest.questCategory == category)
                    results.Add(quest);
            }
            return results;
        }

        public void SetTrackedQuest(string questId)
        {
            if (!_allQuests.TryGetValue(questId, out var quest)) return;
            _trackedQuestId = questId;
            OnActiveQuestChanged?.Invoke(quest);
        }

        public void AbandonQuest(string questId)
        {
            if (!_activeQuests.ContainsKey(questId)) return;
            _activeQuests.Remove(questId);
            _questStatus[questId] = QuestStatus.NotStarted;
            GameEvents.Publish(new QuestFailedEvent { QuestId = questId });
        }

        // ─── Serialization ────────────────────────────────────────────────────
        public Dictionary<string, QuestStatus> SerializeStatus() => new(_questStatus);

        public void DeserializeStatus(Dictionary<string, QuestStatus> data)
        {
            foreach (var kv in data)
            {
                _questStatus[kv.Key] = kv.Value;
                if (kv.Value == QuestStatus.Active && _allQuests.TryGetValue(kv.Key, out var q))
                    _activeQuests[kv.Key] = q;
            }
        }
    }
}
