// Chronicles of Aetherion — QuestSystem.cs
// Sistema de missões integrado à lore oficial "Crônicas do Reino das Sombras"
// Criado por Lucas.dev | https://lucascorrea-portfolio.vercel.app/

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.Quests
{
    public enum QuestStatus { Locked, Available, Active, Completed, Failed }
    public enum ObjectiveType
    {
        KillCreature, CollectItem, ReachLocation, TalkToNPC,
        FindRelic, ReadLoreBook, BuildStructure, SurviveTime, DefeatBoss
    }

    [Serializable]
    public class QuestObjective
    {
        public string        id, description;
        public ObjectiveType type;
        public string        targetId;
        public int           requiredCount, currentCount;
        public bool          IsCompleted => currentCount >= requiredCount;
    }

    [Serializable]
    public class QuestReward
    {
        public int      experience, gold;
        public string[] itemIds;
        public string[] loreBookIds; // Livros do Codex desbloqueados como recompensa
    }

    [Serializable]
    public class QuestData
    {
        public string          id, title, description, giver, loreContext;
        public bool            isMainQuest;
        public string[]        prerequisiteIds;
        public QuestObjective[] objectives;
        public QuestReward     reward;
        public QuestStatus     status;
    }

    public class QuestSystem : MonoBehaviour
    {
        public static QuestSystem Instance { get; private set; }

        [SerializeField] private TextAsset _questDatabase;

        private Dictionary<string, QuestData> _quests      = new();
        private List<QuestData>               _activeQuests = new();

        public static event Action<QuestData>                    OnQuestStarted;
        public static event Action<QuestData>                    OnQuestCompleted;
        public static event Action<QuestData>                    OnQuestFailed;
        public static event Action<QuestData, QuestObjective>    OnObjectiveCompleted;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            LoadBuiltInQuests();
            Core.GameEvents.Subscribe(Core.GameEventType.EntityDied,    OnEntityDied);
            Core.GameEvents.Subscribe(Core.GameEventType.ItemAdded,     OnItemAdded);
            Core.GameEvents.Subscribe(Core.GameEventType.RelicFound,    OnRelicFound);
            Core.GameEvents.Subscribe(Core.GameEventType.LoreBookRead,  OnLoreBookRead);
            Core.GameEvents.Subscribe(Core.GameEventType.BossDefeated,  OnBossDefeated);
        }

        private void OnDestroy()
        {
            Core.GameEvents.Unsubscribe(Core.GameEventType.EntityDied,   OnEntityDied);
            Core.GameEvents.Unsubscribe(Core.GameEventType.ItemAdded,    OnItemAdded);
            Core.GameEvents.Unsubscribe(Core.GameEventType.RelicFound,   OnRelicFound);
            Core.GameEvents.Unsubscribe(Core.GameEventType.LoreBookRead, OnLoreBookRead);
            Core.GameEvents.Unsubscribe(Core.GameEventType.BossDefeated, OnBossDefeated);
        }

        private void LoadBuiltInQuests()
        {
            // ── Q001: O Despertar (Quest principal — integrada ao prólogo oficial) ──
            AddQuest(new QuestData
            {
                id          = "Q001",
                title       = "O Despertar",
                description = "Você acordou sem memória em um reino devastado. Descubra onde está e o que aconteceu.",
                giver       = "Sistema",
                isMainQuest = true,
                loreContext = "Prólogo: Você desperta sem memória em um reino devastado. À sua frente existe apenas um caminho.",
                objectives  = new[]
                {
                    new QuestObjective { id = "Q001_01", description = "Explore os arredores das ruínas",    type = ObjectiveType.ReachLocation, targetId = "zone_ruins_01",    requiredCount = 1 },
                    new QuestObjective { id = "Q001_02", description = "Encontre um sobrevivente",           type = ObjectiveType.TalkToNPC,     targetId = "npc_survivor_01",  requiredCount = 1 },
                    new QuestObjective { id = "Q001_03", description = "Leia o Capítulo 1 do Codex",        type = ObjectiveType.ReadLoreBook,  targetId = "lore_book_001",    requiredCount = 1 }
                },
                reward = new QuestReward { experience = 100, gold = 50, itemIds = new[] { "item_rusty_sword", "item_leather_armor" }, loreBookIds = new[] { "lore_book_002" } },
                status = QuestStatus.Active
            });

            // ── Q002: A Primeira Relíquia ──
            AddQuest(new QuestData
            {
                id             = "Q002",
                title          = "A Primeira Relíquia",
                description    = "Os sábios esconderam relíquias pelo mundo. Encontre a primeira delas na Fortaleza de Valdris.",
                giver          = "npc_elder_01",
                isMainQuest    = true,
                prerequisiteIds = new[] { "Q001" },
                loreContext    = "Os sábios reuniram suas últimas forças para esconder relíquias capazes de derrotar a escuridão.",
                objectives     = new[]
                {
                    new QuestObjective { id = "Q002_01", description = "Chegue à Fortaleza de Valdris",     type = ObjectiveType.ReachLocation, targetId = "zone_valdris_fortress", requiredCount = 1 },
                    new QuestObjective { id = "Q002_02", description = "Derrote o Cavaleiro Negro Eterno",  type = ObjectiveType.DefeatBoss,    targetId = "boss_black_knight",    requiredCount = 1 },
                    new QuestObjective { id = "Q002_03", description = "Recupere a Espada da Aurora",       type = ObjectiveType.FindRelic,     targetId = "relic_aurora_sword",   requiredCount = 1 }
                },
                reward = new QuestReward { experience = 500, gold = 200, itemIds = new[] { "relic_aurora_sword" }, loreBookIds = new[] { "lore_book_071" } },
                status = QuestStatus.Locked
            });

            // ── Q003: O Exército das Trevas ──
            AddQuest(new QuestData
            {
                id          = "Q003",
                title       = "O Exército das Trevas",
                description = "Orcs corrompidos estão atacando a vila. Proteja os sobreviventes.",
                giver       = "npc_guard_01",
                isMainQuest = false,
                loreContext = "Seu exército era formado por orcs, trolls, aranhas gigantes e outras criaturas corrompidas.",
                objectives  = new[]
                {
                    new QuestObjective { id = "Q003_01", description = "Elimine 10 Orcs Corrompidos", type = ObjectiveType.KillCreature, targetId = "creature_corrupted_orc", requiredCount = 10 },
                    new QuestObjective { id = "Q003_02", description = "Fale com o Líder da Vila",    type = ObjectiveType.TalkToNPC,    targetId = "npc_village_leader",    requiredCount = 1  }
                },
                reward = new QuestReward { experience = 200, gold = 100 },
                status = QuestStatus.Available
            });

            Debug.Log($"[QuestSystem] {_quests.Count} quests carregadas.");
        }

        private void AddQuest(QuestData quest)
        {
            _quests[quest.id] = quest;
            if (quest.status == QuestStatus.Active) _activeQuests.Add(quest);
        }

        public void StartQuest(string questId)
        {
            if (!_quests.TryGetValue(questId, out var quest)) return;
            if (quest.status != QuestStatus.Available) return;
            quest.status = QuestStatus.Active;
            _activeQuests.Add(quest);
            OnQuestStarted?.Invoke(quest);
            Core.GameEvents.Publish(Core.GameEventType.QuestStarted, quest);
        }

        private void UpdateObjective(string questId, string objectiveId, int progress = 1)
        {
            if (!_quests.TryGetValue(questId, out var quest)) return;
            foreach (var obj in quest.objectives)
            {
                if (obj.id == objectiveId && !obj.IsCompleted)
                {
                    obj.currentCount += progress;
                    Core.GameEvents.Publish(Core.GameEventType.QuestUpdated, quest);
                    if (obj.IsCompleted)
                    {
                        OnObjectiveCompleted?.Invoke(quest, obj);
                        Core.GameEvents.Publish(Core.GameEventType.ObjectiveCompleted, obj);
                    }
                }
            }
            CheckQuestCompletion(quest);
        }

        private void CheckQuestCompletion(QuestData quest)
        {
            foreach (var obj in quest.objectives)
                if (!obj.IsCompleted) return;

            quest.status = QuestStatus.Completed;
            _activeQuests.Remove(quest);
            GrantReward(quest.reward);
            UnlockNextQuests(quest.id);
            OnQuestCompleted?.Invoke(quest);
            Core.GameEvents.Publish(Core.GameEventType.QuestCompleted, quest);
            if (quest.isMainQuest)
                Core.GameEvents.Publish(Core.GameEventType.MainQuestProgressed, quest);
        }

        private void UnlockNextQuests(string completedId)
        {
            foreach (var q in _quests.Values)
            {
                if (q.status != QuestStatus.Locked || q.prerequisiteIds == null) continue;
                bool allMet = true;
                foreach (var prereq in q.prerequisiteIds)
                    if (!_quests.TryGetValue(prereq, out var p) || p.status != QuestStatus.Completed)
                    { allMet = false; break; }
                if (allMet) q.status = QuestStatus.Available;
            }
        }

        private void GrantReward(QuestReward reward)
        {
            if (reward == null) return;
            Core.GameEvents.Publish(Core.GameEventType.RewardGranted, reward);
            // Desbloquear livros de lore como recompensa
            if (reward.loreBookIds != null)
                foreach (var bookId in reward.loreBookIds)
                    Lore.LoreManager.Instance?.DiscoverBook(bookId);
        }

        // ── Listeners de eventos ──────────────────────────────────────────────

        private void OnEntityDied(object data)
        {
            if (data is not Creatures.CreatureAI creature) return;
            foreach (var q in _activeQuests)
                foreach (var obj in q.objectives)
                    if (obj.type == ObjectiveType.KillCreature && obj.targetId == creature.Stats.id)
                        UpdateObjective(q.id, obj.id);
        }

        private void OnItemAdded(object data) { /* Atualizar objetivos de coleta */ }

        private void OnRelicFound(object data)
        {
            if (data is not string relicId) return;
            foreach (var q in _activeQuests)
                foreach (var obj in q.objectives)
                    if (obj.type == ObjectiveType.FindRelic && obj.targetId == relicId)
                        UpdateObjective(q.id, obj.id);
        }

        private void OnLoreBookRead(object data)
        {
            if (data is not Lore.LoreBook book) return;
            foreach (var q in _activeQuests)
                foreach (var obj in q.objectives)
                    if (obj.type == ObjectiveType.ReadLoreBook && obj.targetId == book.id)
                        UpdateObjective(q.id, obj.id);
        }

        private void OnBossDefeated(object data)
        {
            if (data is not Creatures.BossController boss) return;
            foreach (var q in _activeQuests)
                foreach (var obj in q.objectives)
                    if (obj.type == ObjectiveType.DefeatBoss && obj.targetId == boss.Stats.id)
                        UpdateObjective(q.id, obj.id);
        }

        public List<QuestData> GetActiveQuests()    => _activeQuests;
        public QuestData       GetQuest(string id)  => _quests.TryGetValue(id, out var q) ? q : null;
        public int             TotalQuests          => _quests.Count;
        public int             CompletedQuests      { get { int c = 0; foreach (var q in _quests.Values) if (q.status == QuestStatus.Completed) c++; return c; } }
    }
}
