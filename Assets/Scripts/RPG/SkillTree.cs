using System;
using System.Collections.Generic;
using UnityEngine;
using Aetherion.RPG;

namespace Aetherion.RPG
{
    public enum SkillBranch { Branch1 = 0, Branch2 = 1, Branch3 = 2 }

    [Serializable]
    public class SkillNode
    {
        public string skillId;
        public string skillName;
        public string description;
        public PlayerClass requiredClass;
        public SkillBranch branch;
        public int tier;                    // 1-5, higher = deeper in tree
        public int maxRank;                 // how many times it can be upgraded
        public int currentRank;
        public int skillPointCost;          // points needed per rank
        public List<string> prerequisites;  // skillIds that must be unlocked first
        public bool isPassive;
        public float cooldown;
        public float manaCost;
        public Sprite icon;

        // Scaling values per rank
        public float[] damagePerRank;
        public float[] healPerRank;
        public float[] durationPerRank;
        public float[] rangePerRank;

        public bool IsUnlocked => currentRank > 0;
        public bool IsMaxRank  => currentRank >= maxRank;
    }

    public class SkillTree : MonoBehaviour
    {
        public static SkillTree Instance { get; private set; }

        [Header("Skill Points")]
        [SerializeField] private int _availableSkillPoints;
        [SerializeField] private int _totalSkillPoints;
        [SerializeField] private int _resetCostGold = 500;

        [Header("Skills")]
        [SerializeField] private List<SkillNode> _allSkills = new();

        public event Action<SkillNode> OnSkillUnlocked;
        public event Action<SkillNode> OnSkillUpgraded;
        public event Action OnSkillTreeReset;
        public event Action<int> OnSkillPointsChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        // ─── Skill Points ────────────────────────────────────────────────────

        public void AddSkillPoints(int amount)
        {
            _availableSkillPoints += amount;
            _totalSkillPoints += amount;
            OnSkillPointsChanged?.Invoke(_availableSkillPoints);
        }

        public int GetAvailablePoints() => _availableSkillPoints;

        // ─── Unlock / Upgrade ────────────────────────────────────────────────

        public bool TryUnlockSkill(string skillId)
        {
            var skill = GetSkill(skillId);
            if (skill == null) { Debug.LogWarning($"[SkillTree] Skill {skillId} not found"); return false; }
            if (skill.IsUnlocked) { Debug.LogWarning($"[SkillTree] {skillId} already unlocked"); return false; }
            if (!ArePrerequisitesMet(skill)) { Debug.LogWarning($"[SkillTree] Prerequisites not met for {skillId}"); return false; }
            if (_availableSkillPoints < skill.skillPointCost) { Debug.LogWarning($"[SkillTree] Not enough skill points"); return false; }

            _availableSkillPoints -= skill.skillPointCost;
            skill.currentRank = 1;
            OnSkillUnlocked?.Invoke(skill);
            OnSkillPointsChanged?.Invoke(_availableSkillPoints);
            Debug.Log($"[SkillTree] Unlocked: {skill.skillName}");
            return true;
        }

        public bool TryUpgradeSkill(string skillId)
        {
            var skill = GetSkill(skillId);
            if (skill == null || !skill.IsUnlocked || skill.IsMaxRank) return false;
            if (_availableSkillPoints < skill.skillPointCost) return false;

            _availableSkillPoints -= skill.skillPointCost;
            skill.currentRank++;
            OnSkillUpgraded?.Invoke(skill);
            OnSkillPointsChanged?.Invoke(_availableSkillPoints);
            Debug.Log($"[SkillTree] Upgraded: {skill.skillName} to rank {skill.currentRank}");
            return true;
        }

        // ─── Reset ───────────────────────────────────────────────────────────

        public bool TryResetSkillTree(int playerGold)
        {
            if (playerGold < _resetCostGold)
            {
                Debug.LogWarning($"[SkillTree] Need {_resetCostGold} gold to reset. Have {playerGold}.");
                return false;
            }

            foreach (var skill in _allSkills)
                skill.currentRank = 0;

            _availableSkillPoints = _totalSkillPoints;
            OnSkillTreeReset?.Invoke();
            OnSkillPointsChanged?.Invoke(_availableSkillPoints);
            Debug.Log("[SkillTree] Skill tree reset.");
            return true;
        }

        // ─── Queries ─────────────────────────────────────────────────────────

        public SkillNode GetSkill(string skillId) => _allSkills.Find(s => s.skillId == skillId);

