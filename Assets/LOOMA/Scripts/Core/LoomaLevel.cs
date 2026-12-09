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
        [Tooltip("1 = Stony 01 The Green Entrance, 2 = Stony 02 Little River")]
        public int levelNumber = 1;
        public int seed = 7;
        public bool postProcessing = true;

        [Header("Population")]
        public int minnows = 7;
        public int trout = 2;
        public int dragonflies = 2;
        public int butterflies = 3;
        public int floatingLeaves = 22;

        LoomaMaterials _mats;
        Transform _world;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            LoomaLayout.Current = LoomaLayout.ForLevel(levelNumber);
            var layout = LoomaLayout.Current;
            LoomaDiscovery.SetSpecies(layout.species);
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

            var builder = new LoomaEnvironmentBuilder(_mats, seed, _world, nature);
            var env = builder.Build();
            if (builder.NatureInstances > 0)
                Debug.Log($"[LOOMA] Niveau {levelNumber} — assets nature réalistes : {builder.NatureInstances} objets, {builder.NatureTriangles} triangles ; perchoirs martin-pêcheur : {env.KingfisherPerches.Count}.");

            var water = new GameObject("Water").AddComponent<LoomaWater>();
            water.transform.SetParent(transform, false);
            water.Init(_mats.Water);
            var flow = water.gameObject.AddComponent<LoomaFlow>();
            flow.Init();

            SpawnReeds(env);
            var pads = SpawnLilyPads(env);
            SpawnLeaves();
            SpawnCreatures(env, pads);

            var systems = new GameObject("Systems");
            systems.transform.SetParent(transform, false);
            systems.AddComponent<LoomaAudio>().Init();
            systems.AddComponent<LoomaGestures>().Init(cam, rig, water, flow, _mats.Unlit);
            systems.AddComponent<LoomaHud>();
            systems.AddComponent<LoomaWind>();
            systems.AddComponent<LoomaSplash>();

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
                Water = new Material(waterShader) { name = "LOOMA_Water" },
                Unlit = new Material(unlitShader) { name = "LOOMA_Unlit" },
            };
            _mats.Water.renderQueue = (int)RenderQueue.Transparent;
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
            m.SetColor("_GrassTint", new Color(0.60f, 0.88f, 0.52f));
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
            sun.color = LoomaPalette.Sun;
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = LoomaPalette.SkyAmbient;
            RenderSettings.ambientEquatorColor = Color.Lerp(LoomaPalette.SkyAmbient, LoomaPalette.GroundAmbient, 0.5f);
            RenderSettings.ambientGroundColor = LoomaPalette.GroundAmbient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = LoomaPalette.Fog;
            RenderSettings.fogStartDistance = 24f;
            RenderSettings.fogEndDistance = 70f;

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
            cam.backgroundColor = LoomaPalette.Background;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = postProcessing;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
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
            var bloom = profile.Add<Bloom>(true);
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
            vg.intensity.Override(0.22f);
            vg.smoothness.Override(0.5f);
            vol.sharedProfile = profile;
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

        void SpawnCreatures(LoomaEnvironmentResult env, List<LoomaFloater> pads)
        {
            var root = new GameObject("Creatures").transform;
            root.SetParent(transform, false);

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
                bool river = LoomaLayout.Current.number >= 2; // Little River : les truites tiennent le courant
                go.transform.position = RandomWaterPoint(river ? 0.42f : 0.8f, !river);
                var f = go.AddComponent<LoomaFish>();
                f.cruiseSpeed = Random.Range(0.4f, 0.55f);
                f.maxSpeed = 2.6f;
                f.minDepth = LoomaLayout.Current.number >= 2 ? 0.35f : 0.5f;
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
