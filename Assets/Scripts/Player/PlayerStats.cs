using System;
using UnityEngine;
using Aetherion.Core;
using Aetherion.RPG;

namespace Aetherion.Player
{
    /// <summary>
    /// Holds all player stats: health, stamina, mana, hunger, thirst, temperature.
    /// Integrates with AttributeSystem for derived stats.
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        // ─── Vital Stats ──────────────────────────────────────────────────────
        [Header("Health")]
        [SerializeField] private float _maxHealth    = 100f;
        [SerializeField] private float _currentHealth;
        [SerializeField] private float _healthRegen  = 0.5f; // per second when not in combat

        [Header("Stamina")]
        [SerializeField] private float _maxStamina   = 100f;
        [SerializeField] private float _currentStamina;
        [SerializeField] private float _staminaRegen = 10f;
        [SerializeField] private float _staminaDrain = 20f; // per second while sprinting

        [Header("Mana")]
        [SerializeField] private float _maxMana      = 100f;
        [SerializeField] private float _currentMana;
        [SerializeField] private float _manaRegen    = 2f;

        [Header("Survival")]
        [SerializeField] private float _hunger       = 100f;
        [SerializeField] private float _thirst       = 100f;
        [SerializeField] private float _temperature  = 37f;  // Celsius
        [SerializeField] private float _hungerDrain  = 0.5f; // per minute
        [SerializeField] private float _thirstDrain  = 0.8f; // per minute

        // ─── Combat State ─────────────────────────────────────────────────────
        private float _lastDamageTime;
        private const float COMBAT_TIMEOUT = 5f;
        public bool IsInCombat => Time.time - _lastDamageTime < COMBAT_TIMEOUT;

        // ─── Events ───────────────────────────────────────────────────────────
        public event Action<float, float> OnHealthChanged;   // current, max
        public event Action<float, float> OnStaminaChanged;
        public event Action<float, float> OnManaChanged;
        public event Action<float>        OnHungerChanged;
        public event Action<float>        OnThirstChanged;
        public event Action               OnDied;

        // ─── Properties ───────────────────────────────────────────────────────
        public float MaxHealth     => _maxHealth;
        public float CurrentHealth => _currentHealth;
        public float MaxStamina    => _maxStamina;
        public float CurrentStamina => _currentStamina;
        public float MaxMana       => _maxMana;
        public float CurrentMana   => _currentMana;
        public float Hunger        => _hunger;
        public float Thirst        => _thirst;
        public float Temperature   => _temperature;
        public bool  IsAlive       => _currentHealth > 0f;
        public bool  IsDead        => !IsAlive;

        private AttributeSystem _attributes;

        // ─── Init ─────────────────────────────────────────────────────────────
        private void Awake()
        {
            _currentHealth  = _maxHealth;
            _currentStamina = _maxStamina;
            _currentMana    = _maxMana;
        }

        private void Start()
        {
            _attributes = GetComponent<AttributeSystem>();
            if (_attributes != null)
                _attributes.OnAttributesChanged += RecalculateStats;
        }

        // ─── Update ───────────────────────────────────────────────────────────
        private void Update()
        {
            if (IsDead) return;

            float dt = Time.deltaTime;

            // Regen (only when not in combat)
            if (!IsInCombat)
            {
                Heal(_healthRegen * dt);
            }

            RegenerateMana(_manaRegen * dt);

            // Survival drain (per minute → per second)
            float survivalDt = dt / 60f;
            _hunger    = Mathf.Max(0f, _hunger    - _hungerDrain  * survivalDt);
            _thirst    = Mathf.Max(0f, _thirst    - _thirstDrain  * survivalDt);

            OnHungerChanged?.Invoke(_hunger);
            OnThirstChanged?.Invoke(_thirst);

            // Starvation/dehydration damage
            if (_hunger <= 0f || _thirst <= 0f)
                TakeDamage(1f * dt, DamageType.Physical);
        }

