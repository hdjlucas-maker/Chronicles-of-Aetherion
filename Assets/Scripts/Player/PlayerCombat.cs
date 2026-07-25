using System.Collections;
using UnityEngine;
using Aetherion.Core;
using Aetherion.Combat;
using Aetherion.Inventory;

namespace Aetherion.Player
{
    /// <summary>
    /// Handles player combat: melee attacks, ranged attacks, magic casting,
    /// blocking, parrying, and combo system.
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        [Header("Melee")]
        [SerializeField] private float _attackRange    = 2.5f;
        [SerializeField] private float _attackAngle    = 120f;
        [SerializeField] private float _attackCooldown = 0.5f;
        [SerializeField] private LayerMask _enemyMask;

        [Header("Combo")]
        [SerializeField] private int   _maxCombo       = 3;
        [SerializeField] private float _comboWindow    = 1.2f;

        [Header("Block")]
        [SerializeField] private float _blockDamageReduction = 0.7f;
        [SerializeField] private float _parryWindow    = 0.2f;

        [Header("Effects")]
        [SerializeField] private ParticleSystem _hitEffect;
        [SerializeField] private AudioSource    _audioSource;
        [SerializeField] private AudioClip[]    _attackSounds;
        [SerializeField] private AudioClip      _blockSound;
        [SerializeField] private AudioClip      _parrySound;

        // ─── State ────────────────────────────────────────────────────────────
        private PlayerStats     _stats;
        private EquipmentSystem _equipment;
        private CombatSystem    _combatSystem;
        private Animator        _animator;

        private float _lastAttackTime;
        private int   _comboCount;
        private float _lastComboTime;
        private bool  _isBlocking;
        private bool  _isParrying;
        private bool  _isAttacking;

        public bool IsBlocking  => _isBlocking;
        public bool IsParrying  => _isParrying;
        public float BlockDamageReduction => _isBlocking ? _blockDamageReduction : 0f;

        // ─── Init ─────────────────────────────────────────────────────────────
        private void Awake()
        {
            _stats     = GetComponent<PlayerStats>();
            _equipment = GetComponent<EquipmentSystem>();
            _animator  = GetComponent<Animator>();
        }

        private void Start()
        {
            _combatSystem = ServiceLocator.Get<CombatSystem>();
        }

        // ─── Update ───────────────────────────────────────────────────────────
        private void Update()
        {
            // Reset combo if window expired
            if (_comboCount > 0 && Time.time - _lastComboTime > _comboWindow)
                _comboCount = 0;
        }

        // ─── Attack ───────────────────────────────────────────────────────────
        public void TryAttack()
        {
            if (_stats.IsDead || _isAttacking) return;
            if (Time.time - _lastAttackTime < _attackCooldown) return;

            _lastAttackTime = Time.time;
            _lastComboTime  = Time.time;
            _comboCount     = (_comboCount % _maxCombo) + 1;

            StartCoroutine(PerformAttack(_comboCount));
        }

        private IEnumerator PerformAttack(int comboStep)
        {
            _isAttacking = true;

            // Trigger animation
            _animator?.SetTrigger($"Attack{comboStep}");

            // Play sound
            if (_attackSounds != null && _attackSounds.Length > 0)
            {
                int idx = Mathf.Min(comboStep - 1, _attackSounds.Length - 1);
                _audioSource?.PlayOneShot(_attackSounds[idx]);
            }

            // Wait for attack frame
            yield return new WaitForSeconds(0.15f);

            // Detect hits
            PerformHitDetection();

            yield return new WaitForSeconds(0.2f);
            _isAttacking = false;
        }

        private void PerformHitDetection()
        {
            var hits = Physics.OverlapSphere(transform.position, _attackRange, _enemyMask);
            bool hitAnything = false;

            foreach (var hit in hits)
            {
                // Check angle
                Vector3 dir = (hit.transform.position - transform.position).normalized;
                float angle = Vector3.Angle(transform.forward, dir);
                if (angle > _attackAngle * 0.5f) continue;

                // Calculate damage
                float baseDamage = _equipment?.GetWeaponDamage() ?? 10f;
                float comboMult  = 1f + (_comboCount - 1) * 0.2f;
                float damage     = baseDamage * comboMult;

                // Apply damage via CombatSystem
                var target = hit.GetComponent<Combat.IDamageable>();
                if (target != null)
                {
                    _combatSystem?.DealDamage(gameObject, hit.gameObject, damage, DamageType.Physical);
                    hitAnything = true;
                }
            }

            if (hitAnything && _hitEffect != null)
                _hitEffect.Play();
        }

        // ─── Block / Parry ────────────────────────────────────────────────────
        public void StartBlock()
        {
            _isBlocking = true;
            _animator?.SetBool("IsBlocking", true);
            StartCoroutine(ParryWindow());
        }

        public void StopBlock()
        {
            _isBlocking = false;
            _isParrying = false;
            _animator?.SetBool("IsBlocking", false);
        }

        private IEnumerator ParryWindow()
        {
            _isParrying = true;
            yield return new WaitForSeconds(_parryWindow);
            _isParrying = false;
        }

        // ─── Receive Damage ───────────────────────────────────────────────────
        public float ModifyIncomingDamage(float damage)
        {
            if (_isParrying)
            {
                _audioSource?.PlayOneShot(_parrySound);
                _animator?.SetTrigger("Parry");
                return 0f; // Perfect parry
            }
            if (_isBlocking)
            {
                _audioSource?.PlayOneShot(_blockSound);
                return damage * (1f - _blockDamageReduction);
            }
            return damage;
        }

        // ─── Magic ────────────────────────────────────────────────────────────
        public void CastSpell(string spellId)
        {
            var magicSystem = ServiceLocator.Get<MagicSystem>();
            magicSystem?.CastSpell(spellId, gameObject, transform.position + transform.forward * 2f);
        }
    }
}
