using UnityEngine;

namespace Aetherion.Voxel
{
    /// <summary>
    /// DDA (Digital Differential Analysis) raycaster for voxel worlds.
    /// Used for block selection, placement, and line-of-sight checks.
    /// </summary>
    public static class VoxelRaycaster
    {
        public struct VoxelHit
        {
            public bool      Hit;
            public Vector3   HitPoint;
            public Vector3Int BlockPosition;
            public Vector3Int NormalFace;   // face normal of the hit block
            public Vector3Int PlacePosition; // position to place a new block
            public BlockState Block;
            public float     Distance;
        }

        /// <summary>
        /// Cast a ray through the voxel world and return the first solid block hit.
        /// </summary>
        public static VoxelHit Cast(VoxelEngine engine, Ray ray, float maxDistance = 8f)
        {
            var result = new VoxelHit();

            Vector3 pos = ray.origin;
            Vector3 dir = ray.direction.normalized;

            // Current voxel
            int x = Mathf.FloorToInt(pos.x);
            int y = Mathf.FloorToInt(pos.y);
            int z = Mathf.FloorToInt(pos.z);

            // Step direction
            int stepX = dir.x >= 0 ? 1 : -1;
            int stepY = dir.y >= 0 ? 1 : -1;
            int stepZ = dir.z >= 0 ? 1 : -1;

            // tMax: distance to next voxel boundary
            float tMaxX = IntBound(pos.x, dir.x);
            float tMaxY = IntBound(pos.y, dir.y);
            float tMaxZ = IntBound(pos.z, dir.z);

            // tDelta: distance to cross one voxel
            float tDeltaX = Mathf.Abs(1f / dir.x);
            float tDeltaY = Mathf.Abs(1f / dir.y);
            float tDeltaZ = Mathf.Abs(1f / dir.z);

            Vector3Int face = Vector3Int.zero;
            float t = 0f;

            while (t < maxDistance)
            {
                var block = engine.GetBlock(new Vector3(x + 0.5f, y + 0.5f, z + 0.5f));

                if (!block.IsAir)
                {
                    result.Hit           = true;
                    result.BlockPosition = new Vector3Int(x, y, z);
                    result.NormalFace    = face;
                    result.PlacePosition = new Vector3Int(x + face.x, y + face.y, z + face.z);
                    result.HitPoint      = ray.origin + ray.direction * t;
                    result.Block         = block;
                    result.Distance      = t;
                    return result;
                }

                // Advance to next voxel
                if (tMaxX < tMaxY && tMaxX < tMaxZ)
                {
                    x     += stepX;
                    t      = tMaxX;
                    tMaxX += tDeltaX;
                    face   = new Vector3Int(-stepX, 0, 0);
                }
                else if (tMaxY < tMaxZ)
                {
                    y     += stepY;
                    t      = tMaxY;
                    tMaxY += tDeltaY;
                    face   = new Vector3Int(0, -stepY, 0);
                }
                else
                {
                    z     += stepZ;
                    t      = tMaxZ;
                    tMaxZ += tDeltaZ;
                    face   = new Vector3Int(0, 0, -stepZ);
                }
            }

            return result; // no hit
        }

        private static float IntBound(float s, float ds)
        {
            if (ds == 0f) return float.MaxValue;
            if (ds > 0f)
                return (Mathf.Floor(s) + 1 - s) / ds;
            else
                return (s - Mathf.Floor(s)) / (-ds);
        }

        /// <summary>
        /// Check if there is line of sight between two world positions.
        /// </summary>
        public static bool HasLineOfSight(VoxelEngine engine, Vector3 from, Vector3 to, float maxDist = 50f)
        {
            var dir = (to - from).normalized;
            var ray = new Ray(from, dir);
            var hit = Cast(engine, ray, maxDist);
            if (!hit.Hit) return true;
            return hit.Distance >= Vector3.Distance(from, to) - 0.5f;
        }
    }
}
