using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.RPG
{
    public enum PlayerClass
    {
        Warrior   = 0,
        Mage      = 1,
        Archer    = 2,
        Rogue     = 3,
        Paladin   = 4,
        Necromancer = 5
    }

    [Serializable]
    public class ClassBaseStats
    {
        public float baseHealth;
        public float baseMana;
        public float baseStamina;
        public float baseStrength;
        public float baseAgility;
        public float baseIntelligence;
        public float baseDefense;
        public float baseAttackSpeed;
        public float baseCritChance;
        public float healthPerLevel;
        public float manaPerLevel;
        public float strengthPerLevel;
        public float agilityPerLevel;
        public float intelligencePerLevel;
    }

    [Serializable]
    public class PlayerClassDefinition
    {
        public PlayerClass classType;
        public string className;
        public string description;
        public string lore;
        public Sprite classIcon;
        public ClassBaseStats baseStats;
        public List<string> allowedWeaponTypes;
        public List<string> allowedArmorTypes;
        public string primaryResource;   // "mana","stamina","rage","energy","faith","souls"
        public string playstyle;
    }

    public class PlayerClassLibrary : MonoBehaviour
    {
        public static PlayerClassLibrary Instance { get; private set; }

        [SerializeField] private PlayerClass _currentClass = PlayerClass.Warrior;
        [SerializeField] private List<PlayerClassDefinition> _classDefinitions = new();

        public PlayerClass CurrentClass => _currentClass;
        public event Action<PlayerClass> OnClassChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            InitializeDefaultClasses();
        }

        private void InitializeDefaultClasses()
        {
            if (_classDefinitions.Count > 0) return;

            _classDefinitions = new List<PlayerClassDefinition>
            {
                new PlayerClassDefinition
                {
                    classType = PlayerClass.Warrior,
                    className = "Guerreiro",
                    description = "Mestre do combate corpo a corpo, resistente e devastador.",
                    lore = "Os Guerreiros de Aetherion foram os primeiros a enfrentar os exércitos de Malachar. Forjados em batalha, carregam as cicatrizes de mil guerras.",
                    primaryResource = "stamina",
                    playstyle = "Tank/DPS melee",
                    allowedWeaponTypes = new List<string> { "Sword","Axe","Mace","Spear","Shield" },
                    allowedArmorTypes  = new List<string> { "Heavy","Medium" },
                    baseStats = new ClassBaseStats
                    {
                        baseHealth=150, baseMana=30, baseStamina=120,
                        baseStrength=18, baseAgility=10, baseIntelligence=6, baseDefense=15,
                        baseAttackSpeed=1f, baseCritChance=5f,
                        healthPerLevel=12, manaPerLevel=2, strengthPerLevel=3,
                        agilityPerLevel=1, intelligencePerLevel=0.5f
                    }
                },
                new PlayerClassDefinition
                {
                    classType = PlayerClass.Mage,
                    className = "Mago",
                    description = "Conjurador de magias arcanas, frágil mas imensamente poderoso.",
                    lore = "Os Magos guardam os segredos dos Sábios que esconderam as relíquias. Cada feitiço carrega o risco da Corrupção.",
                    primaryResource = "mana",
                    playstyle = "Ranged DPS/Control",
                    allowedWeaponTypes = new List<string> { "Staff","Wand","Tome" },
                    allowedArmorTypes  = new List<string> { "Cloth","Light" },
                    baseStats = new ClassBaseStats
                    {
                        baseHealth=70, baseMana=200, baseStamina=50,
                        baseStrength=5, baseAgility=8, baseIntelligence=22, baseDefense=4,
                        baseAttackSpeed=0.8f, baseCritChance=8f,
                        healthPerLevel=5, manaPerLevel=15, strengthPerLevel=0.5f,
                        agilityPerLevel=1, intelligencePerLevel=4
                    }
                },
                new PlayerClassDefinition
                {
                    classType = PlayerClass.Archer,
                    className = "Arqueiro",
                    description = "Especialista em combate à distância, ágil e preciso.",
                    lore = "Os Arqueiros das Florestas Encantadas foram os olhos dos reinos durante a Grande Guerra.",
                    primaryResource = "stamina",
                    playstyle = "Ranged DPS/Mobility",
                    allowedWeaponTypes = new List<string> { "Bow","Crossbow","Dagger" },
                    allowedArmorTypes  = new List<string> { "Light","Medium" },
                    baseStats = new ClassBaseStats
                    {
                        baseHealth=90, baseMana=60, baseStamina=100,
                        baseStrength=10, baseAgility=20, baseIntelligence=8, baseDefense=7,
                        baseAttackSpeed=1.4f, baseCritChance=12f,
                        healthPerLevel=7, manaPerLevel=4, strengthPerLevel=1.5f,
                        agilityPerLevel=3, intelligencePerLevel=1
                    }
                },
                new PlayerClassDefinition
                {
                    classType = PlayerClass.Rogue,
                    className = "Ladino",
                    description = "Mestre das sombras, veneno e golpes críticos devastadores.",
                    lore = "Os Ladinos sobreviveram à queda dos reinos operando nas sombras, roubando dos corruptos para sobreviver.",
                    primaryResource = "energy",
                    playstyle = "Stealth/Burst DPS",
                    allowedWeaponTypes = new List<string> { "Dagger","Sword","Bow" },
                    allowedArmorTypes  = new List<string> { "Light" },
                    baseStats = new ClassBaseStats
                    {
                        baseHealth=80, baseMana=50, baseStamina=90,
                        baseStrength=12, baseAgility=22, baseIntelligence=10, baseDefense=5,
                        baseAttackSpeed=1.6f, baseCritChance=18f,
                        healthPerLevel=6, manaPerLevel=3, strengthPerLevel=2,
                        agilityPerLevel=3.5f, intelligencePerLevel=1
                    }
                },
                new PlayerClassDefinition
                {
                    classType = PlayerClass.Paladin,
                    className = "Paladino",
                    description = "Guerreiro sagrado que combina combate e cura divina.",
                    lore = "Os Paladinos são os últimos guardiões da Luz em Aetherion, juramentados a destruir a corrupção de Malachar.",
                    primaryResource = "faith",
                    playstyle = "Tank/Support/Healer",
                    allowedWeaponTypes = new List<string> { "Sword","Mace","Shield","Holy Staff" },
                    allowedArmorTypes  = new List<string> { "Heavy","Medium" },
                    baseStats = new ClassBaseStats
                    {
                        baseHealth=130, baseMana=80, baseStamina=100,
                        baseStrength=15, baseAgility=8, baseIntelligence=12, baseDefense=18,
                        baseAttackSpeed=0.9f, baseCritChance=6f,
                        healthPerLevel=10, manaPerLevel=6, strengthPerLevel=2,
                        agilityPerLevel=0.8f, intelligencePerLevel=1.5f
                    }
                },
                new PlayerClassDefinition
                {
                    classType = PlayerClass.Necromancer,
                    className = "Necromante",
                    description = "Conjurador de mortos-vivos, drena vida e comanda exércitos de ossos.",
                    lore = "Os Necromantes caminham na fronteira entre a vida e a morte. Alguns dizem que Malachar foi o primeiro deles.",
                    primaryResource = "souls",
                    playstyle = "Summoner/DoT/Drain",
                    allowedWeaponTypes = new List<string> { "Staff","Scythe","Tome","Wand" },
                    allowedArmorTypes  = new List<string> { "Cloth","Light" },
                    baseStats = new ClassBaseStats
                    {
                        baseHealth=85, baseMana=180, baseStamina=40,
                        baseStrength=6, baseAgility=7, baseIntelligence=20, baseDefense=5,
                        baseAttackSpeed=0.85f, baseCritChance=10f,
                        healthPerLevel=6, manaPerLevel=12, strengthPerLevel=0.5f,
                        agilityPerLevel=0.8f, intelligencePerLevel=3.5f
                    }
                }
            };
        }

        public PlayerClassDefinition GetClassDefinition(PlayerClass cls)
        {
            return _classDefinitions.Find(c => c.classType == cls);
        }

        public ClassBaseStats GetBaseStats(PlayerClass cls)
        {
            return GetClassDefinition(cls)?.baseStats;
        }

        public bool ChangeClass(PlayerClass newClass)
        {
            if (_currentClass == newClass) return false;
            _currentClass = newClass;
            OnClassChanged?.Invoke(newClass);
            Debug.Log($"[PlayerClassLibrary] Class changed to {newClass}");
            return true;
        }

        public bool CanEquipWeapon(string weaponType)
        {
            var def = GetClassDefinition(_currentClass);
            return def != null && def.allowedWeaponTypes.Contains(weaponType);
        }

        public bool CanEquipArmor(string armorType)
        {
            var def = GetClassDefinition(_currentClass);
            return def != null && def.allowedArmorTypes.Contains(armorType);
        }

        public List<PlayerClassDefinition> GetAllClasses() => _classDefinitions;
    }
}
