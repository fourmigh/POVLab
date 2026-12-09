using UnityEngine;

namespace POVLab
{
    /// <summary>A normalized Cartesian voxel grid in [-1, 1]^3, with y up.</summary>
    public class VoxelVolume
    {
        public readonly int resolution;
        public readonly Color32[] voxels;

        public VoxelVolume(int resolution)
        {
            this.resolution = Mathf.Max(2, resolution);
            voxels = new Color32[this.resolution * this.resolution * this.resolution];
        }

        public int Index(int x, int y, int z) => x + y * resolution + z * resolution * resolution;

        public void Set(int x, int y, int z, Color32 color)
        {
            if (x < 0 || y < 0 || z < 0 || x >= resolution || y >= resolution || z >= resolution) return;
            voxels[Index(x, y, z)] = color;
        }

        public Color32 Get(int x, int y, int z)
        {
            if (x < 0 || y < 0 || z < 0 || x >= resolution || y >= resolution || z >= resolution)
                return new Color32(0, 0, 0, 0);
            return voxels[Index(x, y, z)];
        }

        public bool IsLit(int x, int y, int z)
        {
            Color32 c = Get(x, y, z);
            return c.a > 0 && (c.r + c.g + c.b) > 0;
        }

        public Vector3 NormalizedCenter(int x, int y, int z)
        {
            float scale = 2f / (resolution - 1);
            return new Vector3(-1f + x * scale, -1f + y * scale, -1f + z * scale);
        }

        public Color32 SampleNormalized(Vector3 p)
        {
            int x = Mathf.Clamp(Mathf.RoundToInt((p.x * 0.5f + 0.5f) * (resolution - 1)), 0, resolution - 1);
            int y = Mathf.Clamp(Mathf.RoundToInt((p.y * 0.5f + 0.5f) * (resolution - 1)), 0, resolution - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt((p.z * 0.5f + 0.5f) * (resolution - 1)), 0, resolution - 1);
            return voxels[Index(x, y, z)];
        }

        public int CountLit()
        {
            int count = 0;
            for (int i = 0; i < voxels.Length; i++)
            {
                Color32 c = voxels[i];
                if (c.a > 0 && (c.r + c.g + c.b) > 0) count++;
            }
            return count;
        }
    }
}
