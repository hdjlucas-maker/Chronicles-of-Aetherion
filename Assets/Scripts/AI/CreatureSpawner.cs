using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Aetherion.Core;
using Aetherion.World;

namespace Aetherion.AI
{
    /// <summary>
    /// Manages creature spawning based on biome, time of day, and player proximity.
    /// Uses object pooling for performance.
    /// </summary>
    public class CreatureSpawner : AetherionSystem<CreatureSpawner>
    {
        [Header("Spawn Settings")]
        [SerializeField] private int   _maxCreaturesPerChunk = 8;
        [SerializeField] private float _spawnRadius          = 60f;
        [SerializeField] private float _despawnRadius        = 80f;
        [SerializeField] private float _minSpawnDistFromPlayer = 20f;
        [SerializeField] private float _spawnInterval        = 5f;

        private Transform       _player;
        private BiomeManager    _biomeManager;
        private DayNightCycle   _dayNight;
        private CreatureDatabase _database;

        private readonly List<GameObject> _activeCreatures = new();
        private float _spawnTimer;

        protected override void Awake()
        {
            base.Awake();
        }

        private void Start()
        {
            _biomeManager = ServiceLocator.Get<BiomeManager>();
            _dayNight     = ServiceLocator.Get<DayNightCycle>();
            _database     = ServiceLocator.Get<CreatureDatabase>();

            GameEvents.Subscribe<CreatureDiedEvent>(OnCreatureDied);
        }

        private void OnDestroy()
        {
            GameEvents.Unsubscribe<CreatureDiedEvent>(OnCreatureDied);
        }

        public void SetPlayer(Transform player) => _player = player;

        private void Update()
        {
            if (_player == null) return;

            _spawnTimer += Time.deltaTime;
            if (_spawnTimer >= _spawnInterval)
            {
                _spawnTimer = 0f;
                DespawnDistantCreatures();
                TrySpawnCreatures();
            }
        }

        private void TrySpawnCreatures()
        {
            if (_activeCreatures.Count >= _maxCreaturesPerChunk * 4) return;

            // Pick a random spawn point around the player
            Vector2 randomCircle = UnityEngine.Random.insideUnitCircle.normalized
                * UnityEngine.Random.Range(_minSpawnDistFromPlayer, _spawnRadius);

            Vector3 spawnPos = _player.position + new Vector3(randomCircle.x, 0f, randomCircle.y);

            // Find valid NavMesh position
            if (!NavMesh.SamplePosition(spawnPos, out var hit, 5f, NavMesh.AllAreas))
                return;

            spawnPos = hit.position;

            // Get biome at spawn position
            var biome = _biomeManager?.GetBiome(spawnPos.x, spawnPos.z);
            if (biome == null) return;

            // Pick creature for this biome and time
            bool isNight = _dayNight?.IsNight ?? false;
            string[] candidates = isNight ? biome.NightCreatures : biome.DayCreatures;
            if (candidates == null || candidates.Length == 0) return;

            string creatureId = candidates[UnityEngine.Random.Range(0, candidates.Length)];
            SpawnCreature(creatureId, spawnPos);
        }

        public GameObject SpawnCreature(string creatureId, Vector3 position, int level = -1)
        {
            var data = _database?.GetCreature(creatureId);
            if (data == null) return null;

            var go = ObjectPool.Instance?.Get(data.PrefabId, position, Quaternion.identity);
            if (go == null)
            {
                // Fallback: instantiate directly
                var prefab = Resources.Load<GameObject>($"Creatures/{data.PrefabId}");
                if (prefab == null) return null;
                go = Instantiate(prefab, position, Quaternion.identity);
            }

            var ai = go.GetComponent<CreatureAI>();
            if (ai != null)
            {
                // Set level
                int spawnLevel = level >= 0 ? level
                    : UnityEngine.Random.Range(data.LevelMin, data.LevelMax + 1);
                // ai.SetLevel(spawnLevel); // would be set via reflection or public method
            }

            _activeCreatures.Add(go);

            GameEvents.Publish(new CreatureSpawnedEvent
            {
                CreatureId = creatureId,
                Position   = position
            });

            return go;
        }

