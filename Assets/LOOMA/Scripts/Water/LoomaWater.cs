using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Eau interactive : simulation d'équation d'onde sur une grille (CPU), appliquée à un maillage.
    /// Les rives sont des murs : les ondulations rebondissent sur les berges.
    /// Coût : ~8 000 cellules, une étape par image à 60 Hz. Supporté par les téléphones d'entrée de gamme.
    /// </summary>
    [DisallowMultipleComponent]
    public class LoomaWater : MonoBehaviour
    {
        public static LoomaWater Instance { get; private set; }

        [Header("Simulation")]
        public float cellSize = 0.2f;
        /// <summary>Pas de la simulation (1/60 s ; 1/30 s dans le profil navigateur allégé).</summary>
        public float simStep = 1f / 60f;
        public float waveSpeed = 2.2f;         // m/s
        [Range(0.9f, 1f)] public float damping = 0.986f;
        public float maxHeight = 0.55f;

        [Header("Vie ambiante")]
        public float springBubbleInterval = 0.22f;
        public bool springBubbles = true; // désactivé quand la cascade alimente la source
        public float randomDropInterval = 3.5f;

        int _nx, _nz;
        float[] _h, _prev;
        bool[] _wall;
        Vector3[] _verts;
        Vector3[] _normals;
        Mesh _mesh;
        Rect _rect;
        float _k;
        float _accum;
        float _bubbleTimer, _dropTimer, _rapidTimer;

        static Vector2 PointOnStream(float t, float side) =>
            LoomaTerrainShape.StreamSide(t, 1f, side * LoomaTerrainShape.StreamWidth(t));
        bool _ready;

        public Rect Rect => _rect;

        public void Init(Material material)
        {
            Instance = this;
            _rect = LoomaTerrainShape.WaterRect;
            _nx = Mathf.CeilToInt(_rect.width / cellSize) + 1;
            _nz = Mathf.CeilToInt(_rect.height / cellSize) + 1;
            int n = _nx * _nz;
            _h = new float[n];
            _prev = new float[n];
            _wall = new bool[n];
            _verts = new Vector3[n];
            _normals = new Vector3[n];
            var colors = new Color[n];
            var tris = new int[(_nx - 1) * (_nz - 1) * 6];

            for (int z = 0; z < _nz; z++)
            for (int x = 0; x < _nx; x++)
            {
                int i = z * _nx + x;
                float wx = _rect.xMin + x * cellSize;
                float wz = _rect.yMin + z * cellSize;
                float ground = LoomaTerrainShape.Height(wx, wz);
                float depth = LoomaTerrainShape.WaterLevel - ground;
                bool border = x == 0 || z == 0 || x == _nx - 1 || z == _nz - 1;
                _wall[i] = border || depth < 0.03f;
                _verts[i] = new Vector3(wx, LoomaTerrainShape.WaterLevel, wz);
                _normals[i] = Vector3.up;
                float depth01 = Mathf.Clamp01(depth / 1.3f);
                float shore = 1f - Mathf.Clamp01((depth - 0.02f) / 0.22f);
                colors[i] = new Color(depth01, shore, 0f, 1f);
            }

            int t = 0;
            for (int z = 0; z < _nz - 1; z++)
            for (int x = 0; x < _nx - 1; x++)
            {
                int i0 = z * _nx + x, i1 = i0 + 1, i2 = i0 + _nx, i3 = i2 + 1;
                tris[t++] = i0; tris[t++] = i2; tris[t++] = i1;
                tris[t++] = i1; tris[t++] = i2; tris[t++] = i3;
            }

            _mesh = new Mesh { name = "LOOMA_Water" };
            _mesh.indexFormat = n > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            _mesh.MarkDynamic();
            _mesh.vertices = _verts;
            _mesh.normals = _normals;
            _mesh.colors = colors;
            _mesh.triangles = tris;
            _mesh.bounds = new Bounds(new Vector3(_rect.center.x, 0f, _rect.center.y), new Vector3(_rect.width, 2f, _rect.height));

            var mf = gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = _mesh;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;

            float dt = simStep;
            float c = waveSpeed * dt / cellSize;
            _k = Mathf.Min(c * c, 0.45f);
            _ready = true;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (!_ready) return;
            AmbientLife(Time.deltaTime);

            _accum += Mathf.Min(Time.deltaTime, 0.1f);
            float step = simStep;
            int steps = 0;
            while (_accum >= step && steps < 2)
            {
                Step();
                _accum -= step;
                steps++;
            }
            if (steps == 2) _accum = 0f;
            if (steps > 0) UploadMesh();
        }

        void AmbientLife(float dt)
        {
            // La source bouillonne doucement
            _bubbleTimer -= dt;
            if (springBubbles && _bubbleTimer <= 0f)
            {
                _bubbleTimer = springBubbleInterval * Random.Range(0.6f, 1.4f);
                Vector2 s = LoomaTerrainShape.SpringPos + Random.insideUnitCircle * 0.35f;
                Disturb(new Vector3(s.x, 0f, s.y), 0.22f, -0.035f);
            }
            // Petits rapides : l'eau vive frémit sans arrêt
            if (LoomaLayout.Current.rapids.Length > 0)
            {
                _rapidTimer -= dt;
                if (_rapidTimer <= 0f)
                {
                    _rapidTimer = 0.06f;
                    var rp = LoomaLayout.Current.rapids;
                    float t = rp[Random.Range(0, rp.Length)] + Random.Range(-0.03f, 0.03f);
                    Vector2 q = PointOnStream(t, Random.Range(-0.6f, 0.6f));
                    Disturb(new Vector3(q.x, 0f, q.y), 0.22f, Random.Range(-0.04f, 0.04f));
                }
            }
            // Gouttes / insectes qui touchent l'eau de temps en temps
            _dropTimer -= dt;
            if (_dropTimer <= 0f)
            {
                _dropTimer = randomDropInterval * Random.Range(0.5f, 1.5f);
                for (int tries = 0; tries < 6; tries++)
                {
                    float x = Random.Range(_rect.xMin, _rect.xMax);
                    float z = Random.Range(_rect.yMin, _rect.yMax);
                    if (LoomaTerrainShape.IsWater(x, z, 0.3f))
                    {
                        Disturb(new Vector3(x, 0f, z), 0.15f, -0.03f);
                        break;
                    }
                }
            }
        }

        void Step()
        {
            for (int z = 1; z < _nz - 1; z++)
            {
                int row = z * _nx;
                for (int x = 1; x < _nx - 1; x++)
                {
                    int i = row + x;
                    if (_wall[i]) { _prev[i] = 0f; continue; }
                    float hc = _h[i];
                    // Les murs renvoient l'onde (réflexion) : on utilise la hauteur centrale à leur place.
                    float hl = _wall[i - 1] ? hc : _h[i - 1];
                    float hr = _wall[i + 1] ? hc : _h[i + 1];
                    float hd = _wall[i - _nx] ? hc : _h[i - _nx];
                    float hu = _wall[i + _nx] ? hc : _h[i + _nx];
                    float lap = hl + hr + hd + hu - 4f * hc;
                    float v = (hc - _prev[i]) * damping;
                    float nh = hc + v + _k * lap;
                    nh *= 0.9995f; // retour lent vers le repos
                    _prev[i] = Mathf.Clamp(nh, -maxHeight, maxHeight);
                }
            }
            var tmp = _h; _h = _prev; _prev = tmp;
        }

        void UploadMesh()
        {
            float inv2 = 1f / (2f * cellSize);
            float level = LoomaTerrainShape.WaterLevel;
            for (int z = 0; z < _nz; z++)
            {
                int row = z * _nx;
                for (int x = 0; x < _nx; x++)
                {
                    int i = row + x;
                    float h = _h[i];
                    _verts[i].y = level + h;
                    if (x > 0 && x < _nx - 1 && z > 0 && z < _nz - 1)
                    {
                        float gx = (_h[i + 1] - _h[i - 1]) * inv2;
                        float gz = (_h[i + _nx] - _h[i - _nx]) * inv2;
                        _normals[i] = new Vector3(-gx, 1f, -gz).normalized;
                    }
                }
            }
            _mesh.vertices = _verts;
            _mesh.normals = _normals;
        }

        // ------------------------------------------------------------------ API publique

        /// <summary>Pousse la surface (amount négatif = enfoncer). radius en mètres.</summary>
        public void Disturb(Vector3 worldPos, float radius, float amount)
        {
            if (!_ready) return;
            int cx = Mathf.RoundToInt((worldPos.x - _rect.xMin) / cellSize);
            int cz = Mathf.RoundToInt((worldPos.z - _rect.yMin) / cellSize);
            int r = Mathf.CeilToInt(radius / cellSize);
            for (int z = cz - r; z <= cz + r; z++)
            {
                if (z <= 0 || z >= _nz - 1) continue;
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x <= 0 || x >= _nx - 1) continue;
                    int i = z * _nx + x;
                    if (_wall[i]) continue;
                    float dx = (x - cx) * cellSize, dz = (z - cz) * cellSize;
                    float d = Mathf.Sqrt(dx * dx + dz * dz) / Mathf.Max(radius, 0.01f);
                    if (d > 1f) continue;
                    float w = 0.5f + 0.5f * Mathf.Cos(d * Mathf.PI);
                    _h[i] = Mathf.Clamp(_h[i] + amount * w, -maxHeight, maxHeight);
                }
            }
        }

        public float SampleHeight(float wx, float wz)
        {
            if (!_ready) return 0f;
            float fx = (wx - _rect.xMin) / cellSize, fz = (wz - _rect.yMin) / cellSize;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, _nx - 2);
            int z0 = Mathf.Clamp(Mathf.FloorToInt(fz), 0, _nz - 2);
            float tx = Mathf.Clamp01(fx - x0), tz = Mathf.Clamp01(fz - z0);
            int i = z0 * _nx + x0;
            float a = Mathf.Lerp(_h[i], _h[i + 1], tx);
            float b = Mathf.Lerp(_h[i + _nx], _h[i + _nx + 1], tx);
            return Mathf.Lerp(a, b, tz);
        }

        public float SurfaceY(float wx, float wz) => LoomaTerrainShape.WaterLevel + transform.position.y + SampleHeight(wx, wz); // + marée

        public Vector3 SampleNormal(float wx, float wz)
        {
            float e = cellSize;
            float gx = (SampleHeight(wx + e, wz) - SampleHeight(wx - e, wz)) / (2f * e);
            float gz = (SampleHeight(wx, wz + e) - SampleHeight(wx, wz - e)) / (2f * e);
            return new Vector3(-gx, 1f, -gz).normalized;
        }
    }
}
