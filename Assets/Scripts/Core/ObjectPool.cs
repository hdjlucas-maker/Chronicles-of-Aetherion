using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.Core
{
    /// <summary>
    /// Generic object pool for GameObjects. Reduces GC pressure on mobile.
    /// </summary>
    public class ObjectPool : Singleton<ObjectPool>
    {
        [Serializable]
        public class PoolConfig
        {
            public string Key;
            public GameObject Prefab;
            public int InitialSize = 10;
            public int MaxSize = 100;
            public bool AutoExpand = true;
        }

        [SerializeField] private List<PoolConfig> _preWarmConfigs = new List<PoolConfig>();

        private readonly Dictionary<string, Queue<GameObject>> _pools
            = new Dictionary<string, Queue<GameObject>>();
        private readonly Dictionary<string, PoolConfig> _configs
            = new Dictionary<string, PoolConfig>();
        private readonly Dictionary<GameObject, string> _activeObjects
            = new Dictionary<GameObject, string>();

        private Transform _poolRoot;

        protected override void Awake()
        {
            base.Awake();
            _poolRoot = new GameObject("[PoolRoot]").transform;
            _poolRoot.SetParent(transform);

            foreach (var cfg in _preWarmConfigs)
                PreWarm(cfg);
        }

        // ─── Registration ─────────────────────────────────────────────────────
        public void Register(string key, GameObject prefab, int initialSize = 10, int maxSize = 100)
        {
            if (_configs.ContainsKey(key)) return;

            var cfg = new PoolConfig
            {
                Key = key,
                Prefab = prefab,
                InitialSize = initialSize,
                MaxSize = maxSize,
                AutoExpand = true
            };
            PreWarm(cfg);
        }

        private void PreWarm(PoolConfig cfg)
        {
            _configs[cfg.Key] = cfg;
            if (!_pools.ContainsKey(cfg.Key))
                _pools[cfg.Key] = new Queue<GameObject>();

            for (int i = 0; i < cfg.InitialSize; i++)
                _pools[cfg.Key].Enqueue(CreateInstance(cfg));
        }

        // ─── Get / Return ─────────────────────────────────────────────────────
        public GameObject Get(string key, Vector3 position = default, Quaternion rotation = default)
        {
            if (!_pools.TryGetValue(key, out var pool))
            {
                Debug.LogError($"[ObjectPool] Pool '{key}' not registered.");
                return null;
            }

            GameObject obj;
            if (pool.Count > 0)
            {
                obj = pool.Dequeue();
            }
            else if (_configs[key].AutoExpand)
            {
                obj = CreateInstance(_configs[key]);
            }
            else
            {
                Debug.LogWarning($"[ObjectPool] Pool '{key}' exhausted and AutoExpand=false.");
                return null;
            }

            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            _activeObjects[obj] = key;
            return obj;
        }

        public T Get<T>(string key, Vector3 position = default, Quaternion rotation = default)
            where T : Component
        {
            var obj = Get(key, position, rotation);
            return obj != null ? obj.GetComponent<T>() : null;
        }

        public void Return(GameObject obj)
        {
            if (obj == null) return;

            if (!_activeObjects.TryGetValue(obj, out string key))
            {
                Debug.LogWarning($"[ObjectPool] Returning unregistered object '{obj.name}'.");
                Destroy(obj);
                return;
            }

            _activeObjects.Remove(obj);
            obj.SetActive(false);
            obj.transform.SetParent(_poolRoot);

            var pool = _pools[key];
            if (pool.Count < _configs[key].MaxSize)
                pool.Enqueue(obj);
            else
                Destroy(obj);
        }

        public void ReturnDelayed(GameObject obj, float delay)
        {
            StartCoroutine(ReturnAfterDelay(obj, delay));
        }

        private System.Collections.IEnumerator ReturnAfterDelay(GameObject obj, float delay)
        {
            yield return new WaitForSeconds(delay);
            Return(obj);
        }

        // ─── Helpers ──────────────────────────────────────────────────────────
        private GameObject CreateInstance(PoolConfig cfg)
        {
            var obj = Instantiate(cfg.Prefab, _poolRoot);
            obj.name = $"{cfg.Key}_pooled";
            obj.SetActive(false);
            return obj;
        }

        public void ClearPool(string key)
        {
            if (!_pools.TryGetValue(key, out var pool)) return;
            while (pool.Count > 0)
                Destroy(pool.Dequeue());
        }

        public int GetAvailableCount(string key)
            => _pools.TryGetValue(key, out var pool) ? pool.Count : 0;
    }
}
