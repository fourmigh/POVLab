using System;
using UnityEngine;

namespace POVLab
{
    public enum SimMode
    {
        Panel,
        Strip
    }

    /// <summary>
    /// Simulation parameters shared by the mapping, accumulation and export stages.
    /// Values mirror shared/params.md; geometry is in millimetres, Unity converts to metres.
    /// </summary>
    [Serializable]
    public class SimParams
    {
        [Header("Mode")]
        public SimMode mode = SimMode.Panel;

        [Header("Sampling")]
        [Min(1)] public int nTheta = 240;
        [Min(1)] public int nLed = 16;
        [Min(1)] public int nCol = 16;
        public int zeroOffset = 0;
        [Range(-1, 1)] public int direction = 1;

        [Header("Strip geometry (mm)")]
        [Min(0.001f)] public float radiusMm = 100f;
        [Min(0.001f)] public float heightMm = 200f;

        [Header("Panel geometry (mm)")]
        [Min(0.001f)] public float panelWidthMm = 100f;
        [Min(0.001f)] public float panelHeightMm = 100f;
        public float axisOffsetMm = 0f;

        [Header("Timing")]
        [Min(0.001f)] public float periodHz = 60f;
        [Min(0.0001f)] public float eyeIntegrationSeconds = 1f / 60f;

        [Header("Color")]
        public bool rgb = false;
        [Range(1, 16)] public int bitsPerChannel = 8;

        public float DeltaThetaRadians => 2f * Mathf.PI / nTheta;

        /// <summary>Time budget for one slice (seconds).</summary>
        public float SliceSeconds => 1f / (periodHz * nTheta);

        public float RadiusMeters => radiusMm / 1000f;
        public float HeightMeters => heightMm / 1000f;
        public float PanelWidthMeters => panelWidthMm / 1000f;
        public float PanelHeightMeters => panelHeightMm / 1000f;
        public float AxisOffsetMeters => axisOffsetMm / 1000f;

        /// <summary>Maximum radius swept by the panel (mm).</summary>
        public float PanelRmaxMm =>
            Mathf.Max(Mathf.Abs(-panelWidthMm * 0.5f - axisOffsetMm),
                      Mathf.Abs(panelWidthMm * 0.5f - axisOffsetMm));

        public float PanelRmaxMeters => PanelRmaxMm / 1000f;

        public int Channels => rgb ? 3 : 1;
        public int BytesPerSample => bitsPerChannel / 8;

        public void Validate()
        {
            if (nTheta < 1 || nTheta > ushort.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(nTheta), "nTheta must be in [1, 65535].");
            if (nLed < 1 || nLed > ushort.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(nLed), "nLed must be in [1, 65535].");
            if (nCol < 1 || nCol > ushort.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(nCol), "nCol must be in [1, 65535].");
            if (zeroOffset < short.MinValue || zeroOffset > short.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(zeroOffset), "zeroOffset must fit int16.");
            if (direction != 1 && direction != -1)
                throw new ArgumentOutOfRangeException(nameof(direction), "direction must be +1 or -1.");
            if (radiusMm <= 0f || heightMm <= 0f)
                throw new ArgumentOutOfRangeException(nameof(radiusMm), "Radius and height must be positive.");
            if (panelWidthMm <= 0f || panelHeightMm <= 0f)
                throw new ArgumentOutOfRangeException(nameof(panelWidthMm), "Panel width and height must be positive.");
            if (axisOffsetMm < -panelWidthMm * 0.5f || axisOffsetMm > panelWidthMm * 0.5f)
                throw new ArgumentOutOfRangeException(nameof(axisOffsetMm), "Axis offset must lie within the panel width.");
            if (periodHz <= 0f)
                throw new ArgumentOutOfRangeException(nameof(periodHz), "periodHz must be positive.");
            if (bitsPerChannel != 8)
                throw new NotSupportedException("lookup v0 supports 8 bits per channel only.");
        }

        /// <summary>Height of LED j (mm), endpoints inclusive; a single LED sits at mid-height.</summary>
        public float LedZ(int j)
        {
            if (nLed <= 1) return 0f;
            return -heightMm * 0.5f + j * heightMm / (nLed - 1);
        }

        /// <summary>Normalized v coordinate (0 = bottom, 1 = top) of LED j.</summary>
        public float LedV(int j)
        {
            if (nLed <= 1) return 0.5f;
            return (float)j / (nLed - 1);
        }

        /// <summary>Height of panel row j (mm), endpoints inclusive.</summary>
        public float PanelLedZ(int j)
        {
            if (nLed <= 1) return 0f;
            return -panelHeightMm * 0.5f + j * panelHeightMm / (nLed - 1);
        }

        /// <summary>Normalized v coordinate of panel row j.</summary>
        public float PanelLedV(int j)
        {
            if (nLed <= 1) return 0.5f;
            return (float)j / (nLed - 1);
        }

        /// <summary>Normalized u coordinate of slice k, wrapping at 2π.</summary>
        public float SliceU(int k)
        {
            float theta = (k + zeroOffset) * DeltaThetaRadians;
            return Mathf.Repeat(theta / (2f * Mathf.PI), 1f);
        }
    }
}
