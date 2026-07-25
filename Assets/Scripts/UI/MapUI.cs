using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Aetherion.UI
{
    public enum MapMarkerType { Quest, Player, Town, Dungeon, Boss, Waypoint, POI }

    [System.Serializable]
    public class MapMarker
    {
        public string markerId;
        public MapMarkerType type;
        public Vector2 worldPosition;
        public string label;
        public Sprite icon;
        public Color color;
        public GameObject markerObject;
    }

    public class MapUI : MonoBehaviour
    {
        public static MapUI Instance { get; private set; }

        [Header("Map Panel")]
        [SerializeField] private GameObject _mapPanel;
        [SerializeField] private RectTransform _mapContent;
        [SerializeField] private RawImage _mapImage;
        [SerializeField] private GameObject _markerPrefab;

        [Header("Fog of War")]
        [SerializeField] private RawImage _fogOfWarImage;
        [SerializeField] private Texture2D _fogTexture;
        [SerializeField] private int _fogTextureSize = 512;
        [SerializeField] private float _revealRadius = 50f;

        [Header("Player Marker")]
        [SerializeField] private RectTransform _playerMarker;

        [Header("Zoom")]
        [SerializeField] private float _minZoom = 0.5f;
        [SerializeField] private float _maxZoom = 3f;
        [SerializeField] private float _currentZoom = 1f;

        [Header("World Bounds")]
        [SerializeField] private Vector2 _worldMin = new Vector2(-1000f, -1000f);
        [SerializeField] private Vector2 _worldMax = new Vector2(1000f, 1000f);

        [Header("Close")]
        [SerializeField] private Button _closeButton;

        private List<MapMarker> _markers = new();
        private bool _isOpen;
        private Vector2 _lastPinchCenter;
        private float _lastPinchDist;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            _closeButton?.onClick.AddListener(CloseMap);
            _mapPanel?.SetActive(false);
            InitFogOfWar();
        }

        private void Update()
        {
            if (!_isOpen) return;
            UpdatePlayerMarker();
            HandlePinchZoom();
        }

        // ─── Open / Close ────────────────────────────────────────────────────

        public void OpenMap()
        {
            _isOpen = true;
            _mapPanel?.SetActive(true);
            Time.timeScale = 0f;
            RefreshMarkers();
        }

        public void CloseMap()
        {
            _isOpen = false;
            _mapPanel?.SetActive(false);
            Time.timeScale = 1f;
        }

        // ─── Markers ─────────────────────────────────────────────────────────

        public void AddMarker(MapMarker marker)
        {
            _markers.Add(marker);
            if (_isOpen) CreateMarkerUI(marker);
        }

        public void RemoveMarker(string markerId)
        {
            var marker = _markers.Find(m => m.markerId == markerId);
            if (marker == null) return;
            if (marker.markerObject != null) Destroy(marker.markerObject);
            _markers.Remove(marker);
        }

        private void RefreshMarkers()
        {
            // Clear existing marker UIs
            foreach (var m in _markers)
                if (m.markerObject != null) Destroy(m.markerObject);

            foreach (var m in _markers)
                CreateMarkerUI(m);
        }

        private void CreateMarkerUI(MapMarker marker)
        {
            if (_markerPrefab == null || _mapContent == null) return;
            var obj = Instantiate(_markerPrefab, _mapContent);
            marker.markerObject = obj;

            var img = obj.GetComponent<Image>();
            if (img != null) { img.sprite = marker.icon; img.color = marker.color; }

            var label = obj.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = marker.label;

            var rt = obj.GetComponent<RectTransform>();
            if (rt != null) rt.anchoredPosition = WorldToMapPosition(marker.worldPosition);
        }

        private void UpdatePlayerMarker()
        {
            if (_playerMarker == null) return;
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;
            _playerMarker.anchoredPosition = WorldToMapPosition(new Vector2(
                player.transform.position.x, player.transform.position.z));
        }

        // ─── Fog of War ──────────────────────────────────────────────────────

        private void InitFogOfWar()
        {
            if (_fogTexture == null)
            {
                _fogTexture = new Texture2D(_fogTextureSize, _fogTextureSize, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[_fogTextureSize * _fogTextureSize];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(0f, 0f, 0f, 0.9f);
                _fogTexture.SetPixels(pixels);
                _fogTexture.Apply();
            }
            if (_fogOfWarImage != null) _fogOfWarImage.texture = _fogTexture;
        }

        public void RevealArea(Vector2 worldPos)
        {
            if (_fogTexture == null) return;
            Vector2 texPos = WorldToFogTexture(worldPos);
            int cx = (int)texPos.x, cy = (int)texPos.y;
            int radius = (int)(_revealRadius / (_worldMax.x - _worldMin.x) * _fogTextureSize);

            for (int x = cx - radius; x <= cx + radius; x++)
            {
                for (int y = cy - radius; y <= cy + radius; y++)
                {
                    if (x < 0 || x >= _fogTextureSize || y < 0 || y >= _fogTextureSize) continue;
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    if (dist <= radius)
                    {
                        float alpha = Mathf.Clamp01(dist / radius - 0.5f) * 0.5f;
                        _fogTexture.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
                    }
                }
            }
            _fogTexture.Apply();
        }

        // ─── Zoom ────────────────────────────────────────────────────────────

        private void HandlePinchZoom()
        {
            var controls = MobileControls.Instance;
            if (controls == null) return;
            float pinchDelta = controls.PinchZoomDelta;
            if (Mathf.Abs(pinchDelta) > 0.001f)
            {
                _currentZoom = Mathf.Clamp(_currentZoom + pinchDelta, _minZoom, _maxZoom);
                if (_mapContent != null) _mapContent.localScale = Vector3.one * _currentZoom;
            }
        }

        // ─── Coordinate Conversion ───────────────────────────────────────────

        private Vector2 WorldToMapPosition(Vector2 worldPos)
        {
            if (_mapContent == null) return Vector2.zero;
            float nx = Mathf.InverseLerp(_worldMin.x, _worldMax.x, worldPos.x);
            float ny = Mathf.InverseLerp(_worldMin.y, _worldMax.y, worldPos.y);
            return new Vector2(
                (nx - 0.5f) * _mapContent.rect.width,
                (ny - 0.5f) * _mapContent.rect.height);
        }

        private Vector2 WorldToFogTexture(Vector2 worldPos)
        {
            float nx = Mathf.InverseLerp(_worldMin.x, _worldMax.x, worldPos.x);
            float ny = Mathf.InverseLerp(_worldMin.y, _worldMax.y, worldPos.y);
            return new Vector2(nx * _fogTextureSize, ny * _fogTextureSize);
        }
    }
}
