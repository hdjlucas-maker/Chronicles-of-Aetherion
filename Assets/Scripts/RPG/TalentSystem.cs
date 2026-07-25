using System;
using System.Collections.Generic;
using UnityEngine;
using Aetherion.RPG;

namespace Aetherion.RPG
{
    public enum TalentCategory
    {
        Combat, Survival, Exploration, Crafting, Social, Magic, Stealth, Nature
    }

    [Serializable]
    public class TalentDefinition
    {
        public string talentId;
        public string talentName;
        public string description;
        public TalentCategory category;
        public int requiredLevel;
        public bool isUnlocked;
        public Sprite icon;
    }

    public class TalentSystem : MonoBehaviour
    {
        public static TalentSystem Instance { get; private set; }

        [SerializeField] private List<TalentDefinition> _allTalents = new();
        [SerializeField] private List<string> _unlockedTalentIds = new();
        [SerializeField] private int _maxActiveTalents = 5;

        public event Action<TalentDefinition> OnTalentUnlocked;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            InitializeDefaultTalents();
        }

        private void InitializeDefaultTalents()
        {
            if (_allTalents.Count > 0) return;
            _allTalents = new List<TalentDefinition>
            {
                // Combat
                new TalentDefinition { talentId="t_night_hunter",   talentName="Caçador Noturno",    description="+20% dano durante a noite",                    category=TalentCategory.Combat,      requiredLevel=5  },
                new TalentDefinition { talentId="t_executioner",    talentName="Executor",           description="+30% dano em inimigos abaixo de 20% de vida",  category=TalentCategory.Combat,      requiredLevel=10 },
                new TalentDefinition { talentId="t_berserker_rage", talentName="Fúria Berserk",      description="Cada morte restaura 10% de vida",              category=TalentCategory.Combat,      requiredLevel=15 },
                new TalentDefinition { talentId="t_armor_pierce",   talentName="Perfurador",         description="Ignora 15% da defesa do inimigo",              category=TalentCategory.Combat,      requiredLevel=8  },
                new TalentDefinition { talentId="t_crit_master",    talentName="Mestre Crítico",     description="+10% chance de crítico, +25% dano crítico",    category=TalentCategory.Combat,      requiredLevel=12 },
                // Survival
                new TalentDefinition { talentId="t_iron_skin",      talentName="Pele de Ferro",      description="+15% resistência a dano físico",               category=TalentCategory.Survival,    requiredLevel=5  },
                new TalentDefinition { talentId="t_herbalist",      talentName="Herbalista",         description="Poções curam 30% a mais",                      category=TalentCategory.Survival,    requiredLevel=3  },
                new TalentDefinition { talentId="t_second_wind",    talentName="Segundo Fôlego",     description="Uma vez por combate, sobrevive com 1 HP",       category=TalentCategory.Survival,    requiredLevel=20 },
                new TalentDefinition { talentId="t_hunger_resist",  talentName="Resistência à Fome", description="Consome 40% menos comida",                     category=TalentCategory.Survival,    requiredLevel=4  },
                // Exploration
                new TalentDefinition { talentId="t_pathfinder",     talentName="Desbravador",        description="+20% velocidade de movimento fora de combate", category=TalentCategory.Exploration, requiredLevel=3  },
                new TalentDefinition { talentId="t_treasure_sense", talentName="Sentido do Tesouro", description="Detecta baús e itens raros no minimapa",        category=TalentCategory.Exploration, requiredLevel=7  },
                new TalentDefinition { talentId="t_cartographer",   talentName="Cartógrafo",         description="Revela biomas adjacentes no mapa",             category=TalentCategory.Exploration, requiredLevel=5  },
                new TalentDefinition { talentId="t_climber",        talentName="Escalador",          description="Pode escalar paredes de pedra",                category=TalentCategory.Exploration, requiredLevel=6  },
                // Crafting
                new TalentDefinition { talentId="t_double_harvest",  talentName="Colheita Dupla",    description="25% de chance de colher o dobro de recursos",  category=TalentCategory.Crafting,    requiredLevel=4  },
                new TalentDefinition { talentId="t_master_smith",    talentName="Ferreiro Mestre",   description="Armas e armaduras crafted têm +10% de stats",  category=TalentCategory.Crafting,    requiredLevel=15 },
                new TalentDefinition { talentId="t_alchemist",       talentName="Alquimista",        description="Pode criar poções de nível superior",          category=TalentCategory.Crafting,    requiredLevel=10 },
                // Social
                new TalentDefinition { talentId="t_merchant",        talentName="Mercador",          description="Preços de compra 15% menores",                 category=TalentCategory.Social,      requiredLevel=5  },
                new TalentDefinition { talentId="t_diplomat",        talentName="Diplomata",         description="Reputação com facções aumenta 20% mais rápido",category=TalentCategory.Social,      requiredLevel=8  },
                // Magic
                new TalentDefinition { talentId="t_mana_well",       talentName="Poço de Mana",      description="+25% mana máxima",                             category=TalentCategory.Magic,       requiredLevel=6  },
                new TalentDefinition { talentId="t_corruption_ward", talentName="Proteção da Corrupção", description="-30% acúmulo de Corrupção",               category=TalentCategory.Magic,       requiredLevel=10 },
                // Stealth
                new TalentDefinition { talentId="t_shadow_step",     talentName="Passo das Sombras", description="Teleporta curta distância ao atacar furtivamente", category=TalentCategory.Stealth, requiredLevel=12 },
                new TalentDefinition { talentId="t_ghost",           talentName="Fantasma",          description="Inimigos demoram 50% mais para detectar você", category=TalentCategory.Stealth,     requiredLevel=8  },
                // Nature
                new TalentDefinition { talentId="t_beast_tamer",     talentName="Domador de Bestas", description="Animais neutros não atacam você",              category=TalentCategory.Nature,      requiredLevel=7  },
                new TalentDefinition { talentId="t_nature_affinity", talentName="Afinidade Natural", description="+15% dano em criaturas corrompidas",           category=TalentCategory.Nature,      requiredLevel=5  },
            };
        }

