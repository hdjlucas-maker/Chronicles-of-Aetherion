// Chronicles of Aetherion — NPCBrain.cs
// IA de NPC com rotina, memória, emoções e diálogos sobre a lore oficial
// Criado por Lucas.dev | https://lucascorrea-portfolio.vercel.app/

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Aetherion.NPCs
{
    public enum NPCEmotion { Neutral, Happy, Sad, Afraid, Angry, Hopeful, Desperate }
    public enum NPCScheduleActivity { Sleep, Eat, Work, Wander, Trade, Pray, Guard, Flee }

    [Serializable]
    public class NPCMemory
    {
        public string id, description;
        public float  timestamp;
        public float  emotionalImpact; // -1 negativo, +1 positivo
    }

    [Serializable]
    public class NPCData
    {
        public string       id, name, profession, faction, homeId;
        public int          age;
        public string[]     familyIds;
        public float        relationshipWithPlayer; // -100 a 100
        public NPCEmotion   currentEmotion;
        public List<NPCMemory> memories = new();
    }

    [RequireComponent(typeof(NavMeshAgent))]
    public class NPCBrain : MonoBehaviour
    {
        [SerializeField] private NPCData    _data;
        [SerializeField] private Transform[] _scheduleLocations;

        private NavMeshAgent         _agent;
        private Animator             _animator;
        private NPCScheduleActivity  _currentActivity;
        private float                _activityTimer;
        private const float          ACTIVITY_DURATION = 120f;

        public NPCData    Data           => _data;
        public NPCEmotion CurrentEmotion => _data.currentEmotion;

        // Diálogos sobre a lore oficial de "Crônicas do Reino das Sombras"
        private static readonly Dictionary<string, string[]> LORE_DIALOGUES = new()
        {
            ["afraid"] = new[]
            {
                "O Senhor das Trevas destruiu tudo. Não há esperança.",
                "Os heróis partiram e nunca voltaram. Você é diferente?",
                "Fuja daqui. As criaturas atacam à noite.",
                "Meu pai viu a fortaleza cair. Em um único dia.",
                "Os orcs eram diferentes — maiores, mais ferozes. Algo os controla."
            },
            ["hopeful"] = new[]
            {
                "Dizem que as relíquias dos sábios ainda existem. Talvez você possa encontrá-las.",
                "Os dragões não eram maus. Algo os corrompeu. Talvez possam ser salvos.",
                "Meu avô viu os reinos em paz. Quero acreditar que isso pode voltar.",
                "Você parece diferente dos outros aventureiros. Talvez você consiga.",
                "A Espada da Aurora existe. Eu sei que existe. Minha avó a viu."
            },
            ["neutral"] = new[]
            {
                "Cuidado com as cavernas ao norte. Algo se move lá dentro.",
                "O mercador passou por aqui ontem. Disse que viu ruínas ao leste.",
                "Não confie em estranhos. Mas você parece diferente.",
                "Os livros do Codex estão espalhados pelo mundo. Encontre-os.",
                "Cada castelo guarda um segredo. Cada caverna esconde um perigo."
            },
            ["angry"] = new[]
            {
                "Onde estavam os heróis quando precisávamos deles?",
                "Os reis nos abandonaram. Agora estamos sozinhos.",
                "Não me fale de esperança. Já perdi tudo."
            },
            ["desperate"] = new[]
            {
                "Não há mais nada. O Senhor das Trevas venceu.",
                "Minha família... todos se foram.",
                "Se você encontrar as relíquias, por favor... salve o que sobrou."
            }
        };

        private void Awake()
        {
            _agent    = GetComponent<NavMeshAgent>();
            _animator = GetComponent<Animator>();
            Core.GameEvents.Subscribe(Core.GameEventType.WeatherChanged,  OnWeatherChanged);
            Core.GameEvents.Subscribe(Core.GameEventType.NightStarted,    OnNightStarted);
            Core.GameEvents.Subscribe(Core.GameEventType.BossDefeated,    OnBossDefeated);
        }

        private void OnDestroy()
        {
            Core.GameEvents.Unsubscribe(Core.GameEventType.WeatherChanged, OnWeatherChanged);
            Core.GameEvents.Unsubscribe(Core.GameEventType.NightStarted,   OnNightStarted);
            Core.GameEvents.Unsubscribe(Core.GameEventType.BossDefeated,   OnBossDefeated);
        }

        private void Update()
        {
            _activityTimer += Time.deltaTime;
            if (_activityTimer >= ACTIVITY_DURATION) { _activityTimer = 0f; UpdateSchedule(); }
            ExecuteActivity();
        }

        private void UpdateSchedule()
        {
            float hour = Weather.DayNightCycle.Instance?.CurrentHour ?? 12f;
            _currentActivity = hour switch
            {
                < 6f  => NPCScheduleActivity.Sleep,
                < 8f  => NPCScheduleActivity.Eat,
                < 12f => NPCScheduleActivity.Work,
                < 13f => NPCScheduleActivity.Eat,
                < 18f => NPCScheduleActivity.Work,
                < 20f => NPCScheduleActivity.Wander,
                < 22f => NPCScheduleActivity.Trade,
                _     => NPCScheduleActivity.Sleep
            };
        }

        private void ExecuteActivity()
        {
            if (_scheduleLocations == null || _scheduleLocations.Length == 0) return;
            int locIdx = (int)_currentActivity % _scheduleLocations.Length;
            if (_agent.isActiveAndEnabled && _scheduleLocations[locIdx] != null)
                _agent.SetDestination(_scheduleLocations[locIdx].position);
            _animator?.SetFloat("Speed", _agent.velocity.magnitude);
        }

        public void AddMemory(string id, string desc, float impact)
        {
            _data.memories.Add(new NPCMemory { id = id, description = desc, timestamp = Time.time, emotionalImpact = impact });
            if (_data.memories.Count > 20) _data.memories.RemoveAt(0); // Limite de memória
            UpdateEmotion();
        }

        private void UpdateEmotion()
        {
            float total = 0f;
            foreach (var m in _data.memories) total += m.emotionalImpact;
            float avg = _data.memories.Count > 0 ? total / _data.memories.Count : 0f;
            _data.currentEmotion = avg switch
            {
                > 0.5f  => NPCEmotion.Happy,
                > 0.1f  => NPCEmotion.Hopeful,
                < -0.7f => NPCEmotion.Desperate,
                < -0.4f => NPCEmotion.Afraid,
                < -0.1f => NPCEmotion.Sad,
                _       => NPCEmotion.Neutral
            };
        }

        public string GetDialogue()
        {
            string key = _data.currentEmotion switch
            {
                NPCEmotion.Afraid or NPCEmotion.Desperate => "afraid",
                NPCEmotion.Happy  or NPCEmotion.Hopeful   => "hopeful",
                NPCEmotion.Angry                          => "angry",
                NPCEmotion.Desperate                      => "desperate",
                _                                         => "neutral"
            };
            var lines = LORE_DIALOGUES.TryGetValue(key, out var l) ? l : LORE_DIALOGUES["neutral"];
            return lines[UnityEngine.Random.Range(0, lines.Length)];
        }

        public void ModifyRelationship(float delta)
        {
            _data.relationshipWithPlayer = Mathf.Clamp(_data.relationshipWithPlayer + delta, -100f, 100f);
            Core.GameEvents.Publish(Core.GameEventType.NPCRelationshipChanged, _data);
        }

        // ── Listeners ────────────────────────────────────────────────────────

        private void OnWeatherChanged(object data)
        {
            if (data is Weather.WeatherType wt && wt == Weather.WeatherType.CorruptionStorm)
                AddMemory("corruption_storm", "Uma tempestade de corrupção passou por aqui.", -0.5f);
        }

        private void OnNightStarted(object data)
        {
            if (_currentActivity != NPCScheduleActivity.Guard)
                _currentActivity = NPCScheduleActivity.Sleep;
        }

        private void OnBossDefeated(object data)
        {
            // NPCs ficam mais esperançosos quando um chefe é derrotado
            AddMemory("boss_defeated", "Ouvi dizer que um herói derrotou uma das criaturas do Senhor das Trevas!", 0.6f);
        }
    }
}
