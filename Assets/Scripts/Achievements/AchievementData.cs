using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.Achievements
{
    public enum AchievementCategory { Combat, Exploration, Crafting, Social, Lore, Survival, Boss, Collection, Hidden }

    [Serializable]
    public class AchievementReward
    {
        public int xpReward;
        public int goldReward;
        public int[] itemRewards;
        public string titleUnlocked;
    }

    [CreateAssetMenu(fileName = "AchievementData", menuName = "Aetherion/Achievement")]
    public class AchievementData : ScriptableObject
    {
        [Header("Identity")]
        public string achievementId;
        public string achievementName;
        [TextArea(2, 4)]
        public string description;
        public AchievementCategory category;
        public Sprite icon;
        public bool isHidden;

        [Header("Progress")]
        public bool isProgressive;
        public int requiredCount;
        public int currentCount;
        public bool isUnlocked;
        public float unlockedTimestamp;

        [Header("Rewards")]
        public AchievementReward reward;

        public float Progress => requiredCount > 0 ? Mathf.Clamp01((float)currentCount / requiredCount) : (isUnlocked ? 1f : 0f);

        public bool TryUnlock()
        {
            if (isUnlocked) return false;
            if (isProgressive && currentCount < requiredCount) return false;
            isUnlocked = true;
            unlockedTimestamp = Time.time;
            return true;
        }

        public bool AddProgress(int amount = 1)
        {
            if (isUnlocked) return false;
            currentCount = Mathf.Min(currentCount + amount, requiredCount);
            return TryUnlock();
        }
    }

    // ─── Achievement Database ────────────────────────────────────────────────

    public class AchievementDatabase : MonoBehaviour
    {
        public static AchievementDatabase Instance { get; private set; }

        [SerializeField] private List<AchievementData> _achievements = new();

        public event Action<AchievementData> OnAchievementUnlocked;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            InitializeDefaultAchievements();
        }

        public void TriggerAchievement(string id)
        {
            var ach = GetAchievement(id);
            if (ach == null || ach.isUnlocked) return;
            if (ach.TryUnlock())
            {
                OnAchievementUnlocked?.Invoke(ach);
                UI.HUDController.Instance?.ShowNotification($"🏆 Conquista: {ach.achievementName}!", 4f);
                Debug.Log($"[Achievement] Unlocked: {ach.achievementName}");
            }
        }

        public void AddProgress(string id, int amount = 1)
        {
            var ach = GetAchievement(id);
            if (ach == null) return;
            if (ach.AddProgress(amount))
            {
                OnAchievementUnlocked?.Invoke(ach);
                UI.HUDController.Instance?.ShowNotification($"🏆 Conquista: {ach.achievementName}!", 4f);
            }
        }

        public AchievementData GetAchievement(string id) => _achievements.Find(a => a.achievementId == id);
        public List<AchievementData> GetAll() => _achievements;
        public List<AchievementData> GetByCategory(AchievementCategory cat) => _achievements.FindAll(a => a.category == cat);
        public List<AchievementData> GetUnlocked() => _achievements.FindAll(a => a.isUnlocked);

        private void InitializeDefaultAchievements()
        {
            // Achievements are created as ScriptableObjects in the editor.
            // This method populates runtime-only defaults if none are assigned.
            if (_achievements.Count > 0) return;

            var defaults = new List<(string id, string name, string desc, AchievementCategory cat, bool prog, int req)>
            {
                ("ach_first_kill",      "Primeira Sangue",        "Derrote seu primeiro inimigo",                    AchievementCategory.Combat,      false, 1),
                ("ach_kill_100",        "Caçador",                "Derrote 100 inimigos",                            AchievementCategory.Combat,      true,  100),
                ("ach_kill_1000",       "Exterminador",           "Derrote 1000 inimigos",                           AchievementCategory.Combat,      true,  1000),
                ("ach_first_boss",      "Caçador de Chefões",     "Derrote seu primeiro chefão",                     AchievementCategory.Boss,        false, 1),
                ("ach_all_bosses",      "Lenda de Aetherion",     "Derrote todos os 40 chefões",                     AchievementCategory.Boss,        true,  40),
                ("ach_first_craft",     "Artesão",                "Crie seu primeiro item",                          AchievementCategory.Crafting,    false, 1),
                ("ach_craft_100",       "Mestre Artesão",         "Crie 100 itens",                                  AchievementCategory.Crafting,    true,  100),
                ("ach_explore_biomes",  "Explorador",             "Descubra 50 biomas diferentes",                   AchievementCategory.Exploration, true,  50),
                ("ach_all_kingdoms",    "Viajante dos Reinos",    "Visite todos os 12 reinos",                       AchievementCategory.Exploration, true,  12),
                ("ach_first_relic",     "Guardião das Relíquias", "Encontre sua primeira relíquia dos Sábios",       AchievementCategory.Lore,        false, 1),
                ("ach_all_relics",      "Herdeiro dos Sábios",    "Colete todas as 8 relíquias",                     AchievementCategory.Lore,        true,  8),
                ("ach_read_lore",       "Estudioso",              "Leia 50 capítulos do Codex Aetherion",            AchievementCategory.Lore,        true,  50),
                ("ach_survive_7days",   "Sobrevivente",           "Sobreviva por 7 dias no mundo",                   AchievementCategory.Survival,    true,  7),
                ("ach_no_death",        "Imortal",                "Complete uma sessão de 2h sem morrer",            AchievementCategory.Survival,    false, 1),
                ("ach_exalted_faction", "Campeão da Facção",      "Alcance Exaltado com qualquer facção",            AchievementCategory.Social,      false, 1),
                ("ach_collect_items",   "Colecionador",           "Colete 500 itens únicos",                         AchievementCategory.Collection,  true,  500),
                ("ach_legendary_item",  "Lendário",               "Obtenha seu primeiro item Lendário",              AchievementCategory.Collection,  false, 1),
                ("ach_defeat_malachar", "Herói de Aetherion",     "Derrote o Senhor das Trevas Malachar",            AchievementCategory.Hidden,      false, 1),
                ("ach_true_ending",     "Fim Verdadeiro",         "Descubra o verdadeiro final de Aetherion",        AchievementCategory.Hidden,      false, 1),
                ("ach_build_castle",    "Arquiteto",              "Construa um castelo com mais de 1000 blocos",     AchievementCategory.Crafting,    false, 1),
            };

            foreach (var (id, name, desc, cat, prog, req) in defaults)
            {
                var ach = ScriptableObject.CreateInstance<AchievementData>();
                ach.achievementId   = id;
                ach.achievementName = name;
                ach.description     = desc;
                ach.category        = cat;
                ach.isProgressive   = prog;
                ach.requiredCount   = req;
                ach.isHidden        = cat == AchievementCategory.Hidden;
                _achievements.Add(ach);
            }
        }

        // ─── Serialization ───────────────────────────────────────────────────

        public Dictionary<string, (bool unlocked, int count)> GetSaveData()
        {
            var data = new Dictionary<string, (bool, int)>();
            foreach (var ach in _achievements)
                data[ach.achievementId] = (ach.isUnlocked, ach.currentCount);
            return data;
        }

        public void LoadSaveData(Dictionary<string, (bool unlocked, int count)> data)
        {
            foreach (var ach in _achievements)
            {
                if (data.TryGetValue(ach.achievementId, out var entry))
                {
                    ach.isUnlocked   = entry.unlocked;
                    ach.currentCount = entry.count;
                }
            }
        }
    }
}
