// Chronicles of Aetherion — ChunkManager.cs
// Gerencia dados e mesh de um chunk individual (16x128x16 blocos)
// Criado por Lucas.dev | https://lucascorrea-portfolio.vercel.app/

using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.World
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public class ChunkManager : MonoBehaviour
    {
        private Vector2Int _coord;
        private int _size, _height;
        private BlockType[,,] _blocks;
        private MeshFilter _meshFilter;
        private MeshCollider _meshCollider;
        private bool _isDirty;

        public void Initialize(Vector2Int coord, int size, int height)
        {
            _coord = coord; _size = size; _height = height;
            _blocks = new BlockType[size, height, size];
            _meshFilter   = GetComponent<MeshFilter>();
            _meshCollider = GetComponent<MeshCollider>();
            GenerateTerrain();
            BuildMesh();
        }

        private void GenerateTerrain()
        {
            var gen = WorldGenerator.Instance;
            for (int x = 0; x < _size; x++)
            for (int z = 0; z < _size; z++)
            {
                int wx = _coord.x * _size + x;
                int wz = _coord.y * _size + z;
                int surfaceY = gen != null ? gen.GetSurfaceHeight(wx, wz) : 40;

                for (int y = 0; y < _height; y++)
                {
                    if (y == 0)                  _blocks[x, y, z] = BlockType.Bedrock;
                    else if (y < surfaceY - 4)   _blocks[x, y, z] = BlockType.Stone;
                    else if (y < surfaceY)        _blocks[x, y, z] = BlockType.Dirt;
                    else if (y == surfaceY)       _blocks[x, y, z] = BlockType.Grass;
                    else                          _blocks[x, y, z] = BlockType.Air;
                }
            }
        }

        public BlockType GetBlock(Vector3Int local)
        {
            if (!InBounds(local)) return BlockType.Air;
            return _blocks[local.x, local.y, local.z];
        }

        public void SetBlock(Vector3Int local, BlockType type)
        {
            if (!InBounds(local)) return;
            _blocks[local.x, local.y, local.z] = type;
            _isDirty = true;
        }

        private bool InBounds(Vector3Int p) =>
            p.x >= 0 && p.x < _size && p.y >= 0 && p.y < _height && p.z >= 0 && p.z < _size;

        private void LateUpdate()
        {
            if (_isDirty) { BuildMesh(); _isDirty = false; }
        }

        private void BuildMesh()
        {
            var verts = new List<Vector3>();
            var tris  = new List<int>();
            var uvs   = new List<Vector2>();

            for (int x = 0; x < _size; x++)
            for (int y = 0; y < _height; y++)
            for (int z = 0; z < _size; z++)
            {
                if (_blocks[x, y, z] == BlockType.Air) continue;
                AddVisibleFaces(x, y, z, verts, tris, uvs);
            }

            var mesh = new Mesh { name = $"Chunk_{_coord}" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _meshFilter.mesh = mesh;
            _meshCollider.sharedMesh = mesh;
        }

        private static readonly Vector3Int[] Dirs = {
            Vector3Int.up, Vector3Int.down,
            Vector3Int.right, Vector3Int.left,
            new(0,0,1), new(0,0,-1)
        };

        private void AddVisibleFaces(int x, int y, int z,
            List<Vector3> v, List<int> t, List<Vector2> u)
        {
            Vector3[][] faceVerts = {
                new[]{new Vector3(x,y+1,z),new Vector3(x,y+1,z+1),new Vector3(x+1,y+1,z+1),new Vector3(x+1,y+1,z)},
                new[]{new Vector3(x,y,z+1),new Vector3(x,y,z),new Vector3(x+1,y,z),new Vector3(x+1,y,z+1)},
                new[]{new Vector3(x+1,y,z),new Vector3(x+1,y+1,z),new Vector3(x+1,y+1,z+1),new Vector3(x+1,y,z+1)},
                new[]{new Vector3(x,y,z+1),new Vector3(x,y+1,z+1),new Vector3(x,y+1,z),new Vector3(x,y,z)},
                new[]{new Vector3(x,y,z+1),new Vector3(x+1,y,z+1),new Vector3(x+1,y+1,z+1),new Vector3(x,y+1,z+1)},
                new[]{new Vector3(x+1,y,z),new Vector3(x,y,z),new Vector3(x,y+1,z),new Vector3(x+1,y+1,z)}
            };

            for (int i = 0; i < 6; i++)
            {
                var nb = new Vector3Int(x + Dirs[i].x, y + Dirs[i].y, z + Dirs[i].z);
                if (InBounds(nb) && _blocks[nb.x, nb.y, nb.z] != BlockType.Air) continue;
                int idx = v.Count;
                v.AddRange(faceVerts[i]);
                t.AddRange(new[] { idx, idx+1, idx+2, idx, idx+2, idx+3 });
                u.AddRange(new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right });
            }
        }
    }
}
