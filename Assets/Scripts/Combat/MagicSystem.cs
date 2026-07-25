using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;
using Aetherion.Core;

namespace Aetherion.Combat
{
    [Serializable]
    public class SpellData
    {
        public string   Id;
        public string   Name;
        public string   Description;
        public string   School;       // "Fire","Ice","Lightning","Dark","Holy","Arcane","Nature","Corruption"
        public float    ManaCost;
        public float    CastTime;     // seconds (0=instant)
        public float    Cooldown;
        public float    Range;
        public float    Damage;
        public float    Duration;     // for DoT/buffs
        public float    Radius;       // for AoE
        public DamageType DamageType;
        public StatusEffectType[] AppliedEffects;
        public float[]  EffectDurations;
        public float[]  EffectIntensities;
        public string   ProjectilePrefabId;
        public string   ImpactEffectId;
        public string   CastSoundId;
        public int      RequiredLevel;
        public string   RequiredClass;
        public float    CorruptionCost; // using dark magic increases corruption
    }

    /// <summary>
    /// Manages spell casting, projectiles, and the Corruption mechanic.
    /// Corruption increases when using dark magic; at 100% the player transforms.
    /// </summary>
    public class MagicSystem : AetherionSystem<MagicSystem>
    {
        [Header("Corruption")]
        [SerializeField] private float _corruption = 0f;
        [SerializeField] private float _corruptionDecayRate = 0.1f; // per second
        [SerializeField] private float _corruptionTransformThreshold = 100f;

        private Dictionary<string, SpellData> _spells = new();
        private Dictionary<string, float>     _cooldowns = new();
        private CombatSystem _combatSystem;

        public float Corruption => _corruption;
        public bool  IsCorrupted => _corruption >= _corruptionTransformThreshold;

        protected override void Awake()
        {
            base.Awake();
            LoadSpells();
        }

        private void Start()
        {
            _combatSystem = ServiceLocator.Get<CombatSystem>();
        }

        private void Update()
        {
            // Decay corruption over time
            if (_corruption > 0f)
                _corruption = Mathf.Max(0f, _corruption - _corruptionDecayRate * Time.deltaTime);
        }

        private void LoadSpells()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Data", "spells.json");
            if (!File.Exists(path)) { Debug.LogWarning("[MagicSystem] spells.json not found."); return; }
            var list = JsonConvert.DeserializeObject<List<SpellData>>(File.ReadAllText(path));
            foreach (var s in list) _spells[s.Id] = s;
            Debug.Log($"[MagicSystem] Loaded {_spells.Count} spells.");
        }

        // ─── Casting ──────────────────────────────────────────────────────────
        public bool CastSpell(string spellId, GameObject caster, Vector3 targetPos)
        {
            if (!_spells.TryGetValue(spellId, out var spell))
            {
                Debug.LogWarning($"[MagicSystem] Spell '{spellId}' not found.");
                return false;
            }

            // Check cooldown
            if (_cooldowns.TryGetValue(spellId, out float cdEnd) && Time.time < cdEnd)
                return false;

            // Check mana
            var stats = caster.GetComponent<Player.PlayerStats>();
            if (stats != null && !stats.UseMana(spell.ManaCost))
                return false;

            // Apply corruption cost
            if (spell.CorruptionCost > 0f)
                _corruption = Mathf.Min(_corruptionTransformThreshold, _corruption + spell.CorruptionCost);

            // Set cooldown
            _cooldowns[spellId] = Time.time + spell.Cooldown;

            // Execute spell
            if (spell.CastTime > 0f)
                StartCoroutine(CastWithDelay(spell, caster, targetPos));
            else
                ExecuteSpell(spell, caster, targetPos);

            return true;
        }

        private IEnumerator CastWithDelay(SpellData spell, GameObject caster, Vector3 targetPos)
        {
            // TODO: Show cast bar UI
            yield return new WaitForSeconds(spell.CastTime);
            ExecuteSpell(spell, caster, targetPos);
        }

        private void ExecuteSpell(SpellData spell, GameObject caster, Vector3 targetPos)
        {
            if (spell.Radius > 0f)
            {
                // AoE
                _combatSystem?.DealAreaDamage(targetPos, spell.Radius, spell.Damage,
                    spell.DamageType, caster, LayerMask.GetMask("Enemy", "NPC"));
            }
            else if (!string.IsNullOrEmpty(spell.ProjectilePrefabId))
            {
                // Projectile
                SpawnProjectile(spell, caster, targetPos);
            }
            else
            {
                // Instant hit
                var hits = Physics.OverlapSphere(targetPos, 1f, LayerMask.GetMask("Enemy", "NPC"));
                foreach (var hit in hits)
                    _combatSystem?.DealDamage(caster, hit.gameObject, spell.Damage, spell.DamageType);
            }

            // Apply status effects
            if (spell.AppliedEffects != null)
            {
                var hits = Physics.OverlapSphere(targetPos, Mathf.Max(1f, spell.Radius),
                    LayerMask.GetMask("Enemy", "NPC"));
                for (int i = 0; i < spell.AppliedEffects.Length; i++)
                {
                    foreach (var hit in hits)
                    {
                        _combatSystem?.ApplyStatusEffect(hit.gameObject, spell.AppliedEffects[i],
                            spell.EffectDurations[i], spell.EffectIntensities[i], caster);
                    }
                }
            }

            // Spawn impact effect
            if (!string.IsNullOrEmpty(spell.ImpactEffectId))
                ObjectPool.Instance?.Get(spell.ImpactEffectId, targetPos);
        }

        private void SpawnProjectile(SpellData spell, GameObject caster, Vector3 targetPos)
        {
            var proj = ObjectPool.Instance?.Get(spell.ProjectilePrefabId,
                caster.transform.position + Vector3.up,
                Quaternion.LookRotation(targetPos - caster.transform.position));

            if (proj != null)
            {
                var projComp = proj.GetComponent<MagicProjectile>();
                projComp?.Initialize(spell, caster, targetPos);
            }
        }

        public SpellData GetSpell(string id)
            => _spells.TryGetValue(id, out var s) ? s : null;

        public IEnumerable<SpellData> AllSpells => _spells.Values;
    }

    /// <summary>
    /// Projectile component for magic spells.
    /// </summary>
    public class MagicProjectile : MonoBehaviour
    {
        private SpellData  _spell;
        private GameObject _caster;
        private Vector3    _targetPos;
        private float      _speed = 15f;
        private CombatSystem _combat;

        public void Initialize(SpellData spell, GameObject caster, Vector3 target)
        {
            _spell     = spell;
            _caster    = caster;
            _targetPos = target;
            _combat    = ServiceLocator.Get<CombatSystem>();
            Destroy(gameObject, 5f);
        }

        private void Update()
        {
            transform.position = Vector3.MoveTowards(transform.position, _targetPos,
                _speed * Time.deltaTime);

            if (Vector3.Distance(transform.position, _targetPos) < 0.5f)
                OnImpact();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.gameObject == _caster) return;
            _combat?.DealDamage(_caster, other.gameObject, _spell.Damage, _spell.DamageType);
            OnImpact();
        }

        private void OnImpact()
        {
            if (!string.IsNullOrEmpty(_spell.ImpactEffectId))
                ObjectPool.Instance?.Get(_spell.ImpactEffectId, transform.position);
            ObjectPool.Instance?.Return(gameObject);
        }
    }
}
