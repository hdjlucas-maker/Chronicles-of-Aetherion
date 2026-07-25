using System;
using UnityEngine;
using Aetherion.Core;

namespace Aetherion.RPG
{
    /// <summary>
    /// Player level and experience system. Supports up to level 100.
    /// XP curve: XP(level) = 100 * level^1.5
    /// </summary>
    public class LevelSystem : AetherionSystem<LevelSystem>
    {
        [Header("Level")]
        [SerializeField] private int   _currentLevel = 1;
        [SerializeField] private int   _maxLevel     = 100;
        [SerializeField] private float _currentXP    = 0f;
        [SerializeField] private float _xpMultiplier = 1f;

        private AttributeSystem _attributes;
        private ClassSystem     _classSystem;

        public int   CurrentLevel => _currentLevel;
        public float CurrentXP    => _currentXP;
        public float XPToNextLevel => GetXPForLevel(_currentLevel + 1);
        public float XPProgress   => _currentXP / XPToNextLevel;

        public event Action<int> OnLevelUp;

        protected override void Awake()
        {
            base.Awake();
        }

        private void Start()
        {
            _attributes  = GetComponent<AttributeSystem>();
            _classSystem = ServiceLocator.Get<ClassSystem>();

            GameEvents.Subscribe<CreatureDiedEvent>(OnCreatureDied);
        }

        private void OnDestroy()
        {
            GameEvents.Unsubscribe<CreatureDiedEvent>(OnCreatureDied);
        }

        private void OnCreatureDied(CreatureDiedEvent evt)
        {
            AddXP(evt.XPValue);
        }

        public void AddXP(int amount)
        {
            if (_currentLevel >= _maxLevel) return;

            _currentXP += amount * _xpMultiplier;

            while (_currentXP >= XPToNextLevel && _currentLevel < _maxLevel)
            {
                _currentXP -= XPToNextLevel;
                LevelUp();
            }
        }

        private void LevelUp()
        {
            _currentLevel++;
            _attributes?.ApplyLevelBonus(_currentLevel, _classSystem?.CurrentClass?.Id ?? "");

            OnLevelUp?.Invoke(_currentLevel);
            GameEvents.Publish(new PlayerLevelUpEvent
            {
                NewLevel  = _currentLevel,
                ClassName = _classSystem?.CurrentClass?.Name ?? ""
            });

            Debug.Log($"[LevelSystem] Level up! Now level {_currentLevel}");
        }

        public static float GetXPForLevel(int level)
            => 100f * Mathf.Pow(level, 1.5f);

        public void SetLevel(int level, float xp = 0f)
        {
            _currentLevel = Mathf.Clamp(level, 1, _maxLevel);
            _currentXP    = xp;
            _attributes?.ApplyLevelBonus(_currentLevel, _classSystem?.CurrentClass?.Id ?? "");
        }
    }

    /// <summary>
    /// Class system: manages the 6 player classes and their progression.
    /// Classes: Warrior, Ranger, Mage, Rogue, Cleric, Necromancer
    /// </summary>
    public class ClassSystem : AetherionSystem<ClassSystem>
    {
        [Serializable]
        public class ClassDefinition
        {
            public string Id;
            public string Name;
            public string Description;
            public string PrimaryAttribute;
            public string[] StartingSpells;
            public string[] StartingItems;
            public float HealthMultiplier;
            public float ManaMultiplier;
            public float StaminaMultiplier;
        }

        private static readonly ClassDefinition[] Classes = {
            new() { Id="warrior",    Name="Warrior",    PrimaryAttribute="Strength",     HealthMultiplier=1.5f, ManaMultiplier=0.5f, StaminaMultiplier=1.2f },
            new() { Id="ranger",     Name="Ranger",     PrimaryAttribute="Agility",      HealthMultiplier=1.0f, ManaMultiplier=0.8f, StaminaMultiplier=1.3f },
            new() { Id="mage",       Name="Mage",       PrimaryAttribute="Intelligence", HealthMultiplier=0.7f, ManaMultiplier=2.0f, StaminaMultiplier=0.8f },
            new() { Id="rogue",      Name="Rogue",      PrimaryAttribute="Agility",      HealthMultiplier=0.9f, ManaMultiplier=0.7f, StaminaMultiplier=1.5f },
            new() { Id="cleric",     Name="Cleric",     PrimaryAttribute="Intelligence", HealthMultiplier=1.1f, ManaMultiplier=1.5f, StaminaMultiplier=1.0f },
            new() { Id="necromancer",Name="Necromancer",PrimaryAttribute="Intelligence", HealthMultiplier=0.8f, ManaMultiplier=1.8f, StaminaMultiplier=0.9f }
        };

        private ClassDefinition _currentClass;
        public ClassDefinition CurrentClass => _currentClass;

        public void SelectClass(string classId)
        {
            foreach (var c in Classes)
            {
                if (c.Id == classId)
                {
                    _currentClass = c;
                    Debug.Log($"[ClassSystem] Class selected: {c.Name}");
                    return;
                }
            }
        }

        public ClassDefinition[] GetAllClasses() => Classes;
    }
}
