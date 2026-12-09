using UnityEngine;

namespace POVLab
{
    /// <summary>
    /// Runtime IMGUI control panel for the standalone player.
    /// Adds itself automatically from POVSimulation.Awake if the scene has no panel.
    /// </summary>
    public class POVControlPanel : MonoBehaviour
    {
        public POVSimulation simulation;

        private Vector2 scroll;
        private string status = "";

        private void Awake()
        {
            if (simulation == null) simulation = FindObjectOfType<POVSimulation>();
        }

        private void OnGUI()
        {
            if (simulation == null)
            {
                GUI.Label(new Rect(12f, 12f, 420f, 24f), "POVLab: no POVSimulation found.");
                return;
            }

            SimParams p = simulation.sim;
            bool dirty = false;

            GUILayout.BeginArea(new Rect(12f, 12f, 440f, Mathf.Min(820f, Screen.height - 24f)), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll, false, false,
                GUILayout.Width(420f), GUILayout.Height(Mathf.Min(800f, Screen.height - 40f)));

            GUILayout.Label("POVLab Control Panel");
            GUILayout.Label($"angle={simulation.angleDegrees:F1} deg  slice={simulation.CurrentSliceIndex}/{p.nTheta}");
            GUILayout.Label($"physical={p.periodHz:F1} Hz  preview={simulation.previewRevPerSecond:F2} rev/s{(simulation.previewPaused ? " (paused)" : "")}");
            GUILayout.Label($"lookup={LookupExporter.HeaderSize + p.nTheta * p.nCol * p.nLed * p.Channels * p.BytesPerSample} bytes");
            GUILayout.Space(6);

            GUILayout.Label("Sampling");
            int newTheta = Mathf.RoundToInt(GUILayout.HorizontalSlider(p.nTheta, 16f, 1024f));
            GUILayout.Label($"Theta slices: {newTheta}");
            if (newTheta != p.nTheta) { p.nTheta = newTheta; dirty = true; }

            int newLed = Mathf.RoundToInt(GUILayout.HorizontalSlider(p.nLed, 8f, 256f));
            GUILayout.Label($"LEDs: {newLed}");
            if (newLed != p.nLed) { p.nLed = newLed; dirty = true; }

            float newRadius = GUILayout.HorizontalSlider(p.radiusMm, 20f, 500f);
            GUILayout.Label($"Radius: {newRadius:F0} mm");
            if (!Mathf.Approximately(newRadius, p.radiusMm)) { p.radiusMm = newRadius; dirty = true; }

            float newHeight = GUILayout.HorizontalSlider(p.heightMm, 20f, 1000f);
            GUILayout.Label($"Height: {newHeight:F0} mm");
            if (!Mathf.Approximately(newHeight, p.heightMm)) { p.heightMm = newHeight; dirty = true; }

            int newZero = Mathf.RoundToInt(GUILayout.HorizontalSlider(p.zeroOffset, -p.nTheta, p.nTheta));
            GUILayout.Label($"Zero offset: {newZero}");
            if (newZero != p.zeroOffset) { p.zeroOffset = newZero; dirty = true; }

            bool positive = GUILayout.Toggle(p.direction > 0, "Direction +1");
            int newDirection = positive ? 1 : -1;
            if (newDirection != p.direction) { p.direction = newDirection; dirty = true; }

            float newLedSize = GUILayout.HorizontalSlider(simulation.ledSize, 0.002f, 0.03f);
            GUILayout.Label($"LED size: {newLedSize:F3} m");
            if (!Mathf.Approximately(newLedSize, simulation.ledSize)) { simulation.ledSize = newLedSize; dirty = true; }

            bool newRgb = GUILayout.Toggle(p.rgb, "RGB output (else mono)");
            if (newRgb != p.rgb) { p.rgb = newRgb; dirty = true; }

            GUILayout.Label("Pattern");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Text")) { simulation.pattern = TestPattern.Text; dirty = true; }
            if (GUILayout.Button("Stripe")) { simulation.pattern = TestPattern.VerticalStripe; dirty = true; }
            if (GUILayout.Button("Checker")) { simulation.pattern = TestPattern.Checkerboard; dirty = true; }
            GUILayout.EndHorizontal();

            if (dirty) GUILayout.Label("Pending changes: click Rebuild.");
            if (GUILayout.Button("Rebuild"))
            {
                simulation.Rebuild();
                status = "Rebuilt.";
            }

            GUILayout.Space(6);
            GUILayout.Label("Preview");
            float newPreview = GUILayout.HorizontalSlider(simulation.previewRevPerSecond, 0f, 2f);
            GUILayout.Label($"Preview speed: {newPreview:F2} rev/s");
            simulation.previewRevPerSecond = newPreview;
            simulation.previewPaused = GUILayout.Toggle(simulation.previewPaused, "Pause preview");
            simulation.rotate = GUILayout.Toggle(simulation.rotate, "Auto rotate");

            float newAngle = GUILayout.HorizontalSlider(simulation.angleDegrees, 0f, 360f);
            GUILayout.Label($"Angle: {newAngle:F1} deg");
            if (!Mathf.Approximately(newAngle, simulation.angleDegrees))
            {
                simulation.angleDegrees = newAngle;
                simulation.previewPaused = true;
            }

            GUILayout.Space(6);
            GUILayout.Label("Display");
            simulation.showAccumulated = GUILayout.Toggle(simulation.showAccumulated, "Show accumulated cylinder");
            simulation.showLiveColumn = GUILayout.Toggle(simulation.showLiveColumn, "Show live LED column");

            GUILayout.Space(6);
            GUILayout.Label("Export");
            if (GUILayout.Button("Export lookup .bin"))
            {
                string path = simulation.ExportLookup();
                status = string.IsNullOrEmpty(path) ? "Export failed." : "Exported: " + path;
            }
            if (!string.IsNullOrEmpty(simulation.LastExportPath))
            {
                GUILayout.Label("Last: " + simulation.LastExportPath);
            }
            if (!string.IsNullOrEmpty(status))
            {
                GUILayout.Label(status);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
