#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace POVLab.Editor
{
    /// <summary>Adds the MVP simulation bootstrap to Assets/scenes/Main.scene.</summary>
    public static class POVSceneSetup
    {
        [MenuItem("POVLab/Setup MVP Scene")]
        public static void Setup()
        {
            const string scenePath = "Assets/scenes/Main.scene";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            var go = GameObject.Find("POV Simulation");
            if (go == null) go = new GameObject("POV Simulation");
            var sim = go.GetComponent<POVSimulation>();
            if (sim == null) sim = go.AddComponent<POVSimulation>();

            var panel = go.GetComponent<POVControlPanel>();
            if (panel == null) panel = go.AddComponent<POVControlPanel>();
            panel.simulation = sim;

            sim.sim.nTheta = 240;
            sim.sim.nCol = 16;
            sim.sim.nLed = 16;
            sim.sim.panelWidthMm = 100f;
            sim.sim.panelHeightMm = 100f;
            sim.sim.axisOffsetMm = 0f;
            sim.sim.radiusMm = 50f;
            sim.sim.heightMm = 100f;
            sim.sim.periodHz = 60f;
            sim.sim.zeroOffset = 0;
            sim.sim.direction = 1;
            sim.sim.rgb = false;
            sim.sim.bitsPerChannel = 8;
            sim.sim.mode = SimMode.Panel;
            sim.panelContent = PanelContentType.CubeWireframe;
            sim.panelText = "POV";
            sim.voxelResolution = 64;
            sim.cubeHalfSize = 0.7f;
            sim.liveAccumulation = true;
            sim.staticProgress = 1f;
            sim.ledThreshold = 0.08f;
            sim.pointSize = 0.002f;
            sim.pattern = TestPattern.Text;
            sim.showAccumulated = true;
            sim.showLiveColumn = true;
            sim.rotate = true;
            sim.previewRevPerSecond = 0.2f;
            sim.previewPaused = false;
            sim.configureCamera = true;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("POV MVP scene setup complete: " + scenePath);
        }
    }
}
#endif
