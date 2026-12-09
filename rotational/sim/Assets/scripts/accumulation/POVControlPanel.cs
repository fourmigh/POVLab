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
        private bool showPanel = true;
        private bool confirmVisible;
        private float confirmTimer;
        private bool wasPreviewPaused;
        private const float ConfirmSeconds = 5f;

        private void Awake()
        {
            if (simulation == null) simulation = FindObjectOfType<POVSimulation>();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (confirmVisible) CancelConfirm();
                else OpenConfirm();
            }

            if (!confirmVisible) return;
            confirmTimer -= Time.unscaledDeltaTime;
            if (confirmTimer <= 0f) QuitApplication();
        }

        private void OnGUI()
        {
            if (simulation == null)
            {
                GUI.Label(new Rect(12f, 12f, 420f, 24f), "POVLab: no POVSimulation found.");
                return;
            }

            if (!showPanel)
            {
                if (GUI.Button(new Rect(12f, 12f, 110f, 26f), "Controls")) showPanel = true;
                if (confirmVisible) DrawConfirmDialog();
                return;
            }

            SimParams p = simulation.sim;
            bool dirty = false;

            GUILayout.BeginArea(new Rect(12f, 12f, 450f, Mathf.Min(860f, Screen.height - 24f)), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll, false, false,
                GUILayout.Width(430f), GUILayout.Height(Mathf.Min(840f, Screen.height - 40f)));

            GUILayout.BeginHorizontal();
            GUILayout.Label("POVLab Control Panel");
            if (GUILayout.Button("Hide", GUILayout.Width(60f))) { showPanel = false; return; }
            GUILayout.EndHorizontal();
            GUILayout.Label($"angle={simulation.angleDegrees:F1} deg  slice={simulation.CurrentSliceIndex}/{p.nTheta}");
            GUILayout.Label($"physical={p.periodHz:F1} Hz  preview={simulation.previewRevPerSecond:F2} rev/s{(simulation.previewPaused ? " (paused)" : "")}");
            GUILayout.Label($"lookup={LookupExporter.HeaderSize + p.nTheta * p.nCol * p.nLed * p.Channels * p.BytesPerSample} bytes");
            float rpm = p.periodHz * 60f;
            float sliceUs = p.nTheta > 0 ? 1e6f / (p.periodHz * p.nTheta) : 0f;
            float dataRate = p.nTheta * p.nCol * p.nLed * p.Channels * p.BytesPerSample * p.periodHz / (1024f * 1024f);
            GUILayout.Label($"RPM={rpm:F0}  slice={sliceUs:F1} us  data={dataRate:F2} MB/s");
            GUILayout.Space(6);

            GUILayout.Label("Mode");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Strip")) SwitchMode(p, SimMode.Strip, ref dirty);
            if (GUILayout.Button("Panel")) SwitchMode(p, SimMode.Panel, ref dirty);
            GUILayout.EndHorizontal();

            if (p.mode == SimMode.Panel)
            {
                GUILayout.Space(6);
                GUILayout.Label("Panel");
                int newCols = Mathf.RoundToInt(GUILayout.HorizontalSlider(p.nCol, 4f, 64f));
                GUILayout.Label($"Columns: {newCols}");
                if (newCols != p.nCol) { p.nCol = newCols; dirty = true; }

                int newRows = Mathf.RoundToInt(GUILayout.HorizontalSlider(p.nLed, 4f, 64f));
                GUILayout.Label($"Rows: {newRows}");
                if (newRows != p.nLed) { p.nLed = newRows; dirty = true; }

                float newWidth = GUILayout.HorizontalSlider(p.panelWidthMm, 20f, 300f);
                GUILayout.Label($"Panel width: {newWidth:F0} mm");
                if (!Mathf.Approximately(newWidth, p.panelWidthMm))
                {
                    p.panelWidthMm = newWidth;
                    p.axisOffsetMm = Mathf.Clamp(p.axisOffsetMm, -newWidth * 0.5f, newWidth * 0.5f);
                    dirty = true;
                }

                float newHeight = GUILayout.HorizontalSlider(p.panelHeightMm, 20f, 300f);
                GUILayout.Label($"Panel height: {newHeight:F0} mm");
                if (!Mathf.Approximately(newHeight, p.panelHeightMm)) { p.panelHeightMm = newHeight; dirty = true; }

                float newAxis = GUILayout.HorizontalSlider(p.axisOffsetMm, -p.panelWidthMm * 0.5f, p.panelWidthMm * 0.5f);
                GUILayout.Label($"Axis offset: {newAxis:F1} mm");
                if (!Mathf.Approximately(newAxis, p.axisOffsetMm)) { p.axisOffsetMm = newAxis; dirty = true; }

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Center")) { p.axisOffsetMm = 0f; dirty = true; }
                if (GUILayout.Button("Left edge")) { p.axisOffsetMm = -p.panelWidthMm * 0.5f; dirty = true; }
                if (GUILayout.Button("Right edge")) { p.axisOffsetMm = p.panelWidthMm * 0.5f; dirty = true; }
                GUILayout.EndHorizontal();

                GUILayout.Label("Content");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Cube")) { simulation.panelContent = PanelContentType.CubeWireframe; dirty = true; }
                if (GUILayout.Button("Text")) { simulation.panelContent = PanelContentType.Text; dirty = true; }
                GUILayout.EndHorizontal();
                if (simulation.panelContent == PanelContentType.Text)
                {
                    simulation.panelText = GUILayout.TextField(simulation.panelText ?? "POV");
                }

                int newRes = Mathf.RoundToInt(GUILayout.HorizontalSlider(simulation.voxelResolution, 16f, 96f));
                GUILayout.Label($"Voxel resolution: {newRes}");
                if (newRes != simulation.voxelResolution) { simulation.voxelResolution = newRes; dirty = true; }

                float newHalf = GUILayout.HorizontalSlider(simulation.cubeHalfSize, 0.2f, 0.95f);
                GUILayout.Label($"Cube half size: {newHalf:F2}");
                if (!Mathf.Approximately(newHalf, simulation.cubeHalfSize)) { simulation.cubeHalfSize = newHalf; dirty = true; }
            }
            else
            {
                GUILayout.Space(6);
                GUILayout.Label("Strip");
                int newLed = Mathf.RoundToInt(GUILayout.HorizontalSlider(p.nLed, 8f, 256f));
                GUILayout.Label($"LEDs: {newLed}");
                if (newLed != p.nLed) { p.nLed = newLed; dirty = true; }

                float newRadius = GUILayout.HorizontalSlider(p.radiusMm, 20f, 500f);
                GUILayout.Label($"Radius: {newRadius:F0} mm");
                if (!Mathf.Approximately(newRadius, p.radiusMm)) { p.radiusMm = newRadius; dirty = true; }

                float newHeight = GUILayout.HorizontalSlider(p.heightMm, 20f, 1000f);
                GUILayout.Label($"Height: {newHeight:F0} mm");
                if (!Mathf.Approximately(newHeight, p.heightMm)) { p.heightMm = newHeight; dirty = true; }

                float newLedSize = GUILayout.HorizontalSlider(simulation.ledSize, 0.002f, 0.03f);
                GUILayout.Label($"LED size: {newLedSize:F3} m");
                if (!Mathf.Approximately(newLedSize, simulation.ledSize)) { simulation.ledSize = newLedSize; dirty = true; }

                GUILayout.Label("Pattern");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Text")) { simulation.pattern = TestPattern.Text; dirty = true; }
                if (GUILayout.Button("Stripe")) { simulation.pattern = TestPattern.VerticalStripe; dirty = true; }
                if (GUILayout.Button("Checker")) { simulation.pattern = TestPattern.Checkerboard; dirty = true; }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6);
            GUILayout.Label("POV Accumulation");
            simulation.liveAccumulation = GUILayout.Toggle(simulation.liveAccumulation, "Live accumulation (follow angle)");
            if (!simulation.liveAccumulation)
            {
                float progress = GUILayout.HorizontalSlider(simulation.staticProgress, 0f, 1f);
                GUILayout.Label($"Static progress: {progress * 100f:F0}%");
                simulation.staticProgress = progress;
            }
            GUILayout.Label($"Progress: {simulation.AccumulationProgress * 100f:F0}%");

            float threshold = GUILayout.HorizontalSlider(simulation.ledThreshold, 0f, 1f);
            GUILayout.Label($"LED threshold: {threshold:F2}");
            if (!Mathf.Approximately(threshold, simulation.ledThreshold)) { simulation.ledThreshold = threshold; dirty = true; }

            float pointSize = GUILayout.HorizontalSlider(simulation.pointSize, 0.0005f, 0.01f);
            GUILayout.Label($"Point size: {pointSize:F4} m");
            if (!Mathf.Approximately(pointSize, simulation.pointSize)) { simulation.pointSize = pointSize; dirty = true; }

            if (GUILayout.Button("Clear accumulation"))
            {
                simulation.angleDegrees = 0f;
                simulation.previewPaused = true;
                simulation.staticProgress = 0f;
                status = "Accumulation cleared.";
            }

            GUILayout.Space(6);
            GUILayout.Label("Sampling");
            int newThetaShared = Mathf.RoundToInt(GUILayout.HorizontalSlider(p.nTheta, 16f, 1024f));
            GUILayout.Label($"Theta slices: {newThetaShared}");
            if (newThetaShared != p.nTheta) { p.nTheta = newThetaShared; dirty = true; }

            int newZero = Mathf.RoundToInt(GUILayout.HorizontalSlider(p.zeroOffset, -p.nTheta, p.nTheta));
            GUILayout.Label($"Zero offset: {newZero}");
            if (newZero != p.zeroOffset) { p.zeroOffset = newZero; dirty = true; }

            bool positive = GUILayout.Toggle(p.direction > 0, "Direction +1");
            int newDirection = positive ? 1 : -1;
            if (newDirection != p.direction) { p.direction = newDirection; dirty = true; }

            float newPeriod = GUILayout.HorizontalSlider(p.periodHz, 1f, 120f);
            GUILayout.Label($"Refresh: {newPeriod:F1} Hz");
            p.periodHz = newPeriod;

            bool newRgb = GUILayout.Toggle(p.rgb, "RGB output (else mono)");
            if (newRgb != p.rgb) { p.rgb = newRgb; dirty = true; }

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
            string accumulatedLabel = p.mode == SimMode.Panel ? "Show accumulated volume" : "Show accumulated cylinder";
            string liveLabel = p.mode == SimMode.Panel ? "Show live panel" : "Show live LED column";
            simulation.showAccumulated = GUILayout.Toggle(simulation.showAccumulated, accumulatedLabel);
            simulation.showLiveColumn = GUILayout.Toggle(simulation.showLiveColumn, liveLabel);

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

            if (confirmVisible) DrawConfirmDialog();
        }

        private void OpenConfirm()
        {
            confirmVisible = true;
            confirmTimer = ConfirmSeconds;
            if (simulation != null)
            {
                wasPreviewPaused = simulation.previewPaused;
                simulation.previewPaused = true;
            }
        }

        private void CancelConfirm()
        {
            confirmVisible = false;
            if (simulation != null) simulation.previewPaused = wasPreviewPaused;
        }

        private void HidePanel()
        {
            showPanel = false;
            confirmVisible = false;
            if (simulation != null) simulation.previewPaused = wasPreviewPaused;
        }

        private void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void DrawConfirmDialog()
        {
            Color oldColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = oldColor;

            const float w = 460f;
            const float h = 230f;
            var rect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            GUI.Box(rect, "POVLab");

            GUILayout.BeginArea(new Rect(rect.x + 20f, rect.y + 42f, rect.width - 40f, rect.height - 62f));
            GUILayout.Label("Esc pressed. Hide the control panel or quit?");
            GUILayout.Label($"Auto-quit in {Mathf.Max(0f, confirmTimer):F1} s");

            Rect bar = GUILayoutUtility.GetRect(1f, 10f, GUILayout.ExpandWidth(true));
            GUI.Box(bar, GUIContent.none);
            GUI.color = new Color(0.3f, 0.8f, 1f, 1f);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(confirmTimer / ConfirmSeconds), bar.height), Texture2D.whiteTexture);
            GUI.color = oldColor;

            GUILayout.Space(10f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Hide panel")) HidePanel();
            if (GUILayout.Button("Quit now")) QuitApplication();
            if (GUILayout.Button("Cancel")) CancelConfirm();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private static void SwitchMode(SimParams p, SimMode mode, ref bool dirty)
        {
            if (p.mode == mode) return;
            p.mode = mode;
            if (mode == SimMode.Panel)
            {
                if (p.nCol < 4) p.nCol = 16;
                if (p.nLed < 4) p.nLed = 16;
                p.panelWidthMm = Mathf.Max(20f, p.panelWidthMm);
                p.panelHeightMm = Mathf.Max(20f, p.panelHeightMm);
                p.axisOffsetMm = Mathf.Clamp(p.axisOffsetMm, -p.panelWidthMm * 0.5f, p.panelWidthMm * 0.5f);
            }
            else
            {
                p.nCol = 1;
                p.nLed = Mathf.Max(8, p.nLed);
            }
            dirty = true;
        }
    }
}
