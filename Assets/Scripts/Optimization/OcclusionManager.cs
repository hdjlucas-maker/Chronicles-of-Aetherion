using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.Optimization
{
    public class OcclusionManager : MonoBehaviour
    {
        public static OcclusionManager Instance { get; private set; }

        [Header("Frustum Culling")]
        [SerializeField] private bool _enableFrustumCulling = true;
        [SerializeField] private float _frustumCullInterval = 0.1f;

        [Header("Distance Culling")]
        [SerializeField] private bool _enableDistanceCulling = true;
        [SerializeField] private float _maxRenderDistance = 200f;

        [Header("Occlusion")]
        [SerializeField] private bool _enableOcclusionCulling = true;
        [SerializeField] private LayerMask _occluderLayers;

        private Camera _mainCamera;
        private Plane[] _frustumPlanes = new Plane[6];
        private List<Renderer> _managedRenderers = new();
        private float _frustumTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            _mainCamera = Camera.main;
        }

        private void Update()
        {
            _frustumTimer += Time.deltaTime;
            if (_frustumTimer >= _frustumCullInterval)
            {
                _frustumTimer = 0f;
                if (_mainCamera != null)
                {
                    GeometryUtility.CalculateFrustumPlanes(_mainCamera, _frustumPlanes);
                    CullRenderers();
                }
            }
        }

        // ─── Culling ─────────────────────────────────────────────────────────

        private void CullRenderers()
        {
            Vector3 camPos = _mainCamera.transform.position;

            foreach (var r in _managedRenderers)
            {
                if (r == null) continue;

                bool visible = true;

                // Distance culling
                if (_enableDistanceCulling)
                {
                    float dist = Vector3.Distance(camPos, r.bounds.center);
                    if (dist > _maxRenderDistance) { r.enabled = false; continue; }
                }

                // Frustum culling
                if (_enableFrustumCulling)
                {
                    visible = GeometryUtility.TestPlanesAABB(_frustumPlanes, r.bounds);
                    if (!visible) { r.enabled = false; continue; }
                }

                // Occlusion culling (simple raycast-based)
                if (_enableOcclusionCulling && visible)
                {
                    Vector3 dir = r.bounds.center - camPos;
                    float dist = dir.magnitude;
                    if (dist > 5f) // don't occlude nearby objects
                    {
                        if (Physics.Raycast(camPos, dir.normalized, dist - 0.5f, _occluderLayers))
                            visible = false;
                    }
                }

                r.enabled = visible;
            }
        }

        // ─── Registration ────────────────────────────────────────────────────

        public void Register(Renderer r)
        {
            if (!_managedRenderers.Contains(r))
                _managedRenderers.Add(r);
        }

        public void RegisterAll(GameObject obj)
        {
            foreach (var r in obj.GetComponentsInChildren<Renderer>())
                Register(r);
        }

        public void Unregister(Renderer r) => _managedRenderers.Remove(r);

        public void UnregisterAll(GameObject obj)
        {
            foreach (var r in obj.GetComponentsInChildren<Renderer>())
                _managedRenderers.Remove(r);
        }

        // ─── Chunk Visibility ────────────────────────────────────────────────

        public bool IsChunkVisible(Bounds chunkBounds)
        {
            if (_mainCamera == null) return true;
            if (_enableDistanceCulling)
            {
                float dist = Vector3.Distance(_mainCamera.transform.position, chunkBounds.center);
                if (dist > _maxRenderDistance) return false;
            }
            if (_enableFrustumCulling)
                return GeometryUtility.TestPlanesAABB(_frustumPlanes, chunkBounds);
            return true;
        }

        public void SetMaxRenderDistance(float dist) => _maxRenderDistance = dist;
    }
}