        public List<SkillNode> GetSkillsByBranch(SkillBranch branch) =>
            _allSkills.FindAll(s => s.branch == branch);

        public List<SkillNode> GetUnlockedSkills() => _allSkills.FindAll(s => s.IsUnlocked);

        public bool IsSkillUnlocked(string skillId)
        {
            var s = GetSkill(skillId);
            return s != null && s.IsUnlocked;
        }

        public float GetSkillValue(string skillId, float[] perRankArray)
        {
            var skill = GetSkill(skillId);
            if (skill == null || !skill.IsUnlocked || perRankArray == null) return 0f;
            int idx = Mathf.Clamp(skill.currentRank - 1, 0, perRankArray.Length - 1);
            return perRankArray[idx];
        }

        private bool ArePrerequisitesMet(SkillNode skill)
        {
            foreach (var prereqId in skill.prerequisites)
            {
                if (!IsSkillUnlocked(prereqId)) return false;
            }
            return true;
        }

        // ─── Serialization ───────────────────────────────────────────────────

        public Dictionary<string, int> GetSaveData()
        {
            var data = new Dictionary<string, int>();
            foreach (var skill in _allSkills)
                if (skill.currentRank > 0)
                    data[skill.skillId] = skill.currentRank;
            return data;
        }

        public void LoadSaveData(Dictionary<string, int> data, int availablePoints)
        {
            foreach (var skill in _allSkills)
                skill.currentRank = data.TryGetValue(skill.skillId, out int rank) ? rank : 0;
            _availableSkillPoints = availablePoints;
        }

        // ─── Default Warrior Skills (example population) ─────────────────────

        public void PopulateWarriorSkills()
        {
            _allSkills.Clear();
            // Branch 1: Strength
            _allSkills.Add(new SkillNode { skillId="war_b1_t1", skillName="Golpe Poderoso", branch=SkillBranch.Branch1, tier=1, maxRank=3, skillPointCost=1, requiredClass=PlayerClass.Warrior, isPassive=false, cooldown=4f, manaCost=10f, damagePerRank=new float[]{1.2f,1.5f,1.8f}, description="Golpe que causa dano aumentado." });
            _allSkills.Add(new SkillNode { skillId="war_b1_t2", skillName="Fúria Guerreira", branch=SkillBranch.Branch1, tier=2, maxRank=3, skillPointCost=1, requiredClass=PlayerClass.Warrior, prerequisites=new List<string>{"war_b1_t1"}, isPassive=true, damagePerRank=new float[]{0.05f,0.10f,0.15f}, description="+5/10/15% dano por rank." });
            _allSkills.Add(new SkillNode { skillId="war_b1_t3", skillName="Berserker", branch=SkillBranch.Branch1, tier=3, maxRank=1, skillPointCost=2, requiredClass=PlayerClass.Warrior, prerequisites=new List<string>{"war_b1_t2"}, isPassive=false, cooldown=30f, description="Entra em modo Berserker por 10s: +50% dano, -30% defesa." });
            // Branch 2: Defense
            _allSkills.Add(new SkillNode { skillId="war_b2_t1", skillName="Escudo de Ferro", branch=SkillBranch.Branch2, tier=1, maxRank=3, skillPointCost=1, requiredClass=PlayerClass.Warrior, isPassive=true, description="+5/10/15 defesa." });
            _allSkills.Add(new SkillNode { skillId="war_b2_t2", skillName="Provocar", branch=SkillBranch.Branch2, tier=2, maxRank=1, skillPointCost=1, requiredClass=PlayerClass.Warrior, prerequisites=new List<string>{"war_b2_t1"}, isPassive=false, cooldown=8f, description="Força inimigos próximos a atacar você por 5s." });
            // Branch 3: Weapons
            _allSkills.Add(new SkillNode { skillId="war_b3_t1", skillName="Maestria com Espadas", branch=SkillBranch.Branch3, tier=1, maxRank=5, skillPointCost=1, requiredClass=PlayerClass.Warrior, isPassive=true, description="+3% dano com espadas por rank." });
            _allSkills.Add(new SkillNode { skillId="war_b3_t2", skillName="Redemoinho", branch=SkillBranch.Branch3, tier=2, maxRank=1, skillPointCost=2, requiredClass=PlayerClass.Warrior, prerequisites=new List<string>{"war_b3_t1"}, isPassive=false, cooldown=12f, description="Gira causando dano em todos os inimigos ao redor." });
        }
    }
}
