using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Looma
{
    /// <summary>
    /// Vue immersive (essai, demande d'Elie du 23/12/2026 : une vraie immersion, dans l'esprit des grands jeux de paysage).
    /// La caméra descend vers l'horizon (<see cref="LoomaCameraRig.Immersed"/>) et le diorama s'ouvre sur un monde :
    /// vallée fleurie, montagnes en couches dans la brume, ciel, soleil bas, hautes herbes traversées par les rafales,
    /// pétales portés par le vent. La vue de jeu et la vue diorama de l'Art Bible ne changent pas : tout ce décor
    /// n'existe à l'écran que pendant la vue immersive.
    /// </summary>
    [DefaultExecutionOrder(50)] // après la caméra (LateUpdate)
    public class LoomaImmersion : MonoBehaviour
    {
        public static LoomaImmersion Instance { get; private set; }

        /// <summary>Essai sur un seul niveau, en attendant la validation d'Elie.</summary>
        public static bool Available(LoomaLayout l) => l != null && l.universe == "dimerss" && l.number == 1;

        const float VistaRadius = 125f;     // bord de la vallée (les montagnes commencent là)
        const float FarClip = 620f;
        static readonly Quaternion LowSun = Quaternion.Euler(15f, 152f, 0f); // presque le côté du soleil du jeu, mais bas : il se couche dans le champ de la vue de départ

        Camera _cam;
        LoomaCameraRig _rig;
        LoomaMaterials _mats;
        Transform _root;
        Material _sky, _vista, _grass, _mist;
        Light _sun;
        Quaternion _sunRot;
        Color _sunColor, _fog, _background, _waterSky;
        float _sunIntensity, _farClip;
        Bloom _bloom;
        float _bloomBase;
        float _applied = -1f;
        System.Random _rng;

        Transform[] _mistQuads;
        Vector3[] _mistHome;

        struct AirPetal { public Vector3 offset; public float fall, sway, phase, spin, size; }
        AirPetal[] _petals;
        Matrix4x4[] _petalM;
        Mesh _petalMesh;
        RenderParams _petalRp;

        public bool On => _rig != null && _rig.Immersed;

        float R() => (float)_rng.NextDouble();
        float R(float a, float b) => a + (b - a) * R();

        public void Init(Camera cam, LoomaCameraRig rig, LoomaMaterials mats, Shader particle, int seed)
        {
            var skySh = Resources.Load<Shader>("Shaders/LoomaSky");
            var vistaSh = Resources.Load<Shader>("Shaders/LoomaVista");
            var grassSh = Resources.Load<Shader>("Shaders/LoomaWindGrass");
            if (skySh == null || vistaSh == null || grassSh == null || particle == null)
            {
                Debug.LogError("[LOOMA] Vue immersive : shaders introuvables, vue désactivée.");
                enabled = false;
                return;
            }
            Instance = this;
            _cam = cam; _rig = rig; _mats = mats; _rng = new System.Random(seed * 977 + 5);

            _sun = RenderSettings.sun;
            _sunRot = _sun.transform.rotation; _sunColor = _sun.color; _sunIntensity = _sun.intensity;
            _fog = RenderSettings.fogColor; _background = cam.backgroundColor; _farClip = cam.farClipPlane;
            _waterSky = mats.Water.GetColor("_SkyColor");

            Vector4 toSun = LowSun * Vector3.back;
            _sky = new Material(skySh) { name = "LOOMA_Sky" };
            _sky.SetVector("_SunDir", toSun);
            _sky.SetColor("_FlatColor", _background);
            _vista = new Material(vistaSh) { name = "LOOMA_Vista" };
            _vista.SetVector("_SunDir", toSun);
            _grass = new Material(grassSh) { name = "LOOMA_WindGrass" };
            _mist = new Material(particle) { name = "LOOMA_Mist" };
            _mist.SetFloat("_Softness", 1.3f);

            _root = new GameObject("Immersion").transform;
            _root.SetParent(transform, false);
            rig.GroundHeight = VistaHeight;

            BuildValley();
            BuildMountains();
            BuildBlossomWoods();
            BuildGrass();
            BuildMist();
            BuildAirPetals();
            _root.gameObject.SetActive(false);
            ApplyLook(0f);
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            RenderSettings.skybox = null;
        }

        public void Toggle() { if (_rig != null) _rig.Immersed = !_rig.Immersed; }

        /// <summary>Retour immédiat à la vue de jeu (plongée).</summary>
        public void LeaveNow()
        {
            if (_rig == null || (!_rig.Immersed && _rig.Immersion01 <= 0f)) return;
            _rig.SnapImmersion(false);
            ApplyLook(0f);
        }

        void LateUpdate()
        {
            if (_rig == null || _rig.Suspended) return;
            float t = _rig.Immersion01;
            if (t != _applied) ApplyLook(t);
            if (t <= 0f) return;
            MoveMist(Time.time);
            DrawPetals(null, Time.time);
        }

        /// <summary>Capture hors du mode Play : vue immersive complète, à un instant donné.</summary>
        public void EditorFrame(Camera cam, float time)
        {
            _rig.SnapImmersion(true);
            ApplyLook(1f);
            MoveMist(time);
            DrawPetals(cam, time);
        }

        // ------------------------------------------------------------------ Lumière et ambiance

        void ApplyLook(float t)
        {
            _applied = t;
            bool on = t > 0f;
            if (_root.gameObject.activeSelf != on) _root.gameObject.SetActive(on);

            Color warmFog = new Color(0.97f, 0.84f, 0.79f);
            RenderSettings.fogColor = Color.Lerp(_fog, warmFog, t);
            _cam.farClipPlane = on ? FarClip : _farClip;
            _cam.clearFlags = on ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            RenderSettings.skybox = on ? _sky : null;
            _sky.SetFloat("_Fade", Mathf.Clamp01(t * 2f));

            _sun.transform.rotation = Quaternion.Slerp(_sunRot, LowSun, t);
            _sun.color = Color.Lerp(_sunColor, new Color(1f, 0.80f, 0.56f), t);
            _sun.intensity = Mathf.Lerp(_sunIntensity, 1.75f, t);
            Shader.SetGlobalColor("_LoomaSkyAmbient", Color.Lerp(LoomaPalette.SkyAmbient, new Color(0.62f, 0.62f, 0.74f), t));
            Shader.SetGlobalColor("_LoomaGroundAmbient", Color.Lerp(LoomaPalette.GroundAmbient, new Color(0.38f, 0.33f, 0.30f), t));
            _mats.Water.SetColor("_SkyColor", Color.Lerp(_waterSky, new Color(1f, 0.86f, 0.78f), t));

            _grass.SetFloat("_Grow", Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 1f, t)));
            _mist.SetColor("_BaseColor", new Color(1f, 0.93f, 0.90f, 0.20f * t));

            if (_bloom == null)
            {
                foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
                    if (v.sharedProfile != null && v.sharedProfile.TryGet(out Bloom b) && b.active) { _bloom = b; _bloomBase = b.intensity.value; break; }
            }
            if (_bloom != null) _bloom.intensity.Override(Mathf.Lerp(_bloomBase, _bloomBase * 1.7f, t));
        }

        // ------------------------------------------------------------------ Vallée

        /// <summary>Hauteur du sol partout : le diorama au centre, puis la vallée qui le prolonge sans marche.</summary>
        public static float VistaHeight(float x, float z)
        {
            float H = LoomaTerrainShape.HalfSize;
            float cx = Mathf.Clamp(x, -H, H), cz = Mathf.Clamp(z, -H, H);
            float edge = LoomaTerrainShape.Height(cx, cz);
            float d = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz));
            if (d <= 0f) return edge;
            float r = Mathf.Sqrt(x * x + z * z);
            float roll = (LoomaTerrainShape.Fbm(x * 0.05f + 60f, z * 0.05f + 20f) - 0.42f) * 5f;
            float hills = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(38f, 115f, r)) * (3f + 20f * Mathf.Pow(LoomaTerrainShape.Fbm(x * 0.021f + 5f, z * 0.021f + 31f), 1.6f));
            return Mathf.Lerp(edge, roll + hills, Mathf.SmoothStep(0f, 1f, d / 20f));
        }

        static Vector3 VistaNormal(float x, float z)
        {
            const float e = 0.6f;
            return new Vector3(VistaHeight(x - e, z) - VistaHeight(x + e, z), 2f * e, VistaHeight(x, z - e) - VistaHeight(x, z + e)).normalized;
        }

        void BuildValley()
        {
            // anneau : du bord carré du diorama (un peu rentré, pour ne laisser aucun jour) jusqu'au pied des montagnes
            const int around = 208, rings = 30;
            float H = LoomaTerrainShape.HalfSize;
            bool textured = _mats.Terrain != null;
            var mb = new MeshBuilder();
            for (int j = 0; j <= rings; j++)
            {
                float s = Mathf.Pow(Mathf.Max(0, j - 1) / (float)(rings - 1), 2f);
                for (int i = 0; i <= around; i++)
                {
                    float u = i % around / (float)around * 4f;
                    int sideIdx = Mathf.Min(3, (int)u);
                    float f = (u - sideIdx) * 2f - 1f;
                    Vector2 sq = sideIdx == 0 ? new Vector2(f, -1f) : sideIdx == 1 ? new Vector2(1f, f) : sideIdx == 2 ? new Vector2(-f, 1f) : new Vector2(-1f, -f);
                    Vector2 p = Vector2.Lerp(sq * (j == 0 ? H - 0.35f : H), sq.normalized * VistaRadius, s);
                    float y = VistaHeight(p.x, p.y) - (j == 0 ? 0.25f : 0f);
                    Color c;
                    if (textured) // poids des couches : herbe, avec de la mousse et un peu de terre par taches
                    {
                        float n = LoomaTerrainShape.Fbm(p.x * 0.11f + 3f, p.y * 0.11f + 8f);
                        c = new Color(Mathf.Clamp01(0.36f - n) * 1.2f, Mathf.Clamp01(n * 1.7f - 0.75f) * 0.7f, 0f, 0f);
                    }
                    else { c = Color.Lerp(LoomaPalette.Emerald, LoomaPalette.MossLight, 0.4f); c.a = 0f; }
                    mb.AddVertex(new Vector3(p.x, y, p.y), VistaNormal(p.x, p.y), c);
                }
            }
            int w = around + 1;
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < around; i++)
                {
                    int a = j * w + i, b = a + 1, c = a + w, d = c + 1;
                    mb.AddTriangle(a, b, c);
                    mb.AddTriangle(b, d, c);
                }
            Spawn("Valley", mb.ToMesh("LOOMA_Valley"), textured ? _mats.Terrain : _mats.Ground, false, true);
        }

        // ------------------------------------------------------------------ Montagnes

        void BuildMountains()
        {
            const int around = 720, rows = 7;
            // rayon, hauteur de base, amplitude, part de brume, couleur
            var layers = new (float r, float low, float amp, float haze, Color c)[]
            {
                (138f, 6f, 24f, 0.30f, new Color(0.34f, 0.42f, 0.40f)),
                (200f, 14f, 50f, 0.50f, new Color(0.36f, 0.43f, 0.50f)),
                (290f, 26f, 92f, 0.67f, new Color(0.40f, 0.45f, 0.58f)),
                (420f, 44f, 150f, 0.80f, new Color(0.46f, 0.48f, 0.64f)),
            };
            for (int l = 0; l < layers.Length; l++)
            {
                var L = layers[l];
                var pos = new Vector3[(around + 1) * (rows + 1)];
                for (int i = 0; i <= around; i++)
                {
                    float a = i % around / (float)around * Mathf.PI * 2f, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                    float n1 = Ridge(cs, sn, 2.1f + l * 0.35f, l * 19f), n2 = Ridge(cs, sn, 6.5f, l * 31f + 4f), n3 = Ridge(cs, sn, 21f, l * 7f + 9f);
                    // pics élancés séparés par des cols noyés dans la brume
                    float peak = Mathf.Pow(Mathf.Clamp01(n1 * 0.62f + n2 * 0.38f), 2.1f);
                    float crest = L.low + L.amp * (peak * 1.25f + 0.08f * n3 * (0.3f + peak));
                    for (int k = 0; k <= rows; k++)
                    {
                        float v = k / (float)rows;
                        float crag = (Mathf.PerlinNoise(cs * 23f + v * 3.1f + l * 5f + 50f, sn * 23f + v * 2.3f + 50f) - 0.5f) * L.amp * 0.22f * (1f - v * 0.7f);
                        float rr = L.r - (1f - v) * L.amp * 0.55f + crag;
                        pos[i * (rows + 1) + k] = new Vector3(cs * rr, Mathf.Lerp(-12f, crest, Mathf.Pow(v, 0.85f)), sn * rr);
                    }
                }
                var mb = new MeshBuilder();
                for (int i = 0; i <= around; i++)
                    for (int k = 0; k <= rows; k++)
                    {
                        int ip = (i + 1) % around, im = (i - 1 + around) % around;
                        Vector3 du = pos[ip * (rows + 1) + k] - pos[im * (rows + 1) + k];
                        Vector3 dv = pos[i * (rows + 1) + Mathf.Min(k + 1, rows)] - pos[i * (rows + 1) + Mathf.Max(k - 1, 0)];
                        Vector3 p = pos[i * (rows + 1) + k];
                        Vector3 n = Vector3.Cross(du, dv).normalized;
                        if (n.x * p.x + n.z * p.z > 0f) n = -n; // vers le joueur
                        Color c = L.c * Mathf.Lerp(0.85f, 1.12f, Mathf.PerlinNoise(p.x * 0.05f + 90f, p.y * 0.09f + p.z * 0.05f + 90f));
                        c.a = L.haze;
                        mb.AddVertex(p, n, c);
                    }
                for (int i = 0; i < around; i++)
                    for (int k = 0; k < rows; k++)
                    {
                        int a = i * (rows + 1) + k, b = a + rows + 1;
                        mb.AddTriangle(a, a + 1, b);
                        mb.AddTriangle(b, a + 1, b + 1);
                    }
                Spawn("Mountains" + l, mb.ToMesh("LOOMA_Mountains" + l), _vista, false, false);
            }
        }

        /// <summary>Bruit en arêtes sur un cercle (se referme sans couture), de 0 à 1.</summary>
        static float Ridge(float cs, float sn, float freq, float off)
            => 1f - Mathf.Abs(Mathf.PerlinNoise(cs * freq + off + 100f, sn * freq + off * 0.7f + 100f) * 2f - 1f);

        // ------------------------------------------------------------------ Bois de cerisiers de la vallée

        void BuildBlossomWoods()
        {
            var wood = new MeshBuilder();
            var bloom = new MeshBuilder();
            int wanted = LoomaWebProfile.Light ? 45 : 90, placed = 0;
            for (int i = 0; i < 1500 && placed < wanted; i++)
            {
                float a = R() * Mathf.PI * 2f, r = Mathf.Lerp(24f, 95f, Mathf.Pow(R(), 1.5f));
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                if (LoomaTerrainShape.Fbm(x * 0.07f + 13f, z * 0.07f + 77f) < 0.46f) continue; // en bosquets, avec des clairières
                BlossomTree(wood, bloom, new Vector3(x, VistaHeight(x, z), z), R(4.2f, 7.5f), r < 48f);
                placed++;
            }
            Spawn("BlossomWood", wood.ToMesh("LOOMA_BlossomWood"), _mats.Props, false, false);
            Spawn("BlossomCrowns", bloom.ToMesh("LOOMA_BlossomCrowns"), _mats.Foliage, false, false);
        }

        void BlossomTree(MeshBuilder wood, MeshBuilder bloom, Vector3 p, float h, bool detailed)
        {
            Color bark = new Color(0.30f, 0.21f, 0.18f, 0f);
            Vector3 fork = p + new Vector3(R(-0.5f, 0.5f), h * 0.42f, R(-0.5f, 0.5f));
            wood.AddTube(p - Vector3.up * 0.5f, fork, h * 0.055f, h * 0.036f, 6, bark, bark);
            int limbs = 4 + (int)(R() * 3f);
            float turn = R() * Mathf.PI * 2f;
            for (int i = 0; i < limbs; i++)
            {
                float a = turn + i * Mathf.PI * 2f / limbs + R(-0.3f, 0.3f);
                Vector3 c = fork + new Vector3(Mathf.Cos(a) * h * R(0.18f, 0.36f), h * R(0.18f, 0.42f), Mathf.Sin(a) * h * R(0.18f, 0.36f));
                wood.AddTube(fork, c, h * 0.026f, h * 0.008f, 4, bark, bark);
                float s = h * R(0.17f, 0.25f);
                Color deep = Color.Lerp(new Color(0.86f, 0.50f, 0.62f), new Color(0.93f, 0.62f, 0.72f), R());
                Color light = new Color(1f, 0.88f, 0.90f);
                bloom.AddBlob(Matrix4x4.TRS(c, Quaternion.identity, new Vector3(s, s * 0.62f, s)), 1, 0.35f, 2.4f, _rng.Next(900), false,
                    (d, n) => Blend(deep, light, Mathf.Clamp01(d.y * 0.6f + 0.35f), 0.4f));
                if (!detailed) continue;
                // petites touffes de fleurs en surface : la silhouette devient légère au lieu d'une boule
                int cards = LoomaWebProfile.Light ? 22 : 46;
                for (int k = 0; k < cards; k++)
                {
                    Vector3 d = new Vector3(R(-1f, 1f), R(-0.6f, 1f), R(-1f, 1f)).normalized;
                    Vector3 q = c + new Vector3(d.x * s, d.y * s * 0.62f, d.z * s) * R(0.92f, 1.22f);
                    Vector3 side = Vector3.Cross(d, new Vector3(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f))).normalized * R(0.09f, 0.2f);
                    Vector3 up = Vector3.Cross(side.normalized, d) * R(0.09f, 0.2f);
                    Color col = Blend(deep, light, Mathf.Clamp01(d.y * 0.5f + R(0.2f, 0.7f)), 0.5f);
                    int v = bloom.AddVertex(q - side, d, col);
                    bloom.AddVertex(q + up, d, col); bloom.AddVertex(q + side, d, col); bloom.AddVertex(q - up, d, col);
                    bloom.AddTriangle(v, v + 1, v + 2);
                    bloom.AddTriangle(v, v + 2, v + 3);
                }
            }
        }

        static Color Blend(Color a, Color b, float t, float wind) { var c = Color.Lerp(a, b, t); c.a = wind; return c; }

        // ------------------------------------------------------------------ Hautes herbes

        class GrassChunk
        {
            public readonly List<Vector3> v = new List<Vector3>(), root = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<Color> c = new List<Color>();
            public readonly List<int> t = new List<int>();
        }

        void BuildGrass()
        {
            const int sectors = 10; // découpé en parts : seules celles à l'écran sont dessinées
            var chunks = new GrassChunk[sectors];
            for (int i = 0; i < sectors; i++) chunks[i] = new GrassChunk();
            int tufts = LoomaWebProfile.Light ? 2600 : 6500;
            for (int i = 0; i < tufts; i++)
            {
                float a = R() * Mathf.PI * 2f, r = Mathf.Sqrt(R()) * 27f;
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                float clump = LoomaTerrainShape.Fbm(x * 0.22f + 31f, z * 0.22f + 6f);
                if (R() > Mathf.InverseLerp(0.28f, 0.52f, clump)) continue;
                float y = VistaHeight(x, z);
                bool inside = LoomaTerrainShape.InsideIsland(x, z, 0f);
                if (inside && (y < 0.12f || LoomaEnvironmentBuilder.TrailMask(x, z) > 0.2f)) continue;
                float shore = inside ? Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(0.12f, 0.7f, y)) : 1f; // plus court près de l'eau : les animaux restent visibles
                var chunk = chunks[Mathf.Min(sectors - 1, (int)(a / (Mathf.PI * 2f) * sectors))];
                var root = new Vector3(x, y - 0.03f, z);
                float hgt = Mathf.Lerp(0.30f, 0.78f, clump) * R(0.75f, 1.2f) * shore;
                Color foot = LoomaPalette.Vary(new Color(0.16f, 0.30f, 0.13f), 0.15f, _rng);
                Color tip = Color.Lerp(new Color(0.52f, 0.66f, 0.26f), new Color(0.86f, 0.74f, 0.40f), Mathf.Clamp01(R() * 0.7f + (clump - 0.45f) * 1.5f));
                for (int b = 0; b < 4; b++)
                    Blade(chunk, root + new Vector3(R(-0.12f, 0.12f), 0f, R(-0.12f, 0.12f)), 0f, hgt * R(0.65f, 1.1f), R(0.022f, 0.04f), foot, tip);
                // plumeaux argentés, par endroits
                if (shore > 0.95f && r > 9f && clump > 0.5f && R() < 0.16f) Plume(chunk, root, R(1.15f, 1.65f));
            }
            for (int i = 0; i < sectors; i++)
            {
                var k = chunks[i];
                if (k.v.Count == 0) continue;
                var mesh = new Mesh { name = "LOOMA_WindGrass" + i, indexFormat = k.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(k.v);
                mesh.SetUVs(0, k.uv);
                mesh.SetUVs(1, k.root);
                if (QualitySettings.activeColorSpace == ColorSpace.Linear) for (int j = 0; j < k.c.Count; j++) k.c[j] = k.c[j].linear;
                mesh.SetColors(k.c);
                mesh.SetTriangles(k.t, 0);
                mesh.RecalculateBounds();
                var bd = mesh.bounds; bd.Expand(2f); mesh.bounds = bd; // les rafales couchent les brins hors de leur boîte
                Spawn("WindGrass" + i, mesh, _grass, false, true);
            }
        }

        /// <summary>Brin en 5 sommets. from = hauteur de départ au-dessus du pied (épis des plumeaux).</summary>
        void Blade(GrassChunk k, Vector3 root, float from, float length, float width, Color foot, Color tip, float flexFrom = 0f, float spread = 0.22f)
        {
            float a = R() * Mathf.PI * 2f, rnd = R();
            Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * width;
            Vector3 lean = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * (length * R(-spread, spread));
            Vector3 b = root + Vector3.up * from;
            int s = k.v.Count;
            for (int i = 0; i < 3; i++)
            {
                float t = i * 0.5f;
                Vector3 p = b + Vector3.up * (length * t) + lean * (t * t);
                float flex = Mathf.Lerp(flexFrom, 1f, t);
                Color c = Color.Lerp(foot, tip, t);
                if (i < 2)
                {
                    float w = from > 0f ? (i == 0 ? 0.3f : 1f) : (i == 0 ? 1f : 0.75f);
                    k.v.Add(p - side * w); k.v.Add(p + side * w);
                    k.c.Add(c); k.c.Add(c);
                    k.uv.Add(new Vector2(flex, rnd)); k.uv.Add(new Vector2(flex, rnd));
                    k.root.Add(root); k.root.Add(root);
                }
                else { k.v.Add(p); k.c.Add(c); k.uv.Add(new Vector2(flex, rnd)); k.root.Add(root); }
            }
            k.t.AddRange(new[] { s, s + 2, s + 1, s + 1, s + 2, s + 3, s + 2, s + 4, s + 3 });
        }

        void Plume(GrassChunk k, Vector3 root, float h)
        {
            Color stem = new Color(0.62f, 0.58f, 0.36f), cream = new Color(0.98f, 0.90f, 0.80f);
            for (int s = 0; s < 3; s++)
            {
                Vector3 r = root + new Vector3(R(-0.18f, 0.18f), 0f, R(-0.18f, 0.18f));
                float hh = h * R(0.8f, 1.1f);
                Blade(k, r, 0f, hh, 0.011f, stem, stem, 0f, 0.02f);
                for (int i = 0; i < 5; i++) Blade(k, r, hh * R(0.70f, 0.82f), hh * R(0.24f, 0.34f), 0.024f, cream * 0.88f, cream, 0.72f, 0.45f);
            }
        }

        // ------------------------------------------------------------------ Brume et pétales dans l'air

        void BuildMist()
        {
            var mesh = new Mesh { name = "LOOMA_MistQuad" };
            mesh.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            int n = LoomaWebProfile.Light ? 10 : 22;
            _mistQuads = new Transform[n];
            _mistHome = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = (i + R(-0.3f, 0.3f)) / n * Mathf.PI * 2f, r = i % 3 == 0 ? R(17f, 24f) : R(34f, 85f);
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                _mistHome[i] = new Vector3(x, VistaHeight(x, z) + r * 0.035f + 0.6f, z);
                var tr = Spawn("Mist", mesh, _mist, false, false).transform;
                tr.localScale = new Vector3(r * R(0.7f, 1.1f), r * R(0.09f, 0.15f), 1f);
                _mistQuads[i] = tr;
            }
        }

        void MoveMist(float time)
        {
            Quaternion face = Quaternion.Euler(0f, _cam.transform.eulerAngles.y, 0f);
            for (int i = 0; i < _mistQuads.Length; i++)
            {
                Vector3 h = _mistHome[i];
                h.x += Mathf.Sin(time * 0.05f + i * 1.7f) * 4f;
                h.z += Mathf.Cos(time * 0.04f + i * 2.3f) * 3f;
                _mistQuads[i].SetPositionAndRotation(h, face);
            }
        }

        static readonly Vector3 AirBox = new Vector3(20f, 8f, 20f); // volume autour de la caméra où volent les pétales

        void BuildAirPetals()
        {
            int n = LoomaWebProfile.Light ? 60 : 150;
            _petals = new AirPetal[n];
            _petalM = new Matrix4x4[n];
            for (int i = 0; i < n; i++)
                _petals[i] = new AirPetal { offset = new Vector3(R() * AirBox.x, R() * AirBox.y, R() * AirBox.z), fall = R(0.18f, 0.5f), sway = R(0.3f, 0.9f), phase = R() * 40f, spin = R(60f, 220f), size = R(0.7f, 1.3f) };
            var mb = new MeshBuilder();
            mb.AddDisc(Matrix4x4.Scale(new Vector3(0.7f, 1f, 1f)), 0.045f, 6, 0.6f, 0.012f, new Color(1f, 0.88f, 0.92f, 0f), new Color(0.98f, 0.70f, 0.80f, 0f), 0f);
            _petalMesh = mb.ToMesh("LOOMA_AirPetal");
            _petalRp = new RenderParams(_mats.Creatures) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = new Bounds(Vector3.zero, Vector3.one * 200f) };
        }

        void DrawPetals(Camera only, float time)
        {
            Vector4 w = Shader.GetGlobalVector("_LoomaWind");
            Vector2 wd = new Vector2(w.x, w.y);
            if (wd.sqrMagnitude < 0.01f) wd = new Vector2(0.8f, 0.6f);
            Vector3 min = _cam.transform.position + _cam.transform.forward * (AirBox.z * 0.45f) - AirBox * 0.5f;
            float shown = Mathf.Clamp01(_applied);
            for (int i = 0; i < _petals.Length; i++)
            {
                var p = _petals[i];
                float drift = time * (1.5f + p.sway * 0.8f);
                Vector3 q = p.offset + new Vector3(wd.x * drift, -p.fall * time, wd.y * drift);
                q.x += Mathf.Sin(time * 1.1f + p.phase) * p.sway;
                q.y += Mathf.Sin(time * 0.8f + p.phase * 1.3f) * p.sway * 0.5f;
                // le volume suit la caméra : un pétale qui en sort rentre par l'autre côté
                q = new Vector3(min.x + Mathf.Repeat(q.x - min.x, AirBox.x), min.y + Mathf.Repeat(q.y - min.y, AirBox.y), min.z + Mathf.Repeat(q.z - min.z, AirBox.z));
                bool hidden = q.y < Mathf.Max(LoomaTerrainShape.WaterLevel, VistaHeight(q.x, q.z)) || (q - _cam.transform.position).sqrMagnitude < 1.2f;
                _petalM[i] = Matrix4x4.TRS(q, Quaternion.Euler(time * p.spin, p.phase * 30f + time * p.spin * 0.6f, 25f), Vector3.one * (hidden ? 0f : p.size * shown));
            }
            _petalRp.camera = only;
            Graphics.RenderMeshInstanced(_petalRp, _petalMesh, 0, _petalM);
        }

        GameObject Spawn(string name, Mesh mesh, Material mat, bool castShadows, bool receiveShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = receiveShadows;
            return go;
        }
    }
}