        public bool TryUnlockTalent(string talentId, int playerLevel)
        {
            var talent = _allTalents.Find(t => t.talentId == talentId);
            if (talent == null) return false;
            if (talent.isUnlocked) return false;
            if (playerLevel < talent.requiredLevel) { Debug.LogWarning($"[Talents] Need level {talent.requiredLevel}"); return false; }
            if (_unlockedTalentIds.Count >= _maxActiveTalents) { Debug.LogWarning("[Talents] Max active talents reached"); return false; }

            talent.isUnlocked = true;
            _unlockedTalentIds.Add(talentId);
            OnTalentUnlocked?.Invoke(talent);
            Debug.Log($"[Talents] Unlocked: {talent.talentName}");
            return true;
        }

        public bool HasTalent(string talentId) => _unlockedTalentIds.Contains(talentId);

        public List<TalentDefinition> GetUnlockedTalents() =>
            _allTalents.FindAll(t => t.isUnlocked);

        public List<TalentDefinition> GetAvailableTalents(int playerLevel) =>
            _allTalents.FindAll(t => !t.isUnlocked && t.requiredLevel <= playerLevel);

        public List<TalentDefinition> GetTalentsByCategory(TalentCategory cat) =>
            _allTalents.FindAll(t => t.category == cat);

        // Modifier helpers used by other systems
        public float GetCombatDamageMultiplier(bool isNight, bool targetBelow20Pct)
        {
            float mult = 1f;
            if (isNight && HasTalent("t_night_hunter"))       mult += 0.20f;
            if (targetBelow20Pct && HasTalent("t_executioner")) mult += 0.30f;
            return mult;
        }

        public float GetPotionHealMultiplier() => HasTalent("t_herbalist") ? 1.30f : 1f;
        public float GetMovementSpeedMultiplier(bool inCombat) => (!inCombat && HasTalent("t_pathfinder")) ? 1.20f : 1f;
        public float GetHarvestMultiplier() => HasTalent("t_double_harvest") && UnityEngine.Random.value < 0.25f ? 2f : 1f;
        public float GetCorruptionAccumMultiplier() => HasTalent("t_corruption_ward") ? 0.70f : 1f;

        public List<string> GetSaveData() => new List<string>(_unlockedTalentIds);

        public void LoadSaveData(List<string> ids)
        {
            _unlockedTalentIds = ids ?? new List<string>();
            foreach (var talent in _allTalents)
                talent.isUnlocked = _unlockedTalentIds.Contains(talent.talentId);
        }
    }
}
