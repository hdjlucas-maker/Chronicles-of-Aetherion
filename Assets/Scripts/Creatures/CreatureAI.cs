// Chronicles of Aetherion — CreatureAI.cs
// IA base para todas as 500+ criaturas do mundo
// Criado por Lucas.dev | https://lucascorrea-portfolio.vercel.app/

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace Aetherion.Creatures
{
    public enum CreatureState { Idle, Patrol, Chase, Attack, Flee, Dead, Corrupted }

    [Serializable]
    public class CreatureStats
    {
        public string id, displayName, lore;
        public int    level;
        public float  maxHealth, currentHealth;
        public float  attackDamage, attackRange, attackCooldown;
        public float  moveSpeed, detectionRange, fleeHealthPercent;
        public string[] weaknesses, resistances, lootTable;
        public bool   isCorrupted; // Corrompido por Malachar
    }

    [RequireComponent(typeof(NavMeshAgent))]
    public class CreatureAI : MonoBehaviour
    {
        [Header("Stats")]
        [SerializeField] protected CreatureStats _stats;

        [Header("Patrol")]
        [SerializeField] private Transform[] _patrolPoints;
        [SerializeField] private float _patrolWaitTime = 2f;

        protected NavMeshAgent _agent;
        protected Animator     _animator;
        protected CreatureState _state = CreatureState.Idle;
        protected Transform    _target;

        private int   _patrolIndex;
        private float _attackTimer;
        private float _patrolTimer;

        public CreatureStats Stats => _stats;
        public CreatureState State => _state;

        public static event Action<CreatureAI> OnCreatureDied;

        protected virtual void Awake()
        {
            _agent    = GetComponent<NavMeshAgent>();
            _animator = GetComponent<Animator>();
            if (_stats != null)
            {
                _stats.currentHealth = _stats.maxHealth;
                _agent.speed = _stats.moveSpeed;
                // Criaturas corrompidas por Malachar são mais rápidas
                if (_stats.isCorrupted) _agent.speed *= 1.3f;
            }
        }

        protected virtual void Update()
        {
            if (_state == CreatureState.Dead) return;
            _attackTimer -= Time.deltaTime;

            switch (_state)
            {
                case CreatureState.Idle:      UpdateIdle();      break;
                case CreatureState.Patrol:    UpdatePatrol();    break;
                case CreatureState.Chase:     UpdateChase();     break;
                case CreatureState.Attack:    UpdateAttack();    break;
                case CreatureState.Flee:      UpdateFlee();      break;
                case CreatureState.Corrupted: UpdateCorrupted(); break;
            }
        }

        private void UpdateIdle()
        {
            _patrolTimer += Time.deltaTime;
            if (_patrolTimer >= _patrolWaitTime) { _patrolTimer = 0f; SetState(CreatureState.Patrol); }
            DetectPlayer();
        }

        private void UpdatePatrol()
        {
            if (_patrolPoints == null || _patrolPoints.Length == 0) { SetState(CreatureState.Idle); return; }
            if (!_agent.hasPath || _agent.remainingDistance < 0.5f)
            {
                _patrolIndex = (_patrolIndex + 1) % _patrolPoints.Length;
                _agent.SetDestination(_patrolPoints[_patrolIndex].position);
            }
            DetectPlayer();
        }

        private void UpdateChase()
        {
            if (_target == null) { SetState(CreatureState.Patrol); return; }
            _agent.SetDestination(_target.position);
            float dist = Vector3.Distance(transform.position, _target.position);
            if (dist <= _stats.attackRange) SetState(CreatureState.Attack);
            else if (dist > _stats.detectionRange * 1.5f) { _target = null; SetState(CreatureState.Patrol); }
            CheckFlee();
        }

        private void UpdateAttack()
        {
            if (_target == null) { SetState(CreatureState.Patrol); return; }
            _agent.SetDestination(transform.position);
            transform.LookAt(_target);
            float dist = Vector3.Distance(transform.position, _target.position);
            if (dist > _stats.attackRange) { SetState(CreatureState.Chase); return; }
            if (_attackTimer <= 0f) { PerformAttack(); _attackTimer = _stats.attackCooldown; }
            CheckFlee();
        }

        private void UpdateFlee()
        {
            if (_target == null) { SetState(CreatureState.Patrol); return; }
            var fleeDir = (transform.position - _target.position).normalized;
            _agent.SetDestination(transform.position + fleeDir * 10f);
            if (_stats.currentHealth > _stats.maxHealth * _stats.fleeHealthPercent)
                SetState(CreatureState.Chase);
        }

        // Criaturas corrompidas por Malachar: mais agressivas, sem fuga, dano aumentado
        private void UpdateCorrupted()
        {
            if (_target == null) DetectPlayer();
            if (_target != null)
            {
                _agent.SetDestination(_target.position);
                float dist = Vector3.Distance(transform.position, _target.position);
                if (dist <= _stats.attackRange && _attackTimer <= 0f)
                {
                    PerformAttack();
                    _attackTimer = _stats.attackCooldown * 0.7f; // 30% mais rápido
                }
            }
        }

        private void DetectPlayer()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;
            float dist = Vector3.Distance(transform.position, player.transform.position);
            // Criaturas corrompidas detectam de mais longe
            float range = _stats.isCorrupted ? _stats.detectionRange * 1.5f : _stats.detectionRange;
            if (dist <= range) { _target = player.transform; SetState(_stats.isCorrupted ? CreatureState.Corrupted : CreatureState.Chase); }
        }

        private void CheckFlee()
        {
            if (_stats.isCorrupted) return; // Corrompidas nunca fogem
            if (_stats.fleeHealthPercent > 0 && _stats.currentHealth <= _stats.maxHealth * _stats.fleeHealthPercent)
                SetState(CreatureState.Flee);
        }

        protected virtual void PerformAttack()
        {
            _animator?.SetTrigger("Attack");
            if (_target == null) return;
            var combat = _target.GetComponent<Combat.CombatSystem>();
            float dmg = _stats.isCorrupted ? _stats.attackDamage * 1.25f : _stats.attackDamage;
            combat?.TakeDamage(dmg, gameObject);
        }

        public virtual void TakeDamage(float amount, GameObject source)
        {
            if (_state == CreatureState.Dead) return;
            _stats.currentHealth -= amount;
            Core.GameEvents.Publish(Core.GameEventType.EntityDamaged, this);
            _animator?.SetTrigger("Hit");
            if (_stats.currentHealth <= 0f) Die();
            else if (_target == null && source != null) { _target = source.transform; SetState(CreatureState.Chase); }
        }

        protected virtual void Die()
        {
            SetState(CreatureState.Dead);
            _agent.enabled = false;
            _animator?.SetTrigger("Die");
            Core.GameEvents.Publish(Core.GameEventType.EntityDied, this);
            OnCreatureDied?.Invoke(this);
            StartCoroutine(DespawnAfterDelay(5f));
        }

        private IEnumerator DespawnAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            Core.GameEvents.Publish(Core.GameEventType.EntityDespawned, this);
            Destroy(gameObject);
        }

        protected void SetState(CreatureState newState)
        {
            _state = newState;
            _animator?.SetInteger("State", (int)newState);
        }
    }
}
