using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using Aetherion.Core;

namespace Aetherion.NPC
{
    /// <summary>
    /// NPC Brain: drives daily schedule, memory, relationships, dialogue, and trade.
    /// Each NPC has a name, family, profession, home, and emotional state.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Animator))]
    public class NPCBrain : MonoBehaviour, Player.IInteractable
    {
        // ─── Identity ─────────────────────────────────────────────────────────
        [Header("Identity")]
        [SerializeField] private string _npcId;
        [SerializeField] private string _npcName;
        [SerializeField] private string _profession;
        [SerializeField] private string _familyId;
        [SerializeField] private Vector3 _homePosition;

        public string NpcId     => _npcId;
        public string NpcName   => _npcName;
        public string Profession => _profession;

        // ─── Emotional State ──────────────────────────────────────────────────
        [Header("Emotions")]
        [SerializeField] private float _happiness  = 0.7f; // 0-1
        [SerializeField] private float _fear       = 0f;
        [SerializeField] private float _anger      = 0f;
        [SerializeField] private float _trust      = 0.5f; // trust toward player

        public float Happiness => _happiness;
        public float Fear      => _fear;
        public float Anger     => _anger;
        public float Trust     => _trust;

        // ─── Components ───────────────────────────────────────────────────────
        private NavMeshAgent  _agent;
        private Animator      _animator;
        private NPCSchedule   _schedule;
        private NPCMemory     _memory;
        private NPCRelationship _relationship;
        private DialogueSystem _dialogue;
        private TradeSystem   _trade;

        // ─── State ────────────────────────────────────────────────────────────
        private NPCState _currentState = NPCState.Idle;
        private bool     _isInteracting;

        public enum NPCState { Idle, Walking, Working, Sleeping, Talking, Trading, Fleeing, Dead }

        // ─── Init ─────────────────────────────────────────────────────────────
        private void Awake()
        {
            _agent        = GetComponent<NavMeshAgent>();
            _animator     = GetComponent<Animator>();
            _schedule     = GetComponent<NPCSchedule>();
            _memory       = GetComponent<NPCMemory>();
            _relationship = GetComponent<NPCRelationship>();
            _dialogue     = ServiceLocator.Get<DialogueSystem>();
            _trade        = GetComponent<TradeSystem>();
        }

        private void Start()
        {
            _homePosition = transform.position;
            StartCoroutine(BehaviourLoop());
        }

        // ─── Behaviour Loop ───────────────────────────────────────────────────
        private IEnumerator BehaviourLoop()
        {
            while (true)
            {
                if (!_isInteracting)
                {
                    var activity = _schedule?.GetCurrentActivity();
                    ExecuteActivity(activity);
                }

                // Update emotions
                UpdateEmotions();

                yield return new WaitForSeconds(1f);
            }
        }

        private void ExecuteActivity(ScheduleActivity activity)
        {
            if (activity == null)
            {
                GoHome();
                return;
            }

            switch (activity.Type)
            {
                case ActivityType.Work:
                    MoveTo(activity.Location);
                    SetState(NPCState.Working);
                    _animator?.SetBool("IsWorking", true);
                    break;

                case ActivityType.Sleep:
                    MoveTo(_homePosition);
                    SetState(NPCState.Sleeping);
                    _animator?.SetBool("IsSleeping", true);
                    break;

                case ActivityType.Wander:
                    Vector3 wanderTarget = _homePosition + UnityEngine.Random.insideUnitSphere * 10f;
                    wanderTarget.y = _homePosition.y;
                    MoveTo(wanderTarget);
                    SetState(NPCState.Walking);
                    break;

                case ActivityType.Socialize:
                    // Find nearby NPC to talk to
                    var nearby = FindNearbyNPC();
                    if (nearby != null)
                        MoveTo(nearby.transform.position);
                    break;

                case ActivityType.Trade:
                    MoveTo(activity.Location);
                    SetState(NPCState.Working);
                    break;
            }
        }

        private void GoHome()
        {
            MoveTo(_homePosition);
            SetState(NPCState.Walking);
        }

        private void MoveTo(Vector3 destination)
        {
            if (_agent.isOnNavMesh)
            {
                _agent.SetDestination(destination);
                _animator?.SetBool("IsMoving", true);
            }
        }

        private void UpdateEmotions()
        {
            // Happiness decays toward neutral
            _happiness = Mathf.Lerp(_happiness, 0.5f, 0.001f);
            _fear      = Mathf.Lerp(_fear, 0f, 0.005f);
            _anger     = Mathf.Lerp(_anger, 0f, 0.003f);

            // Happiness affects behaviour
            if (_happiness < 0.2f)
                _anger = Mathf.Min(1f, _anger + 0.01f);
        }

        private void SetState(NPCState state)
        {
            _currentState = state;
        }

        private NPCBrain FindNearbyNPC()
        {
            var hits = Physics.OverlapSphere(transform.position, 15f, LayerMask.GetMask("NPC"));
            foreach (var hit in hits)
            {
                var npc = hit.GetComponent<NPCBrain>();
                if (npc != null && npc != this) return npc;
            }
            return null;
        }

        // ─── IInteractable ────────────────────────────────────────────────────
        public void Interact(GameObject interactor)
        {
            if (_isInteracting) return;
            _isInteracting = true;

            // Record memory of interaction
            _memory?.RecordEvent($"Talked to player at {System.DateTime.Now}");

            // Update relationship
            _relationship?.ModifyRelationship(interactor, 1f);

            // Start dialogue
            _dialogue?.StartDialogue(_npcId, interactor, OnDialogueEnd);

            GameEvents.Publish(new DialogueStartedEvent { NpcId = _npcId });
        }

        public string GetInteractPrompt()
        {
            return _trust > 0.7f ? $"Talk to {_npcName}" : $"Approach {_npcName}";
        }

        private void OnDialogueEnd()
        {
            _isInteracting = false;
            GameEvents.Publish(new DialogueEndedEvent { NpcId = _npcId });
        }

        // ─── Reactions ────────────────────────────────────────────────────────
        public void OnWitnessedCrime(GameObject criminal)
        {
            _fear  = Mathf.Min(1f, _fear + 0.5f);
            _anger = Mathf.Min(1f, _anger + 0.3f);
            _memory?.RecordEvent($"Witnessed crime by {criminal.name}");
        }

        public void OnGiftReceived(string itemId, float value)
        {
            float happinessGain = Mathf.Clamp01(value / 100f);
            _happiness = Mathf.Min(1f, _happiness + happinessGain);
            _trust     = Mathf.Min(1f, _trust + happinessGain * 0.5f);
        }

        public void OnAttacked(GameObject attacker)
        {
            _fear  = 1f;
            _anger = 1f;
            SetState(NPCState.Fleeing);
            _memory?.RecordEvent($"Attacked by {attacker.name}");
        }

        // ─── World Simulation (offline) ───────────────────────────────────────
        public void SimulateOfflineTime(float hours)
        {
            // NPCs continue their lives while player is offline
            _schedule?.AdvanceTime(hours);
            _memory?.PruneOldMemories();

            // Random events
            if (UnityEngine.Random.value < 0.1f * hours)
                _happiness = Mathf.Clamp01(_happiness + UnityEngine.Random.Range(-0.1f, 0.1f));
        }
    }
}