        private void DespawnDistantCreatures()
        {
            for (int i = _activeCreatures.Count - 1; i >= 0; i--)
            {
                var creature = _activeCreatures[i];
                if (creature == null)
                {
                    _activeCreatures.RemoveAt(i);
                    continue;
                }

                float dist = Vector3.Distance(_player.position, creature.transform.position);
                if (dist > _despawnRadius)
                {
                    ObjectPool.Instance?.Return(creature);
                    _activeCreatures.RemoveAt(i);
                }
            }
        }

        private void OnCreatureDied(CreatureDiedEvent evt)
        {
            _activeCreatures.RemoveAll(c => c == null);
        }
    }

    /// <summary>
    /// Database of all creature definitions. Loaded from JSON.
    /// </summary>
    public class CreatureDatabase : AetherionSystem<CreatureDatabase>
    {
        private readonly Dictionary<string, CreatureData> _creatures = new();

        protected override void Awake()
        {
            base.Awake();
            LoadCreatures();
        }

        private void LoadCreatures()
        {
            string path = System.IO.Path.Combine(Application.streamingAssetsPath, "Data", "creatures.json");
            if (!System.IO.File.Exists(path)) { Debug.LogWarning("[CreatureDatabase] creatures.json not found."); return; }

            var list = Newtonsoft.Json.JsonConvert.DeserializeObject<List<CreatureData>>(
                System.IO.File.ReadAllText(path));

            foreach (var c in list) _creatures[c.Id] = c;
            Debug.Log($"[CreatureDatabase] Loaded {_creatures.Count} creatures.");
        }

        public CreatureData GetCreature(string id)
            => _creatures.TryGetValue(id, out var c) ? c : null;

        public IEnumerable<CreatureData> AllCreatures => _creatures.Values;
    }

    /// <summary>
    /// Loot system — drops items from a loot table at a world position.
    /// </summary>
    public class LootSystem : AetherionSystem<LootSystem>
    {
        [SerializeField] private GameObject _lootPickupPrefab;

        public void DropLoot(LootEntry[] lootTable, Vector3 position)
        {
            if (lootTable == null) return;

            foreach (var entry in lootTable)
            {
                if (UnityEngine.Random.value > entry.DropChance) continue;

                int qty = UnityEngine.Random.Range(entry.QuantityMin, entry.QuantityMax + 1);
                if (qty <= 0) continue;

                // Spawn pickup
                var pickup = ObjectPool.Instance?.Get("LootPickup",
                    position + UnityEngine.Random.insideUnitSphere * 0.5f,
                    Quaternion.identity);

                if (pickup != null)
                {
                    var lootPickup = pickup.GetComponent<LootPickup>();
                    lootPickup?.Initialize(entry.ItemId, qty);
                }
            }
        }
    }

    /// <summary>
    /// World-space loot pickup that the player can collect.
    /// </summary>
    public class LootPickup : MonoBehaviour, Player.IInteractable
    {
        private string _itemId;
        private int    _quantity;

        public void Initialize(string itemId, int quantity)
        {
            _itemId   = itemId;
            _quantity = quantity;
        }

        public void Interact(GameObject interactor)
        {
            var inventory = ServiceLocator.Get<Inventory.InventorySystem>();
            if (inventory != null && inventory.AddItem(_itemId, _quantity))
            {
                GameEvents.Publish(new ItemPickedUpEvent { ItemId = _itemId, Quantity = _quantity });
                ObjectPool.Instance?.Return(gameObject);
            }
        }

        public string GetInteractPrompt() => $"Pick up {_itemId} x{_quantity}";
    }
}
