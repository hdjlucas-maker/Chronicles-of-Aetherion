using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.Optimization
{
    public enum LODLevel { High = 0, Medium = 1, Low = 2, Culled = 3 }

    [System.Serializable]
    public class LODEntry
    {
        public GameObject target;
        public float highDistance   = 20f;
        public float mediumDistance = 50f;
        public float lowDistance    = 100f;
        public float cullDistance   = 150f;
        public LODLevel currentLevel = LODLevel.High;
        public Renderer[] renderers;
        public int[] highPolyMeshes;
        public int[] lowPolyMeshes;
    }

    public class LODManager : MonoBehaviour
    {
        public static LODManager Instance { get; private set; }

        [Header("Settings")]
        [SerializeField] private float _updateInterval = 0.5f;
        [SerializeField] private int _maxUpdatesPerFrame = 20;

        [Header("Chunk LOD")]
        [SerializeField] private float _chunkHighDist   = 3f;   // in chunk units
        [SerializeField] private float _chunkMediumDist = 6f;
        [SerializeField] private float _chunkLowDist    = 10f;
        [SerializeField] private float _chunkCullDist   = 14f;

        private List<LODEntry> _entries = new();
        private Transform _cameraTransform;
        private float _updateTimer;
        private int _updateIndex;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            _cameraTransform = Camera.main?.transform;
        }

        private void Update()
        {
            _updateTimer += Time.deltaTime;
            if (_updateTimer < _updateInterval) return;
            _updateTimer = 0f;
            UpdateLODs();
        }

        // ─── LOD Updates ─────────────────────────────────────────────────────

        private void UpdateLODs()
        {
            if (_cameraTransform == null || _entries.Count == 0) return;

            int count = 0;
            for (int i = 0; i < _entries.Count && count < _maxUpdatesPerFrame; i++)
            {
                int idx = (_updateIndex + i) % _entries.Count;
                UpdateEntry(_entries[idx]);
                count++;
            }
            _updateIndex = (_updateIndex + count) % _entries.Count;
        }

        private void UpdateEntry(LODEntry entry)
        {
            if (entry.target == null) return;
            float dist = Vector3.Distance(_cameraTransform.position, entry.target.transform.position);

            LODLevel newLevel;
            if      (dist <= entry.highDistance)   newLevel = LODLevel.High;
            else if (dist <= entry.mediumDistance) newLevel = LODLevel.Medium;
            else if (dist <= entry.lowDistance)    newLevel = LODLevel.Low;
            else                                   newLevel = LODLevel.Culled;

            if (newLevel == entry.currentLevel) return;
            entry.currentLevel = newLevel;
            ApplyLOD(entry, newLevel);
        }

        private void ApplyLOD(LODEntry entry, LODLevel level)
        {
            bool visible = level != LODLevel.Culled;
            if (entry.renderers != null)
                foreach (var r in entry.renderers)
                    if (r != null) r.enabled = visible;

            if (!visible) return;

            // Shadow casting based on LOD
            UnityEngine.Rendering.ShadowCastingMode shadowMode = level switch
            {
                LODLevel.High   => UnityEngine.Rendering.ShadowCastingMode.On,
                LODLevel.Medium => UnityEngine.Rendering.ShadowCastingMode.On,
                LODLevel.Low    => UnityEngine.Rendering.ShadowCastingMode.Off,
                _ => UnityEngine.Rendering.ShadowCastingMode.Off
            };

            if (entry.renderers != null)
                foreach (var r in entry.renderers)
                    if (r != null) r.shadowCastingMode = shadowMode;
        }

        // ─── Registration ────────────────────────────────────────────────────

        public void Register(GameObject obj, float highDist = 20f, float medDist = 50f,
            float lowDist = 100f, float cullDist = 150f)
        {
            var entry = new LODEntry
            {
                target = obj,
                highDistance   = highDist,
                mediumDistance = medDist,
                lowDistance    = lowDist,
                cullDistance   = cullDist,
                renderers = obj.GetComponentsInChildren<Renderer>()
            };
            _entries.Add(entry);
        }

        public void Unregister(GameObject obj)
        {
            _entries.RemoveAll(e => e.target == obj);
        }

        // ─── Chunk LOD ───────────────────────────────────────────────────────

        public LODLevel GetChunkLOD(Vector3 chunkWorldPos)
        {
            if (_cameraTransform == null) return LODLevel.High;
            float dist = Vector3.Distance(_cameraTransform.position, chunkWorldPos);
            float chunkSize = 16f; // standard chunk size

            if      (dist <= _chunkHighDist   * chunkSize) return LODLevel.High;
            else if (dist <= _chunkMediumDist * chunkSize) return LODLevel.Medium;
            else if (dist <= _chunkLowDist    * chunkSize) return LODLevel.Low;
            else if (dist <= _chunkCullDist   * chunkSize) return LODLevel.Culled;
            return LODLevel.Culled;
        }

        public int GetChunkMeshResolution(LODLevel level) => level switch
        {
            LODLevel.High   => 1,  // full resolution
            LODLevel.Medium => 2,  // every 2nd voxel
            LODLevel.Low    => 4,  // every 4th voxel
            _ => 0
        };
    }
}
