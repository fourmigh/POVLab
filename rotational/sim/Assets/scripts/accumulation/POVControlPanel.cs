using UnityEngine;

namespace POVLab
{
    /// <summary>
    /// Runtime IMGUI control panel for the standalone player.
    /// Adds itself automatically from POVSimulation.Awake if the scene has no panel.
    /// All user-facing text comes from StreamingAssets/i18n/*.json.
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
        private Font uiFont;
        private bool fontApplied;
        private const float ConfirmSeconds = 5f;

        private void Awake()
        {
            Localization.Initialize();
            uiFont = Resources.Load<Font>("Fonts/NotoSansSC-Regular");
            if (uiFont == null)
            {
                uiFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei", "SimHei", "Noto Sans CJK SC", "Arial" }, 14);
            }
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
            ApplyFont();

            if (simulation == null)
            {
                GUI.Label(new Rect(12f, 12f, 420f, 24f), Localization.Get("ui.no_sim"));
                return;
            }

            if (!showPanel)
            {
                if (GUI.Button(new Rect(12f, 12f, 120f, 26f), Localization.Get("ui.controls"))) showPanel = true;
                if (confirmVisible) DrawConfirmDialog();
                return;
            }

            SimParams p = simulation.sim;
            bool dirty = false;

            GUILayout.BeginArea(new Rect(12f, 12f, 450f, Mathf.Min(880f, Screen.height - 24f)), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll, false, false,
                GUILayout.Width(430f), GUILayout.Height(Mathf.Min(860f, Screen.height - 40f)));

            GUILayout.BeginHorizontal();
            GUILayout.Label(Localization.Get("ui.title"));
            if (GUILayout.Button(Localization.Get("ui.hide"), GUILayout.Width(70f))) { showPanel = false; return; }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label(Localization.Get("ui.language"));
            var languages = Localization.Languages;
            for (int i = 0; i < languages.Count; i++)
            {
                LanguageInfo language = languages[i];
                if (GUILayout.Button(language.Name)) Localization.SetLanguage(language.Code);
            }
            if (GUILayout.Button(Localization.Get("ui.reload"))) Localization.Reload();
            GUILayout.EndHorizontal();

            string paused = simulation.previewPaused ? Localization.Get("status.paused") : "";
            GUILayout.Label(Localization.Format("status.angle_slice",
                simulation.angleDegrees, simulation.CurrentSliceIndex, p.nTheta));
            GUILayout.Label(Localization.Format("status.physical_preview",
                p.periodHz, simulation.previewRevPerSecond) + paused);
            GUILayout.Label(Localization.Format("status.lookup",
                LookupExporter.HeaderSize + p.nTheta * p.nCol * p.nLed * p.Channels * p.BytesPerSample));

            float rpm = p.periodHz * 60f;
            float sliceUs = p.nTheta > 0 ? 1e6f / (p.periodHz * p.nTheta) : 0f;
            float dataRate = p.nTheta * p.nCol * p.nLed * p.Channels * p.BytesPerSample * p.periodHz / (1024f * 1024f);
            GUILayout.Label(Localization.Format("status.timing", rpm, sliceUs, dataRate));
            GUILayout.Space(6);

            GUILayout.Label(Localization.Get("section.mode"));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Localization.Get("mode.strip"))) SwitchMode(p, SimMode.Strip, ref dirty);
            if (GUILayout.Button(Localization.Get("mode.panel"))) SwitchMode(p, SimMode.Panel, ref dirty);
            GUILayout.EndHorizontal();

            if (p.mode == SimMode.Panel)
            {
                GUILayout.Space(6);
                GUILayout.Label(Localization.Get("section.panel"));

                int newCols = Mathf.RoundToInt(GUILayout.HorizontalSlider(p.nCol, 4f, 64f));
                GUILayout.Label(Localization.Format("field.columns", newCols));
                if (newCols != p.nCol) { p.nCol = newCols; dirty = true; }

                int newRows = Mathf.RoundToInt(GUILayout.HorizontalSlider(p.nLed, 4f, 64f));
                GUILayout.Label(Localization.Format("field.rows", newRows));
                if (newRows != p.nLed) { p.nLed = newRows; dirty = true; }

                float newWidth = GUILayout.HorizontalSlider(p.panelWidthMm, 20f, 300f);
                GUILayout.Label(Localization.Format("field.panel_width", newWidth));
                if (!Mathf.Approximately(newWidth, p.panelWidthMm))
                {
                    p.panelWidthMm = newWidth;
                    p.axisOffsetMm = Mathf.Clamp(p.axisOffsetMm, -newWidth * 0.5f, newWidth * 0.5f);
                    dirty = true;
                }

                float newHeight = GUILayout.HorizontalSlider(p.panelHeightMm, 20f, 300f);
                GUILayout.Label(Localization.Format("field.panel_height", newHeight));
                if (!Mathf.Approximately(newHeight, p.panelHeightMm)) { p.panelHeightMm = newHeight; dirty = true; }

                float newAxis = GUILayout.HorizontalSlider(p.axisOffsetMm, -p.panelWidthMm * 0.5f, p.panelWidthMm * 0.5f);
                GUILayout.Label(Localization.Format("field.axis_offset", newAxis));
                if (!Mathf.Approximately(newAxis, p.axisOffsetMm)) { p.axisOffsetMm = newAxis; dirty = true; }

                GUILayout.BeginHorizontal();
                if (GUILayout.Button(Localization.Get("button.center"))) { p.axisOffsetMm = 0f; dirty = true; }
                if (GUILayout.Button(Localization.Get("button.left_edge"))) { p.axisOffsetMm = -p.panelWidthMm * 0.5f; dirty = true; }
                if (GUILayout.Button(Localization.Get("button.right_edge"))) { p.axisOffsetMm = p.panelWidthMm * 0.5f; dirty = true; }
                GUILayout.EndHorizontal();

                GUILayout.Label(Localization.Get("section.content"));
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(Localization.Get("content.cube"))) { simulation.panelContent = PanelContentType.CubeWireframe; dirty = true; }
                if (GUILayout.Button(Localization.Get("content.text"))) { simulation.panelContent = PanelContentType.Text; dirty = true; }
                GUILayout.EndHorizontal();
                if (simulation.panelContent == PanelContentType.Text)
                {
                    simulation.panelText = GUILayout.TextField(simulation.panelText ?? "POV");
                }

                int newRes = Mathf.RoundToInt(GUILayout.HorizontalSlider(simulation.voxelResolution, 16f, 96f));
                GUILayout.Label(Localization.Format("field.voxel_resolution", newRes));
                if (newRes != simulation.voxelResolution) { simulation.voxelResolution = newRes; dirty = true; }

                float newHalf = GUILayout.HorizontalSlider(simulation.cubeHalfSize, 0.2f, 0.95f);
                GUILayout.Label(Localization.Format("field.cube_half_size", newHalf));
                if (!Mathf.Approximately(newHalf, simulation.cubeHalfSize)) { simulation.cubeHalfSize = newHalf; dirty = true; }
            }
            else
            {
                GUILayout.Space(6);
                GUILayout.Label(Localization.Get("section.strip"));

                int newLed = Mathf.RoundToInt(GUILayout.HorizontalSlider(p.nLed, 8f, 256f));
                GUILayout.Label(Localization.Format("field.leds", newLed));
                if (newLed != p.nLed) { p.nLed = newLed; dirty = true; }

                float newRadius = GUILayout.HorizontalSlider(p.radiusMm, 20f, 500f);
                GUILayout.Label(Localization.Format("field.radius", newRadius));
                if (!Mathf.Approximately(newRadius, p.radiusMm)) { p.radiusMm = newRadius; dirty = true; }

                float newHeight = GUILayout.HorizontalSlider(p.heightMm, 20f, 1000f);
                GUILayout.Label(Localization.Format("field.height", newHeight));
                if (!Mathf.Approximately(newHeight, p.heightMm)) { p.heightMm = newHeight; dirty = true; }

                float newLedSize = GUILayout.HorizontalSlider(simulation.ledSize, 0.002f, 0.03f);
                GUILayout.Label(Localization.Format("field.led_size", newLedSize));
                if (!Mathf.Approximately(newLedSize, simulation.ledSize)) { simulation.ledSize = newLedSize; dirty = true; }

                GUILayout.Label(Localization.Get("section.pattern"));
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(Localization.Get("pattern.text"))) { simulation.pattern = TestPattern.Text; dirty = true; }
                if (GUILayout.Button(Localization.Get("pattern.stripe"))) { simulation.pattern = TestPattern.VerticalStripe; dirty = true; }
                if (GUILayout.Button(Localization.Get("pattern.checker"))) { simulation.pattern = TestPattern.Checkerboard; dirty = true; }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6);
            GUILayout.Label(Localization.Get("section.accumulation"));
            simulation.liveAccumulation = GUILayout.Toggle(simulation.liveAccumulation, Localization.Get("field.live_accumulation"));
            if (!simulation.liveAccumulation)
            {
                float progress = GUILayout.HorizontalSlider(simulation.staticProgress, 0f, 1f);
                GUILayout.Label(Localization.Format("field.static_progress", progress * 100f));
                simulation.staticProgress = progress;
            }
            GUILayout.Label(Localization.Format("field.progress", simulation.AccumulationProgress * 100f));

            float threshold = GUILayout.HorizontalSlider(simulation.ledThreshold, 0f, 1f);
            GUILayout.Label(Localization.Format("field.led_threshold", threshold));
            if (!Mathf.Approximately(threshold, simulation.ledThreshold)) { simulation.ledThreshold = threshold; dirty = true; }

            float pointSize = GUILayout.HorizontalSlider(simulation.pointSize, 0.0005f, 0.01f);
            GUILayout.Label(Localization.Format("field.point_size", pointSize));
            if (!Mathf.Approximately(pointSize, simulation.pointSize)) { simulation.pointSize = pointSize; dirty = true; }

            if (GUILayout.Button(Localization.Get("button.clear_accumulation")))
            {
                simulation.angleDegrees = 0f;
                simulation.previewPaused = true;
                simulation.staticProgress = 0f;
                status = Localization.Get("status.cleared");
            }

            GUILayout.Space(6);
            GUILayout.Label(Localization.Get("section.sampling"));
            int newThetaShared = Mathf.RoundToInt(GUILayout.HorizontalSlider(p.nTheta, 16f, 1024f));
            GUILayout.Label(Localization.Format("field.theta_slices", newThetaShared));
            if (newThetaShared != p.nTheta) { p.nTheta = newThetaShared; dirty = true; }

            int newZero = Mathf.RoundToInt(GUILayout.HorizontalSlider(p.zeroOffset, -p.nTheta, p.nTheta));
            GUILayout.Label(Localization.Format("field.zero_offset", newZero));
            if (newZero != p.zeroOffset) { p.zeroOffset = newZero; dirty = true; }

            bool positive = GUILayout.Toggle(p.direction > 0, Localization.Get("field.direction"));
            int newDirection = positive ? 1 : -1;
            if (newDirection != p.direction) { p.direction = newDirection; dirty = true; }

            float newPeriod = GUILayout.HorizontalSlider(p.periodHz, 1f, 120f);
            GUILayout.Label(Localization.Format("field.refresh", newPeriod));
            p.periodHz = newPeriod;

            bool newRgb = GUILayout.Toggle(p.rgb, Localization.Get("field.rgb"));
            if (newRgb != p.rgb) { p.rgb = newRgb; dirty = true; }

            if (dirty) GUILayout.Label(Localization.Get("status.pending"));
            if (GUILayout.Button(Localization.Get("button.rebuild")))
            {
                simulation.Rebuild();
                status = Localization.Get("status.rebuilt");
            }

            GUILayout.Space(6);
            GUILayout.Label(Localization.Get("section.preview"));
            float newPreview = GUILayout.HorizontalSlider(simulation.previewRevPerSecond, 0f, 2f);
            GUILayout.Label(Localization.Format("field.preview_speed", newPreview));
            simulation.previewRevPerSecond = newPreview;
            simulation.previewPaused = GUILayout.Toggle(simulation.previewPaused, Localization.Get("field.pause"));
            simulation.rotate = GUILayout.Toggle(simulation.rotate, Localization.Get("field.auto_rotate"));

            float newAngle = GUILayout.HorizontalSlider(simulation.angleDegrees, 0f, 360f);
            GUILayout.Label(Localization.Format("field.angle", newAngle));
            if (!Mathf.Approximately(newAngle, simulation.angleDegrees))
            {
                simulation.angleDegrees = newAngle;
                simulation.previewPaused = true;
            }

            GUILayout.Space(6);
            GUILayout.Label(Localization.Get("section.display"));
            string accumulatedKey = p.mode == SimMode.Panel ? "field.show_volume" : "field.show_cylinder";
            string liveKey = p.mode == SimMode.Panel ? "field.show_panel" : "field.show_column";
            simulation.showAccumulated = GUILayout.Toggle(simulation.showAccumulated, Localization.Get(accumulatedKey));
            simulation.showLiveColumn = GUILayout.Toggle(simulation.showLiveColumn, Localization.Get(liveKey));

            GUILayout.Space(6);
            GUILayout.Label(Localization.Get("section.export"));
            if (GUILayout.Button(Localization.Get("button.export")))
            {
                string path = simulation.ExportLookup();
                status = string.IsNullOrEmpty(path)
                    ? Localization.Get("status.export_failed")
                    : Localization.Format("status.exported", path);
            }
            if (!string.IsNullOrEmpty(simulation.LastExportPath))
            {
                GUILayout.Label(Localization.Format("field.last_export", simulation.LastExportPath));
            }
            if (!string.IsNullOrEmpty(status))
            {
                GUILayout.Label(status);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();

            if (confirmVisible) DrawConfirmDialog();
        }

        private void ApplyFont()
        {
            if (fontApplied) return;
            fontApplied = true;
            if (uiFont == null) return;

            GUI.skin.font = uiFont;
            GUI.skin.label.fontSize = 14;
            GUI.skin.button.fontSize = 14;
            GUI.skin.toggle.fontSize = 14;
            GUI.skin.textField.fontSize = 14;
            GUI.skin.textArea.fontSize = 14;
            GUI.skin.box.fontSize = 14;
            GUI.skin.window.fontSize = 14;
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
            GUI.Box(rect, Localization.Get("ui.title"));

            GUILayout.BeginArea(new Rect(rect.x + 20f, rect.y + 42f, rect.width - 40f, rect.height - 62f));
            GUILayout.Label(Localization.Get("dialog.message"));
            GUILayout.Label(Localization.Format("dialog.auto_quit", Mathf.Max(0f, confirmTimer)));

            Rect bar = GUILayoutUtility.GetRect(1f, 10f, GUILayout.ExpandWidth(true));
            GUI.Box(bar, GUIContent.none);
            GUI.color = new Color(0.3f, 0.8f, 1f, 1f);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(confirmTimer / ConfirmSeconds), bar.height), Texture2D.whiteTexture);
            GUI.color = oldColor;

            GUILayout.Space(10f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Localization.Get("dialog.hide"))) HidePanel();
            if (GUILayout.Button(Localization.Get("dialog.quit"))) QuitApplication();
            if (GUILayout.Button(Localization.Get("dialog.cancel"))) CancelConfirm();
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
