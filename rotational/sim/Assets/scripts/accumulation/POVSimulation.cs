using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace POVLab
{
    /// <summary>
    /// Minimal Phase 1 visualisation:
    /// - a cylinder showing the accumulated cylindrical unwrap
    /// - a rotating column of LEDs showing the current slice
    /// </summary>
    public class POVSimulation : MonoBehaviour
    {
        [Header("Parameters")]
        public SimParams sim = new SimParams();

        [Header("Source")]
        public Texture2D sourceTexture;
        public TestPattern pattern = TestPattern.Text;
        [Min(8)] public int sourceWidth = 512;
        [Min(8)] public int sourceHeight = 128;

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
            if (accumulatedObject != null) accumulatedObject.SetActive(showAccumulated);
            if (columnObject != null) columnObject.SetActive(showLiveColumn);
            UpdateColumn();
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
            if (configureCamera) SetupCamera();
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
            float distance = Mathf.Max(sim.RadiusMeters * 4f, 0.5f);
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

        public string ExportLookup()
        {
            if (sourceTexture == null)
            {
                Debug.LogError("POVSimulation: no source texture to export.");
                return null;
            }
            string path = Path.Combine(Application.persistentDataPath, LookupExporter.DefaultFileName(sim));
            LastExportPath = LookupExporter.WriteFile(path, sim, sourceTexture, true);
            Debug.Log("POV lookup exported: " + LastExportPath);
            return LastExportPath;
        }

        private void EnsureControlPanel()
        {
            var panel = GetComponent<POVControlPanel>();
            if (panel == null) panel = gameObject.AddComponent<POVControlPanel>();
            panel.simulation = this;
        }

        private void OnDestroy()
        {
            ClearGenerated();
        }
    }
}
