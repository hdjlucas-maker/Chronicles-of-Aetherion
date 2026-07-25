using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Aetherion.Core;
using Aetherion.Combat;
using Aetherion.Inventory;

namespace Aetherion.AI
{
    /// <summary>
    /// Main creature AI component. Implements IDamageable.
    /// Uses AIStateMachine with NavMeshAgent for pathfinding.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Animator))]
    public class CreatureAI : MonoBehaviour, IDamageable
    {
        // ─── Data ─────────────────────────────────────────────────────────────
        [Header("Data")]
        [SerializeField] private string _creatureId;
        [SerializeField] private int    _level = 1;

        public CreatureData Data { get; private set; }
        public int          Level => _level;

        // ─── Stats ────────────────────────────────────────────────────────────
        private float _maxHealth;
        private float _currentHealth;
        private float _damage;
        private float _defense;

        public float CurrentHealth => _currentHealth;
        public float MaxHealth     => _maxHealth;
        public bool  IsAlive       => _currentHealth > 0f;

        // ─── AI ───────────────────────────────────────────────────────────────
        public AIStateMachine StateMachine { get; private set; }
        public GameObject     Target       { get; private set; }
        public float          AttackRange  => Data?.AttackRange ?? 2f;
        public float          AttackCooldown => Data?.AttackCooldown ?? 2f;

        // ─── Components ───────────────────────────────────────────────────────
        private NavMeshAgent _agent;
        public  Animator     Animator { get; private set; }
        private AudioSource  _audio;
        private CombatSystem _combatSystem;

        // ─── Spawn Point ──────────────────────────────────────────────────────
        private Vector3 _spawnPoint;

        // ─── Init ─────────────────────────────────────────────────────────────
        private void Awake()
        {
            _agent   = GetComponent<NavMeshAgent>();
            Animator = GetComponent<Animator>();
            _audio   = GetComponent<AudioSource>();
        }

        private void Start()
        {
            _combatSystem = ServiceLocator.Get<CombatSystem>();
            _spawnPoint   = transform.position;

            // Load data
            Data = CreatureDatabase.Instance?.GetCreature(_creatureId);
            if (Data == null)
            {
                Debug.LogError($"[CreatureAI] Creature '{_creatureId}' not found in database.");
                return;
            }

            // Calculate stats for level
            _maxHealth     = Data.HealthBase + Data.HealthPerLevel * (_level - 1);
            _currentHealth = _maxHealth;
            _damage        = Data.DamageBase + Data.DamagePerLevel * (_level - 1);
            _defense       = Data.DefenseBase;

            // Configure NavMeshAgent
            _agent.speed        = Data.MoveSpeed;
            _agent.stoppingDistance = Data.AttackRange * 0.8f;
            _agent.angularSpeed = 360f;

            // Build state machine
            StateMachine = new AIStateMachine(this);
            StateMachine.AddState(new IdleState());
            StateMachine.AddState(new PatrolState());
            StateMachine.AddState(new AlertState());
            StateMachine.AddState(new ChaseState());
            StateMachine.AddState(new AttackState());
            StateMachine.AddState(new FleeState());
            StateMachine.AddState(new DeadState());
            StateMachine.SetState<IdleState>();
        }

        private void Update()
        {
            if (!IsAlive) return;

            // Nocturnal creatures only active at night
            if (Data != null && Data.IsNocturnal)
            {
                var dayNight = ServiceLocator.Get<World.DayNightCycle>();
                if (dayNight != null && dayNight.IsDaytime)
                {
                    StopMovement();
                    return;
                }
            }

            StateMachine?.Update();
        }

        // ─── IDamageable ──────────────────────────────────────────────────────
        public void TakeDamage(float amount, DamageType type, GameObject source)
        {
            if (!IsAlive) return;

            // Apply defense
            float finalDamage = Mathf.Max(1f, amount - _defense * 0.3f);
            _currentHealth = Mathf.Max(0f, _currentHealth - finalDamage);

            // React to damage
            if (Target == null && source != null)
                SetTarget(source);

            Animator?.SetTrigger("Hurt");
            PlaySound(Data?.HurtSound);

            if (_currentHealth <= 0f)
                StateMachine.SetState<DeadState>();
            else if (ShouldFlee())
                StateMachine.SetState<FleeState>();
            else if (StateMachine.IsInState<IdleState>() || StateMachine.IsInState<PatrolState>())
                StateMachine.SetState<AlertState>();
        }

