using System;
using UnityEngine;

namespace POVLab
{
    /// <summary>
    /// Maps a 3D voxel volume onto a rotating 2D LED panel.
    /// Payload order matches shared/lookup-format.md v0: k -> c -> j -> channel.
    /// </summary>
    public static class PanelMapper
    {
        public static byte[] BuildLookup(SimParams sim, PanelGeometry geom, VoxelVolume volume, out int payloadSize)
        {
            sim.Validate();
            if (volume == null) throw new ArgumentNullException(nameof(volume));
            if (sim.nCol != geom.cols || sim.nLed != geom.rows)
                throw new ArgumentException("Panel geometry does not match sim.nCol/nLed.");

            int channels = sim.Channels;
            int samplesPerSlice = geom.cols * geom.rows * channels;
            var data = new byte[sim.nTheta * samplesPerSlice];
            float rmax = Mathf.Max(0.0001f, geom.RmaxMm);

            for (int k = 0; k < sim.nTheta; k++)
            {
                float theta = (k + sim.zeroOffset) * sim.DeltaThetaRadians;
                for (int c = 0; c < geom.cols; c++)
                {
                    geom.Column(c, out float radiusMm, out float side);
                    float phi = theta + side;
                    float nx = (radiusMm / rmax) * Mathf.Cos(phi);
                    float nz = (radiusMm / rmax) * Mathf.Sin(phi);

                    for (int j = 0; j < geom.rows; j++)
                    {
                        float ny = geom.heightMm > 0f ? geom.RowZ(j) / (geom.heightMm * 0.5f) : 0f;
                        Color32 px = volume.SampleNormalized(new Vector3(nx, ny, nz));
                        int index = ((k * geom.cols + c) * geom.rows + j) * channels;
                        if (channels == 1)
                        {
                            data[index] = CylindricalMapper.ToLuminance(px);
                        }
                        else
                        {
                            data[index] = px.r;
                            data[index + 1] = px.g;
                            data[index + 2] = px.b;
                        }
                    }
                }
            }

            payloadSize = data.Length;
            return data;
        }

        public static Color32 Sample(SimParams sim, PanelGeometry geom, VoxelVolume volume, int c, int j, float theta)
        {
            geom.Column(c, out float radiusMm, out float side);
            float phi = theta + side;
            float rmax = Mathf.Max(0.0001f, geom.RmaxMm);
            float nx = (radiusMm / rmax) * Mathf.Cos(phi);
            float nz = (radiusMm / rmax) * Mathf.Sin(phi);
            float ny = geom.heightMm > 0f ? geom.RowZ(j) / (geom.heightMm * 0.5f) : 0f;
            return volume.SampleNormalized(new Vector3(nx, ny, nz));
        }
    }
}