        // ─── Health ───────────────────────────────────────────────────────────
        public void TakeDamage(float amount, DamageType type)
        {
            if (IsDead) return;

            _lastDamageTime = Time.time;
            _currentHealth  = Mathf.Max(0f, _currentHealth - amount);

            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
            GameEvents.Publish(new PlayerDamagedEvent { Amount = amount, Type = type });

            if (_currentHealth <= 0f)
                Die();
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            _currentHealth = Mathf.Min(_maxHealth, _currentHealth + amount);
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
            GameEvents.Publish(new PlayerHealedEvent { Amount = amount });
        }

        private void Die()
        {
            _currentHealth = 0f;
            OnDied?.Invoke();
            GameEvents.Publish(new PlayerDiedEvent { Player = gameObject });
        }

        // ─── Stamina ──────────────────────────────────────────────────────────
        public bool UseStamina(float amount)
        {
            if (_currentStamina < amount) return false;
            _currentStamina = Mathf.Max(0f, _currentStamina - amount);
            OnStaminaChanged?.Invoke(_currentStamina, _maxStamina);
            return true;
        }

        public void RegenerateStamina(float amount)
        {
            _currentStamina = Mathf.Min(_maxStamina, _currentStamina + amount);
            OnStaminaChanged?.Invoke(_currentStamina, _maxStamina);
        }

        public bool HasStamina(float amount) => _currentStamina >= amount;

        // ─── Mana ─────────────────────────────────────────────────────────────
        public bool UseMana(float amount)
        {
            if (_currentMana < amount) return false;
            _currentMana = Mathf.Max(0f, _currentMana - amount);
            OnManaChanged?.Invoke(_currentMana, _maxMana);
            return true;
        }

        public void RegenerateMana(float amount)
        {
            _currentMana = Mathf.Min(_maxMana, _currentMana + amount);
            OnManaChanged?.Invoke(_currentMana, _maxMana);
        }

        // ─── Survival ─────────────────────────────────────────────────────────
        public void Eat(float amount)
        {
            _hunger = Mathf.Min(100f, _hunger + amount);
            OnHungerChanged?.Invoke(_hunger);
        }

        public void Drink(float amount)
        {
            _thirst = Mathf.Min(100f, _thirst + amount);
            OnThirstChanged?.Invoke(_thirst);
        }

        // ─── Recalculate from Attributes ──────────────────────────────────────
        private void RecalculateStats()
        {
            if (_attributes == null) return;

            float prevMaxHealth = _maxHealth;
            _maxHealth  = 100f + _attributes.GetAttribute(AttributeType.Vitality) * 10f;
            _maxStamina = 100f + _attributes.GetAttribute(AttributeType.Endurance) * 8f;
            _maxMana    = 100f + _attributes.GetAttribute(AttributeType.Intelligence) * 12f;

            // Scale current health proportionally
            if (prevMaxHealth > 0f)
                _currentHealth = _currentHealth / prevMaxHealth * _maxHealth;

            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
            OnStaminaChanged?.Invoke(_currentStamina, _maxStamina);
            OnManaChanged?.Invoke(_currentMana, _maxMana);
        }

        // ─── Serialization ────────────────────────────────────────────────────
        public PlayerStatsData Serialize() => new PlayerStatsData
        {
            CurrentHealth  = _currentHealth,
            MaxHealth      = _maxHealth,
            CurrentStamina = _currentStamina,
            MaxStamina     = _maxStamina,
            CurrentMana    = _currentMana,
            MaxMana        = _maxMana,
            Hunger         = _hunger,
            Thirst         = _thirst
        };

        public void Deserialize(PlayerStatsData data)
        {
            _maxHealth      = data.MaxHealth;
            _currentHealth  = data.CurrentHealth;
            _maxStamina     = data.MaxStamina;
            _currentStamina = data.CurrentStamina;
            _maxMana        = data.MaxMana;
            _currentMana    = data.CurrentMana;
            _hunger         = data.Hunger;
            _thirst         = data.Thirst;
        }
    }

    [Serializable]
    public class PlayerStatsData
    {
        public float CurrentHealth, MaxHealth;
        public float CurrentStamina, MaxStamina;
        public float CurrentMana, MaxMana;
        public float Hunger, Thirst;
    }
}
