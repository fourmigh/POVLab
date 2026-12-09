using System;
using UnityEngine;

namespace POVLab
{
    /// <summary>
    /// Implementation-independent cylindrical mapping:
    /// position k on the index axis -> column of the cylindrical unwrap.
    /// v0 samples with nearest neighbour and supports a single LED column (nCol = 1).
    /// </summary>
    public static class CylindricalMapper
    {
        /// <summary>
        /// Build the lookup payload in slice-major order:
        /// k -> c -> j -> channel.
        /// </summary>
        public static byte[] BuildLookup(SimParams p, Texture2D source, out int payloadSize)
        {
            p.Validate();
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (!source.isReadable) throw new ArgumentException("Source texture must be readable (Read/Write Enabled).", nameof(source));
            if (source.width < 1 || source.height < 1) throw new ArgumentException("Source texture is empty.", nameof(source));
            if (p.nCol != 1) throw new NotSupportedException("MVP supports nCol = 1 only.");

            int channels = p.Channels;
            int samplesPerSlice = p.nCol * p.nLed * channels;
            var data = new byte[p.nTheta * samplesPerSlice];

            Color32[] pixels = source.GetPixels32();
            int w = source.width;
            int h = source.height;

            for (int k = 0; k < p.nTheta; k++)
            {
                int x = Mathf.Clamp(Mathf.FloorToInt(p.SliceU(k) * w), 0, w - 1);
                for (int j = 0; j < p.nLed; j++)
                {
                    int y = Mathf.Clamp(Mathf.FloorToInt(p.LedV(j) * h), 0, h - 1);
                    Color32 px = pixels[y * w + x];
                    int index = (k * samplesPerSlice) + (j * channels);
                    if (channels == 1)
                    {
                        data[index] = ToLuminance(px);
                    }
                    else
                    {
                        data[index] = px.r;
                        data[index + 1] = px.g;
                        data[index + 2] = px.b;
                    }
                }
            }

            payloadSize = data.Length;
            return data;
        }

        /// <summary>Sample one LED for the live visualisation.</summary>
        public static Color32 Sample(SimParams p, Texture2D source, int k, int j)
        {
            p.Validate();
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (!source.isReadable) throw new ArgumentException("Source texture must be readable.", nameof(source));
            if (p.nCol != 1) throw new NotSupportedException("MVP supports nCol = 1 only.");

            Color32[] pixels = source.GetPixels32();
            int w = source.width;
            int h = source.height;
            int x = Mathf.Clamp(Mathf.FloorToInt(p.SliceU(k) * w), 0, w - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(p.LedV(j) * h), 0, h - 1);
            return pixels[y * w + x];
        }

        /// <summary>sRGB luminance approximation used for mono output.</summary>
        public static byte ToLuminance(Color32 c)
        {
            float l = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
            return (byte)Mathf.Clamp(Mathf.RoundToInt(l), 0, 255);
        }
    }
}
