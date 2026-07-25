// Chronicles of Aetherion — BossController.cs
// Controlador de chefões com fases, cinemáticas e drops de relíquias
// Criado por Lucas.dev | https://lucascorrea-portfolio.vercel.app/

using System;
using System.Collections;
using UnityEngine;

namespace Aetherion.Creatures
{
    [Serializable]
    public class BossPhase
    {
        public string   phaseName;
        [Range(0f, 1f)]
        public float    healthThreshold;
        public float    damageMultiplier = 1f;
        public float    speedMultiplier  = 1f;
        public string[] newAttacks;
        public GameObject[] spawnOnPhase;
        public string   cinematicId;
    }

    public class BossController : CreatureAI
    {
        [Header("Boss")]
        [SerializeField] private string      _bossId;
        [SerializeField] private string      _bossLore;
        [SerializeField] private BossPhase[] _phases;
        [SerializeField] private string[]    _relicDrops;
        [SerializeField] private AudioClip   _bossMusic;
        [SerializeField] private AudioClip   _defeatMusic;
        [SerializeField] private AudioSource _musicSource;

        private int  _currentPhaseIndex = -1;
        private bool _isDefeated;

        public static event Action<BossController, int> OnBossPhaseChanged;
        public static event Action<BossController>      OnBossDefeated;

        protected override void Awake()
        {
            base.Awake();
            Debug.Log($"[Boss] {Stats.displayName} inicializado.");
            Debug.Log($"[Boss] Lore: {_bossLore}");
        }

        protected override void Update()
        {
            base.Update();
            if (!_isDefeated) CheckPhaseTransition();
        }

        private void CheckPhaseTransition()
        {
            if (_phases == null || _phases.Length == 0) return;
            float healthPct = Stats.currentHealth / Stats.maxHealth;
            for (int i = _phases.Length - 1; i >= 0; i--)
            {
                if (healthPct <= _phases[i].healthThreshold && i > _currentPhaseIndex)
                {
                    EnterPhase(i);
                    break;
                }
            }
        }

        private void EnterPhase(int index)
        {
            _currentPhaseIndex = index;
            var phase = _phases[index];
            Debug.Log($"[Boss] {Stats.displayName} — Fase: {phase.phaseName}");

            if (_agent != null) _agent.speed = Stats.moveSpeed * phase.speedMultiplier;

            // Spawnar inimigos da fase
            if (phase.spawnOnPhase != null)
                foreach (var prefab in phase.spawnOnPhase)
                    if (prefab) Instantiate(prefab, transform.position + UnityEngine.Random.insideUnitSphere * 5f, Quaternion.identity);

            // Cinemática de fase
            if (!string.IsNullOrEmpty(phase.cinematicId))
                Lore.CutsceneController.Instance?.PlayCutscene(Lore.CutsceneId.Boss_Malachar_Intro);

            OnBossPhaseChanged?.Invoke(this, index);
            Core.GameEvents.Publish(Core.GameEventType.BossPhaseChanged, (this, index));
        }

        protected override void Die()
        {
            if (_isDefeated) return;
            _isDefeated = true;
            base.Die();
            StartCoroutine(BossDefeatSequence());
        }

        private IEnumerator BossDefeatSequence()
        {
            // Música de derrota
            if (_musicSource && _defeatMusic)
            {
                _musicSource.clip = _defeatMusic;
                _musicSource.Play();
            }

            // Cinemática de derrota
            Lore.CutsceneController.Instance?.PlayCutscene(Lore.CutsceneId.Boss_Malachar_Defeat);
            yield return new WaitForSeconds(3f);

            // Dropar relíquias escondidas pelos sábios
            if (_relicDrops != null)
                foreach (var relic in _relicDrops)
                    Core.GameEvents.Publish(Core.GameEventType.RelicFound, relic);

            OnBossDefeated?.Invoke(this);
            Core.GameEvents.Publish(Core.GameEventType.BossDefeated, this);
        }

        private void OnTriggerEnter(Collider other)
        {
            // Iniciar música do boss quando jogador entra na arena
            if (other.CompareTag("Player") && _musicSource && _bossMusic)
            {
                _musicSource.clip = _bossMusic;
                _musicSource.loop = true;
                _musicSource.Play();
            }
        }
    }
}
