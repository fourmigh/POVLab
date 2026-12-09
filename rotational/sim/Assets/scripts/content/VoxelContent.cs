using UnityEngine;

namespace POVLab
{
    public enum PanelContentType
    {
        CubeWireframe,
        Text
    }

    /// <summary>Built-in 3D content used by the rotating panel simulation.</summary>
    public static class VoxelContent
    {
        private static readonly Color32 White = new Color32(255, 255, 255, 255);

        public static VoxelVolume Create(PanelContentType type, int resolution, string text, float cubeHalfSize)
        {
            return type == PanelContentType.Text
                ? CreateText(resolution, text)
                : CreateCubeWireframe(resolution, cubeHalfSize);
        }

        public static VoxelVolume CreateCubeWireframe(int resolution, float halfSize = 0.7f, int thickness = 1)
        {
            var volume = new VoxelVolume(resolution);
            halfSize = Mathf.Clamp(halfSize, 0.1f, 0.98f);
            float eps = Mathf.Max(0.5f / resolution, thickness * 1.5f / resolution);

            for (int z = 0; z < resolution; z++)
            {
                for (int y = 0; y < resolution; y++)
                {
                    for (int x = 0; x < resolution; x++)
                    {
                        Vector3 p = volume.NormalizedCenter(x, y, z);
                        bool edgeXY = Near(Mathf.Abs(p.x), halfSize, eps) && Near(Mathf.Abs(p.y), halfSize, eps) && Mathf.Abs(p.z) <= halfSize + eps;
                        bool edgeXZ = Near(Mathf.Abs(p.x), halfSize, eps) && Near(Mathf.Abs(p.z), halfSize, eps) && Mathf.Abs(p.y) <= halfSize + eps;
                        bool edgeYZ = Near(Mathf.Abs(p.y), halfSize, eps) && Near(Mathf.Abs(p.z), halfSize, eps) && Mathf.Abs(p.x) <= halfSize + eps;
                        if (edgeXY || edgeXZ || edgeYZ) volume.Set(x, y, z, White);
                    }
                }
            }
            return volume;
        }

        public static VoxelVolume CreateText(int resolution, string text)
        {
            var volume = new VoxelVolume(resolution);
            var texture = TestPatternGenerator.CreateText(resolution, resolution, text);
            Color32[] pixels = texture.GetPixels32();
            int zCenter = resolution / 2;
            int thickness = Mathf.Max(1, resolution / 32);

            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    if (pixels[y * resolution + x].r <= 128) continue;
                    for (int dz = -thickness; dz <= thickness; dz++)
                    {
                        volume.Set(x, y, zCenter + dz, White);
                    }
                }
            }

            if (Application.isPlaying) Object.Destroy(texture);
            else Object.DestroyImmediate(texture);
            return volume;
        }

        private static bool Near(float value, float target, float eps)
        {
            return Mathf.Abs(value - target) <= eps;
        }
    }
}