        // ─── Detection ────────────────────────────────────────────────────────
        public bool DetectThreat(out GameObject threat)
        {
            threat = null;
            if (Data == null || !Data.IsAggressive) return false;

            float range = Data.DetectionRange;
            var hits = Physics.OverlapSphere(transform.position, range, LayerMask.GetMask("Player"));

            foreach (var hit in hits)
            {
                // Line of sight check
                if (VoxelRaycaster.HasLineOfSight(
                    ServiceLocator.Get<Voxel.VoxelEngine>(),
                    transform.position + Vector3.up,
                    hit.transform.position + Vector3.up, range))
                {
                    threat = hit.gameObject;
                    return true;
                }
            }
            return false;
        }

        // ─── Movement ─────────────────────────────────────────────────────────
        public void MoveTo(Vector3 destination)
        {
            if (_agent.isOnNavMesh)
                _agent.SetDestination(destination);
        }

        public void StopMovement()
        {
            if (_agent.isOnNavMesh)
                _agent.ResetPath();
        }

        public bool ReachedDestination()
            => !_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance;

        public Vector3 GetRandomPatrolPoint()
        {
            float radius = Data?.PatrolRadius ?? 10f;
            Vector3 randomDir = UnityEngine.Random.insideUnitSphere * radius;
            randomDir += _spawnPoint;

            if (NavMesh.SamplePosition(randomDir, out var hit, radius, NavMesh.AllAreas))
                return hit.position;

            return _spawnPoint;
        }

        public void FaceTarget()
        {
            if (Target == null) return;
            Vector3 dir = (Target.transform.position - transform.position).normalized;
            dir.y = 0f;
            if (dir != Vector3.zero)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(dir), 10f * Time.deltaTime);
        }

        // ─── Combat ───────────────────────────────────────────────────────────
        public void PerformAttack()
        {
            if (Target == null || Data == null) return;

            // Pick a random attack
            var attacks = Data.Attacks;
            if (attacks == null || attacks.Length == 0) return;

            var attack = attacks[UnityEngine.Random.Range(0, attacks.Length)];
            Animator?.SetTrigger(attack.AnimationTrigger ?? "Attack");
            PlaySound(Data.AttackSound);

            StartCoroutine(DelayedHit(attack, 0.3f));
        }

        private IEnumerator DelayedHit(AttackDefinition attack, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (Target == null) yield break;

            float dist = Vector3.Distance(transform.position, Target.transform.position);
            if (dist <= attack.Range * 1.5f)
            {
                _combatSystem?.DealDamage(gameObject, Target, attack.Damage,
                    System.Enum.TryParse<DamageType>(attack.DamageType, out var dt) ? dt : DamageType.Physical);
            }
        }

        public bool ShouldFlee()
        {
            if (Data == null) return false;
            return _currentHealth / _maxHealth < Data.FleeHealthThreshold;
        }

        public void SetTarget(GameObject target) => Target = target;

        public void AlertNearbyAllies()
        {
            float alertRadius = Data?.AlertRadius ?? 15f;
            var allies = Physics.OverlapSphere(transform.position, alertRadius,
                LayerMask.GetMask("Creature"));

            foreach (var ally in allies)
            {
                var ai = ally.GetComponent<CreatureAI>();
                if (ai != null && ai != this && ai.Data?.Id == Data?.Id && ai.Target == null)
                {
                    ai.SetTarget(Target);
                    ai.StateMachine.SetState<ChaseState>();
                }
            }
        }

        // ─── Death ────────────────────────────────────────────────────────────
        public void OnDeath()
        {
            PlaySound(Data?.DeathSound);
            _agent.enabled = false;

            // Drop loot
            DropLoot();

            // Publish event
            int xp = (Data?.XPValue ?? 10) + (Data?.XPPerLevel ?? 5) * (_level - 1);
            GameEvents.Publish(new CreatureDiedEvent
            {
                CreatureId = _creatureId,
                Position   = transform.position,
                XPValue    = xp
            });

            // Destroy after death animation
            Destroy(gameObject, 3f);
        }

        private void DropLoot()
        {
            if (Data?.LootTable == null) return;

            var lootSystem = ServiceLocator.Get<LootSystem>();
            lootSystem?.DropLoot(Data.LootTable, transform.position);
        }

        // ─── Audio ────────────────────────────────────────────────────────────
        public void PlaySound(string soundId)
        {
            if (string.IsNullOrEmpty(soundId) || _audio == null) return;
            ServiceLocator.Get<Audio.AudioManager>()?.PlaySFX(soundId, transform.position);
        }

        // ─── Gizmos ───────────────────────────────────────────────────────────
        private void OnDrawGizmosSelected()
        {
            if (Data == null) return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, Data.DetectionRange);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, Data.AttackRange);
        }
    }
}
