using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Aetherion.Core;
using Aetherion.Combat;
using Aetherion.AI;

namespace Aetherion.Boss
{
    /// <summary>
    /// Boss controller: manages boss phases, special attacks, arena, and cinematics.
    /// Extends CreatureAI with phase-based behaviour.
    /// </summary>
    [RequireComponent(typeof(CreatureAI))]
    public class BossController : MonoBehaviour, IDamageable
    {
        [Header("Boss Data")]
        [SerializeField] private string _bossId;
        [SerializeField] private string _bossName;
        [SerializeField] private BossPhase[] _phases;

        [Header("Arena")]
        [SerializeField] private BossArena _arena;
        [SerializeField] private float     _arenaRadius = 30f;

        [Header("Cinematic")]
        [SerializeField] private bool _hasIntrocinematic = true;

        // ─── State ────────────────────────────────────────────────────────────
        private float _maxHealth;
        private float _currentHealth;
        private int   _currentPhaseIndex = 0;
        private bool  _isDefeated;
        private bool  _isIntroPlaying;

        private CreatureAI _creatureAI;
        private Animator   _animator;

        public float CurrentHealth => _currentHealth;
        public float MaxHealth     => _maxHealth;
        public bool  IsAlive       => _currentHealth > 0f && !_isDefeated;

        // ─── Events ───────────────────────────────────────────────────────────
        public event Action<int> OnPhaseChanged;
        public event Action      OnDefeated;

        // ─── Init ─────────────────────────────────────────────────────────────
        private void Awake()
        {
            _creatureAI = GetComponent<CreatureAI>();
            _animator   = GetComponent<Animator>();
        }

        private void Start()
        {
            _maxHealth     = _creatureAI?.MaxHealth ?? 5000f;
            _currentHealth = _maxHealth;

            if (_hasIntrocinematic)
                StartCoroutine(PlayIntro());
            else
                ActivateBoss();
        }

        // ─── Intro ────────────────────────────────────────────────────────────
        private IEnumerator PlayIntro()
        {
            _isIntroPlaying = true;
            _creatureAI.enabled = false;

            // Lock arena
            _arena?.LockArena();

            // Play cinematic
            _animator?.SetTrigger("Intro");
            ServiceLocator.Get<Audio.AudioManager>()?.PlayBossMusic(_bossId);

            yield return new WaitForSeconds(4f);

            _isIntroPlaying = false;
            _creatureAI.enabled = true;
            ActivateBoss();
        }

        private void ActivateBoss()
        {
            if (_phases != null && _phases.Length > 0)
                EnterPhase(0);
        }

        // ─── IDamageable ──────────────────────────────────────────────────────
        public void TakeDamage(float amount, DamageType type, GameObject source)
        {
            if (!IsAlive || _isIntroPlaying) return;

            _currentHealth = Mathf.Max(0f, _currentHealth - amount);

            // Check phase transitions
            CheckPhaseTransition();

            if (_currentHealth <= 0f)
                StartCoroutine(DefeatSequence());
        }

        // ─── Phase Management ─────────────────────────────────────────────────
        private void CheckPhaseTransition()
        {
            if (_phases == null) return;

            float hpPercent = _currentHealth / _maxHealth;

            for (int i = _phases.Length - 1; i >= 0; i--)
            {
                if (hpPercent <= _phases[i].HealthThreshold && _currentPhaseIndex < i)
                {
                    EnterPhase(i);
                    break;
                }
            }
        }

        private void EnterPhase(int phaseIndex)
        {
            if (phaseIndex >= _phases.Length) return;

            _currentPhaseIndex = phaseIndex;
            var phase = _phases[phaseIndex];

            // Apply phase modifiers
            // (would modify NavMeshAgent speed, attack damage, etc.)

            // Spawn adds
            if (phase.SpawnCreatureIds != null)
            {
                foreach (var creatureId in phase.SpawnCreatureIds)
                {
                    Vector3 spawnPos = transform.position + UnityEngine.Random.insideUnitSphere * 10f;
                    spawnPos.y = transform.position.y;
                    ServiceLocator.Get<CreatureSpawner>()?.SpawnCreature(creatureId, spawnPos);
                }
            }

            // Phase effect
            if (!string.IsNullOrEmpty(phase.PhaseTransitionEffect))
                ObjectPool.Instance?.Get(phase.PhaseTransitionEffect, transform.position);

            // Phase music
            if (!string.IsNullOrEmpty(phase.PhaseMusic))
                ServiceLocator.Get<Audio.AudioManager>()?.PlayBossMusic(phase.PhaseMusic);

            _animator?.SetTrigger($"Phase{phase.PhaseNumber}");

            OnPhaseChanged?.Invoke(phase.PhaseNumber);
            GameEvents.Publish(new BossPhaseChangedEvent { BossId = _bossId, Phase = phase.PhaseNumber });

            Debug.Log($"[BossController] {_bossName} entered phase {phase.PhaseNumber}!");
        }

        // ─── Defeat ───────────────────────────────────────────────────────────
        private IEnumerator DefeatSequence()
        {
            _isDefeated = true;
            _creatureAI.enabled = false;

            _animator?.SetTrigger("Defeat");
            ServiceLocator.Get<Audio.AudioManager>()?.StopBossMusic();

            yield return new WaitForSeconds(3f);

            // Drop loot
            DropBossLoot();

            // Unlock arena
            _arena?.UnlockArena();

            OnDefeated?.Invoke();
            GameEvents.Publish(new BossDefeatedEvent { BossId = _bossId });

            yield return new WaitForSeconds(2f);
            Destroy(gameObject);
        }

        private void DropBossLoot()
        {
            // Boss-specific guaranteed drops
            var inventory = ServiceLocator.Get<Inventory.InventorySystem>();
            // TODO: Load boss loot table from JSON
            Debug.Log($"[BossController] {_bossName} defeated! Dropping loot...");
        }
    }

}
