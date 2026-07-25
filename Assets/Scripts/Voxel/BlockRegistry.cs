using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;
using Aetherion.Core;

namespace Aetherion.Voxel
{
    /// <summary>
    /// Loads and indexes all block definitions from StreamingAssets/Data/blocks.json.
    /// Provides O(1) lookup by ID or name.
    /// </summary>
    public class BlockRegistry : AetherionSystem<BlockRegistry>
    {
        private readonly Dictionary<int, BlockData>    _byId   = new Dictionary<int, BlockData>();
        private readonly Dictionary<string, BlockData> _byName = new Dictionary<string, BlockData>();

        [Header("Atlas")]
        [SerializeField] private Texture2D _blockAtlas;
        [SerializeField] private int       _atlasSize = 16; // 16x16 tiles

        public Texture2D BlockAtlas => _blockAtlas;
        public int       AtlasSize  => _atlasSize;
        public int       BlockCount => _byId.Count;

        protected override void Awake()
        {
            base.Awake();
            LoadFromJson();
        }

        private void LoadFromJson()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Data", "blocks.json");

            string json;
#if UNITY_ANDROID && !UNITY_EDITOR
            // Android: use UnityWebRequest for StreamingAssets
            var www = new UnityEngine.Networking.UnityWebRequest(path);
            www.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
            www.SendWebRequest();
            while (!www.isDone) { }
            json = www.downloadHandler.text;
#else
            json = File.ReadAllText(path);
#endif

            var list = JsonConvert.DeserializeObject<List<BlockData>>(json);
            foreach (var block in list)
            {
                _byId[block.Id]     = block;
                _byName[block.Name] = block;
            }

            // Always ensure Air is registered
            if (!_byId.ContainsKey(0))
            {
                _byId[0]    = BlockData.Air;
                _byName["Air"] = BlockData.Air;
            }

            Debug.Log($"[BlockRegistry] Loaded {_byId.Count} block types.");
        }

        public BlockData GetById(int id)
        {
            return _byId.TryGetValue(id, out var b) ? b : BlockData.Air;
        }

        public BlockData GetByName(string name)
        {
            return _byName.TryGetValue(name, out var b) ? b : BlockData.Air;
        }

        public bool TryGetById(int id, out BlockData data)
            => _byId.TryGetValue(id, out data);

        /// <summary>
        /// Returns UV rect for a given texture atlas index.
        /// </summary>
        public Rect GetAtlasUV(int textureIndex)
        {
            float tileSize = 1f / _atlasSize;
            int col = textureIndex % _atlasSize;
            int row = textureIndex / _atlasSize;
            return new Rect(col * tileSize, row * tileSize, tileSize, tileSize);
        }

        public IEnumerable<BlockData> AllBlocks => _byId.Values;
    }
}
