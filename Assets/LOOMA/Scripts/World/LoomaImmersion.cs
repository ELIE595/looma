using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Looma
{
    /// <summary>
    /// Vue immersive de tous les niveaux (demande d'Elie du 23/12/2026 : une vraie immersion, dans l'esprit des grands jeux de paysage).
    /// La caméra descend vers l'horizon (<see cref="LoomaCameraRig.Immersed"/>) et le diorama s'ouvre sur un monde :
    /// vallée fleurie, montagnes en couches dans la brume, ciel, soleil bas, hautes herbes traversées par les rafales,
    /// pétales portés par le vent. La vue de jeu et la vue diorama de l'Art Bible ne changent pas : tout ce décor
    /// n'existe à l'écran que pendant la vue immersive. Ce qui change d'un univers et d'un niveau à l'autre (relief, mer,
    /// arbres, heure du jour, ciel) est décrit par <see cref="LoomaImmersiveStyle"/>.
    /// </summary>
    [DefaultExecutionOrder(50)] // après la caméra (LateUpdate)
    public class LoomaImmersion : MonoBehaviour
    {
        public static LoomaImmersion Instance { get; private set; }

        /// <summary>
        /// Les arbres réalistes du jeu, feuillage recoloré : cerisiers en fleurs de Dimerss, arbres d'or d'Amberfen. Mêmes modèles
        /// et écorces (les bouleaux restent verts). Dans les autres univers, les arbres ne changent pas.
        /// </summary>
        public static List<LoomaNatureAsset> Foliage(List<LoomaNatureAsset> nature)
        {
            var shader = Resources.Load<Shader>("Shaders/LoomaBlossom");
            var style = LoomaImmersiveStyle.Current;
            if (nature == null || shader == null || !style.tinted) return nature;
            var list = new List<LoomaNatureAsset>(nature.Count);
            foreach (var a in nature)
            {
                if (a == null || !LoomaNatureAsset.IsTree(a.role) || a.role == LoomaNatureRole.TreeBirch || a.leafMaterial == null) { list.Add(a); continue; }
                var leaves = new Material(shader) { name = a.leafMaterial.name + "_Blossom", enableInstancing = true };
                leaves.SetTexture("_BaseMap", a.leafMaterial.GetTexture("_BaseMap"));
                foreach (var f in new[] { "_WindStrength", "_CausticStrength", "_WaterLevel", "_Smoothness", "_Cull", "_AlphaClip", "_Cutoff" }) leaves.SetFloat(f, a.leafMaterial.GetFloat(f));
                leaves.SetColor("_BaseColor", style.leafDeep);
                leaves.SetColor("_GrassTint", style.leafLight);
                leaves.EnableKeyword("_ALPHATEST_ON");
                list.Add(new LoomaNatureAsset { id = a.id, role = a.role, mesh = a.mesh, lod1 = a.lod1, material = a.material, leafMaterial = leaves, leafSubmesh = a.leafSubmesh, leafSubmeshLod1 = a.leafSubmeshLod1 });
            }
            return list;
        }

        /// <summary>Tous les niveaux depuis le 24/12/2026 (Elie : « dans tous les niveaux mais juste diversifié »).</summary>
        public static bool Available(LoomaLayout l) => l != null;

        const string OpenKey = "looma_immersive";
        /// <summary>Le niveau s'ouvre en vue immersive (choix d'Elie, 24/12/2026), sauf si le joueur a préféré la vue de jeu la dernière fois.</summary>
        static bool OpensImmersed => Application.isPlaying && (OpenInTests || !Application.isBatchMode) && PlayerPrefs.GetInt(OpenKey, 1) == 1;
        /// <summary>Les tests automatiques mesurent la vue de jeu ; celui de la vue immersive met cette valeur à vrai.</summary>
        public static bool OpenInTests;

        const float VistaRadius = 125f;     // bord de la vallée (les montagnes commencent là)
        const float FarClip = 620f;
        LoomaImmersiveStyle _st;
        Quaternion _lowSun;      // presque le côté du soleil du jeu, mais bas : souvent dans le champ de la vue de départ
        Material _seaMat;
        LoomaCreature[] _creatures;
        Vector3[] _creatureSize;
        GameObject _shafts;      // rayons du sous-bois : penchés comme le soleil du jeu, donc cachés sous le soleil bas

        Camera _cam;
        LoomaCameraRig _rig;
        LoomaMaterials _mats;
        Transform _root;
        Material _sky, _vista, _grass, _mist;
        List<LoomaNatureAsset> _nature;
        ColorAdjustments _grade;
        float _exposure, _contrast;
        Light _sun;
        Quaternion _sunRot;
        Color _sunColor, _fog, _background, _waterSky;
        float _sunIntensity, _farClip;
        Bloom _bloom;
        float _bloomBase;
        float _applied = -1f;
        bool _resume; // la plongée est partie de la vue immersive : on y revient à la surface
        System.Random _rng;
        List<Vector4> _solids; // ce que le joueur contourne : x, z, rayon, hauteur du sommet

        GameObject _miniatureRange;
        System.Func<float, float, float> _relief;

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

        public void Init(Camera cam, LoomaCameraRig rig, LoomaMaterials mats, Shader particle, int seed, List<LoomaNatureAsset> nature, List<Vector3> obstacles, List<Vector4> solids, System.Func<float, float, float> relief, GameObject miniatureRange, List<Vector3> village)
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
            _cam = cam; _rig = rig; _mats = mats; _st = LoomaImmersiveStyle.Current;
            _rng = new System.Random(seed * 977 + 5 + _st.seed);
            _lowSun = Quaternion.Euler(_st.sunElevation, rig.HomeYaw + _st.sunYaw, 0f);
            rig.immersiveFogEnd = _st.fogEnd;

            _sun = RenderSettings.sun;
            _sunRot = _sun.transform.rotation; _sunColor = _sun.color; _sunIntensity = _sun.intensity;
            _fog = RenderSettings.fogColor; _background = cam.backgroundColor; _farClip = cam.farClipPlane;
            _waterSky = mats.Water.GetColor("_SkyColor");

            Vector4 toSun = _lowSun * Vector3.back;
            _sky = new Material(skySh) { name = "LOOMA_Sky" };
            _sky.SetVector("_SunDir", toSun);
            _sky.SetColor("_FlatColor", _background);
            _sky.SetColor("_ZenithColor", _st.zenith); _sky.SetColor("_MidColor", _st.mid);
            _sky.SetColor("_CloudColor", _st.cloud); _sky.SetFloat("_CloudAmount", _st.clouds);
            _sky.SetColor("_DiscColor", _st.disc);
            _sky.SetFloat("_Stars", _st.stars); _sky.SetFloat("_Aurora", _st.aurora);
            _vista = new Material(vistaSh) { name = "LOOMA_Vista" };
            _vista.SetVector("_SunDir", toSun);
            _vista.SetColor("_FarColor", _st.far);
            _vista.SetFloat("_MistHeight", _st.mistHeight);
            _vista.SetFloat("_Light", _st.light);
            if (!_st.original)
            {
                _sky.SetColor("_SunColor", _st.sun); _vista.SetColor("_SunColor", _st.sun);
                mats.Water.SetColor("_HorizonColor", _st.horizon);
            }
            _grass = new Material(grassSh) { name = "LOOMA_WindGrass" };
            _mist = new Material(particle) { name = "LOOMA_Mist" };
            _mist.SetFloat("_Softness", 1.3f);

            _root = new GameObject("Immersion").transform;
            _root.SetParent(transform, false);
            rig.GroundHeight = VistaHeight;
            _miniatureRange = miniatureRange;
            _relief = relief;
            rig.Obstacles = obstacles;
            _solids = rig.Free.Solids;
            _solids.Clear();
            _solids.AddRange(solids);
            _solids.AddRange(LoomaWaterBed.Solids);
            rig.Frame = village;
            _nature = Foliage(nature);
            var shafts = transform.parent != null ? transform.parent.Find("LightShafts") : null;
            if (shafts != null) _shafts = shafts.gameObject;

            BuildValley();
            BuildMountains();
            BuildSea();
            BuildWoods();
            BuildLandmarks();
            BuildGrass();
            BuildMist();
            BuildAirPetals();
            _root.gameObject.SetActive(false);
            ApplyLook(0f);
            if (!OpensImmersed) return;
            _rig.SnapImmersion(true);
            ApplyLook(1f);
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            LoomaAmbientFauna.Closeness = 0f;
            Instance = null;
            RenderSettings.skybox = null;
            Shader.SetGlobalFloat("_LoomaImmersion", 0f);
            if (_around != null) foreach (var f in _around) if (f != null) Dispose(f);
        }

        /// <summary>Change de vue ; le choix du joueur vaut aussi pour la prochaine ouverture du niveau.</summary>
        public void Toggle()
        {
            if (_rig == null) return;
            _rig.Immersed = !_rig.Immersed;
            PlayerPrefs.SetInt(OpenKey, _rig.Immersed ? 1 : 0);
        }

        /// <summary>Retour immédiat à la vue de jeu (plongée).</summary>
        public void LeaveNow()
        {
            if (_rig == null || (!_rig.Immersed && _rig.Immersion01 <= 0f)) return;
            _resume = _rig.Immersed;
            _rig.SnapImmersion(false);
            ApplyLook(0f);
        }

        void LateUpdate()
        {
            if (_rig == null) return;
            float t = _rig.Immersion01;
            if (!_rig.Suspended)
            {
                if (_resume) { _resume = false; _rig.Immersed = true; }
                if (t != _applied) ApplyLook(t);
            }
            if (t <= 0f) return;
            if (_around == null) PhotographSurroundings();
            bool under = LoomaDive.CameraUnderwater; // ni brume ni pétales sous l'eau
            if (_mistQuads.Length > 0 && _mistQuads[0].gameObject.activeSelf == under) foreach (var q in _mistQuads) q.gameObject.SetActive(!under);
            if (under) return;
            MoveMist(Time.time);
            DrawPetals(null, Time.time);
        }

        /// <summary>Capture hors du mode Play : vue immersive complète, à un instant donné.</summary>
        public void EditorFrame(Camera cam, float time, bool keepPose = false)
        {
            if (!keepPose) _rig.SnapImmersion(true);
            ApplyLook(1f);
            if (_around == null) PhotographSurroundings();
            foreach (var q in _mistQuads) q.gameObject.SetActive(!LoomaDive.CameraUnderwater);
            if (LoomaDive.CameraUnderwater) return;
            MoveMist(time);
            DrawPetals(cam, time);
        }

        // ------------------------------------------------------------------ Lumière et ambiance

        void ApplyLook(float t)
        {
            _applied = t;
            bool on = t > 0f;
            if (_root.gameObject.activeSelf != on) _root.gameObject.SetActive(on);
            if (_miniatureRange != null && _miniatureRange.activeSelf == on) _miniatureRange.SetActive(!on);

            if (_shafts != null && _shafts.activeSelf == on) _shafts.SetActive(!on);

            // les animaux sont agrandis pour la vue de jeu (de loin) : ici, ils reprennent presque leur vraie taille
            LoomaAmbientFauna.Closeness = t;
            if (_creatures == null)
            {
                _creatures = transform.root.GetComponentsInChildren<LoomaCreature>(true);
                _creatureSize = new Vector3[_creatures.Length];
                for (int i = 0; i < _creatures.Length; i++) _creatureSize[i] = _creatures[i].transform.localScale;
            }
            for (int i = 0; i < _creatures.Length; i++)
                if (_creatures[i] != null && !(_creatures[i] is LoomaAquaticCritter)) _creatures[i].transform.localScale = _creatureSize[i] * Mathf.Lerp(1f, 1f / LoomaLevel.CreatureVisualScale, t);

            RenderSettings.fogColor = Color.Lerp(_fog, _st.fog, t);
            _cam.farClipPlane = on ? FarClip : _farClip;
            _cam.clearFlags = on ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            RenderSettings.skybox = on ? _sky : null;
            _sky.SetFloat("_Fade", Mathf.Clamp01(t * 2f));

            _sun.transform.rotation = Quaternion.Slerp(_sunRot, _lowSun, t);
            _sun.color = Color.Lerp(_sunColor, _st.sun, t);
            _sun.intensity = Mathf.Lerp(_sunIntensity, _st.sunPower, t);
            Shader.SetGlobalColor("_LoomaSkyAmbient", Color.Lerp(LoomaPalette.SkyAmbient, _st.skyAmbient, t));
            Shader.SetGlobalColor("_LoomaGroundAmbient", Color.Lerp(LoomaPalette.GroundAmbient, _st.groundAmbient, t));
            _mats.Water.SetColor("_SkyColor", Color.Lerp(_waterSky, _st.water, t));
            if (_seaMat != null) { _seaMat.SetColor("_SkyColor", _st.water); _seaMat.SetFloat("_Mirror", 1f); }
            _mats.Water.SetFloat("_Mirror", t);
            Shader.SetGlobalFloat("_LoomaImmersion", t);

            _grass.SetFloat("_Grow", Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 1f, t)));
            _mist.SetColor("_BaseColor", new Color(_st.mist.r, _st.mist.g, _st.mist.b, _st.mistAlpha * t));

            if (_grade == null)
            {
                foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
                    {
                        if (v.sharedProfile == null) continue;
                        if (v.sharedProfile.TryGet(out Bloom b) && b.active) { _bloom = b; _bloomBase = b.intensity.value; }
                        if (_grade == null && v.sharedProfile.TryGet(out ColorAdjustments g)) { _grade = g; _exposure = g.postExposure.value; _contrast = g.contrast.value; }
                    }
            }
            if (_bloom != null) _bloom.intensity.Override(Mathf.Lerp(_bloomBase, _bloomBase * 1.5f, t));
            if (_grade != null)
            {
                _grade.postExposure.Override(Mathf.Lerp(_exposure, _exposure + _st.exposure, t));
                _grade.contrast.Override(Mathf.Lerp(_contrast, _contrast + 10f, t));
            }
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
            var st = LoomaImmersiveStyle.Current;
            if (st.around != LoomaSurround.Valley)
            {
                // plage qui descend dans l'eau, ou falaise au-dessus des nuages ; le rivage avance et recule
                float shore = (LoomaTerrainShape.Fbm(x * 0.09f + 21f, z * 0.09f + 47f) - 0.5f) * 9f;
                float width = st.around == LoomaSurround.Clouds ? 9f : 13f;
                float floor = st.around == LoomaSurround.Clouds ? -16f : st.around == LoomaSurround.Sea ? -5f : st.woods == LoomaWoods.Mangrove ? -1.1f : -2.8f;
                return Mathf.Lerp(edge, floor, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d + Mathf.Min(shore, d)) / width)));
            }
            float roll = (LoomaTerrainShape.Fbm(x * 0.05f + 60f, z * 0.05f + 20f) - 0.42f) * 5f;
            float hills = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(38f, 115f, r)) * st.hills * (3f + 20f * Mathf.Pow(LoomaTerrainShape.Fbm(x * 0.021f + 5f, z * 0.021f + 31f), 1.6f));
            return Mathf.Lerp(edge, roll + hills, Mathf.SmoothStep(0f, 1f, d / 20f));
        }

        /// <summary>Profondeur de l'eau partout : bassin et ruisseau du niveau, puis la mer ou le lagon autour. Négative à sec.</summary>
        public static float WaterDepthAt(float x, float z)
        {
            if (LoomaTerrainShape.InsideIsland(x, z, 0f)) return LoomaTerrainShape.WaterDepth(x, z);
            var around = LoomaImmersiveStyle.Current.around;
            return around == LoomaSurround.Sea || around == LoomaSurround.Lagoon ? LoomaTerrainShape.WaterLevel - VistaHeight(x, z) : -1f;
        }

        /// <summary>Jusqu'où l'on peut s'éloigner du centre du niveau (mètres).</summary>
        public static float WalkRadius
        {
            get
            {
                var around = LoomaImmersiveStyle.Current.around;
                return around == LoomaSurround.Valley ? 60f : around == LoomaSurround.Clouds ? 26f : 42f;
            }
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
                        if (_st.around != LoomaSurround.Valley && y < 0.35f) // rivage de galets, puis fond de vase
                        {
                            float wet = Mathf.InverseLerp(0.35f, 0.05f, y);
                            c = Color.Lerp(c, new Color(0f, 0f, 0.8f, Mathf.InverseLerp(0f, -1f, y) * 0.5f), wet);
                        }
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
            Spawn("Valley", mb.ToMesh("LOOMA_Valley"), _st.around == LoomaSurround.Clouds ? Dry(textured ? _mats.Terrain : _mats.Ground) : textured ? _mats.Terrain : _mats.Ground, false, true);
        }

        // ------------------------------------------------------------------ Montagnes

        void BuildMountains()
        {
            int around = LoomaWebProfile.Light && !_st.original ? 480 : 720;
            const int rows = 14;
            _vista.SetTexture("_RockMap", RockTexture(LoomaWebProfile.Light ? 128 : 256));
            // rayon, hauteur de base, amplitude, part de brume, couleur
            var layers = new (float r, float low, float amp, float haze, Color c)[]
            {
                (138f, 5f, 17f, 0.08f, _st.layers[0]),
                (200f, 9f, 34f, 0.20f, _st.layers[1]),
                (290f, 14f, 62f, 0.34f, _st.layers[2]),
                (420f, 20f, 108f, 0.50f, _st.layers[3]),
            };
            bool steep = _st.relief == LoomaRelief.Karst || _st.relief == LoomaRelief.Spires || _st.relief == LoomaRelief.Mesa;
            bool soft = _st.relief == LoomaRelief.Golden || _st.relief == LoomaRelief.Lowland;
            bool overWater = _st.around != LoomaSurround.Valley;
            float rough = soft ? 0.35f : steep ? 0.55f : 1f;
            for (int l = 0; l < layers.Length; l++)
            {
                var L = layers[l];
                if (!_st.original) { L.amp *= _st.height; if (overWater) L.low = -7f; }
                var pos = new Vector3[(around + 1) * (rows + 1)];
                float tile = 14f + L.amp * 1.1f;                                   // taille d'un motif de roche, en mètres
                float repeats = Mathf.Round(2f * Mathf.PI * L.r / tile);           // nombre entier : le motif fait le tour sans couture
                for (int i = 0; i <= around; i++)
                {
                    float a = i % around / (float)around * Mathf.PI * 2f, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                    float n1 = Ridge(cs, sn, 2.1f + l * 0.35f, l * 19f), n2 = Ridge(cs, sn, 6.5f, l * 31f + 4f), n3 = Ridge(cs, sn, 21f, l * 7f + 9f);
                    // pics élancés séparés par des cols noyés dans la brume
                    float peak = Mathf.Pow(Mathf.Clamp01(n1 * 0.55f + n2 * 0.33f + n3 * 0.12f), 2.4f) * Mathf.Lerp(0.45f, 1.15f, Mathf.PerlinNoise(cs * 1.3f + l * 11f + 40f, sn * 1.3f + 40f));
                    float crest = L.low + L.amp * (peak * 1.25f + 0.08f * n3 * (0.3f + peak));
                    if (!_st.original) crest = L.low + (L.amp - Mathf.Min(L.low, 0f)) * Skyline(l, cs, sn, n3);
                    for (int k = 0; k <= rows; k++)
                    {
                        float v = k / (float)rows;
                        float crag = (Mathf.PerlinNoise(cs * 23f + v * 3.1f + l * 5f + 50f, sn * 23f + v * 2.3f + 50f) - 0.5f) * L.amp * 0.22f * (1f - v * 0.7f) * rough;
                        float rr = L.r - (1f - v) * L.amp * (steep ? 0.12f : 0.55f) + crag;
                        // contreforts : des arêtes qui descendent des sommets et accrochent la lumière
                        crag -= (Ridge(cs, sn, 34f + l * 6f, l * 3f + 2f + v * 0.35f) - 0.5f) * L.amp * 0.30f * (1f - v) * (0.35f + v) * rough;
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
                        if (!_st.original) c = Cover(c, p.y, L.low + L.amp, k / (float)rows, n);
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
                var mesh = mb.ToMesh("LOOMA_Mountains" + l);
                var uv = new Vector2[pos.Length];
                for (int i = 0; i <= around; i++)
                    for (int k = 0; k <= rows; k++) uv[i * (rows + 1) + k] = new Vector2(i / (float)around * repeats, pos[i * (rows + 1) + k].y / tile);
                mesh.uv = uv;
                Spawn("Mountains" + l, mesh, _vista, false, false);
            }
        }

        /// <summary>
        /// Ligne des sommets d'une couche, de 0 (col) à 1,3 (plus haut sommet), selon le relief de l'univers et le tirage du niveau.
        /// </summary>
        float Skyline(int l, float cs, float sn, float fine)
        {
            float o = l * 19f + _st.seed % 89;
            float N(float freq, float off) => Mathf.PerlinNoise(cs * freq + o + off + 100f, sn * freq + o * 0.7f + off + 100f);
            float broad = N(1.3f, 7f);
            switch (_st.relief)
            {
                case LoomaRelief.Karst: // pains de sucre : parois raides, sommets ronds
                {
                    float n = N(l < 2 ? 9f : 13f, 0f), t = Mathf.Clamp01((n - 0.46f) / 0.16f);
                    return 0.06f + Mathf.Sqrt(t) * (0.45f + 0.75f * N(5f, 31f)) + 0.05f * fine;
                }
                case LoomaRelief.Spires: // aiguilles serrées
                {
                    float n = N(l < 2 ? 15f : 21f, 0f), t = Mathf.Clamp01((n - 0.50f) / 0.22f);
                    return 0.04f + Mathf.Pow(t, 0.8f) * (0.35f + 1.05f * N(6f, 31f)) + 0.06f * fine;
                }
                case LoomaRelief.Mesa: // plateaux en marches
                {
                    float h = N(4.2f, 0f) * 0.7f + N(9f, 13f) * 0.3f, k = h * 5f, step = Mathf.Floor(k);
                    return Mathf.Clamp01((step + Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - step - 0.72f) / 0.28f)) - 1f) / 3f) * 1.05f + 0.02f * fine;
                }
                case LoomaRelief.Volcano: // cônes isolés, cratère ouvert au sommet
                case LoomaRelief.Islets:
                {
                    bool islets = _st.relief == LoomaRelief.Islets;
                    int count = islets ? 5 : 3;
                    float ang = Mathf.Atan2(sn, cs), best = 0f;
                    float view = (90f - _rig.HomeYaw) * Mathf.Deg2Rad;
                    for (int i = 0; i < count; i++)
                    {
                        float a = Hash01(i * 7 + l * 31 + _st.seed), b = Hash01(i * 11 + l * 17 + _st.seed + 5);
                        // un sommet de chaque couche dans le champ de la vue de départ, les autres tout autour
                        float at = view + (i == 0 ? (a - 0.5f) * 0.75f : i / (float)count * Mathf.PI * 2f + (a - 0.5f) * 0.9f);
                        float d = Mathf.Abs(Mathf.DeltaAngle(ang * Mathf.Rad2Deg, at * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                        float w = islets ? Mathf.Lerp(0.05f, 0.16f, b) : Mathf.Lerp(0.20f, 0.42f, b);
                        float cone = Mathf.Clamp01(1f - d / w);
                        cone = islets ? Mathf.Pow(cone, 0.8f) * Mathf.Lerp(0.45f, 1.05f, a) : Mathf.Min(Mathf.Pow(cone, 1.5f), 0.88f + 0.05f * fine) * Mathf.Lerp(0.8f, 1.25f, b);
                        best = Mathf.Max(best, cone);
                    }
                    return best * (0.90f + 0.18f * fine) + (islets ? 0f : 0.10f * N(6f, 3f));
                }
                case LoomaRelief.Golden: // longues collines
                case LoomaRelief.Lowland:
                    return 0.18f + 0.62f * N(3.2f, 0f) + 0.16f * N(8f, 5f);
                case LoomaRelief.Green: // larges montagnes boisées
                {
                    float r1 = 1f - Mathf.Abs(N(2.4f, 0f) * 2f - 1f), r2 = 1f - Mathf.Abs(N(7f, 5f) * 2f - 1f);
                    return Mathf.Pow(Mathf.Clamp01(r1 * 0.62f + r2 * 0.28f + fine * 0.10f), 1.7f) * Mathf.Lerp(0.6f, 1.25f, broad) + 0.05f * fine;
                }
                default: // pics élancés (Dimerss, Frozen Highlands, Moonlit Lake)
                {
                    float r1 = 1f - Mathf.Abs(N(2.1f + l * 0.35f, 0f) * 2f - 1f), r2 = 1f - Mathf.Abs(N(6.5f, 4f) * 2f - 1f);
                    float peak = Mathf.Pow(Mathf.Clamp01(r1 * 0.55f + r2 * 0.33f + fine * 0.12f), 2.4f) * Mathf.Lerp(0.45f, 1.15f, broad);
                    return peak * 1.25f + 0.08f * fine * (0.3f + peak);
                }
            }
        }

        static float Hash01(int i)
        {
            uint n = (uint)(i * 374761393 + 668265263);
            n = (n ^ (n >> 13)) * 1274126177u;
            return ((n ^ (n >> 16)) & 0xffff) / 65535f;
        }

        /// <summary>Ce qui couvre la roche : neige en altitude, forêt sur les pitons, strates des plateaux.</summary>
        Color Cover(Color c, float y, float full, float v, Vector3 n)
        {
            float h01 = y / Mathf.Max(full, 1f);
            switch (_st.relief)
            {
                case LoomaRelief.Karst:
                case LoomaRelief.Spires:
                    return Color.Lerp(c, _st.top * 0.85f, Mathf.Clamp01((v - 0.72f) / 0.2f) * 0.8f);
                case LoomaRelief.Mesa:
                    c *= 0.88f + 0.24f * Mathf.PingPong(y * 0.16f, 1f);
                    return Color.Lerp(c, _st.top * 0.85f, Mathf.Clamp01((v - 0.92f) / 0.08f) * 0.7f);
            }
            if (_st.snowLine > 1f) return c;
            float edge = _st.snowLine + (Mathf.PerlinNoise(n.x * 6f + y * 0.11f + 60f, n.z * 6f + 60f) - 0.5f) * 0.22f;
            return Color.Lerp(c, _st.snow, Mathf.Clamp01((h01 - edge) / 0.12f) * 0.9f);
        }

        // ------------------------------------------------------------------ Mer, lagon, mer de nuages

        void BuildSea()
        {
            if (_st.around == LoomaSurround.Valley) return;
            bool clouds = _st.around == LoomaSurround.Clouds;
            int around = 96, rings = 26;
            var mb = new MeshBuilder();
            float r0 = LoomaTerrainShape.HalfSize - (clouds ? 3f : 0f);
            for (int j = 0; j <= rings; j++)
            {
                float r = Mathf.Lerp(r0, clouds ? 460f : 260f, Mathf.Pow(j / (float)rings, 2.4f));
                for (int i = 0; i <= around; i++)
                {
                    float a = i % around / (float)around * Mathf.PI * 2f, x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                    // l'anneau part du carré du diorama : à l'intérieur, le terrain le recouvre
                    if (clouds)
                    {
                        Vector3 p = CloudTop(x, z), px = CloudTop(x + 1.5f, z), pz = CloudTop(x, z + 1.5f);
                        mb.AddVertex(p, Vector3.Cross(pz - p, px - p).normalized, Color.Lerp(_st.fog, Color.white, 0.55f) * new Color(1f, 1f, 1f, 0f));
                    }
                    else
                    {
                        float deep = Mathf.Clamp01(-VistaHeight(x, z) / 1.2f), shore = 1f - Mathf.Clamp01(-VistaHeight(x, z) / 0.35f);
                        mb.AddVertex(new Vector3(x, LoomaTerrainShape.WaterLevel - 0.015f, z), Vector3.up, new Color(deep, Mathf.Clamp01(shore) * 0.8f, 0f, 1f));
                    }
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
            if (clouds) { Spawn("CloudSea", mb.ToMesh("LOOMA_CloudSea"), Dry(_mats.Props), false, false); return; }
            _seaMat = new Material(_mats.Water) { name = "LOOMA_Sea" };
            _seaMat.SetFloat("_HasAround", 0f);
            _seaMat.SetFloat("_DetailStrength", 0.06f); // de loin, de grandes rides scintilleraient
            var pal = LoomaLayout.Current.palette;
            Color deepSea = Color.Lerp(pal.waterDeep, pal.waterShallow, _st.around == LoomaSurround.Lagoon ? 0.45f : 0.12f); deepSea.a = 0.94f;
            _seaMat.SetColor("_DeepColor", deepSea);
            _seaMat.SetColor("_HorizonColor", _st.horizon);
            // couleurs de sommet lues telles quelles par le shader de l'eau (profondeur, rive) : pas de passage en linéaire
            var mesh = mb.ToMesh("LOOMA_Sea");
            mesh.SetColors(mb.Colors);
            Spawn("Sea", mesh, _seaMat, false, false);
        }

        /// <summary>Copie d'un matériau sans les reflets et la teinte « sous l'eau » : ici, le sol peut passer sous le niveau 0 sans être mouillé.</summary>
        static Material Dry(Material m)
        {
            var dry = new Material(m) { name = m.name + "_Dry" };
            dry.SetFloat("_CausticStrength", 0f);
            dry.SetFloat("_WaterLevel", -100f);
            return dry;
        }

        static Vector3 CloudTop(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z), grow = Mathf.Lerp(0.6f, 6f, Mathf.InverseLerp(20f, 200f, r)), f = Mathf.Lerp(0.11f, 0.03f, Mathf.InverseLerp(20f, 200f, r));
            float n = 1f - Mathf.Abs(Mathf.PerlinNoise(x * f + 300f, z * f + 300f) * 2f - 1f), m = Mathf.PerlinNoise(x * f * 2.7f + 500f, z * f * 2.7f + 500f);
            return new Vector3(x, -3.2f + (n * 0.75f + m * 0.45f) * 1.6f * grow, z);
        }

        // ------------------------------------------------------------------ Repères propres à un univers

        /// <summary>Colonnes perdues dans la plaine de Forgotten Waters, îles flottantes de Skyfall Springs.</summary>
        void BuildLandmarks()
        {
            string u = LoomaLayout.Current.universe;
            var mb = new MeshBuilder();
            float view = (90f - _rig.HomeYaw) * Mathf.Deg2Rad;
            if (u == "forgotten_waters")
            {
                Color stone = new Color(0.72f, 0.64f, 0.52f, 0f), worn = new Color(0.56f, 0.56f, 0.42f, 0f);
                for (int i = 0; i < 16; i++)
                {
                    float a = i < 6 ? view + R(-0.6f, 0.6f) : R() * Mathf.PI * 2f, r = R(24f, 75f), x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r, g = VistaHeight(x, z);
                    float h = R(3f, 11f) * (0.7f + r / 90f), w = h * R(0.09f, 0.13f);
                    _solids.Add(new Vector4(x, z, w * 1.6f, g + h));
                    Vector3 p = new Vector3(x, g - 0.4f, z), lean = new Vector3(R(-0.12f, 0.12f), 1f, R(-0.12f, 0.12f)).normalized;
                    mb.AddTube(p, p + Vector3.up * (0.4f + w * 0.8f), w * 1.7f, w * 1.6f, 8, worn, stone, true);
                    mb.AddTube(p, p + lean * h, w, w * 0.86f, 10, worn, stone, true);
                    if (i % 2 == 0) mb.AddTube(p + lean * h, p + lean * (h + w * 1.1f), w * 1.15f, w * 1.6f, 8, stone, stone, true);
                    if (i % 4 != 0) continue;
                    // arche : une seconde colonne et son linteau
                    Vector3 side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * h * 0.7f, q = p + side;
                    mb.AddTube(q, q + Vector3.up * h, w, w * 0.86f, 10, worn, stone, true);
                    mb.AddTube(p + Vector3.up * h - side * 0.15f, q + Vector3.up * h + side * 0.15f, w * 0.95f, w * 0.95f, 4, stone, stone, true);
                }
            }
            else if (u == "skyfall_springs")
            {
                Color grass = new Color(0.40f, 0.64f, 0.30f, 0f), rock = new Color(0.60f, 0.56f, 0.56f, 0f), dark = new Color(0.40f, 0.37f, 0.40f, 0f), leaf = new Color(0.34f, 0.54f, 0.26f, 0f);
                for (int i = 0; i < 12; i++)
                {
                    float a = i < 5 ? view + R(-0.7f, 0.7f) : R() * Mathf.PI * 2f, r = R(38f, 120f), size = R(2.5f, 6f) * (0.6f + r / 90f);
                    var p = new Vector3(Mathf.Cos(a) * r, R(5f, 12f) + r * 0.14f, Mathf.Sin(a) * r);
                    LoomaLandscapeKit.FloatingIsland(mb, p, size, size * R(1.1f, 1.7f), grass, rock, dark, _rng);
                    for (int k = 0; k < 5; k++) // bouquet d'arbres sur le dessus
                    {
                        float ta = R() * Mathf.PI * 2f, td = R(0f, 0.55f) * size, th = size * R(0.16f, 0.30f);
                        Vector3 t = p + new Vector3(Mathf.Cos(ta) * td, size * 0.12f, Mathf.Sin(ta) * td);
                        mb.AddTube(t, t + Vector3.up * th * 0.6f, th * 0.09f, th * 0.06f, 5, dark, dark);
                        mb.AddBlob(Matrix4x4.TRS(t + Vector3.up * th * 0.9f, Quaternion.identity, new Vector3(1f, 0.85f, 1f) * th * 0.6f), 2, 0.4f, 3f, _rng.Next(900), false, (d, n) => Color.Lerp(leaf * 0.7f, leaf, d.y * 0.5f + 0.5f));
                    }
                }
            }
            if (mb.VertexCount == 0) return;
            Spawn("Landmarks", mb.ToMesh("LOOMA_Landmarks"), _mats.Creatures, false, false);
        }

        /// <summary>Relief de roche répétable : r = creux et bosses, g et b = pente (0,5 = plat). Arêtes et ravines plus hautes que larges.</summary>
        static Texture2D RockTexture(int size)
        {
            var h = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size, sum = 0f, amp = 0.5f;
                    float warp = Tiled(u, v, 3, 3, 11) * 0.12f;
                    for (int o = 0; o < 4; o++)
                    {
                        float n = 1f - Mathf.Abs(Tiled(u + warp, v, 5 << o, 2 << o, o) * 2f - 1f);
                        sum += n * n * amp; amp *= 0.5f;
                    }
                    h[y * size + x] = sum;
                }
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = h[y * size + (x + 1) % size] - h[y * size + (x + size - 1) % size];
                    float dy = h[(y + 1) % size * size + x] - h[(y + size - 1) % size * size + x];
                    float k = size / 256f * 3f;
                    px[y * size + x] = new Color(h[y * size + x], 0.5f + dx * k, 0.5f + dy * k, 1f);
                }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = "LOOMA_Rock", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>Bruit doux répétable (px × py mailles sur la largeur et la hauteur), de 0 à 1.</summary>
        static float Tiled(float u, float v, int px, int py, int salt)
        {
            u = Mathf.Repeat(u, 1f) * px; v = Mathf.Repeat(v, 1f) * py;
            int x = (int)u, y = (int)v;
            float fx = u - x, fy = v - y;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(H(x, y), H(x + 1, y), fx), Mathf.Lerp(H(x, y + 1), H(x + 1, y + 1), fx), fy);

            float H(int i, int j)
            {
                uint n = (uint)(i % px * 374761393 + j % py * 668265263 + salt * 1274126177);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffff) / 65535f;
            }
        }

        // ------------------------------------------------------------------ Reflets dans l'eau

        const float TreeRing = 13f; // distance moyenne des arbres et de la berge autour du bassin
        RenderTexture[] _around;

        /// <summary>
        /// Le paysage vu du milieu du bassin, photographié une seule fois dans quatre directions (est, nord, ouest, sud).
        /// L'eau y lit ses reflets : de vrais arbres et de vraies montagnes, sans redessiner la scène à chaque image.
        /// </summary>
        void PhotographSurroundings()
        {
            int s = LoomaWebProfile.Light ? 256 : 512;
            // une texture par face, écrite directement par l'appareil : recopier les faces dans une seule image ne marchait pas dans le navigateur
            _around = new RenderTexture[4];
            Vector2 c = LoomaTerrainShape.PoolCenter;
            const float eye = 0.4f;
            _mats.Water.SetVector("_Pool", new Vector4(c.x, c.y, TreeRing, eye));

            float fogStart = RenderSettings.fogStartDistance, fogEnd = RenderSettings.fogEndDistance, look = _applied;
            ApplyLook(1f);
            RenderSettings.fogStartDistance = _rig.immersiveFogStart; RenderSettings.fogEndDistance = _rig.immersiveFogEnd;
            var hidden = new List<Renderer>();
            var water = FindFirstObjectByType<LoomaWater>();
            if (water != null)
                foreach (var r in water.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }

            // la brume est faite de grands plans tournés vers le joueur : sur la photo, ils laissaient une bande à bord net
            foreach (var q in _mistQuads) q.gameObject.SetActive(false);
            var go = new GameObject("SurroundingsCamera");
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.fieldOfView = 90f; cam.aspect = 1f;
            cam.nearClipPlane = 6.5f; // sans ce qui borde le bassin (roseaux, lanternes) : trop près de l'appareil, leur reflet serait géant
            cam.farClipPlane = FarClip;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.cullingMask = _cam.cullingMask;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            go.transform.position = new Vector3(c.x, LoomaTerrainShape.WaterLevel + eye, c.y);
            for (int k = 0; k < 4; k++)
            {
                go.transform.rotation = Quaternion.Euler(0f, 90f - 90f * k, 0f); // +x, +z, -x, -z
                _around[k] = new RenderTexture(s, s, 24, RenderTextureFormat.ARGB32) { name = "LOOMA_Surroundings_" + k, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                cam.targetTexture = _around[k];
                cam.Render();
                _mats.Water.SetTexture("_Around" + k, _around[k]);
            }
            cam.targetTexture = null;
            Dispose(go);
            foreach (var r in hidden) r.enabled = true;
            foreach (var q in _mistQuads) q.gameObject.SetActive(true);
            _mats.Water.SetFloat("_HasAround", 1f);
            RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd;
            ApplyLook(look);
        }

        static void Dispose(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        /// <summary>Bruit en arêtes sur un cercle (se referme sans couture), de 0 à 1.</summary>
        static float Ridge(float cs, float sn, float freq, float off)
            => 1f - Mathf.Abs(Mathf.PerlinNoise(cs * freq + off + 100f, sn * freq + off * 0.7f + 100f) * 2f - 1f);

        // ------------------------------------------------------------------ Bois autour du niveau

        /// <summary>Les mêmes arbres réalistes que dans le niveau, en version allégée, plantés en bosquets dans la vallée.</summary>
        void BuildWoods()
        {
            if (_st.woods != LoomaWoods.Nature) { BuildShapedWoods(); return; }
            var lib = new LoomaNatureLibrary(_nature, _root);
            var roles = new List<LoomaNatureRole>();
            foreach (var r in new[] { LoomaNatureRole.TreeOak, LoomaNatureRole.TreeAlder, LoomaNatureRole.TreeOak, LoomaNatureRole.TreeWillow, LoomaNatureRole.TreeBirch })
                if (lib.Has(r)) roles.Add(r);
            if (roles.Count == 0) return;
            // à la place des montagnes miniatures, derrière le village
            var near = new List<Vector3>(_rig.Obstacles);
            float H = LoomaTerrainShape.HalfSize - 1f;
            for (int i = 0, n = 0; i < 400 && n < 10; i++)
            {
                float x = R(-H, H), z = R(-H, H);
                if (_relief(x, z) < 0.8f || near.Exists(o => (o.x - x) * (o.x - x) + (o.z - z) * (o.z - z) < 3.2f * 3.2f)) continue;
                var tree = lib.Pick(roles[_rng.Next(roles.Count)], _rng);
                float k = R(4f, 6.5f) / Mathf.Max(0.1f, LoomaNatureLibrary.Size(tree).y);
                var p = new Vector3(x, LoomaTerrainShape.Height(x, z) - 0.1f, z);
                lib.Place(tree, p, Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(k * 1.1f, k, k * 1.1f), false, true);
                near.Add(p);
                _solids.Add(new Vector4(x, z, 0.35f, p.y + 4f));
                n++;
            }
            _rig.Obstacles = near;
            bool valley = _st.around == LoomaSurround.Valley;
            int wanted = Mathf.RoundToInt((LoomaWebProfile.Light ? 30 : 70) * _st.trees * (valley ? 1f : 0.3f)), placed = 0;
            for (int i = 0; i < 1500 && placed < wanted; i++)
            {
                float a = R() * Mathf.PI * 2f, r = Mathf.Lerp(valley ? 24f : 19f, valley ? 100f : 26f, Mathf.Pow(R(), 1.4f));
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                if (valley ? LoomaTerrainShape.Fbm(x * 0.07f + 13f, z * 0.07f + 77f) < 0.46f : VistaHeight(x, z) < 0.4f) continue; // en bosquets, avec des clairières
                var tree = lib.Pick(roles[_rng.Next(roles.Count)], _rng);
                float k = R(5f, 8.5f) / Mathf.Max(0.1f, LoomaNatureLibrary.Size(tree).y);
                lib.Place(tree, new Vector3(x, VistaHeight(x, z) - 0.1f, z), Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(k * 1.15f, k, k * 1.15f), false, true);
                _solids.Add(new Vector4(x, z, 0.4f, VistaHeight(x, z) + 5f));
                placed++;
            }
            Debug.Log($"[LOOMA] Vue immersive : {placed} arbres dans la vallée, {lib.Triangles} triangles.");
        }

        /// <summary>Sapins, cocotiers ou palétuviers : les formes que ces univers ont déjà dans le niveau, plantées autour.</summary>
        void BuildShapedWoods()
        {
            var wood = new MeshBuilder();
            var leaves = new MeshBuilder();
            var near = new List<Vector3>(_rig.Obstacles);
            bool snowy = LoomaLayout.Current.universe == "frozen_highlands";
            float H = LoomaTerrainShape.HalfSize - 1f;
            // à la place des montagnes miniatures, derrière le village
            for (int i = 0, n = 0; i < 400 && n < 8 && _st.woods == LoomaWoods.Spruce; i++)
            {
                float x = R(-H, H), z = R(-H, H);
                if (_relief(x, z) < 0.8f || near.Exists(o => (o.x - x) * (o.x - x) + (o.z - z) * (o.z - z) < 2.6f * 2.6f)) continue;
                var p = new Vector3(x, LoomaTerrainShape.Height(x, z) - 0.1f, z);
                float h = R(3.2f, 5.5f);
                LoomaLandscapeKit.Spruce(wood, leaves, p, h, h * 0.28f, snowy, _rng);
                near.Add(new Vector3(x, h * 0.28f, z)); n++;
                _solids.Add(new Vector4(x, z, h * 0.2f, p.y + h));
            }
            _rig.Obstacles = near;
            int wanted = Mathf.RoundToInt((LoomaWebProfile.Light ? 45 : 90) * _st.trees), placed = 0;
            for (int i = 0; i < 2500 && placed < wanted; i++)
            {
                float a = R() * Mathf.PI * 2f, far = _st.woods == LoomaWoods.Spruce ? 95f : _st.woods == LoomaWoods.Mangrove ? 60f : 28f;
                float r = Mathf.Lerp(18.5f, far, Mathf.Pow(R(), 1.5f)), x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r, y = VistaHeight(x, z);
                if (_st.woods == LoomaWoods.Palm ? y < 0.15f : _st.woods == LoomaWoods.Mangrove ? y > 0.5f : y < 0.2f) continue;
                if (_st.woods != LoomaWoods.Palm && LoomaTerrainShape.Fbm(x * 0.07f + 13f, z * 0.07f + 77f) < 0.44f) continue;
                var p = new Vector3(x, y - 0.1f, z);
                float h = R(5f, 10f);
                if (_st.woods == LoomaWoods.Spruce) LoomaLandscapeKit.Spruce(wood, leaves, p, h, h * R(0.22f, 0.28f), snowy, _rng);
                else if (_st.woods == LoomaWoods.Palm) LoomaLandscapeKit.Palm(wood, leaves, p, R(4.2f, 6.8f), new Vector3(x, 0f, z).normalized * R(0.5f, 2.2f) + new Vector3(R(-0.6f, 0.6f), 0f, R(-0.6f, 0.6f)), _rng); // penchés vers la mer
                else Mangrove(wood, leaves, new Vector3(x, LoomaTerrainShape.WaterLevel, z), R(2.6f, 4.6f));
                _solids.Add(new Vector4(x, z, _st.woods == LoomaWoods.Spruce ? h * 0.18f : _st.woods == LoomaWoods.Palm ? 0.25f : 0.9f, y + (_st.woods == LoomaWoods.Mangrove ? 4f : h)));
                placed++;
            }
            if (placed == 0) return;
            Spawn("Trunks", wood.ToMesh("LOOMA_ImmersionTrunks"), _mats.Creatures, false, false);
            Spawn("Crowns", leaves.ToMesh("LOOMA_ImmersionCrowns"), _mats.Foliage, false, true);
            Debug.Log($"[LOOMA] Vue immersive : {placed} arbres ({_st.woods}), {(wood.Triangles.Count + leaves.Triangles.Count) / 3} triangles.");
        }

        void Mangrove(MeshBuilder wood, MeshBuilder leaves, Vector3 p, float h)
        {
            Color bark = new Color(0.42f, 0.34f, 0.26f, 0f), barkL = new Color(0.55f, 0.46f, 0.36f, 0f), leaf = new Color(0.12f, 0.32f, 0.16f, 0.1f), leafL = new Color(0.26f, 0.50f, 0.24f, 0.1f);
            Vector3 hub = p + Vector3.up * h * 0.26f, top = p + Vector3.up * h * 0.72f;
            wood.AddTube(hub, top, h * 0.045f, h * 0.03f, 6, bark, barkL);
            for (int k = 0; k < 7; k++)
            {
                float a = k / 7f * Mathf.PI * 2f + R(-0.2f, 0.2f);
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * h * R(0.24f, 0.38f), knee = hub + d * 0.6f + Vector3.up * h * 0.02f;
                wood.AddTube(hub, knee, h * 0.016f, h * 0.014f, 4, bark, barkL);
                wood.AddTube(knee, p + d + Vector3.down * 0.4f, h * 0.014f, h * 0.012f, 4, barkL, bark);
            }
            for (int k = 0; k < 6; k++)
                leaves.AddBlob(Matrix4x4.TRS(top + new Vector3(R(-0.28f, 0.28f), R(0f, 0.2f), R(-0.28f, 0.28f)) * h, Quaternion.Euler(0f, R() * 360f, 0f), new Vector3(1f, 0.55f, 1f) * h * R(0.17f, 0.26f)), 1, 0.45f, 4f, _rng.Next(1000), false,
                    (d, n) => d.y > 0.15f ? leafL : leaf);
        }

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
            int tufts = Mathf.RoundToInt((LoomaWebProfile.Light ? 6000 : 17000) * _st.grass);
            for (int i = 0; i < tufts; i++)
            {
                float a = R() * Mathf.PI * 2f, r = Mathf.Sqrt(R()) * 27f;
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                float clump = LoomaTerrainShape.Fbm(x * 0.22f + 31f, z * 0.22f + 6f);
                if (R() > Mathf.InverseLerp(0.16f, 0.46f, clump) + 0.12f) continue;
                float y = VistaHeight(x, z);
                bool inside = LoomaTerrainShape.InsideIsland(x, z, 0f);
                if (!inside && _st.around != LoomaSurround.Valley && y < 0.2f) continue;
                if (inside && (y < 0.12f || LoomaEnvironmentBuilder.TrailMask(x, z) > 0.2f)) continue;
                float shore = inside ? Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(0.12f, 0.7f, y)) : 1f; // plus court près de l'eau : les animaux restent visibles
                var chunk = chunks[Mathf.Min(sectors - 1, (int)(a / (Mathf.PI * 2f) * sectors))];
                var root = new Vector3(x, y - 0.03f, z);
                float hgt = Mathf.Lerp(0.26f, 0.92f, Mathf.InverseLerp(0.25f, 0.7f, clump)) * R(0.75f, 1.2f) * shore;
                Color foot = LoomaPalette.Vary(_st.grassFoot, 0.15f, _rng);
                Color tip = Color.Lerp(_st.grassTip, _st.grassDry, Mathf.Clamp01(R() * 0.45f + (clump - 0.45f) * 1.6f));
                for (int b = 0; b < 4; b++)
                    Blade(chunk, root + new Vector3(R(-0.2f, 0.2f), 0f, R(-0.2f, 0.2f)), 0f, hgt * R(0.65f, 1.1f), R(0.009f, 0.017f), foot, tip);
                // plumeaux argentés, par endroits
                if (shore > 0.95f && r > 12f && clump > 0.52f && R() < _st.plumes) Plume(chunk, root, R(1.15f, 1.65f));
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
            Color stem = new Color(0.52f, 0.50f, 0.28f), cream = new Color(0.78f, 0.68f, 0.56f);
            for (int s = 0; s < 3; s++)
            {
                Vector3 r = root + new Vector3(R(-0.18f, 0.18f), 0f, R(-0.18f, 0.18f));
                float hh = h * R(0.8f, 1.1f);
                Blade(k, r, 0f, hh, 0.011f, stem, stem, 0f, 0.02f);
                for (int i = 0; i < 7; i++) Blade(k, r, hh * R(0.72f, 0.84f), hh * R(0.18f, 0.28f), 0.012f, cream * 0.85f, cream, 0.75f, 0.35f);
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
                _mistHome[i] = new Vector3(x, Mathf.Max(VistaHeight(x, z), _st.around == LoomaSurround.Clouds ? -3f : LoomaTerrainShape.WaterLevel) + r * 0.035f + 0.6f, z);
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
            int n = Mathf.Min(1000, Mathf.RoundToInt((LoomaWebProfile.Light ? 60 : 150) * _st.air));
            _petals = new AirPetal[n];
            _petalM = new Matrix4x4[n];
            for (int i = 0; i < n; i++)
                _petals[i] = new AirPetal { offset = new Vector3(R() * AirBox.x, R() * AirBox.y, R() * AirBox.z), fall = R(0.18f, 0.5f) * _st.airFall, sway = R(0.3f, 0.9f), phase = R() * 40f, spin = R(60f, 220f), size = R(0.7f, 1.3f) };
            var mb = new MeshBuilder();
            mb.AddDisc(Matrix4x4.Scale(new Vector3(0.7f, 1f, 1f)), 0.045f, 6, 0.6f, 0.012f, new Color(_st.airA.r, _st.airA.g, _st.airA.b, 0f), new Color(_st.airB.r, _st.airB.g, _st.airB.b, 0f), 0f);
            _petalMesh = mb.ToMesh("LOOMA_AirPetal");
            var petal = _mats.Creatures;
            if (_st.airGlow) { petal = new Material(petal) { name = "LOOMA_Glow", enableInstancing = true }; petal.SetColor("_BaseColor", new Color(5f, 5f, 5f, 1f)); } // lucioles, plancton : visibles la nuit
            _petalRp = new RenderParams(petal) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = new Bounds(Vector3.zero, Vector3.one * 200f) };
        }

        void DrawPetals(Camera only, float time)
        {
            if (_petals.Length == 0) return;
            Vector4 w = Shader.GetGlobalVector("_LoomaWind");
            Vector2 wd = new Vector2(w.x, w.y);
            if (wd.sqrMagnitude < 0.01f) wd = new Vector2(0.8f, 0.6f);
            Vector3 min = _cam.transform.position + _cam.transform.forward * (AirBox.z * 0.45f) - AirBox * 0.5f;
            float shown = Mathf.Clamp01(_applied);
            for (int i = 0; i < _petals.Length; i++)
            {
                var p = _petals[i];
                float drift = time * (1.5f + p.sway * 0.8f) * (_st.airGlow ? 0.12f : 1f);
                Vector3 q = p.offset + new Vector3(wd.x * drift, -p.fall * time, wd.y * drift);
                q.x += Mathf.Sin(time * 1.1f + p.phase) * p.sway;
                q.y += Mathf.Sin(time * 0.8f + p.phase * 1.3f) * p.sway * 0.5f;
                // le volume suit la caméra : un pétale qui en sort rentre par l'autre côté
                q = new Vector3(min.x + Mathf.Repeat(q.x - min.x, AirBox.x), min.y + Mathf.Repeat(q.y - min.y, AirBox.y), min.z + Mathf.Repeat(q.z - min.z, AirBox.z));
                bool hidden = q.y < Mathf.Max(LoomaTerrainShape.WaterLevel, VistaHeight(q.x, q.z)) || (q - _cam.transform.position).sqrMagnitude < 9f;
                _petalM[i] = Matrix4x4.TRS(q, Quaternion.Euler(time * p.spin, p.phase * 30f + time * p.spin * 0.6f, 25f), Vector3.one * (hidden ? 0f : p.size * _st.airSize * shown));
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
