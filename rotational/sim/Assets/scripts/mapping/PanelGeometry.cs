using System;
using UnityEngine;

namespace POVLab
{
    /// <summary>
    /// Flat panel geometry. The pivot is the rotation axis; axisOffsetMm selects
    /// a centre axis (0), an edge (-W/2 or +W/2), or an arbitrary offset.
    /// </summary>
    [Serializable]
    public class PanelGeometry
    {
        public int cols = 16;
        public int rows = 16;
        public float widthMm = 100f;
        public float heightMm = 100f;
        public float axisOffsetMm = 0f;

        public static PanelGeometry From(SimParams p)
        {
            return new PanelGeometry
            {
                cols = p.nCol,
                rows = p.nLed,
                widthMm = p.panelWidthMm,
                heightMm = p.panelHeightMm,
                axisOffsetMm = p.axisOffsetMm
            };
        }

        public float RmaxMm =>
            Mathf.Max(Mathf.Abs(-widthMm * 0.5f - axisOffsetMm),
                      Mathf.Abs(widthMm * 0.5f - axisOffsetMm));

        /// <summary>Panel-local x coordinate of column c (relative to the panel centre).</summary>
        public float ColumnX(int c)
        {
            return -widthMm * 0.5f + (c + 0.5f) * widthMm / Mathf.Max(1, cols);
        }

        /// <summary>Column x relative to the rotation axis.</summary>
        public float ColumnLocalX(int c) => ColumnX(c) - axisOffsetMm;

        public void Column(int c, out float radiusMm, out float sideRadians)
        {
            float d = ColumnLocalX(c);
            radiusMm = Mathf.Abs(d);
            sideRadians = d < 0f ? Mathf.PI : 0f;
        }

        public float RowZ(int j)
        {
            if (rows <= 1) return 0f;
            return -heightMm * 0.5f + j * heightMm / (rows - 1);
        }
    }
}
