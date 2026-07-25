using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;
using Aetherion.Core;

namespace Aetherion.Achievements
{
    [Serializable]
    public class AchievementDefinition
    {
        public string Id;
        public string Title;
        public string Description;
        public string Category;    // "Combat","Exploration","Crafting","Social","World","Hidden"
        public string IconId;
        public int    XPReward;
        public int    GoldReward;
        public string TriggerType; // "Kill","Collect","Reach","Level","Craft","Build","Quest","Time"
        public string TriggerTarget;
        public int    TriggerCount;
        public bool   IsHidden;
        public bool   IsUnlocked;
        public int    CurrentProgress;
    }

    /// <summary>
    /// Achievement system: tracks player accomplishments and awards XP/gold.
    /// </summary>
    public class AchievementSystem : AetherionSystem<AchievementSystem>
    {
        private Dictionary<string, AchievementDefinition> _achievements = new();

        public event Action<AchievementDefinition> OnAchievementUnlocked;

        protected override void Awake()
        {
            base.Awake();
            LoadAchievements();
            SubscribeToEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        private void LoadAchievements()
        {
            // Built-in achievements
            var builtIn = new List<AchievementDefinition>
            {
                new() { Id="first_blood",    Title="First Blood",       Description="Kill your first creature",          Category="Combat",      XPReward=50,   TriggerType="Kill",    TriggerCount=1 },
                new() { Id="slayer_10",      Title="Slayer",            Description="Kill 10 creatures",                 Category="Combat",      XPReward=100,  TriggerType="Kill",    TriggerCount=10 },
                new() { Id="slayer_100",     Title="Veteran Slayer",    Description="Kill 100 creatures",                Category="Combat",      XPReward=500,  TriggerType="Kill",    TriggerCount=100 },
                new() { Id="slayer_1000",    Title="Legendary Slayer",  Description="Kill 1000 creatures",               Category="Combat",      XPReward=2000, TriggerType="Kill",    TriggerCount=1000 },
                new() { Id="first_craft",    Title="Craftsman",         Description="Craft your first item",             Category="Crafting",    XPReward=50,   TriggerType="Craft",   TriggerCount=1 },
                new() { Id="master_crafter", Title="Master Crafter",    Description="Craft 500 items",                   Category="Crafting",    XPReward=1000, TriggerType="Craft",   TriggerCount=500 },
                new() { Id="explorer_1",     Title="Explorer",          Description="Discover 10 biomes",                Category="Exploration", XPReward=200,  TriggerType="Reach",   TriggerCount=10 },
                new() { Id="level_10",       Title="Rising Hero",       Description="Reach level 10",                    Category="Combat",      XPReward=300,  TriggerType="Level",   TriggerCount=10 },
                new() { Id="level_50",       Title="Champion",          Description="Reach level 50",                    Category="Combat",      XPReward=2000, TriggerType="Level",   TriggerCount=50 },
                new() { Id="level_100",      Title="Legend",            Description="Reach the maximum level",           Category="Combat",      XPReward=10000,TriggerType="Level",   TriggerCount=100 },
                new() { Id="first_boss",     Title="Boss Slayer",       Description="Defeat your first boss",            Category="Combat",      XPReward=500,  TriggerType="Kill",    TriggerTarget="boss", TriggerCount=1 },
                new() { Id="all_bosses",     Title="Apex Predator",     Description="Defeat all 40 bosses",              Category="Combat",      XPReward=50000,TriggerType="Kill",    TriggerTarget="boss", TriggerCount=40 },
                new() { Id="builder_100",    Title="Builder",           Description="Place 100 blocks",                  Category="Crafting",    XPReward=100,  TriggerType="Build",   TriggerCount=100 },
                new() { Id="builder_10000",  Title="Master Builder",    Description="Place 10,000 blocks",               Category="Crafting",    XPReward=2000, TriggerType="Build",   TriggerCount=10000 },
                new() { Id="quest_10",       Title="Adventurer",        Description="Complete 10 quests",                Category="Social",      XPReward=300,  TriggerType="Quest",   TriggerCount=10 },
                new() { Id="quest_100",      Title="Hero",              Description="Complete 100 quests",               Category="Social",      XPReward=3000, TriggerType="Quest",   TriggerCount=100 },
                new() { Id="hidden_lore",    Title="Lore Keeper",       Description="Find all 300 lore books",           Category="Hidden",      XPReward=5000, TriggerType="Collect", TriggerTarget="LoreBook", TriggerCount=300, IsHidden=true },
                new() { Id="corruption_max", Title="Touched by Void",   Description="Reach maximum corruption",          Category="Hidden",      XPReward=1000, TriggerType="Corruption", TriggerCount=1, IsHidden=true },
                new() { Id="survive_winter", Title="Winter Survivor",   Description="Survive a full winter season",      Category="World",       XPReward=500,  TriggerType="Time",    TriggerCount=1 },
                new() { Id="kingdom_ally",   Title="Kingdom Ally",      Description="Become allied with a kingdom",      Category="Social",      XPReward=800,  TriggerType="Reputation", TriggerCount=1 }
            };

            foreach (var a in builtIn) _achievements[a.Id] = a;
            Debug.Log($"[AchievementSystem] Loaded {_achievements.Count} achievements.");
        }

        private void SubscribeToEvents()
        {
            GameEvents.Subscribe<CreatureDiedEvent>(OnCreatureDied);
            GameEvents.Subscribe<ItemCraftedEvent>(OnItemCrafted);
            GameEvents.Subscribe<ItemPickedUpEvent>(OnItemPickedUp);
            GameEvents.Subscribe<PlayerLevelUpEvent>(OnLevelUp);
            GameEvents.Subscribe<QuestCompletedEvent>(OnQuestCompleted);
            GameEvents.Subscribe<BlockPlacedEvent>(OnBlockPlaced);
            GameEvents.Subscribe<BossDefeatedEvent>(OnBossDefeated);
        }

        private void UnsubscribeFromEvents()
        {
            GameEvents.Unsubscribe<CreatureDiedEvent>(OnCreatureDied);
            GameEvents.Unsubscribe<ItemCraftedEvent>(OnItemCrafted);
            GameEvents.Unsubscribe<ItemPickedUpEvent>(OnItemPickedUp);
            GameEvents.Unsubscribe<PlayerLevelUpEvent>(OnLevelUp);
            GameEvents.Unsubscribe<QuestCompletedEvent>(OnQuestCompleted);
            GameEvents.Unsubscribe<BlockPlacedEvent>(OnBlockPlaced);
            GameEvents.Unsubscribe<BossDefeatedEvent>(OnBossDefeated);
        }

        private void OnCreatureDied(CreatureDiedEvent evt)   => UpdateProgress("Kill", evt.CreatureId, 1);
        private void OnItemCrafted(ItemCraftedEvent evt)     => UpdateProgress("Craft", evt.ItemId, 1);
        private void OnItemPickedUp(ItemPickedUpEvent evt)   => UpdateProgress("Collect", evt.ItemId, evt.Quantity);
        private void OnLevelUp(PlayerLevelUpEvent evt)       => CheckLevelAchievements(evt.NewLevel);
        private void OnQuestCompleted(QuestCompletedEvent e) => UpdateProgress("Quest", "*", 1);
        private void OnBlockPlaced(BlockPlacedEvent evt)     => UpdateProgress("Build", "*", 1);
        private void OnBossDefeated(BossDefeatedEvent evt)   => UpdateProgress("Kill", "boss", 1);

        private void UpdateProgress(string triggerType, string targetId, int count)
        {
            foreach (var kv in _achievements)
            {
                var ach = kv.Value;
                if (ach.IsUnlocked) continue;
                if (ach.TriggerType != triggerType) continue;
                if (!string.IsNullOrEmpty(ach.TriggerTarget) && ach.TriggerTarget != targetId && ach.TriggerTarget != "*") continue;

                ach.CurrentProgress += count;
                if (ach.CurrentProgress >= ach.TriggerCount)
                    UnlockAchievement(ach);
            }
        }

        private void CheckLevelAchievements(int level)
        {
            foreach (var kv in _achievements)
            {
                var ach = kv.Value;
                if (ach.IsUnlocked || ach.TriggerType != "Level") continue;
                if (level >= ach.TriggerCount)
                    UnlockAchievement(ach);
            }
        }

        private void UnlockAchievement(AchievementDefinition ach)
        {
            ach.IsUnlocked = true;

            // Give rewards
            ServiceLocator.Get<RPG.LevelSystem>()?.AddXP(ach.XPReward);
            if (ach.GoldReward > 0)
                ServiceLocator.Get<Inventory.InventorySystem>()?.AddItem("Gold", ach.GoldReward);

            OnAchievementUnlocked?.Invoke(ach);
            GameEvents.Publish(new AchievementUnlockedEvent { AchievementId = ach.Id });

            Debug.Log($"[AchievementSystem] Achievement unlocked: {ach.Title}");
        }

        public AchievementDefinition GetAchievement(string id)
            => _achievements.TryGetValue(id, out var a) ? a : null;

        public IEnumerable<AchievementDefinition> AllAchievements => _achievements.Values;

        public int UnlockedCount
        {
            get { int c = 0; foreach (var a in _achievements.Values) if (a.IsUnlocked) c++; return c; }
        }
    }
}
