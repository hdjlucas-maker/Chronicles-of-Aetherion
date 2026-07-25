using System;
using System.Collections;
using UnityEngine;
using Aetherion.Core;
using Aetherion.Combat;

namespace Aetherion.Traps
{
    public enum TrapType
    {
        FalseFloor, Arrow, Spike, RollingBoulder, Lava, Poison,
        HiddenDoor, Maze, Lever, SecretRoom, Explosion, Freeze, Lightning
    }

    [Serializable]
    public class TrapData
    {
        public string   Id;
        public string   Name;
        public TrapType Type;
        public float    Damage;
        public DamageType DamageType;
        public float    TriggerRadius;
        public float    Cooldown;
        public bool     IsReusable;
        public bool     IsVisible;
        public string   TriggerSound;
        public string   EffectId;
        public StatusEffectType? AppliedEffect;
        public float    EffectDuration;
    }

    /// <summary>
    /// Trap system: handles all trap types in dungeons and ruins.
    /// Traps can be detected (Perception), disarmed (Dexterity), or triggered.
    /// </summary>
    public class TrapController : MonoBehaviour
    {
        [Header("Trap")]
        [SerializeField] private TrapData _trapData;
        [SerializeField] private bool     _isArmed = true;
        [SerializeField] private bool     _isDetected = false;

        private float _lastTriggerTime;
        private CombatSystem _combatSystem;

        private void Start()
        {
            _combatSystem = ServiceLocator.Get<CombatSystem>();

            // Hide trap visually if not detected
            if (!_isDetected && !_trapData.IsVisible)
                SetVisibility(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_isArmed) return;
            if (Time.time - _lastTriggerTime < _trapData.Cooldown) return;

            // Only trigger on player/creature
            if (!other.CompareTag("Player") && !other.CompareTag("Creature")) return;

            TriggerTrap(other.gameObject);
        }

        private void TriggerTrap(GameObject target)
        {
            _lastTriggerTime = Time.time;

            ServiceLocator.Get<Audio.AudioManager>()?.PlaySFX(_trapData.TriggerSound, transform.position);

            if (!string.IsNullOrEmpty(_trapData.EffectId))
                ObjectPool.Instance?.Get(_trapData.EffectId, transform.position);

            switch (_trapData.Type)
            {
                case TrapType.FalseFloor:
                    StartCoroutine(FalseFloorTrap(target));
                    break;

                case TrapType.Arrow:
                    FireArrows(target);
                    break;

                case TrapType.Spike:
                    DealTrapDamage(target);
                    break;

                case TrapType.RollingBoulder:
                    StartCoroutine(RollBoulder());
                    break;

                case TrapType.Lava:
                    StartCoroutine(LavaFlood());
                    break;

                case TrapType.Poison:
                    DealTrapDamage(target);
                    if (_trapData.AppliedEffect.HasValue)
                        _combatSystem?.ApplyStatusEffect(target, _trapData.AppliedEffect.Value,
                            _trapData.EffectDuration, 5f, gameObject);
                    break;

                case TrapType.Explosion:
                    _combatSystem?.DealAreaDamage(transform.position, 5f, _trapData.Damage,
                        DamageType.Fire, gameObject, LayerMask.GetMask("Player", "Creature"));
                    break;

                case TrapType.Freeze:
                    DealTrapDamage(target);
                    _combatSystem?.ApplyStatusEffect(target, StatusEffectType.Frozen, 3f, 1f, gameObject);
                    break;
            }

            if (!_trapData.IsReusable)
                _isArmed = false;
        }

        private void DealTrapDamage(GameObject target)
        {
            _combatSystem?.DealDamage(gameObject, target, _trapData.Damage, _trapData.DamageType, false);
        }

        private IEnumerator FalseFloorTrap(GameObject target)
        {
            // Collapse the floor
            var rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = false;
            DealTrapDamage(target);
            yield return new WaitForSeconds(3f);
            // Reset
            if (rb != null) rb.isKinematic = true;
            transform.localPosition = Vector3.zero;
        }

        private void FireArrows(GameObject target)
        {
            // Spawn arrow projectiles toward target
            for (int i = 0; i < 3; i++)
            {
                Vector3 dir = (target.transform.position - transform.position).normalized;
                dir += UnityEngine.Random.insideUnitSphere * 0.1f;
                var arrow = ObjectPool.Instance?.Get("TrapArrow", transform.position, Quaternion.LookRotation(dir));
                if (arrow != null)
                {
                    var proj = arrow.GetComponent<Rigidbody>();
                    proj?.AddForce(dir * 20f, ForceMode.VelocityChange);
                }
            }
        }

        private IEnumerator RollBoulder()
        {
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.AddForce(transform.forward * 15f, ForceMode.VelocityChange);
            }
            yield return new WaitForSeconds(5f);
            if (rb != null) rb.isKinematic = true;
        }

        private IEnumerator LavaFlood()
        {
            // Gradually fill area with lava blocks
            var voxelEngine = ServiceLocator.Get<Voxel.VoxelEngine>();
            var lavaId = ServiceLocator.Get<Voxel.BlockRegistry>()?.GetByName("Lava").Id ?? 0;

            for (int x = -3; x <= 3; x++)
            for (int z = -3; z <= 3; z++)
            {
                voxelEngine?.SetBlock(transform.position + new Vector3(x, 0, z), lavaId);
                yield return new WaitForSeconds(0.1f);
            }
        }

        // ─── Detection / Disarm ───────────────────────────────────────────────
        public bool TryDetect(float perceptionScore)
        {
            float detectChance = perceptionScore / 100f;
            if (UnityEngine.Random.value < detectChance)
            {
                _isDetected = true;
                SetVisibility(true);
                return true;
            }
            return false;
        }

        public bool TryDisarm(float dexterityScore)
        {
            if (!_isDetected) return false;
            float disarmChance = dexterityScore / 100f;
            if (UnityEngine.Random.value < disarmChance)
            {
                _isArmed = false;
                return true;
            }
            return false;
        }

        private void SetVisibility(bool visible)
        {
            var renderers = GetComponentsInChildren<Renderer>();
            foreach (var r in renderers) r.enabled = visible;
        }
    }
}
