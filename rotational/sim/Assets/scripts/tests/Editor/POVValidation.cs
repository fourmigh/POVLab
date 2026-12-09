#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace POVLab.Editor
{
    /// <summary>
    /// Batch-mode validation for the v0 mapping and lookup format.
    /// Run with:
    ///   Tuanjie.exe -batchmode -nographics -quit -projectPath ... -executeMethod POVLab.Editor.POVValidation.Run
    /// Optional env var POV_EXPORT_PATH selects the exported .bin path.
    /// </summary>
    public static class POVValidation
    {
        private static int failures;

        [MenuItem("POVLab/Run Validation")]
        public static void Run()
        {
            failures = 0;
            try
            {
                TestCrcKnownVector();
                TestStripe();
                TestZeroOffset();
                TestSeam();
                TestRgb();
                TestExport();
                TestSimulationBuild();
                TestPanelGeometry();
                TestPanelExport();
                TestPanelSimulationBuild();
                TestLocalization();
            }
            catch (Exception ex)
            {
                failures++;
                Debug.LogError("POV validation exception: " + ex);
            }

            if (failures == 0)
            {
                Debug.Log("POV validation passed.");
            }
            else
            {
                Debug.LogError($"POV validation failed: {failures} failure(s).");
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(failures == 0 ? 0 : 1);
            }
        }

        private static void Check(bool condition, string message)
        {
            if (condition) return;
            failures++;
            Debug.LogError("CHECK FAILED: " + message);
        }

        private static Texture2D MakeTexture(int width, int height, Func<int, int, Color32> pixel)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = pixel(x, y);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static SimParams Params(int nTheta, int nLed, bool rgb = false)
        {
            return new SimParams
            {
                mode = SimMode.Strip,
                nTheta = nTheta,
                nLed = nLed,
                nCol = 1,
                rgb = rgb,
                bitsPerChannel = 8,
                radiusMm = 100f,
                heightMm = 200f,
                periodHz = 60f,
                zeroOffset = 0,
                direction = 1
            };
        }

        private static void TestCrcKnownVector()
        {
            uint crc = Crc32.Compute(Encoding.ASCII.GetBytes("123456789"));
            Check(crc == 0xCBF43926u, $"CRC32 known vector: expected CBF43926, got {crc:X8}");
        }

        private static void TestStripe()
        {
            var p = Params(8, 4);
            var tex = MakeTexture(8, 4, (x, y) => x == 0 ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255));
            try
            {
                int size;
                byte[] data = CylindricalMapper.BuildLookup(p, tex, out size);
                Check(size == 8 * 1 * 4, $"stripe payload size: expected 32, got {size}");
                for (int j = 0; j < 4; j++)
                {
                    Check(data[j] == 255, $"stripe slice 0 LED {j} should be white, got {data[j]}");
                }
                for (int k = 1; k < 8; k++)
                {
                    for (int j = 0; j < 4; j++)
                    {
                        int index = k * 4 + j;
                        Check(data[index] == 0, $"stripe slice {k} LED {j} should be black, got {data[index]}");
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        private static void TestZeroOffset()
        {
            var p = Params(8, 4);
            p.zeroOffset = 1;
            var tex = MakeTexture(8, 4, (x, y) => x == 0 ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255));
            try
            {
                int size;
                byte[] data = CylindricalMapper.BuildLookup(p, tex, out size);
                Check(data[0] == 0, "zeroOffset=1: slice 0 should sample source column 1 (black)");
                int last = 7 * 4;
                Check(data[last] == 255, "zeroOffset=1: slice 7 should wrap to source column 0 (white)");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        private static void TestSeam()
        {
            var p = Params(8, 1);
            var tex = MakeTexture(8, 1, (x, y) => x == 0 ? new Color32(255, 255, 255, 255) : (x == 7 ? new Color32(128, 128, 128, 255) : new Color32(0, 0, 0, 255)));
            try
            {
                int size;
                byte[] data = CylindricalMapper.BuildLookup(p, tex, out size);
                Check(size == 8, $"seam payload size: expected 8, got {size}");
                Check(data[0] == 255, $"seam: slice 0 expected 255, got {data[0]}");
                Check(data[7] == 128, $"seam: slice 7 expected 128, got {data[7]}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        private static void TestRgb()
        {
            var p = Params(4, 1, rgb: true);
            var tex = MakeTexture(4, 1, (x, y) =>
            {
                switch (x)
                {
                    case 0: return new Color32(255, 0, 0, 255);
                    case 1: return new Color32(0, 255, 0, 255);
                    case 2: return new Color32(0, 0, 255, 255);
                    default: return new Color32(255, 255, 255, 255);
                }
            });
            try
            {
                int size;
                byte[] data = CylindricalMapper.BuildLookup(p, tex, out size);
                Check(size == 4 * 3, $"rgb payload size: expected 12, got {size}");
                Check(data[0] == 255 && data[1] == 0 && data[2] == 0, "rgb slice 0 should be red");
                Check(data[3] == 0 && data[4] == 255 && data[5] == 0, "rgb slice 1 should be green");
                Check(data[6] == 0 && data[7] == 0 && data[8] == 255, "rgb slice 2 should be blue");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        private static void TestExport()
        {
            var p = Params(8, 4);
            p.zeroOffset = 2;
            p.direction = -1;
            var tex = MakeTexture(8, 4, (x, y) => x == 2 ? new Color32(200, 200, 200, 255) : new Color32(0, 0, 0, 255));
            try
            {
                int payloadSize;
                byte[] payload = CylindricalMapper.BuildLookup(p, tex, out payloadSize);
                byte[] file = LookupExporter.BuildFile(p, tex, true);

                Check(file.Length == LookupExporter.HeaderSize + payloadSize, $"export size: expected {LookupExporter.HeaderSize + payloadSize}, got {file.Length}");
                Check(file[0] == 'P' && file[1] == 'O' && file[2] == 'V' && file[3] == 'L', "export magic");
                Check(BitConverter.ToUInt16(file, 4) == 1, "export version");
                Check(BitConverter.ToUInt16(file, 6) == 32, "export header size");
                Check(file[8] == 0, "export axis should be theta (0)");
                Check(file[9] == 1, "export channels should be mono (1)");
                Check(file[10] == 8, "export bits should be 8");
                Check(file[11] == 0, "export layout should be slice-major (0)");
                Check(BitConverter.ToUInt16(file, 12) == 8, "export n_slice");
                Check(BitConverter.ToUInt16(file, 14) == 1, "export n_col");
                Check(BitConverter.ToUInt16(file, 16) == 4, "export n_led");
                Check(BitConverter.ToInt16(file, 18) == 2, "export zero_offset");
                Check((sbyte)file[20] == -1, "export direction");
                Check(file[21] == 1, "export flags should contain CRC32");
                Check(BitConverter.ToUInt32(file, 24) == (uint)payloadSize, "export payload_size");
                Check(BitConverter.ToUInt32(file, 28) == Crc32.Compute(payload), "export CRC32");

                for (int i = 0; i < payloadSize; i++)
                {
                    Check(file[LookupExporter.HeaderSize + i] == payload[i], $"export payload byte {i}");
                }

                string path = Environment.GetEnvironmentVariable("POV_EXPORT_PATH");
                if (string.IsNullOrWhiteSpace(path))
                {
                    path = Path.Combine(Application.persistentDataPath, "pov_validation.bin");
                }
                LookupExporter.WriteFile(path, p, tex, true);
                Debug.Log("POV export written to: " + Path.GetFullPath(path));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        private static void TestSimulationBuild()
        {
            var go = new GameObject("POVSimulationValidation");
            Texture2D tex = null;
            try
            {
                var sim = go.AddComponent<POVSimulation>();
                sim.sim = Params(8, 4);
                tex = MakeTexture(8, 4, (x, y) => new Color32(255, 255, 255, 255));
                sim.sourceTexture = tex;
                sim.configureCamera = false;
                sim.Rebuild();

                Check(sim.transform.childCount >= 2, $"simulation children: expected >= 2, got {sim.transform.childCount}");
                var renderers = go.GetComponentsInChildren<MeshRenderer>();
                Check(renderers.Length >= 5, $"simulation renderers: expected >= 5, got {renderers.Length}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        private static void TestPanelGeometry()
        {
            var p = new SimParams
            {
                mode = SimMode.Panel,
                nTheta = 8,
                nCol = 4,
                nLed = 4,
                panelWidthMm = 100f,
                panelHeightMm = 100f,
                axisOffsetMm = 0f
            };
            var g = PanelGeometry.From(p);
            Check(Mathf.Approximately(g.ColumnX(0), -37.5f), $"panel column 0 x: {g.ColumnX(0)}");

            g.Column(0, out float r0, out float s0);
            Check(Mathf.Approximately(r0, 37.5f), $"centre axis column 0 radius: {r0}");
            Check(Mathf.Approximately(s0, Mathf.PI), $"centre axis column 0 side: {s0}");

            g.Column(2, out float r2, out float s2);
            Check(Mathf.Approximately(r2, 12.5f), $"centre axis column 2 radius: {r2}");
            Check(Mathf.Approximately(s2, 0f), $"centre axis column 2 side: {s2}");

            p.axisOffsetMm = -50f;
            g = PanelGeometry.From(p);
            g.Column(0, out float er0, out float es0);
            Check(Mathf.Approximately(er0, 12.5f), $"edge axis column 0 radius: {er0}");
            Check(Mathf.Approximately(es0, 0f), $"edge axis column 0 side: {es0}");

            g.Column(3, out float er3, out float es3);
            Check(Mathf.Approximately(er3, 87.5f), $"edge axis column 3 radius: {er3}");
            Check(Mathf.Approximately(es3, 0f), $"edge axis column 3 side: {es3}");
            Check(Mathf.Approximately(g.RmaxMm, 100f), $"edge axis Rmax: {g.RmaxMm}");
        }

        private static void TestPanelExport()
        {
            var p = new SimParams
            {
                mode = SimMode.Panel,
                nTheta = 8,
                nCol = 4,
                nLed = 4,
                panelWidthMm = 100f,
                panelHeightMm = 100f,
                axisOffsetMm = 0f,
                zeroOffset = 0,
                direction = 1,
                rgb = false,
                bitsPerChannel = 8
            };
            var g = PanelGeometry.From(p);
            var vol = new VoxelVolume(8);
            var white = new Color32(255, 255, 255, 255);
            for (int z = 0; z < vol.resolution; z++)
            {
                for (int y = 0; y < vol.resolution; y++)
                {
                    for (int x = 0; x < vol.resolution; x++)
                    {
                        vol.Set(x, y, z, white);
                    }
                }
            }

            int payloadSize;
            byte[] payload = PanelMapper.BuildLookup(p, g, vol, out payloadSize);
            Check(payloadSize == 8 * 4 * 4, $"panel payload size: expected 128, got {payloadSize}");
            for (int i = 0; i < payloadSize; i++)
            {
                if (payload[i] != 255) { Check(false, $"panel payload byte {i} expected 255, got {payload[i]}"); break; }
            }

            byte[] file = LookupExporter.BuildFile(p, payload, true);
            Check(file.Length == LookupExporter.HeaderSize + payloadSize, $"panel export size: expected {LookupExporter.HeaderSize + payloadSize}, got {file.Length}");
            Check(BitConverter.ToUInt16(file, 12) == 8, "panel export n_slice");
            Check(BitConverter.ToUInt16(file, 14) == 4, "panel export n_col");
            Check(BitConverter.ToUInt16(file, 16) == 4, "panel export n_led");
            Check(BitConverter.ToUInt32(file, 24) == (uint)payloadSize, "panel export payload_size");
            Check(BitConverter.ToUInt32(file, 28) == Crc32.Compute(payload), "panel export CRC32");

            string path = Environment.GetEnvironmentVariable("POV_PANEL_EXPORT_PATH");
            if (string.IsNullOrWhiteSpace(path))
            {
                path = Path.Combine(Application.persistentDataPath, "pov_panel_validation.bin");
            }
            LookupExporter.WriteFile(path, p, payload, true);
            Debug.Log("POV panel export written to: " + Path.GetFullPath(path));
        }

        private static void TestPanelSimulationBuild()
        {
            var go = new GameObject("POVPanelValidation");
            try
            {
                var sim = go.AddComponent<POVSimulation>();
                sim.sim = new SimParams
                {
                    mode = SimMode.Panel,
                    nTheta = 64,
                    nCol = 16,
                    nLed = 16,
                    panelWidthMm = 100f,
                    panelHeightMm = 100f,
                    axisOffsetMm = 0f
                };
                sim.panelContent = PanelContentType.CubeWireframe;
                sim.voxelResolution = 32;
                sim.configureCamera = false;
                sim.Rebuild();

                Check(sim.transform.childCount >= 2, $"panel simulation children: expected >= 2, got {sim.transform.childCount}");
                var renderers = go.GetComponentsInChildren<MeshRenderer>();
                Check(renderers.Length >= 1, $"panel simulation renderers: expected >= 1, got {renderers.Length}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void TestLocalization()
        {
            Localization.Initialize();
            Check(Localization.Languages.Count >= 2, $"localization languages: expected >= 2, got {Localization.Languages.Count}");
            Check(Localization.SetLanguage("zh-CN"), "localization: cannot select zh-CN");
            Check(Localization.Get("ui.title") != "ui.title", "localization: ui.title missing in zh-CN");
            Check(Localization.Get("ui.title").Contains("控制面板"), $"localization: zh-CN ui.title = {Localization.Get("ui.title")}");
            Check(Localization.SetLanguage("en-US"), "localization: cannot select en-US");
            Check(Localization.Get("ui.title") == "POVLab Control Panel", $"localization: en-US ui.title = {Localization.Get("ui.title")}");
        }
    }
}
#endif
