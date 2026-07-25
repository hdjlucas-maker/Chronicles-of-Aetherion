using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.Boss
{
    public enum BossPhaseState { Inactive, Active, Transitioning, Enraged, Defeated }

    [Serializable]
    public class BossPhase
    {
        public int phaseNumber;
        public string phaseName;
        public float healthThreshold;   // 0-1, triggers when HP drops below this
        public float damageMultiplier;
        public float speedMultiplier;
        public bool spawnAdds;
        public string[] addPrefabNames;
        public int addCount;
        public string[] newAttackIds;   // attacks unlocked in this phase
        public string cinematicTrigger; // Animator trigger name
        public string musicTrackName;
        public Color arenaLightColor;
        public bool isEnragePhase;
        public float enrageTimer;       // seconds until enrage if > 0
    }

    public class BossPhaseManager : MonoBehaviour
    {
        [Header("Boss Identity")]
        public string bossId;
        public string bossName;

        [Header("Phases")]
        [SerializeField] private List<BossPhase> _phases = new();
        [SerializeField] private int _currentPhaseIndex = 0;
        [SerializeField] private BossPhaseState _state = BossPhaseState.Inactive;

        [Header("Enrage")]
        [SerializeField] private float _enrageTimer;
        [SerializeField] private bool _isEnraged;

        [Header("References")]
        [SerializeField] private Animator _animator;
        [SerializeField] private Light _arenaLight;

        private float _maxHealth;
        private float _currentHealth;
        private Coroutine _enrageCoroutine;

        public BossPhase CurrentPhase => _phases.Count > 0 ? _phases[_currentPhaseIndex] : null;
        public bool IsEnraged => _isEnraged;
        public BossPhaseState State => _state;

        public event Action<BossPhase> OnPhaseStarted;
        public event Action<BossPhase, BossPhase> OnPhaseTransition;
        public event Action OnBossEnraged;
        public event Action OnBossDefeated;

        // ─── Initialization ──────────────────────────────────────────────────

        public void Initialize(float maxHealth)
        {
            _maxHealth = maxHealth;
            _currentHealth = maxHealth;
            _state = BossPhaseState.Active;
            _currentPhaseIndex = 0;

            if (_phases.Count == 0) CreateDefaultPhases();
            StartPhase(_phases[0]);
        }

        private void CreateDefaultPhases()
        {
            _phases = new List<BossPhase>
            {
                new BossPhase { phaseNumber=1, phaseName="Fase 1 - Despertar",    healthThreshold=1.0f, damageMultiplier=1.0f, speedMultiplier=1.0f, spawnAdds=false, cinematicTrigger="Phase1Start", musicTrackName="boss_phase1", arenaLightColor=Color.white },
                new BossPhase { phaseNumber=2, phaseName="Fase 2 - Fúria",        healthThreshold=0.7f, damageMultiplier=1.3f, speedMultiplier=1.2f, spawnAdds=true,  addCount=3, cinematicTrigger="Phase2Start", musicTrackName="boss_phase2", arenaLightColor=new Color(1f,0.5f,0f) },
                new BossPhase { phaseNumber=3, phaseName="Fase 3 - Desespero",    healthThreshold=0.4f, damageMultiplier=1.6f, speedMultiplier=1.4f, spawnAdds=true,  addCount=5, cinematicTrigger="Phase3Start", musicTrackName="boss_phase3", arenaLightColor=new Color(1f,0.1f,0.1f) },
                new BossPhase { phaseNumber=4, phaseName="Fase 4 - Corrupção",    healthThreshold=0.15f,damageMultiplier=2.0f, speedMultiplier=1.6f, spawnAdds=true,  addCount=8, cinematicTrigger="Phase4Start", musicTrackName="boss_enrage", arenaLightColor=new Color(0.5f,0f,0.8f), isEnragePhase=true, enrageTimer=120f },
            };
        }

        // ─── Health Update ───────────────────────────────────────────────────

        public void OnHealthChanged(float currentHealth)
        {
            _currentHealth = currentHealth;
            float healthPercent = _currentHealth / _maxHealth;

            if (_state == BossPhaseState.Transitioning) return;

            // Check for phase transitions
            for (int i = _currentPhaseIndex + 1; i < _phases.Count; i++)
            {
                if (healthPercent <= _phases[i].healthThreshold)
                {
                    StartCoroutine(TransitionToPhase(i));
                    return;
                }
            }

            // Check defeat
            if (_currentHealth <= 0f)
                StartCoroutine(HandleDefeat());
        }

        // ─── Phase Transitions ───────────────────────────────────────────────

        private IEnumerator TransitionToPhase(int newPhaseIndex)
        {
            _state = BossPhaseState.Transitioning;
            var oldPhase = _phases[_currentPhaseIndex];
            var newPhase = _phases[newPhaseIndex];

            OnPhaseTransition?.Invoke(oldPhase, newPhase);

            // Trigger cinematic
            if (_animator != null && !string.IsNullOrEmpty(newPhase.cinematicTrigger))
                _animator.SetTrigger(newPhase.cinematicTrigger);

            // Brief invulnerability during transition
            yield return new WaitForSeconds(2f);

            _currentPhaseIndex = newPhaseIndex;
            StartPhase(newPhase);
        }

        private void StartPhase(BossPhase phase)
        {
            _state = BossPhaseState.Active;

            // Update arena light
            if (_arenaLight != null)
                _arenaLight.color = phase.arenaLightColor;

            // Spawn adds
            if (phase.spawnAdds && BossArena.Instance != null)
                BossArena.Instance.SpawnAdds(phase.addPrefabNames, phase.addCount);

            // Start enrage timer
            if (phase.isEnragePhase && phase.enrageTimer > 0f)
            {
                if (_enrageCoroutine != null) StopCoroutine(_enrageCoroutine);
                _enrageCoroutine = StartCoroutine(EnrageCountdown(phase.enrageTimer));
            }

            OnPhaseStarted?.Invoke(phase);
            Debug.Log($"[Boss] {bossName} entered {phase.phaseName}");
        }

        // ─── Enrage ──────────────────────────────────────────────────────────

        private IEnumerator EnrageCountdown(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            Enrage();
        }

        public void Enrage()
        {
            if (_isEnraged) return;
            _isEnraged = true;
            _state = BossPhaseState.Enraged;

            // Massive stat boost
            if (CurrentPhase != null)
            {
                // Notify BossController to apply enrage multipliers
            }

            if (_animator != null) _animator.SetTrigger("Enrage");
            OnBossEnraged?.Invoke();
            Debug.Log($"[Boss] {bossName} ENRAGED!");
        }

        // ─── Defeat ──────────────────────────────────────────────────────────

        private IEnumerator HandleDefeat()
        {
            _state = BossPhaseState.Defeated;
            if (_animator != null) _animator.SetTrigger("Defeat");
            yield return new WaitForSeconds(3f);
            OnBossDefeated?.Invoke();
            Debug.Log($"[Boss] {bossName} DEFEATED!");
        }

        // ─── Queries ─────────────────────────────────────────────────────────

        public float GetDamageMultiplier()
        {
            float mult = CurrentPhase?.damageMultiplier ?? 1f;
            if (_isEnraged) mult *= 2f;
            return mult;
        }

        public float GetSpeedMultiplier()
        {
            float mult = CurrentPhase?.speedMultiplier ?? 1f;
            if (_isEnraged) mult *= 1.5f;
            return mult;
        }

        public bool HasAttack(string attackId)
        {
            for (int i = 0; i <= _currentPhaseIndex; i++)
            {
                if (_phases[i].newAttackIds == null) continue;
                foreach (var id in _phases[i].newAttackIds)
                    if (id == attackId) return true;
            }
            return false;
        }
    }
}
