using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.Boss
{
    public enum ArenaHazardType { LavaPool, PoisonGas, SpikeTrap, FallingRocks, LightningStrike, CorruptionZone }

    [Serializable]
    public class ArenaHazard
    {
        public string hazardId;
        public ArenaHazardType type;
        public Transform spawnPoint;
        public float damage;
        public float radius;
        public float duration;
        public float activationDelay;
        public bool isActive;
        public GameObject hazardPrefab;
    }

    [Serializable]
    public class DestructiblePillar
    {
        public string pillarId;
        public GameObject pillarObject;
        public float health;
        public float maxHealth;
        public bool isDestroyed;
        public bool provideCover;
    }

    public class BossArena : MonoBehaviour
    {
        public static BossArena Instance { get; private set; }

        [Header("Arena Settings")]
        [SerializeField] private string _arenaName;
        [SerializeField] private float _arenaRadius = 30f;
        [SerializeField] private bool _isSealed;

        [Header("Hazards")]
        [SerializeField] private List<ArenaHazard> _hazards = new();
        [SerializeField] private float _hazardActivationInterval = 15f;

        [Header("Pillars")]
        [SerializeField] private List<DestructiblePillar> _pillars = new();

        [Header("Add Spawns")]
        [SerializeField] private List<Transform> _addSpawnPoints = new();
        [SerializeField] private List<GameObject> _addPrefabs = new();

        [Header("Boundaries")]
        [SerializeField] private Collider _arenaBoundary;

        private float _hazardTimer;
        private List<GameObject> _spawnedAdds = new();

        public event Action<ArenaHazard> OnHazardActivated;
        public event Action<DestructiblePillar> OnPillarDestroyed;
        public event Action<int> OnAddsSpawned;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Update()
        {
            if (!_isSealed) return;
            _hazardTimer += Time.deltaTime;
            if (_hazardTimer >= _hazardActivationInterval)
            {
                _hazardTimer = 0f;
                ActivateRandomHazard();
            }
        }

        // ─── Arena Control ───────────────────────────────────────────────────

        public void SealArena()
        {
            _isSealed = true;
            if (_arenaBoundary != null) _arenaBoundary.enabled = true;
            Debug.Log($"[BossArena] {_arenaName} sealed!");
        }

        public void UnsealArena()
        {
            _isSealed = false;
            if (_arenaBoundary != null) _arenaBoundary.enabled = false;
            ClearAllAdds();
            DeactivateAllHazards();
        }

        // ─── Hazards ─────────────────────────────────────────────────────────

        private void ActivateRandomHazard()
        {
            var inactive = _hazards.FindAll(h => !h.isActive);
            if (inactive.Count == 0) return;
            var hazard = inactive[UnityEngine.Random.Range(0, inactive.Count)];
            StartCoroutine(ActivateHazard(hazard));
        }

        private IEnumerator ActivateHazard(ArenaHazard hazard)
        {
            yield return new WaitForSeconds(hazard.activationDelay);
            hazard.isActive = true;

            // Spawn visual warning
            if (hazard.spawnPoint != null)
            {
                // In real implementation: spawn warning indicator prefab
                Debug.Log($"[BossArena] Hazard activated: {hazard.type} at {hazard.spawnPoint.position}");
            }

            OnHazardActivated?.Invoke(hazard);

            // Apply damage to player if in range
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null && hazard.spawnPoint != null)
            {
                float dist = Vector3.Distance(player.transform.position, hazard.spawnPoint.position);
                if (dist <= hazard.radius)
                {
                    var playerStats = player.GetComponent<Aetherion.Player.PlayerStats>();
                    playerStats?.TakeDamage(hazard.damage, hazard.type.ToString());
                }
            }

            yield return new WaitForSeconds(hazard.duration);
            hazard.isActive = false;
        }

        public void ActivateHazardById(string hazardId)
        {
            var hazard = _hazards.Find(h => h.hazardId == hazardId);
            if (hazard != null && !hazard.isActive)
                StartCoroutine(ActivateHazard(hazard));
        }

        private void DeactivateAllHazards()
        {
            foreach (var h in _hazards) h.isActive = false;
        }

        // ─── Pillars ─────────────────────────────────────────────────────────

        public void DamagePillar(string pillarId, float damage)
        {
            var pillar = _pillars.Find(p => p.pillarId == pillarId);
            if (pillar == null || pillar.isDestroyed) return;

            pillar.health -= damage;
            if (pillar.health <= 0f)
            {
                pillar.isDestroyed = true;
                if (pillar.pillarObject != null)
                    pillar.pillarObject.SetActive(false);
                OnPillarDestroyed?.Invoke(pillar);
                Debug.Log($"[BossArena] Pillar {pillarId} destroyed!");
            }
        }

        public bool IsPillarIntact(string pillarId)
        {
            var pillar = _pillars.Find(p => p.pillarId == pillarId);
            return pillar != null && !pillar.isDestroyed;
        }

        // ─── Add Spawns ──────────────────────────────────────────────────────

        public void SpawnAdds(string[] prefabNames, int count)
        {
            if (_addSpawnPoints.Count == 0) return;

            int spawned = 0;
            for (int i = 0; i < count; i++)
            {
                var spawnPoint = _addSpawnPoints[i % _addSpawnPoints.Count];
                GameObject prefab = GetAddPrefab(prefabNames);
                if (prefab == null) continue;

                var add = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);
                _spawnedAdds.Add(add);
                spawned++;
            }

            OnAddsSpawned?.Invoke(spawned);
            Debug.Log($"[BossArena] Spawned {spawned} adds");
        }

        private GameObject GetAddPrefab(string[] names)
        {
            if (names == null || names.Length == 0) return _addPrefabs.Count > 0 ? _addPrefabs[0] : null;
            // In real implementation: look up by name from Resources or Addressables
            return _addPrefabs.Count > 0 ? _addPrefabs[UnityEngine.Random.Range(0, _addPrefabs.Count)] : null;
        }

        public void ClearAllAdds()
        {
            foreach (var add in _spawnedAdds)
                if (add != null) Destroy(add);
            _spawnedAdds.Clear();
        }

        // ─── Boundary ────────────────────────────────────────────────────────

        public bool IsInsideArena(Vector3 position)
        {
            return Vector3.Distance(position, transform.position) <= _arenaRadius;
        }

        private void OnTriggerExit(Collider other)
        {
            if (!_isSealed) return;
            if (other.CompareTag("Player"))
            {
                // Push player back inside
                Vector3 dir = (transform.position - other.transform.position).normalized;
                other.transform.position = transform.position + dir * (_arenaRadius - 1f);
                Debug.Log("[BossArena] Player pushed back inside arena");
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, _arenaRadius);
        }
    }
}
