using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace POVLab
{
    /// <summary>
    /// Phase 1/2 visualisation:
    /// - Strip: a rotating single LED column showing a cylindrical surface
    /// - Panel: a rotating 2D LED panel showing slices of a 3D voxel volume
    /// </summary>
    public class POVSimulation : MonoBehaviour
    {
        [Header("Parameters")]
        public SimParams sim = new SimParams();

        [Header("Strip Source")]
        public Texture2D sourceTexture;
        public TestPattern pattern = TestPattern.Text;
        [Min(8)] public int sourceWidth = 512;
        [Min(8)] public int sourceHeight = 128;

        [Header("Panel Content")]
        public PanelContentType panelContent = PanelContentType.CubeWireframe;
        public string panelText = "POV";
        [Min(8)] public int voxelResolution = 64;
        [Range(0.1f, 0.98f)] public float cubeHalfSize = 0.7f;

        [Header("Display")]
        public bool showAccumulated = true;
        public bool showLiveColumn = true;
        public bool rotate = true;
        [Range(0f, 360f)] public float angleDegrees = 0f;
        [Min(0.001f)] public float ledSize = 0.012f;
        public bool configureCamera = true;

        [Header("Preview")]
        [Tooltip("Visual rotation speed for preview only; physical timing remains sim.periodHz.")]
        [Range(0f, 2f)] public float previewRevPerSecond = 0.2f;
        public bool previewPaused = false;

        [Header("POV Accumulation")]
        public bool liveAccumulation = true;
        [Range(0f, 1f)] public float staticProgress = 1f;
        [Range(0f, 1f)] public float ledThreshold = 0.08f;
        [Min(0.0002f)] public float pointSize = 0.002f;

        private GameObject accumulatedObject;
        private GameObject columnObject;
        private Mesh accumulatedMesh;
        private Material accumulatedMaterial;
        private Texture2D accumulatedTexture;
        private Material ledMaterial;
        private MeshRenderer[] ledRenderers;
        private MaterialPropertyBlock ledProperties;
        private Color32[] sourcePixels;
        private int sourcePixelWidth;
        private int sourcePixelHeight;
        private Texture2D generatedSource;

        private GameObject panelObject;
        private Mesh panelMesh;
        private Material panelMaterial;
        private Color32[] panelColors;
        private GameObject volumeObject;
        private Mesh volumeMesh;
        private Material volumeMaterial;
        private VoxelVolume volume;
        private PanelGeometry panelGeometry;

        public float AccumulationProgress => liveAccumulation
            ? Mathf.Repeat(angleDegrees, 360f) / 360f
            : Mathf.Clamp01(staticProgress);

        public string LastExportPath { get; private set; }

        private void Awake()
        {
            Rebuild();
            EnsureControlPanel();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (rotate && !previewPaused)
            {
                angleDegrees = Mathf.Repeat(angleDegrees + previewRevPerSecond * 360f * Time.deltaTime, 360f);
            }

            if (sim.mode == SimMode.Panel)
            {
                if (panelObject != null) panelObject.SetActive(showLiveColumn);
                if (volumeObject != null) volumeObject.SetActive(showAccumulated);
                UpdatePanel();
                if (volumeMaterial != null) volumeMaterial.SetFloat("_Progress", AccumulationProgress);
            }
            else
            {
                if (accumulatedObject != null) accumulatedObject.SetActive(showAccumulated);
                if (columnObject != null) columnObject.SetActive(showLiveColumn);
                UpdateColumn();
            }
        }

        [ContextMenu("Rebuild")]
        public void Rebuild()
        {
            ClearGenerated();
            try
            {
                sim.Validate();
            }
            catch (System.Exception ex)
            {
                Debug.LogError("POVSimulation: invalid parameters: " + ex.Message);
                return;
            }

            if (sim.mode == SimMode.Panel) RebuildPanel();
            else RebuildStrip();

            if (configureCamera) SetupCamera();
        }

        private void RebuildStrip()
        {
            if (sim.nCol != 1)
            {
                Debug.LogError("POVSimulation: Strip mode requires sim.nCol = 1.");
                return;
            }

            if (sourceTexture == null)
            {
                sourceTexture = TestPatternGenerator.Create(pattern, sourceWidth, sourceHeight);
                generatedSource = sourceTexture;
            }
            if (sourceTexture == null || !sourceTexture.isReadable)
            {
                Debug.LogError("POVSimulation: source texture must be readable.");
                return;
            }

            sourcePixels = sourceTexture.GetPixels32();
            sourcePixelWidth = sourceTexture.width;
            sourcePixelHeight = sourceTexture.height;

            BuildAccumulated();
            BuildColumn();
        }

        private void RebuildPanel()
        {
            if (sim.nCol < 2 || sim.nLed < 2)
            {
                // Migrate a scene created before panel mode existed.
                sim.nCol = 16;
                sim.nLed = 16;
            }
            panelGeometry = PanelGeometry.From(sim);
            volume = VoxelContent.Create(panelContent, voxelResolution, panelText, cubeHalfSize);
            BuildPanel();
            BuildVolume();
        }

        private void BuildAccumulated()
        {
            accumulatedTexture = new Texture2D(sim.nTheta, sim.nLed, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
                name = "POV Accumulated"
            };
            var pixels = new Color32[sim.nTheta * sim.nLed];
            for (int k = 0; k < sim.nTheta; k++)
            {
                for (int j = 0; j < sim.nLed; j++)
                {
                    Color32 color = SampleSource(k, j);
                    if (!sim.rgb)
                    {
                        byte l = CylindricalMapper.ToLuminance(color);
                        color = new Color32(l, l, l, 255);
                    }
                    pixels[j * sim.nTheta + k] = color;
                }
            }
            accumulatedTexture.SetPixels32(pixels);
            accumulatedTexture.Apply();

            accumulatedMesh = BuildCylinderMesh(sim.nTheta, sim.nLed, sim.RadiusMeters, sim.HeightMeters);
            accumulatedObject = new GameObject("Accumulated Cylinder");
            accumulatedObject.transform.SetParent(transform, false);
            var filter = accumulatedObject.AddComponent<MeshFilter>();
            filter.sharedMesh = accumulatedMesh;
            var renderer = accumulatedObject.AddComponent<MeshRenderer>();
            Shader shader = Shader.Find("Unlit/Texture");
            if (shader != null)
            {
                accumulatedMaterial = new Material(shader) { mainTexture = accumulatedTexture };
                renderer.sharedMaterial = accumulatedMaterial;
            }
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            accumulatedObject.SetActive(showAccumulated);
        }

        private void BuildColumn()
        {
            columnObject = new GameObject("LED Column");
            columnObject.transform.SetParent(transform, false);
            ledProperties = new MaterialPropertyBlock();
            ledRenderers = new MeshRenderer[sim.nLed];
            Shader shader = Shader.Find("Unlit/Color");
            ledMaterial = shader != null ? new Material(shader) : null;
            float radius = sim.RadiusMeters + Mathf.Max(ledSize, 0.01f);

            for (int j = 0; j < sim.nLed; j++)
            {
                GameObject led = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                led.name = "LED " + j;
                led.transform.SetParent(columnObject.transform, false);
                led.transform.localPosition = new Vector3(0f, sim.LedZ(j) / 1000f, radius);
                led.transform.localScale = Vector3.one * ledSize;
                var collider = led.GetComponent<Collider>();
                if (collider != null) DestroySafe(collider);
                var renderer = led.GetComponent<MeshRenderer>();
                if (ledMaterial != null) renderer.sharedMaterial = ledMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                ledRenderers[j] = renderer;
            }
            columnObject.SetActive(showLiveColumn);
            UpdateColumn();
        }

        private void UpdateColumn()
        {
            if (columnObject == null || ledRenderers == null || sourcePixels == null) return;
            columnObject.transform.localRotation = Quaternion.Euler(0f, angleDegrees, 0f);
            int slice = CurrentSliceIndex;
            for (int j = 0; j < sim.nLed; j++)
            {
                Color32 sampled = SampleSource(slice, j);
                Color color = sim.rgb
                    ? (Color)sampled
                    : new Color(sampled.r / 255f, sampled.g / 255f, sampled.b / 255f, 1f);
                ledProperties.SetColor("_Color", color);
                ledRenderers[j].SetPropertyBlock(ledProperties);
            }
        }

        private void BuildPanel()
        {
            panelMesh = BuildPanelLedMesh(panelGeometry);
            panelColors = new Color32[panelMesh.vertexCount];
            panelObject = new GameObject("Rotating LED Panel");
            panelObject.transform.SetParent(transform, false);
            var filter = panelObject.AddComponent<MeshFilter>();
            filter.sharedMesh = panelMesh;
            var renderer = panelObject.AddComponent<MeshRenderer>();
            Shader shader = Shader.Find("POV/VertexColor");
            if (shader != null)
            {
                panelMaterial = new Material(shader);
                renderer.sharedMaterial = panelMaterial;
            }
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            panelObject.SetActive(showLiveColumn);
            UpdatePanel();
        }

        private void UpdatePanel()
        {
            if (panelObject == null || panelMesh == null || volume == null || panelGeometry == null) return;
            if (panelColors == null || panelColors.Length != panelMesh.vertexCount)
                panelColors = new Color32[panelMesh.vertexCount];

            panelObject.transform.localRotation = Quaternion.Euler(0f, angleDegrees, 0f);
            float theta = angleDegrees * Mathf.Deg2Rad;

            for (int c = 0; c < sim.nCol; c++)
            {
                for (int j = 0; j < sim.nLed; j++)
                {
                    Color32 color = PanelMapper.Sample(sim, panelGeometry, volume, c, j, theta);
                    if (!sim.rgb)
                    {
                        byte l = CylindricalMapper.ToLuminance(color);
                        color = new Color32(l, l, l, 255);
                    }
                    int baseIndex = (c * sim.nLed + j) * 4;
                    panelColors[baseIndex] = color;
                    panelColors[baseIndex + 1] = color;
                    panelColors[baseIndex + 2] = color;
                    panelColors[baseIndex + 3] = color;
                }
            }

            panelMesh.colors32 = panelColors;
        }

        private void BuildVolume()
        {
            if (volume == null || panelGeometry == null) return;
            volumeMesh = BuildPovVolumeMesh(sim, panelGeometry, volume);
            if (volumeMesh == null) return;

            volumeObject = new GameObject("Accumulated Volume");
            volumeObject.transform.SetParent(transform, false);
            var filter = volumeObject.AddComponent<MeshFilter>();
            filter.sharedMesh = volumeMesh;
            var renderer = volumeObject.AddComponent<MeshRenderer>();
            Shader shader = Shader.Find("POV/VertexColorSlice");
            if (shader != null)
            {
                volumeMaterial = new Material(shader);
                volumeMaterial.SetFloat("_Progress", AccumulationProgress);
                renderer.sharedMaterial = volumeMaterial;
            }
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            volumeObject.SetActive(showAccumulated);
        }

        private static Mesh BuildPanelLedMesh(PanelGeometry geom)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            float halfX = (geom.widthMm / Mathf.Max(1, geom.cols)) * 0.35f / 1000f;
            float halfY = (geom.heightMm / Mathf.Max(1, geom.rows)) * 0.35f / 1000f;

            for (int c = 0; c < geom.cols; c++)
            {
                float x = (geom.ColumnX(c) - geom.axisOffsetMm) / 1000f;
                for (int j = 0; j < geom.rows; j++)
                {
                    float y = geom.RowZ(j) / 1000f;
                    int i = vertices.Count;
                    vertices.Add(new Vector3(x - halfX, y - halfY, 0f));
                    vertices.Add(new Vector3(x - halfX, y + halfY, 0f));
                    vertices.Add(new Vector3(x + halfX, y + halfY, 0f));
                    vertices.Add(new Vector3(x + halfX, y - halfY, 0f));
                    triangles.Add(i);
                    triangles.Add(i + 1);
                    triangles.Add(i + 2);
                    triangles.Add(i);
                    triangles.Add(i + 2);
                    triangles.Add(i + 3);
                }
            }

            var mesh = new Mesh { name = "POV LED Panel" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.colors32 = new Color32[vertices.Count];
            mesh.RecalculateBounds();
            return mesh;
        }

        private Mesh BuildPovVolumeMesh(SimParams simParams, PanelGeometry geom, VoxelVolume vol)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var colors = new List<Color32>();
            var uvs = new List<Vector2>();
            var seen = new HashSet<Vector3Int>();

            float dedup = Mathf.Max(0.0005f, pointSize * 0.6f);
            float half = Mathf.Max(0.0004f, pointSize * 0.5f);
            float threshold = Mathf.Clamp01(ledThreshold) * 255f;

            for (int k = 0; k < simParams.nTheta; k++)
            {
                float theta = (k + simParams.zeroOffset) * simParams.DeltaThetaRadians;
                float slice = (k + 1f) / Mathf.Max(1, simParams.nTheta);

                for (int c = 0; c < geom.cols; c++)
                {
                    geom.Column(c, out float radiusMm, out float side);
                    float phi = theta + side;
                    float r = radiusMm / 1000f;
                    float x = r * Mathf.Cos(phi);
                    float z = r * Mathf.Sin(phi);

                    for (int j = 0; j < geom.rows; j++)
                    {
                        Color32 color = PanelMapper.Sample(simParams, geom, vol, c, j, theta);
                        float brightness = simParams.rgb
                            ? Mathf.Max(color.r, Mathf.Max(color.g, color.b))
                            : CylindricalMapper.ToLuminance(color);
                        if (brightness < threshold) continue;

                        float y = geom.RowZ(j) / 1000f;
                        var key = new Vector3Int(
                            Mathf.RoundToInt(x / dedup),
                            Mathf.RoundToInt(y / dedup),
                            Mathf.RoundToInt(z / dedup));
                        if (!seen.Add(key)) continue;

                        Color32 outColor = simParams.rgb
                            ? color
                            : new Color32(
                                CylindricalMapper.ToLuminance(color),
                                CylindricalMapper.ToLuminance(color),
                                CylindricalMapper.ToLuminance(color),
                                255);
                        AddCube(vertices, triangles, colors, uvs, new Vector3(x, y, z), half, outColor, slice);
                    }
                }
            }

            if (vertices.Count == 0) return null;

            var mesh = new Mesh { name = "POV Volume", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.colors32 = colors.ToArray();
            mesh.uv = uvs.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddCube(List<Vector3> vertices, List<int> triangles, List<Color32> colors, List<Vector2> uvs, Vector3 center, float h, Color32 color, float slice)
        {
            int i = vertices.Count;
            vertices.Add(center + new Vector3(-h, -h, -h));
            vertices.Add(center + new Vector3(h, -h, -h));
            vertices.Add(center + new Vector3(h, h, -h));
            vertices.Add(center + new Vector3(-h, h, -h));
            vertices.Add(center + new Vector3(-h, -h, h));
            vertices.Add(center + new Vector3(h, -h, h));
            vertices.Add(center + new Vector3(h, h, h));
            vertices.Add(center + new Vector3(-h, h, h));

            int[] indices =
            {
                0,1,2, 0,2,3,
                4,6,5, 4,7,6,
                0,4,5, 0,5,1,
                1,5,6, 1,6,2,
                2,6,7, 2,7,3,
                3,7,4, 3,4,0
            };
            for (int k = 0; k < indices.Length; k++) triangles.Add(i + indices[k]);
            for (int k = 0; k < 8; k++)
            {
                colors.Add(color);
                uvs.Add(new Vector2(slice, 0f));
            }
        }

        public int CurrentSliceIndex
        {
            get
            {
                float normalized = Mathf.Repeat(angleDegrees, 360f) / 360f;
                return Mathf.Clamp(Mathf.FloorToInt(normalized * sim.nTheta), 0, sim.nTheta - 1);
            }
        }

        private Color32 SampleSource(int k, int j)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt(sim.SliceU(k) * sourcePixelWidth), 0, sourcePixelWidth - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(sim.LedV(j) * sourcePixelHeight), 0, sourcePixelHeight - 1);
            return sourcePixels[y * sourcePixelWidth + x];
        }

        private void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 10f;
            float radius = sim.mode == SimMode.Panel ? sim.PanelRmaxMeters : sim.RadiusMeters;
            float distance = Mathf.Max(radius * 4f, 0.5f);
            cam.transform.position = new Vector3(0f, 0f, distance);
            cam.transform.LookAt(Vector3.zero);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.04f, 0.05f, 1f);
        }

        private static Mesh BuildCylinderMesh(int nTheta, int nLed, float radius, float height)
        {
            int cols = nTheta + 1;
            int rows = Mathf.Max(2, nLed);
            var vertices = new Vector3[cols * rows];
            var uvs = new Vector2[cols * rows];
            var triangles = new int[nTheta * (rows - 1) * 6];

            for (int i = 0; i < cols; i++)
            {
                float u = (float)i / nTheta;
                float angle = u * 2f * Mathf.PI;
                float x = Mathf.Sin(angle) * radius;
                float z = Mathf.Cos(angle) * radius;
                for (int j = 0; j < rows; j++)
                {
                    float v = (float)j / (rows - 1);
                    int index = i * rows + j;
                    vertices[index] = new Vector3(x, -height * 0.5f + v * height, z);
                    uvs[index] = new Vector2(u, v);
                }
            }

            int t = 0;
            for (int i = 0; i < nTheta; i++)
            {
                for (int j = 0; j < rows - 1; j++)
                {
                    int a = i * rows + j;
                    int b = (i + 1) * rows + j;
                    int c = i * rows + j + 1;
                    int d = (i + 1) * rows + j + 1;
                    triangles[t++] = a;
                    triangles[t++] = b;
                    triangles[t++] = c;
                    triangles[t++] = b;
                    triangles[t++] = d;
                    triangles[t++] = c;
                }
            }

            var mesh = new Mesh { name = "POV Cylinder" };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public string ExportLookup()
        {
            string path = Path.Combine(Application.persistentDataPath, LookupExporter.DefaultFileName(sim));

            if (sim.mode == SimMode.Panel)
            {
                if (volume == null || panelGeometry == null)
                {
                    Debug.LogError("POVSimulation: panel volume is not built.");
                    return null;
                }
                int payloadSize;
                byte[] payload = PanelMapper.BuildLookup(sim, panelGeometry, volume, out payloadSize);
                LastExportPath = LookupExporter.WriteFile(path, sim, payload, true);
            }
            else
            {
                if (sourceTexture == null)
                {
                    Debug.LogError("POVSimulation: no source texture to export.");
                    return null;
                }
                LastExportPath = LookupExporter.WriteFile(path, sim, sourceTexture, true);
            }

            Debug.Log("POV lookup exported: " + LastExportPath);
            return LastExportPath;
        }

        private void EnsureControlPanel()
        {
            var panel = GetComponent<POVControlPanel>();
            if (panel == null) panel = gameObject.AddComponent<POVControlPanel>();
            panel.simulation = this;
        }

        private void ClearGenerated()
        {
            DestroySafe(accumulatedObject);
            DestroySafe(columnObject);
            DestroySafe(accumulatedMaterial);
            DestroySafe(ledMaterial);
            DestroySafe(accumulatedMesh);
            DestroySafe(accumulatedTexture);
            accumulatedObject = null;
            columnObject = null;
            accumulatedMaterial = null;
            ledMaterial = null;
            accumulatedMesh = null;
            accumulatedTexture = null;
            ledRenderers = null;
            sourcePixels = null;

            DestroySafe(panelObject);
            DestroySafe(volumeObject);
            DestroySafe(panelMaterial);
            DestroySafe(volumeMaterial);
            DestroySafe(panelMesh);
            DestroySafe(volumeMesh);
            panelObject = null;
            volumeObject = null;
            panelMaterial = null;
            volumeMaterial = null;
            panelMesh = null;
            volumeMesh = null;
            panelColors = null;
            volume = null;
            panelGeometry = null;

            if (generatedSource != null)
            {
                if (sourceTexture == generatedSource) sourceTexture = null;
                DestroySafe(generatedSource);
                generatedSource = null;
            }
        }

        private static void DestroySafe(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        private void OnDestroy()
        {
            ClearGenerated();
        }
    }
}
