using System;
using System.Collections.Generic;
using UnityEngine;
using Aetherion.Core;

namespace Aetherion.RPG
{
    public enum AttributeType
    {
        Strength, Agility, Intelligence, Vitality, Endurance, Luck,
        Defense, MagicPower, CritChance, MoveSpeed, AttackSpeed
    }

    /// <summary>
    /// Manages all player/creature attributes. Supports base values, level bonuses,
    /// equipment bonuses, and temporary buffs.
    /// </summary>
    public class AttributeSystem : MonoBehaviour
    {
        [Header("Base Attributes")]
        [SerializeField] private float _strength     = 10f;
        [SerializeField] private float _agility      = 10f;
        [SerializeField] private float _intelligence = 10f;
        [SerializeField] private float _vitality     = 10f;
        [SerializeField] private float _endurance    = 10f;
        [SerializeField] private float _luck         = 5f;

        private readonly Dictionary<AttributeType, float> _baseValues    = new();
        private readonly Dictionary<AttributeType, float> _equipBonuses  = new();
        private readonly Dictionary<AttributeType, float> _buffBonuses   = new();
        private readonly Dictionary<AttributeType, float> _levelBonuses  = new();

        public event Action OnAttributesChanged;

        private void Awake()
        {
            _baseValues[AttributeType.Strength]     = _strength;
            _baseValues[AttributeType.Agility]      = _agility;
            _baseValues[AttributeType.Intelligence] = _intelligence;
            _baseValues[AttributeType.Vitality]     = _vitality;
            _baseValues[AttributeType.Endurance]    = _endurance;
            _baseValues[AttributeType.Luck]         = _luck;
            _baseValues[AttributeType.Defense]      = 0f;
            _baseValues[AttributeType.MagicPower]   = 0f;
            _baseValues[AttributeType.CritChance]   = 0.05f;
            _baseValues[AttributeType.MoveSpeed]    = 5f;
            _baseValues[AttributeType.AttackSpeed]  = 1f;
        }

        public float GetAttribute(AttributeType type)
        {
            float base_  = _baseValues.TryGetValue(type, out var b) ? b : 0f;
            float equip  = _equipBonuses.TryGetValue(type, out var e) ? e : 0f;
            float buff   = _buffBonuses.TryGetValue(type, out var bf) ? bf : 0f;
            float level  = _levelBonuses.TryGetValue(type, out var l) ? l : 0f;
            return base_ + equip + buff + level;
        }

        public void SetBase(AttributeType type, float value)
        {
            _baseValues[type] = value;
            OnAttributesChanged?.Invoke();
        }

        public void AddBonus(AttributeType type, float value)
        {
            if (!_equipBonuses.ContainsKey(type)) _equipBonuses[type] = 0f;
            _equipBonuses[type] += value;
            OnAttributesChanged?.Invoke();
        }

        public void ClearEquipmentBonuses()
        {
            _equipBonuses.Clear();
            OnAttributesChanged?.Invoke();
        }

        public void AddBuff(AttributeType type, float value, float duration)
        {
            if (!_buffBonuses.ContainsKey(type)) _buffBonuses[type] = 0f;
            _buffBonuses[type] += value;
            StartCoroutine(RemoveBuffAfter(type, value, duration));
            OnAttributesChanged?.Invoke();
        }

        private System.Collections.IEnumerator RemoveBuffAfter(AttributeType type, float value, float duration)
        {
            yield return new WaitForSeconds(duration);
            if (_buffBonuses.ContainsKey(type))
                _buffBonuses[type] -= value;
            OnAttributesChanged?.Invoke();
        }

        public void ApplyLevelBonus(int level, string className)
        {
            // Each level grants attribute points based on class
            float strGain = className switch { "Warrior" => 2f, "Ranger" => 1f, _ => 0.5f };
            float agiGain = className switch { "Ranger" => 2f, "Rogue" => 2f, _ => 0.5f };
            float intGain = className switch { "Mage" => 2f, "Cleric" => 1.5f, _ => 0.5f };
            float vitGain = className switch { "Warrior" => 1.5f, "Cleric" => 1f, _ => 0.5f };

            _levelBonuses[AttributeType.Strength]     = strGain * (level - 1);
            _levelBonuses[AttributeType.Agility]      = agiGain * (level - 1);
            _levelBonuses[AttributeType.Intelligence] = intGain * (level - 1);
            _levelBonuses[AttributeType.Vitality]     = vitGain * (level - 1);
            _levelBonuses[AttributeType.Endurance]    = 0.5f * (level - 1);
            _levelBonuses[AttributeType.Luck]         = 0.2f * (level - 1);

            OnAttributesChanged?.Invoke();
        }

        public Dictionary<AttributeType, float> GetAllAttributes()
        {
            var result = new Dictionary<AttributeType, float>();
            foreach (AttributeType type in Enum.GetValues(typeof(AttributeType)))
                result[type] = GetAttribute(type);
            return result;
        }
    }
}
