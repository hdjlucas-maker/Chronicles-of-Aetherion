using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.AI
{
    /// <summary>
    /// Generic hierarchical state machine for creature AI.
    /// States are classes that implement IAIState.
    /// </summary>
    public class AIStateMachine
    {
        private IAIState _currentState;
        private IAIState _previousState;
        private readonly Dictionary<Type, IAIState> _states = new();
        private readonly CreatureAI _owner;

        public IAIState CurrentState => _currentState;
        public string   CurrentStateName => _currentState?.GetType().Name ?? "None";

        public AIStateMachine(CreatureAI owner)
        {
            _owner = owner;
        }

        public void AddState(IAIState state)
        {
            _states[state.GetType()] = state;
        }

        public void SetState<T>() where T : IAIState
        {
            var type = typeof(T);
            if (!_states.TryGetValue(type, out var newState))
            {
                Debug.LogError($"[AIStateMachine] State {type.Name} not registered.");
                return;
            }

            if (_currentState == newState) return;

            _currentState?.OnExit(_owner);
            _previousState = _currentState;
            _currentState  = newState;
            _currentState.OnEnter(_owner);
        }

        public void SetState(Type stateType)
        {
            if (!_states.TryGetValue(stateType, out var newState)) return;
            if (_currentState == newState) return;

            _currentState?.OnExit(_owner);
            _previousState = _currentState;
            _currentState  = newState;
            _currentState.OnEnter(_owner);
        }

        public void RevertToPrevious()
        {
            if (_previousState != null)
                SetState(_previousState.GetType());
        }

        public void Update()
        {
            _currentState?.OnUpdate(_owner);
        }

        public bool IsInState<T>() where T : IAIState
            => _currentState is T;
    }

    /// <summary>
    /// Interface all AI states must implement.
    /// </summary>
    public interface IAIState
    {
        void OnEnter(CreatureAI ai);
        void OnUpdate(CreatureAI ai);
        void OnExit(CreatureAI ai);
    }

    // ─── Concrete States ──────────────────────────────────────────────────────

    public class IdleState : IAIState
    {
        private float _idleTimer;
        private float _idleDuration;

        public void OnEnter(CreatureAI ai)
        {
            ai.StopMovement();
            _idleDuration = UnityEngine.Random.Range(2f, 6f);
            _idleTimer    = 0f;
            ai.Animator?.SetBool("IsMoving", false);
        }

        public void OnUpdate(CreatureAI ai)
        {
            _idleTimer += Time.deltaTime;

            // Check for threats
            if (ai.DetectThreat(out var threat))
            {
                ai.SetTarget(threat);
                ai.StateMachine.SetState<AlertState>();
                return;
            }

            // Transition to patrol after idle
            if (_idleTimer >= _idleDuration)
                ai.StateMachine.SetState<PatrolState>();
        }

        public void OnExit(CreatureAI ai) { }
    }

    public class PatrolState : IAIState
    {
        private Vector3 _destination;
        private bool    _hasDestination;

        public void OnEnter(CreatureAI ai)
        {
            _hasDestination = false;
            ai.Animator?.SetBool("IsMoving", true);
        }

        public void OnUpdate(CreatureAI ai)
        {
            // Check for threats
            if (ai.DetectThreat(out var threat))
            {
                ai.SetTarget(threat);
                ai.StateMachine.SetState<AlertState>();
                return;
            }

            // Pick new patrol point
            if (!_hasDestination || ai.ReachedDestination())
            {
                _destination    = ai.GetRandomPatrolPoint();
                _hasDestination = true;
                ai.MoveTo(_destination);
            }
        }

        public void OnExit(CreatureAI ai) { }
    }

    public class AlertState : IAIState
    {
        private float _alertTimer;

        public void OnEnter(CreatureAI ai)
        {
            _alertTimer = 0f;
            ai.StopMovement();
            ai.PlaySound(ai.Data?.AggroSound);
            ai.Animator?.SetTrigger("Alert");

            // Alert pack members
            if (ai.Data != null && ai.Data.IsPack)
                ai.AlertNearbyAllies();
        }

        public void OnUpdate(CreatureAI ai)
        {
            _alertTimer += Time.deltaTime;

            if (ai.Target == null || !ai.Target.activeInHierarchy)
            {
                ai.StateMachine.SetState<IdleState>();
                return;
            }

            if (_alertTimer > 0.5f)
            {
                if (ai.Data != null && ai.Data.IsAggressive)
                    ai.StateMachine.SetState<ChaseState>();
                else
                    ai.StateMachine.SetState<FleeState>();
            }
        }

        public void OnExit(CreatureAI ai) { }
    }

    public class ChaseState : IAIState
    {
        private float _lostTargetTimer;
        private const float LOST_TARGET_TIMEOUT = 5f;

        public void OnEnter(CreatureAI ai)
        {
            _lostTargetTimer = 0f;
            ai.Animator?.SetBool("IsMoving", true);
        }

        public void OnUpdate(CreatureAI ai)
        {
            if (ai.Target == null)
            {
                ai.StateMachine.SetState<IdleState>();
                return;
            }

            float dist = Vector3.Distance(ai.transform.position, ai.Target.transform.position);

            // In attack range
            if (dist <= ai.AttackRange)
            {
                ai.StateMachine.SetState<AttackState>();
                return;
            }

            // Lost target
            if (dist > ai.Data?.DetectionRange * 2f)
            {
                _lostTargetTimer += Time.deltaTime;
                if (_lostTargetTimer >= LOST_TARGET_TIMEOUT)
                {
                    ai.SetTarget(null);
                    ai.StateMachine.SetState<PatrolState>();
                    return;
                }
            }
            else
            {
                _lostTargetTimer = 0f;
            }

            // Check flee condition
            if (ai.ShouldFlee())
            {
                ai.StateMachine.SetState<FleeState>();
                return;
            }

            ai.MoveTo(ai.Target.transform.position);
        }

        public void OnExit(CreatureAI ai) { }
    }

    public class AttackState : IAIState
    {
        private float _attackTimer;

        public void OnEnter(CreatureAI ai)
        {
            _attackTimer = 0f;
            ai.StopMovement();
            ai.FaceTarget();
        }

        public void OnUpdate(CreatureAI ai)
        {
            if (ai.Target == null)
            {
                ai.StateMachine.SetState<IdleState>();
                return;
            }

            float dist = Vector3.Distance(ai.transform.position, ai.Target.transform.position);

            // Target moved out of range
            if (dist > ai.AttackRange * 1.2f)
            {
                ai.StateMachine.SetState<ChaseState>();
                return;
            }

            if (ai.ShouldFlee())
            {
                ai.StateMachine.SetState<FleeState>();
                return;
            }

            ai.FaceTarget();
            _attackTimer += Time.deltaTime;

            if (_attackTimer >= ai.AttackCooldown)
            {
                ai.PerformAttack();
                _attackTimer = 0f;
            }
        }

        public void OnExit(CreatureAI ai) { }
    }

    public class FleeState : IAIState
    {
        private Vector3 _fleeTarget;
        private float   _fleeTimer;

        public void OnEnter(CreatureAI ai)
        {
            _fleeTimer = 0f;
            if (ai.Target != null)
            {
                Vector3 awayDir = (ai.transform.position - ai.Target.transform.position).normalized;
                _fleeTarget = ai.transform.position + awayDir * 20f;
            }
            ai.Animator?.SetBool("IsMoving", true);
        }

        public void OnUpdate(CreatureAI ai)
        {
            _fleeTimer += Time.deltaTime;
            ai.MoveTo(_fleeTarget);

            if (_fleeTimer > 8f || ai.ReachedDestination())
                ai.StateMachine.SetState<IdleState>();
        }

        public void OnExit(CreatureAI ai) { }
    }

    public class DeadState : IAIState
    {
        public void OnEnter(CreatureAI ai)
        {
            ai.StopMovement();
            ai.Animator?.SetTrigger("Die");
            ai.OnDeath();
        }

        public void OnUpdate(CreatureAI ai) { }
        public void OnExit(CreatureAI ai) { }
    }
}
