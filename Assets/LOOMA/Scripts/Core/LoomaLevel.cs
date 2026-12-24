using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Looma
{
    /// <summary>
    /// Point d'entrée du prototype : construit tout le niveau Stony 01 « The Green Entrance » au lancement
    /// (lumière, caméra, décor, eau, courants, plantes, animaux, gestes, interface, audio).
    /// La scène ne contient qu'un objet avec ce composant (créé par le menu LOOMA de l'éditeur).
    /// </summary>
    public class LoomaLevel : MonoBehaviour
    {
        [Header("Shaders (remplis automatiquement par le menu LOOMA)")]
        public Shader litShader;
        public Shader waterShader;
        public Shader unlitShader;
        public Shader terrainShader;
        public Shader waterfallShader;
        public Shader particleShader;

        [Header("Sol texturé (herbe, terre, mousse, galets, vase) — rempli par le menu LOOMA")]
        public Texture2D[] groundLayers = new Texture2D[5];

        [Header("Assets nature réalistes (remplis par le menu LOOMA > Assets nature)")]
        public List<LoomaNatureAsset> nature = new List<LoomaNatureAsset>();

        [Header("Niveau")]
        [Tooltip("Univers (nom du fichier de données : <univers>_<nn>.json dans Resources/LoomaLevels)")]
        public string universe = "stony";
        [Tooltip("Numéro du niveau dans l'univers (1 à 6)")]
        public int levelNumber = 1;

        /// <summary>Mis à vrai par l'écran Test juste avant d'ouvrir un niveau bloqué.</summary>
        public static bool BypassLockOnce;
        /// <summary>Zone cachée : numéro du niveau à charger à la place de celui de la scène (la zone reprend une scène existante).</summary>
        public static int NumberOverride;
        public int seed = 7;
        /// <summary>Tests (LOOMA > Vérifier les niveaux) : force une autre graine de construction.</summary>
        public static int SeedOverride = int.MinValue;
        public bool postProcessing = true;

        [Header("Population")]
        public int minnows = 7;
        public int trout = 2;
        public int dragonflies = 2;
        public int butterflies = 3;
        public int floatingLeaves = 22;

        LoomaMaterials _mats;
        Transform _world;

        /// <summary>Agrandissement de tous les animaux des niveaux (lisibilité sur téléphone, v1.1).</summary>
        public const float CreatureVisualScale = 1.45f;

        void Awake()
        {
            Application.targetFrameRate = LoomaAmbientFauna.QualityScale < 1f ? 30 : 60;
            LoomaWebProfile.Apply(); // navigateur : profil allégé (30 i/s, rendu 70 %, ombres courtes…)
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            int number = NumberOverride > 0 ? NumberOverride : levelNumber;
            NumberOverride = 0;
            LoomaLayout.Current = LoomaLayout.Load(string.IsNullOrEmpty(universe) ? "stony" : universe, number);
            var layout = LoomaLayout.Current;
            // niveau bloqué lancé directement (hors éditeur) : retour au dernier niveau débloqué
            bool bypass = BypassLockOnce; BypassLockOnce = false; // l'écran Test ouvre aussi les niveaux bloqués
            if (Application.isPlaying && !Application.isEditor && !bypass && !LoomaProgress.IsUnlocked(layout.universe, layout.number))
            {
                var last = LoomaProgress.LastUnlocked();
                if (!string.IsNullOrEmpty(last.scene) && last.scene != UnityEngine.SceneManagement.SceneManager.GetActiveScene().name)
                {
                    UnityEngine.SceneManagement.SceneManager.LoadScene(last.scene);
                    return;
                }
            }
            LoomaDiscovery.SetSpecies(layout.SpeciesIds, layout.RareIds);
            LoomaDiscovery.ResultChanged -= SaveResult;
            LoomaDiscovery.ResultChanged += SaveResult;
            if (SeedOverride != int.MinValue) seed = SeedOverride;
            minnows = layout.minnows; trout = layout.trout; dragonflies = layout.dragonflies; butterflies = layout.butterflies;

            if (litShader == null) litShader = Shader.Find("LOOMA/StylizedLit");
            if (waterShader == null) waterShader = Shader.Find("LOOMA/Water");
            if (unlitShader == null) unlitShader = Shader.Find("LOOMA/UnlitTransparent");
            if (terrainShader == null) terrainShader = Shader.Find("LOOMA/Terrain");
            if (waterfallShader == null) waterfallShader = Shader.Find("LOOMA/Waterfall");
            if (particleShader == null) particleShader = Shader.Find("LOOMA/SoftParticle");
            if (litShader == null || waterShader == null || unlitShader == null)
            {
                Debug.LogError("[LOOMA] Shaders introuvables. Utilisez le menu LOOMA > Créer la scène du prototype.");
                return;
            }

            _world = new GameObject("World").transform;
            _world.SetParent(transform, false);

            CreateMaterials();
            SetupLighting();
            var cam = CreateCamera(out var rig);
            if (postProcessing) CreatePostProcessing();

            var builder = new LoomaEnvironmentBuilder(_mats, seed, _world, LoomaImmersion.Available(layout) ? LoomaImmersion.InBlossom(nature) : nature);
            var env = builder.Build();
            if (builder.NatureInstances > 0)
                Debug.Log($"[LOOMA] Niveau {levelNumber} — assets nature réalistes : {builder.NatureInstances} objets, {builder.NatureTriangles} triangles ; perchoirs martin-pêcheur : {env.KingfisherPerches.Count}.");

            var water = new GameObject("Water").AddComponent<LoomaWater>();
            water.transform.SetParent(transform, false);
            water.cellSize = LoomaWebProfile.WaterCell;
            water.simStep = LoomaWebProfile.WaterStep;
            water.Init(_mats.Water);
            water.damping = layout.waterDamping;
            if (layout.universe == "mangrove_world") water.gameObject.AddComponent<LoomaTide>(); // marée (provisoire)
            if (layout.universe == "amberfen") water.gameObject.AddComponent<LoomaClearingWater>().Init(_mats.Water); // eau qui s'éclaircit
            var flow = water.gameObject.AddComponent<LoomaFlow>();
            flow.Init();

            SpawnReeds(env);
            var pads = SpawnLilyPads(env);
            SpawnLeaves();
            SpawnCreatures(env, pads);
            _creaturesSpawned = true;
            // v0.9.3 : petits animaux obligatoires un peu plus gros (lisibles sur téléphone)
            foreach (var c in GetComponentsInChildren<LoomaCreature>(true))
                if ((c.species == SpeciesId.Snail || c.species == SpeciesId.Shrimp || c.species == SpeciesId.Butterfly || c.species == SpeciesId.Dragonfly)
                    && LoomaDiscovery.InLevel(c.species)) c.transform.localScale *= 1.3f;
            // v1.1 (demande d'Elie : « les animaux sont trop petits et pas visibles ») : tous les animaux du niveau plus gros
            foreach (var c in GetComponentsInChildren<LoomaCreature>(true))
                if (!(c is LoomaAquaticCritter)) c.transform.localScale *= CreatureVisualScale;
            if (layout.shadedGlade && particleShader != null) CreateLightShafts();

            var systems = new GameObject("Systems");
            systems.transform.SetParent(transform, false);
            systems.AddComponent<LoomaAudio>().Init();
            systems.AddComponent<LoomaGestures>().Init(cam, rig, water, flow, _mats.Unlit);
            systems.AddComponent<LoomaDive>().Init(cam, rig, water, _mats, particleShader, env.LilyAnchors, seed); // plongée sous l'eau
            systems.AddComponent<LoomaHud>();
            systems.AddComponent<LoomaFindHelper>().Init(_mats.Unlit); // repère d'aide après 20 s sans découverte
            systems.AddComponent<LoomaHelpers>().Init(_mats.Creatures, _mats.Unlit, rig); // « Va chercher ! » : un personnage court jusqu'à l'animal
            if (LoomaPowers.HasPowers(layout.universe)) systems.AddComponent<LoomaPowers>(); // pouvoirs des personnages (provisoire)
            systems.AddComponent<LoomaWind>();
            systems.AddComponent<LoomaSplash>();
            if (LoomaImmersion.Available(layout)) systems.AddComponent<LoomaImmersion>().Init(cam, rig, _mats, particleShader, seed, nature, builder.CameraObstacles(), builder.ReliefAt, builder.MiniatureRange); // vue immersive (essai)

            // Petite cascade à la source du ruisseau (après LoomaAudio pour sa boucle sonore)
            if (waterfallShader != null)
            {
                var fall = new GameObject("Waterfall").AddComponent<LoomaWaterfall>();
                fall.transform.SetParent(transform, false);
                fall.Init(waterfallShader, particleShader, water, flow);
            }
        }

        // ------------------------------------------------------------------ Rendu

        Material Lit(string name, float wind, float caustics, float rim, bool doubleSided)
        {
            var m = new Material(litShader) { name = name };
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_WindStrength", wind);
            m.SetFloat("_CausticStrength", caustics);
            m.SetFloat("_WaterLevel", LoomaTerrainShape.WaterLevel);
            m.SetFloat("_Smoothness", rim);
            m.SetFloat("_Cull", doubleSided ? (float)CullMode.Off : (float)CullMode.Back);
            return m;
        }

        void CreateMaterials()
        {
            _mats = new LoomaMaterials
            {
                Ground = Lit("LOOMA_Ground", 0f, 0.55f, 0.1f, false),
                Props = Lit("LOOMA_Props", 0f, 0.5f, 0.25f, false),
                Foliage = Lit("LOOMA_Foliage", 0.12f, 0.3f, 0.35f, true),
                Creatures = Lit("LOOMA_Creatures", 0f, 0.25f, 0.5f, true),
                Water = new Material(waterShader) { name = "LOOMA_Water" }, // couleurs de l'eau : palette du niveau
                Unlit = new Material(unlitShader) { name = "LOOMA_Unlit" },
            };
            _mats.Water.renderQueue = (int)RenderQueue.Transparent;
            _mats.Water.SetColor("_ShallowColor", LoomaLayout.Current.palette.waterShallow);
            _mats.Water.SetColor("_DeepColor", LoomaLayout.Current.palette.waterDeep);
            _mats.Terrain = TerrainMaterial();
        }

        /// <summary>Sol texturé si les 5 textures sont présentes ; sinon le sol coloré par sommets sert de secours.</summary>
        Material TerrainMaterial()
        {
            if (terrainShader == null || groundLayers == null || groundLayers.Length < 5) return null;
            foreach (var t in groundLayers) if (t == null) return null;
            var m = new Material(terrainShader) { name = "LOOMA_Terrain" };
            string[] slots = { "_GrassMap", "_SoilMap", "_MossMap", "_PebbleMap", "_MudMap" };
            for (int i = 0; i < 5; i++) m.SetTexture(slots[i], groundLayers[i]);
            m.SetFloat("_GroundTiling", 0.42f);
            m.SetColor("_GrassTint", LoomaLayout.Current.palette.grassTint);
            m.SetFloat("_CausticStrength", 0.55f);
            m.SetFloat("_WaterLevel", LoomaTerrainShape.WaterLevel);
            m.SetFloat("_Smoothness", 0.1f);
            return m;
        }

        void SetupLighting()
        {
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform, false);
            sunGo.transform.rotation = Quaternion.Euler(48f, 135f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            var pal = LoomaLayout.Current.palette;
            sun.color = pal.sunColor;
            sun.intensity = pal.sunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = pal.shadowStrength;
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = pal.ambientSky;
            RenderSettings.ambientEquatorColor = pal.ambientEquator;
            RenderSettings.ambientGroundColor = pal.ambientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = pal.fogColor;
            RenderSettings.fogStartDistance = pal.fogStart;
            RenderSettings.fogEndDistance = pal.fogEnd;

            Shader.SetGlobalColor("_LoomaSkyAmbient", LoomaPalette.SkyAmbient);
            Shader.SetGlobalColor("_LoomaGroundAmbient", LoomaPalette.GroundAmbient);
            Shader.SetGlobalFloat("_LoomaWaterLevel", LoomaTerrainShape.WaterLevel);
            Shader.SetGlobalVector("_LoomaTouch", Vector4.zero);
        }

        Camera CreateCamera(out LoomaCameraRig rig)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.SetParent(transform, false);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = LoomaLayout.Current.palette.background;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = postProcessing;
            data.antialiasing = LoomaWebProfile.Light ? AntialiasingMode.None : AntialiasingMode.FastApproximateAntialiasing;
            data.renderShadows = true;
            go.AddComponent<AudioListener>();
            rig = go.AddComponent<LoomaCameraRig>();
            var lay = LoomaLayout.Current;
            rig.target = lay.camTarget; rig.yaw = lay.camYaw; rig.distance = lay.camDistance;
            rig.panMin = lay.panMin; rig.panMax = lay.panMax;
            rig.Init(cam);
            return cam;
        }

        void CreatePostProcessing()
        {
            var go = new GameObject("PostFX");
            go.transform.SetParent(transform, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            bool light = LoomaWebProfile.Light; // navigateur : seulement tonemapping et étalonnage
            var bloom = profile.Add<Bloom>(true);
            bloom.active = !light;
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.6f);
            var tm = profile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.Neutral);
            var ca = profile.Add<ColorAdjustments>(true);
            ca.saturation.Override(12f);
            ca.contrast.Override(8f);
            ca.postExposure.Override(0.15f);
            var vg = profile.Add<Vignette>(true);
            vg.active = !light;
            vg.intensity.Override(0.22f);
            vg.smoothness.Override(0.5f);
            vol.sharedProfile = profile;
        }

        /// <summary>Rayons de soleil doux qui traversent la canopée (quads croisés transparents, sans post-traitement).</summary>
        void CreateLightShafts()
        {
            var root = new GameObject("LightShafts").transform;
            root.SetParent(transform, false);
            var mat = new Material(particleShader) { name = "LOOMA_LightShaft" };
            mat.SetColor("_BaseColor", new Color(1f, 0.93f, 0.70f, 0.08f));
            mat.SetFloat("_Softness", 1.6f);
            mat.renderQueue = (int)RenderQueue.Transparent + 10;
            // deux quads croisés ; le shader dessine une ellipse douce d'après les UV
            var mesh = new Mesh { name = "LOOMA_LightShaft" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(0.5f, 1f, 0f), new Vector3(-0.5f, 1f, 0f),
                new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, 0.5f), new Vector3(0f, 1f, 0.5f), new Vector3(0f, 1f, -0.5f),
            };
            var uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            mesh.uv = new[] { uv[0], uv[1], uv[2], uv[3], uv[0], uv[1], uv[2], uv[3] };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white, Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7, 4, 6, 5, 4, 7, 6 };
            mesh.RecalculateBounds();
            Vector3 lightDir = RenderSettings.sun != null ? RenderSettings.sun.transform.forward : new Vector3(0.5f, -0.75f, 0.4f);
            Quaternion tilt = Quaternion.FromToRotation(Vector3.up, -lightDir);
            Vector2 c = LoomaTerrainShape.PoolCenter, r = LoomaTerrainShape.PoolRadii;
            var rng = new System.Random(seed * 13);
            for (int i = 0; i < 6; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, k = 0.2f + 0.8f * (float)rng.NextDouble();
                var go = new GameObject("Shaft");
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(c.x + Mathf.Cos(a) * r.x * k, -0.1f, c.y + Mathf.Sin(a) * r.y * k);
                go.transform.rotation = tilt * Quaternion.Euler(0f, (float)rng.NextDouble() * 90f, 0f);
                go.transform.localScale = new Vector3(0.9f + (float)rng.NextDouble() * 1.1f, 8f, 0.9f + (float)rng.NextDouble() * 1.1f);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        // ------------------------------------------------------------------ Objets animés

        void SpawnReeds(LoomaEnvironmentResult env)
        {
            var meshes = new Mesh[4];
            var heights = new float[4];
            for (int i = 0; i < meshes.Length; i++) meshes[i] = LoomaReed.BuildMesh(seed * 31 + i, out heights[i]);
            for (int i = 0; i < env.ReedPoints.Count; i++)
            {
                int v = i % meshes.Length;
                var go = new GameObject("Reeds");
                go.transform.SetParent(_world, false);
                go.transform.position = env.ReedPoints[i];
                go.AddComponent<MeshFilter>().sharedMesh = meshes[v];
                go.AddComponent<MeshRenderer>().sharedMaterial = _mats.Foliage;
                go.AddComponent<LoomaReed>().height = heights[v];
            }
        }

        List<LoomaFloater> SpawnLilyPads(LoomaEnvironmentResult env)
        {
            var list = new List<LoomaFloater>();
            for (int i = 0; i < env.LilyAnchors.Count; i++)
            {
                float r = Random.Range(0.32f, 0.46f);
                var go = new GameObject("LilyPad");
                go.transform.SetParent(_world, false);
                go.AddComponent<MeshFilter>().sharedMesh = LoomaCreatureMeshes.BuildLilyPad(r, i % 3 == 1, seed + i);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _mats.Creatures;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                var f = go.AddComponent<LoomaFloater>();
                f.Setup(LoomaFloater.Kind.LilyPad, env.LilyAnchors[i], r);
                list.Add(f);
            }
            return list;
        }

        void SpawnLeaves()
        {
            var meshes = new Mesh[4];
            for (int i = 0; i < meshes.Length; i++) meshes[i] = LoomaCreatureMeshes.BuildLeaf(seed * 7 + i);
            Rect rect = LoomaTerrainShape.WaterRect;
            int spawned = 0;
            for (int i = 0; i < 500 && spawned < floatingLeaves; i++)
            {
                float x = Random.Range(rect.xMin, rect.xMax), z = Random.Range(rect.yMin, rect.yMax);
                if (!LoomaTerrainShape.IsWater(x, z, 0.15f)) continue;
                var go = new GameObject("Leaf");
                go.transform.SetParent(_world, false);
                go.AddComponent<MeshFilter>().sharedMesh = meshes[spawned % meshes.Length];
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _mats.Creatures;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                go.AddComponent<LoomaFloater>().Setup(LoomaFloater.Kind.Leaf, new Vector3(x, 0f, z), 0.08f);
                spawned++;
            }
        }

        Vector3 RandomWaterPoint(float minDepth, bool poolOnly)
        {
            Rect rect = LoomaTerrainShape.WaterRect;
            for (int i = 0; i < 300; i++)
            {
                float x = Random.Range(rect.xMin, rect.xMax), z = Random.Range(rect.yMin, rect.yMax);
                if (poolOnly && LoomaTerrainShape.PoolDistance01(x, z) > 0.9f) continue;
                float depth = LoomaTerrainShape.WaterDepth(x, z);
                if (depth > minDepth) return new Vector3(x, -Mathf.Min(depth * 0.5f, 0.5f), z);
            }
            var c = LoomaTerrainShape.PoolCenter;
            return new Vector3(c.x, -0.5f, c.y);
        }

        /// <summary>Éclats gagnés pendant cette partie (affichés sur l'écran de fin).</summary>
        public static int ShardsGainedThisRun;

        void OnDestroy() => LoomaDiscovery.ResultChanged -= SaveResult;

        /// <summary>
        /// Garde-fou : chaque espèce obligatoire doit avoir au moins un animal dans la scène.
        /// Sinon (placement raté, profil web allégé…), on la retire de la liste pour que le niveau reste faisable.
        /// </summary>
        bool _creaturesSpawned;

        void Start()
        {
            if (!_creaturesSpawned) return; // niveau pas construit (redirection vers un autre niveau, erreur de shaders…)
            var present = new HashSet<SpeciesId>();
            foreach (var c in FindObjectsByType<LoomaCreature>(FindObjectsSortMode.None)) present.Add(c.species);
            var fauna = LoomaAmbientFauna.Instance;
            foreach (var s in LoomaDiscovery.All)
            {
                if (present.Contains(s.id) || (fauna != null && fauna.HasDiscoverable(s.id))) continue;
                Debug.LogError($"[LOOMA] Espèce obligatoire sans animal dans {LoomaLayout.Current?.scene} : {s.id}. Retirée de la liste pour ne pas bloquer le niveau.");
                LoomaDiscovery.RemoveRequired(s.id);
                if (LoomaDiscovery.Total == 0) break;
            }
        }

        static void SaveResult()
        {
            if (!LoomaDiscovery.IsComplete) return;
            ShardsGainedThisRun += LoomaProgress.RecordLevel(LoomaLayout.Current, LoomaDiscovery.Stars, LoomaDiscovery.Count, LoomaDiscovery.RareCount, LoomaDiscovery.AllFound);
        }

        void SpawnCreatures(LoomaEnvironmentResult env, List<LoomaFloater> pads)
        {
            var root = new GameObject("Creatures").transform;
            root.SetParent(transform, false);
            ShardsGainedThisRun = 0;

            // Faune d'ambiance (instanciation GPU) et espèces rares
            if (LoomaLayout.Current.crystals > 0)
            {
                var cr = new GameObject("Crystals");
                cr.transform.SetParent(root, false);
                cr.AddComponent<LoomaCrystals>().Init(_mats.Unlit, LoomaLayout.Current.crystals);
            }
            if (LoomaLayout.Current.petals > 0)
            {
                var pe = new GameObject("Petals");
                pe.transform.SetParent(root, false);
                pe.AddComponent<LoomaPetals>().Init(_mats.Creatures, LoomaLayout.Current.petals);
            }
            var fauna = new GameObject("AmbientFauna");
            fauna.transform.SetParent(root, false);
            fauna.AddComponent<LoomaAmbientFauna>().Setup(LoomaLayout.Current.ambient, _mats.Creatures, env);

            // Vairons (petit banc)
            LoomaCreatureMeshes.BuildFish(0.28f, new Color(0.36f, 0.42f, 0.32f), new Color(0.93f, 0.90f, 0.82f), new Color(0.80f, 0.42f, 0.30f), false, 1,
                out var minnowBody, out var minnowTail, out float minnowPivot);
            Vector3 school = RandomWaterPoint(0.5f, true);
            for (int i = 0; i < minnows; i++)
            {
                var go = new GameObject("Minnow");
                go.transform.SetParent(root, false);
                go.transform.position = school + new Vector3(Random.Range(-0.8f, 0.8f), 0f, Random.Range(-0.8f, 0.8f));
                var f = go.AddComponent<LoomaFish>();
                f.cruiseSpeed = Random.Range(0.5f, 0.8f);
                f.minDepth = 0.22f;
                f.Setup(SpeciesId.Minnow, minnowBody, minnowTail, minnowPivot, _mats.Creatures, 0.28f);
            }

            // Truites (bassin)
            LoomaCreatureMeshes.BuildFish(0.62f, new Color(0.46f, 0.42f, 0.28f), new Color(0.96f, 0.88f, 0.64f), new Color(0.78f, 0.62f, 0.36f), true, 2,
                out var troutBody, out var troutTail, out float troutPivot);
            for (int i = 0; i < trout; i++)
            {
                var go = new GameObject("Trout");
                go.transform.SetParent(root, false);
                bool river = LoomaLayout.Current.DecorNumber >= 2; // Little River : les truites tiennent le courant
                go.transform.position = RandomWaterPoint(river ? 0.42f : 0.8f, !river);
                var f = go.AddComponent<LoomaFish>();
                f.cruiseSpeed = Random.Range(0.4f, 0.55f);
                f.maxSpeed = 2.6f;
                f.minDepth = LoomaLayout.Current.DecorNumber >= 2 ? 0.35f : 0.5f;
                f.canRise = true;
                f.Setup(SpeciesId.Trout, troutBody, troutTail, troutPivot, _mats.Creatures, 0.62f);
            }

            // Grenouille (niveaux avec nénuphars)
            if (LoomaLayout.Current.frog)
            {
            var frogGo = new GameObject("Frog");
            frogGo.transform.SetParent(root, false);
            frogGo.AddComponent<LoomaFrog>().Setup(LoomaCreatureMeshes.BuildFrog(0.42f), _mats.Creatures, pads, env.BankPerches);
            }

            // Martin-pêcheur : perché au-dessus de l'eau, plonge quand on touche l'eau près de lui
            for (int i = 0; i < LoomaLayout.Current.kingfishers && i < env.KingfisherPerches.Count; i++)
            {
                var kf = new GameObject("Kingfisher");
                kf.transform.SetParent(root, false);
                kf.AddComponent<LoomaKingfisher>().Setup(LoomaCreatureMeshes.BuildKingfisher(0.22f), _mats.Creatures, env.KingfisherPerches, i);
            }

            // Tortue (Hidden Pond) : se dore sur un rocher de l'étang
            if (LoomaLayout.Current.turtles > 0)
            {
                var rocks = new List<Vector3>(env.BaskRocks);
                if (rocks.Count == 0) foreach (var bp in env.BankPerches) if (LoomaTerrainShape.PoolDistance01(bp.x, bp.z) < 1.4f) rocks.Add(bp);
                var turtleMesh = LoomaCreatureMeshes.BuildTurtle(0.36f);
                for (int i = 0; i < LoomaLayout.Current.turtles; i++)
                {
                    var go = new GameObject("Turtle");
                    go.transform.SetParent(root, false);
                    go.AddComponent<LoomaTurtle>().Setup(turtleMesh, _mats.Creatures, rocks);
                }
            }

            // Héron cendré : marche dans l'eau peu profonde du bord et pêche
            if (LoomaLayout.Current.herons > 0)
            {
                var hb = LoomaCreatureMeshes.BuildHeronBody(0.9f);
                var hn = LoomaCreatureMeshes.BuildHeronNeck(0.9f);
                for (int i = 0; i < LoomaLayout.Current.herons; i++)
                {
                    var go = new GameObject("Heron");
                    go.transform.SetParent(root, false);
                    go.AddComponent<LoomaHeron>().Setup(hb, hn, _mats.Creatures);
                }
            }

            // Salamandre : cachée sous un tas de feuilles au bord de l'eau
            if (env.SalamanderHomes.Count > 0)
            {
                var sm = LoomaCreatureMeshes.BuildSalamander(0.28f);
                var leaf = LoomaCreatureMeshes.BuildLeaf(seed * 5 + 1);
                foreach (var home in env.SalamanderHomes)
                {
                    var go = new GameObject("Salamander");
                    go.transform.SetParent(root, false);
                    go.AddComponent<LoomaSalamander>().Setup(sm, _mats.Creatures, leaf, home);
                }
            }

            // Living Roots : loutre dans les chenaux, écureuil sur la rive, gammares cachés dans les racines
            if (LoomaLayout.Current.otters > 0)
            {
                var om = LoomaCreatureMeshes.BuildOtter(0.62f);
                for (int i = 0; i < LoomaLayout.Current.otters; i++)
                {
                    var go = new GameObject("Otter");
                    go.transform.SetParent(root, false);
                    go.AddComponent<LoomaOtter>().Setup(om, _mats.Creatures);
                }
            }
            if (LoomaLayout.Current.squirrels > 0)
            {
                var sq = LoomaCreatureMeshes.BuildSquirrel(0.42f);
                for (int i = 0; i < LoomaLayout.Current.squirrels; i++)
                {
                    var go = new GameObject("Squirrel");
                    go.transform.SetParent(root, false);
                    go.AddComponent<LoomaSquirrel>().Setup(sq, _mats.Creatures, env.TreeBases);
                }
            }
            // v1.0 : niveau sans mur de racines (grotte…) mais crevette obligatoire → un creux au bord de l'étang, côté joueur
            if (env.ShrimpPockets.Count == 0 && System.Array.IndexOf(LoomaLayout.Current.SpeciesIds, SpeciesId.Shrimp) >= 0)
            {
                var L = LoomaLayout.Current;
                Vector2 pc = LoomaTerrainShape.PoolCenter, pr = LoomaTerrainShape.PoolRadii;
                for (int k = 0; k < 400 && env.ShrimpPockets.Count == 0; k++)
                {
                    float ang = Random.Range(0f, Mathf.PI * 2f), rr = Random.Range(0.55f, 0.85f);
                    Vector2 q = pc + new Vector2(Mathf.Cos(ang) * pr.x, Mathf.Sin(ang) * pr.y) * rr;
                    if (q.x < L.panMin.x || q.x > L.panMax.x || q.y < L.panMin.y || q.y > L.panMax.y) continue;
                    float d = LoomaTerrainShape.WaterDepth(q.x, q.y);
                    if (d > 0.12f && d < 0.6f) env.ShrimpPockets.Add(new Vector3(q.x, LoomaTerrainShape.Height(q.x, q.y) + 0.04f, q.y));
                }
                // sinon : l'eau la moins profonde de la zone visible (grille)
                float bestD = float.MaxValue; Vector3 bestP = default;
                for (float x = L.panMin.x; x <= L.panMax.x && env.ShrimpPockets.Count == 0; x += 0.5f)
                    for (float z = L.panMin.y; z <= L.panMax.y; z += 0.5f)
                    {
                        float d = LoomaTerrainShape.WaterDepth(x, z);
                        if (d > 0.08f && Mathf.Abs(d - 0.3f) < bestD) { bestD = Mathf.Abs(d - 0.3f); bestP = new Vector3(x, LoomaTerrainShape.Height(x, z) + 0.04f, z); }
                    }
                if (env.ShrimpPockets.Count == 0 && bestD < float.MaxValue) env.ShrimpPockets.Add(bestP);
                Debug.Log($"[LOOMA] Crevettes : creux de secours {(env.ShrimpPockets.Count > 0 ? env.ShrimpPockets[0].ToString() : "introuvable")}.");
            }
            if (env.ShrimpPockets.Count > 0)
            {
                var sh = LoomaCreatureMeshes.BuildShrimp(0.12f);
                foreach (var pocket in env.ShrimpPockets)
                    for (int k = 0; k < 2; k++)
                    {
                        var go = new GameObject("Shrimp");
                        go.transform.SetParent(root, false);
                        go.AddComponent<LoomaShrimp>().Setup(sh, _mats.Creatures, pocket + new Vector3(k * 0.15f, 0f, k * 0.1f));
                    }
            }

            // Libellules
            var dfBody = LoomaCreatureMeshes.BuildDragonflyBody(0.34f);
            var dfWing = LoomaCreatureMeshes.BuildWing(0.26f, 0.05f, new Color(0.85f, 0.97f, 1f, 1f), false);
            var wingMat = new Material(_mats.Unlit) { name = "LOOMA_Wings" };
            wingMat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.45f));
            for (int i = 0; i < dragonflies; i++)
            {
                var go = new GameObject("Dragonfly");
                go.transform.SetParent(root, false);
                go.transform.position = RandomWaterPoint(0.1f, false) + Vector3.up * 1.2f;
                go.AddComponent<LoomaFlyer>().Setup(LoomaFlyer.Kind.Dragonfly, dfBody, dfWing, _mats.Creatures, wingMat, env.FlowerPoints, 0.05f);
            }

            // Papillons (citron)
            var bfBody = LoomaCreatureMeshes.BuildButterflyBody(0.3f);
            var bfWing = LoomaCreatureMeshes.BuildWing(0.17f, 0.15f, new Color(1f, 0.88f, 0.35f, 0f), true);
            for (int i = 0; i < butterflies; i++)
            {
                var go = new GameObject("Butterfly");
                go.transform.SetParent(root, false);
                Vector3 start = env.FlowerPoints.Count > 0 ? env.FlowerPoints[Random.Range(0, env.FlowerPoints.Count)] : new Vector3(3f, 1f, 3f);
                go.transform.position = start + Vector3.up * 0.8f;
                go.AddComponent<LoomaFlyer>().Setup(LoomaFlyer.Kind.Butterfly, bfBody, bfWing, _mats.Creatures, _mats.Creatures, env.FlowerPoints, 0f);
            }

            // Escargot sur le tronc mort
            LoomaCreatureMeshes.BuildSnail(0.6f, out var snailBody, out var snailShell);
            var snailGo = new GameObject("Snail");
            snailGo.transform.SetParent(root, false);
            snailGo.AddComponent<LoomaSnail>().Setup(snailBody, snailShell, _mats.Creatures, env.LogStart, env.LogEnd, env.LogRadius, 0.6f);
        }
    }
}
