using System.Collections.Generic;
using UnityEngine;
using Aetherion.Core;

namespace Aetherion.Combat
{
    /// <summary>
    /// Interface for any entity that can receive damage.
    /// </summary>
    public interface IDamageable
    {
        void TakeDamage(float amount, DamageType type, GameObject source);
        bool IsAlive { get; }
        float CurrentHealth { get; }
        float MaxHealth { get; }
    }

    /// <summary>
    /// Central combat system. Handles damage calculation, status effects,
    /// hit registration, and combat events.
    /// </summary>
    public class CombatSystem : AetherionSystem<CombatSystem>
    {
        [Header("Combat Settings")]
        [SerializeField] private bool _enableCriticalHits = true;
        [SerializeField] private float _criticalMultiplier = 2f;
        [SerializeField] private float _criticalChanceBase = 0.05f;

        private DamageCalculator _calculator;
        private StatusEffectManager _statusEffects;

        protected override void Awake()
        {
            base.Awake();
            _calculator    = new DamageCalculator();
            _statusEffects = new StatusEffectManager();
        }

        // ─── Damage ───────────────────────────────────────────────────────────
        public DamageResult DealDamage(GameObject attacker, GameObject target,
                                        float baseDamage, DamageType type,
                                        bool canCrit = true)
        {
            if (target == null) return DamageResult.Miss;

            var damageable = target.GetComponent<IDamageable>();
            if (damageable == null || !damageable.IsAlive) return DamageResult.Miss;

            // Calculate final damage
            float damage = _calculator.Calculate(attacker, target, baseDamage, type);

            // Critical hit
            bool isCrit = false;
            if (_enableCriticalHits && canCrit)
            {
                float critChance = _criticalChanceBase;
                // Add attacker's crit chance from attributes
                var attackerAttribs = attacker?.GetComponent<RPG.AttributeSystem>();
                if (attackerAttribs != null)
                    critChance += attackerAttribs.GetAttribute(RPG.AttributeType.Luck) * 0.01f;

                if (Random.value < critChance)
                {
                    damage *= _criticalMultiplier;
                    isCrit = true;
                }
            }

            // Apply block/parry from player
            var playerCombat = target.GetComponent<Player.PlayerCombat>();
            if (playerCombat != null)
                damage = playerCombat.ModifyIncomingDamage(damage);

            // Apply damage
            damage = Mathf.Max(0f, damage);
            damageable.TakeDamage(damage, type, attacker);

            var result = new DamageResult
            {
                Damage    = damage,
                IsCritical = isCrit,
                Type      = type,
                HitPoint  = target.transform.position
            };

            // Publish event
            GameEvents.Publish(new PlayerDamagedEvent
            {
                Amount   = damage,
                Type     = type,
                HitPoint = target.transform.position
            });

            return result;
        }

        // ─── Status Effects ───────────────────────────────────────────────────
        public void ApplyStatusEffect(GameObject target, StatusEffectType effect,
                                       float duration, float intensity, GameObject source)
        {
            _statusEffects.Apply(target, effect, duration, intensity, source);
        }

        public void RemoveStatusEffect(GameObject target, StatusEffectType effect)
        {
            _statusEffects.Remove(target, effect);
        }

        public bool HasStatusEffect(GameObject target, StatusEffectType effect)
            => _statusEffects.Has(target, effect);

        // ─── Area Damage ──────────────────────────────────────────────────────
        public void DealAreaDamage(Vector3 center, float radius, float damage,
                                    DamageType type, GameObject source, LayerMask mask)
        {
            var hits = Physics.OverlapSphere(center, radius, mask);
            foreach (var hit in hits)
            {
                float dist = Vector3.Distance(center, hit.transform.position);
                float falloff = 1f - Mathf.Clamp01(dist / radius);
                DealDamage(source, hit.gameObject, damage * falloff, type, false);
            }
        }
    }

    // ─── Supporting Types ─────────────────────────────────────────────────────

    public struct DamageResult
    {
        public float      Damage;
        public bool       IsCritical;
        public DamageType Type;
        public Vector3    HitPoint;

        public static readonly DamageResult Miss = new DamageResult { Damage = 0f };
    }

    public enum StatusEffectType
    {
        Burning, Frozen, Poisoned, Stunned, Slowed, Bleeding,
        Cursed, Blessed, Hasted, Weakened, Strengthened, Invisible,
        Confused, Feared, Charmed, Silenced, Rooted, Corrupted
    }

    public class DamageCalculator
    {
        public float Calculate(GameObject attacker, GameObject target,
                                float baseDamage, DamageType type)
        {
            float damage = baseDamage;

            // Attacker strength bonus
            var attackerAttribs = attacker?.GetComponent<RPG.AttributeSystem>();
            if (attackerAttribs != null)
            {
                float str = attackerAttribs.GetAttribute(RPG.AttributeType.Strength);
                damage += str * 0.5f;
            }

            // Target defense
            var targetAttribs = target?.GetComponent<RPG.AttributeSystem>();
            if (targetAttribs != null)
            {
                float def = targetAttribs.GetAttribute(RPG.AttributeType.Defense);
                damage = Mathf.Max(1f, damage - def * 0.3f);
            }

            // Type resistances
            var resistances = target?.GetComponent<DamageResistances>();
            if (resistances != null)
                damage *= 1f - resistances.GetResistance(type);

            return Mathf.Max(0f, damage);
        }
    }

    public class StatusEffectManager
    {
        private readonly Dictionary<GameObject, Dictionary<StatusEffectType, StatusEffectInstance>> _effects
            = new Dictionary<GameObject, Dictionary<StatusEffectType, StatusEffectInstance>>();

        public void Apply(GameObject target, StatusEffectType type, float duration,
                           float intensity, GameObject source)
        {
            if (!_effects.ContainsKey(target))
                _effects[target] = new Dictionary<StatusEffectType, StatusEffectInstance>();

            _effects[target][type] = new StatusEffectInstance
            {
                Type      = type,
                Duration  = duration,
                Intensity = intensity,
                Source    = source,
                StartTime = Time.time
            };
        }

        public void Remove(GameObject target, StatusEffectType type)
        {
            if (_effects.TryGetValue(target, out var effects))
                effects.Remove(type);
        }

        public bool Has(GameObject target, StatusEffectType type)
            => _effects.TryGetValue(target, out var effects) && effects.ContainsKey(type);
    }

    public class StatusEffectInstance
    {
        public StatusEffectType Type;
        public float Duration, Intensity, StartTime;
        public GameObject Source;
        public bool IsExpired => Time.time - StartTime >= Duration;
    }

    public class DamageResistances : MonoBehaviour
    {
        [SerializeField] private float[] _resistances = new float[8]; // one per DamageType

        public float GetResistance(DamageType type)
            => Mathf.Clamp01(_resistances[(int)type]);

        public void SetResistance(DamageType type, float value)
            => _resistances[(int)type] = Mathf.Clamp01(value);
    }
}
