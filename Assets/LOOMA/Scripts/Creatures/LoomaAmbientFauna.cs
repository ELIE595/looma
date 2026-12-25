using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Looma
{
    /// <summary>Une ligne de faune d'ambiance dans les données de niveau (ex. { "look": "minnow", "count": 30, "groups": 2 }).</summary>
    [System.Serializable]
    public class LoomaAmbientEntry
    {
        public string look;      // apparence et comportement : voir LoomaAmbientFauna.Looks
        public int count;        // nombre total (réduit de moitié en mode 30 images/s)
        public int groups = 1;   // bancs, nuages ou familles
        public string discover;  // espèce du carnet à découvrir en le touchant (vide = animal d'ambiance)
    }

    /// <summary>
    /// Faune d'ambiance : beaucoup d'animaux vivants pour un coût minimal sur mobile.
    /// Pas de GameObject ni de collider par animal : positions calculées en tableaux (petits boids), dessin par
    /// instanciation GPU (un appel par forme). Réagit à l'eau : les bancs fuient l'onde et suivent un courant doux,
    /// les oiseaux s'envolent si on tape fort, les petits mammifères filent se cacher.
    /// Certaines lignes sont des espèces à découvrir (rouge-gorge, hérisson…) : toucher près d'elles suffit.
    /// Les animaux loin de la caméra sont mis à jour moins souvent. Formes sculptées par espèce : voir LoomaAnimals.
    /// </summary>
    public class LoomaAmbientFauna : MonoBehaviour
    {
        enum Kind { School, Bottom, Skitter, Wiggle, Hover, Flutter, Cloud, Walker, Hopper, Bird, Swimmer, Trunk }

        struct Agent
        {
            public Vector3 pos, vel, target, home;
            public float phase, timer, yaw, hide; // hide : 0 visible → 1 caché
            public float stride, amount, swim, bend; // mouvement : phase et ampleur de la foulée, nage, cou penché
            public int state, group;
            public bool near; // assez grand à l'écran pour la version détaillée
        }

        /// <summary>Un niveau de détail : ses formes et les animaux du groupe à dessiner avec.</summary>
        class Lod
        {
            public Mesh body, wing, wingL;
            public Matrix4x4[] mBody, mWingL, mWingR;
            public Vector4[] aBody, aWing;
            public MaterialPropertyBlock pBody, pWing;
            public int nBody, nWing;

            public Lod(Mesh dot, int count) { body = dot; mBody = new Matrix4x4[count]; }

            public Lod(LoomaAnimal a, bool wings, int count) : this(a.body, count)
            {
                aBody = new Vector4[count]; pBody = new MaterialPropertyBlock();
                if (!wings) return;
                wing = a.wing; wingL = a.wingL;
                mWingL = new Matrix4x4[count]; mWingR = new Matrix4x4[count]; aWing = new Vector4[count]; pWing = new MaterialPropertyBlock();
            }
        }

        class Group
        {
            public LoomaAmbientEntry entry;
            public Kind kind;
            public LoomaAnimal animal; // null : simple point lumineux (lucioles, pollen…)
            public Mesh body, extra;
            public Lod far, near;      // near : version détaillée, sculptée seulement quand un animal s'approche
            public Material bodyMat, wingMat;
            public float hip, form;    // form : taille de sculpture, avant agrandissement
            public bool wings;
            public float size, speed, wingFlapHz, wingAmp;
            public float vis = 1f; // agrandissement pour la lisibilité sur téléphone (vue de loin)
            public bool shadows, discoverable;
            public bool needsCrystals; // poisson de cristal : n'apparaît qu'une fois 3 cristaux allumés (Stony 06)
            public bool Hidden => needsCrystals && LoomaCrystals.LitCount < LoomaCrystals.NeededForFish;
            public SpeciesId species;
            public Agent[] a;
            public Vector3[] centers, centerVel, waypoints;
            public Matrix4x4[] mExtra;
            public int nExtra;
            public float calm; // temps depuis la dernière perturbation proche
        }

        public static LoomaAmbientFauna Instance { get; private set; }
        /// <summary>Mesures « avant / après » : désactive la faune d'ambiance.</summary>
        public static bool Disabled;
        public static float QualityScale => PlayerPrefs.GetInt("looma_quality_30fps", Application.platform == RuntimePlatform.WebGLPlayer ? 1 : 0) == 1 ? 0.5f : 1f; // navigateur : 30 i/s et ambiance réduite par défaut

        readonly List<Group> _groups = new List<Group>();

        /// <summary>
        /// Toucher facile (v0.9.3) : un toucher à moins de <paramref name="radius"/> m d'un animal obligatoire pas encore trouvé
        /// le découvre, même s'il est à moitié caché (il sort alors de sa cachette).
        /// </summary>
        public bool DiscoverNear(Vector3 p, float radius)
        {
            foreach (var g in _groups)
            {
                if (g == null || !g.discoverable || g.Hidden || !LoomaDiscovery.InLevel(g.species) || LoomaDiscovery.IsFound(g.species)) continue;
                float r = radius + g.size * 0.5f;
                for (int i = 0; i < g.a.Length; i++)
                {
                    if (Flat(g.a[i].pos - p) > r) continue;
                    g.a[i].hide = 0f;
                    LoomaDiscovery.Discover(g.species);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Toucher le long du rayon (v1.0) : découvre l'animal obligatoire pas encore trouvé que le doigt couvre à l'écran,
        /// même perché (tronc, paroi, oiseau en vol) ou à moitié caché. Le point touché au sol peut être loin d'un animal en hauteur.
        /// </summary>
        public bool DiscoverAlongRay(Ray ray, float radius)
        {
            Vector3 camPos = _cam != null ? _cam.transform.position : ray.origin;
            foreach (var g in _groups)
            {
                if (g == null || !g.discoverable || g.Hidden || !LoomaDiscovery.InLevel(g.species) || LoomaDiscovery.IsFound(g.species)) continue;
                float r = radius + g.size * 0.6f;
                for (int i = 0; i < g.a.Length; i++)
                {
                    if (g.kind == Kind.Bird && g.a[i].state == 3) continue; // parti hors de l'écran
                    Vector3 p = g.a[i].pos;
                    if (g.kind == Kind.Trunk) { Vector3 t = camPos - p; t.y = 0f; if (t.sqrMagnitude > 1e-4f) p += t.normalized * 0.17f; }
                    Vector3 to = p - ray.origin;
                    if (Vector3.Dot(to, ray.direction) <= 0f) continue;
                    if (Vector3.Cross(ray.direction, to).magnitude > r) continue;
                    g.a[i].hide = 0f;
                    LoomaDiscovery.Discover(g.species);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Repère d'aide : position d'un animal obligatoire pas encore trouvé (le plus visible du groupe), sinon faux.</summary>
        public bool HintPosition(SpeciesId id, out Vector3 pos)
        {
            pos = default;
            var low = LoomaImmersion.Instance != null && LoomaImmersion.Instance.On ? Camera.main : null; // vue immersive : plutôt un animal devant soi
            foreach (var g in _groups)
            {
                if (g == null || !g.discoverable || g.Hidden || g.species != id || g.a.Length == 0) continue;
                // v1.0 : le plus visible, dans la zone où la caméra peut aller, pas un oiseau parti
                int best = 0; float bestS = float.MaxValue;
                for (int i = 0; i < g.a.Length; i++)
                {
                    float sc = g.a[i].hide + (InPan(g.a[i].pos, 1f) ? 0f : 1f) + (g.kind == Kind.Bird && g.a[i].state >= 2 ? 2f : 0f);
                    if (low != null && low.transform.InverseTransformPoint(g.a[i].pos).z < 1f) sc += 1.5f;
                    if (sc < bestS) { bestS = sc; best = i; }
                }
                pos = g.kind == Kind.Bird && g.a[best].state >= 2 ? g.a[best].home : g.a[best].pos;
                return true;
            }
            return false;
        }

        /// <summary>Vrai si l'espèce se déplace en volant (oiseaux, nuées, papillons d'ambiance).</summary>
        public bool IsFlying(SpeciesId id)
        {
            foreach (var g in _groups) if (g != null && g.discoverable && g.species == id && (g.kind == Kind.Bird || g.kind == Kind.Cloud || g.kind == Kind.Hover || g.kind == Kind.Flutter)) return true;
            return false;
        }

        /// <summary>Vrai si un groupe d'ambiance permet de découvrir cette espèce.</summary>
        public bool HasDiscoverable(SpeciesId id)
        {
            foreach (var g in _groups) if (g != null && g.discoverable && g.species == id) return true;
            return false;
        }
        int _ambientUsed;
        Material _mat;
        LoomaEnvironmentResult _env;
        Camera _cam;
        int _frame;
        float _globalCalm;
        Bounds _bounds;

        public int Total { get { int n = 0; foreach (var g in _groups) n += g.a.Length; return n; } }
        public int SpeciesCount => _groups.Count;

        public void Setup(LoomaAmbientEntry[] entries, Material mat, LoomaEnvironmentResult env)
        {
            BuildHeightGrid();
            Instance = this;
            _mat = mat;
            _env = env;
            if (!_mat.enableInstancing) _mat.enableInstancing = true;
            _bounds = new Bounds(Vector3.zero, Vector3.one * 200f);
            if (entries == null || Disabled) return;
            foreach (var e in entries)
            {
                if (e == null || string.IsNullOrEmpty(e.look) || e.count <= 0) continue;
                var g = Build(e);
                if (g != null) _groups.Add(g);
            }
            LoomaEvents.Tapped += OnTap;
            LoomaEvents.WaveReleased += OnWave;
            LoomaEvents.Dragged += OnDrag;
            LoomaEvents.Brushed += OnBrush;
            // quelques secondes de simulation pour que tout soit déjà en place
            for (int i = 0; i < 60; i++) Step(1f / 30f, true);
        }

        void OnDestroy()
        {
            LoomaEvents.Tapped -= OnTap;
            LoomaEvents.WaveReleased -= OnWave;
            LoomaEvents.Dragged -= OnDrag;
            LoomaEvents.Brushed -= OnBrush;
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ Apparences

        Group Build(LoomaAmbientEntry e)
        {
            var g = new Group { entry = e, size = 1f, speed = 1f };
            int count = Mathf.Max(1, Mathf.RoundToInt(e.count * (string.IsNullOrEmpty(e.discover) ? QualityScale : 1f)));
            // Profil navigateur : 25 animaux d'ambiance au plus (les espèces à découvrir sont toujours présentes).
            if (LoomaWebProfile.Light && string.IsNullOrEmpty(e.discover))
            {
                count = Mathf.Min(count, LoomaWebProfile.MaxAmbientAnimals - _ambientUsed);
                if (count <= 0) return null;
            }
            if (string.IsNullOrEmpty(e.discover)) _ambientUsed += count;
            int groups = Mathf.Clamp(e.groups, 1, count);
            if (!string.IsNullOrEmpty(e.discover) && System.Enum.TryParse(e.discover, out SpeciesId sp)) { g.discoverable = true; g.species = sp; }
            switch (e.look)
            {
                // --- eau
                // --- Dimerss
                case "tree_frog": g.kind = Kind.Hopper; g.size = 0.12f; g.shadows = true; break;
                case "red_dragonfly": g.kind = Kind.Hover; g.size = 0.06f; g.wingFlapHz = 20f; g.wingAmp = 30f; break;
                case "bush_warbler": g.kind = Kind.Bird; g.size = 0.14f; g.shadows = true; BirdWings(g); break;
                case "varied_tit": g.kind = Kind.Bird; g.size = 0.13f; g.shadows = true; BirdWings(g); break;
                case "koi": g.kind = Kind.School; g.size = 0.45f; g.speed = 0.35f; break;
                case "mandarin_duck": g.kind = Kind.Swimmer; g.size = 0.34f; g.shadows = true; BirdWings(g); break;
                case "sawagani": g.kind = Kind.Bottom; g.size = 0.1f; g.speed = 0.3f; break;
                case "swallow": g.kind = Kind.Bird; g.size = 0.15f; g.shadows = true; BirdWings(g); break;
                case "pond_turtle": g.kind = Kind.Swimmer; g.size = 0.26f; g.shadows = true; g.speed = 0.25f; break;
                case "little_egret": g.kind = Kind.Bird; g.size = 0.42f; g.shadows = true; BirdWings(g); g.wingFlapHz = 4f; break;
                case "loach": g.kind = Kind.Bottom; g.size = 0.16f; g.speed = 0.4f; break;
                case "giant_salamander": g.kind = Kind.Bottom; g.size = 0.7f; g.shadows = true; g.speed = 0.12f; break;
                case "ayu": g.kind = Kind.School; g.size = 0.24f; break;
                case "jp_squirrel": g.kind = Kind.Walker; g.size = 0.22f; g.shadows = true; g.speed = 0.9f; break;
                case "higurashi": g.kind = Kind.Hover; g.size = 0.06f; g.wingFlapHz = 18f; g.wingAmp = 25f; break;
                case "genji_firefly": g.kind = Kind.Cloud; g.size = 0.02f; g.body = AmbientMeshes.Dot(0.018f, new Color(0.85f, 1f, 0.35f)); break;
                case "dipper": g.kind = Kind.Bird; g.size = 0.18f; g.shadows = true; BirdWings(g); break;
                case "kajika_frog": g.kind = Kind.Hopper; g.size = 0.16f; g.shadows = true; break;
                case "scops_owl": g.kind = Kind.Trunk; g.size = 0.2f; g.shadows = true; BirdWings(g); break;
                case "crane": g.kind = Kind.Bird; g.size = 0.6f; g.shadows = true; BirdWings(g); g.wingFlapHz = 3f; break;
                case "mejiro": g.kind = Kind.Bird; g.size = 0.11f; g.shadows = true; BirdWings(g); break;
                case "jp_hare": g.kind = Kind.Walker; g.size = 0.3f; g.shadows = true; g.speed = 1.2f; break;
                case "green_pheasant": g.kind = Kind.Walker; g.size = 0.4f; g.shadows = true; g.speed = 0.6f; break;
                // --- Wild Jungle
                case "toucan": g.kind = Kind.Bird; g.size = 0.34f; g.shadows = true; BirdWings(g); g.wingFlapHz = 6f; break;
                case "coati": g.kind = Kind.Walker; g.size = 0.4f; g.shadows = true; g.speed = 0.8f; break;
                case "heliconius": ButterflyWings(g); break;
                case "red_eyed_frog": g.kind = Kind.Hopper; g.size = 0.11f; g.shadows = true; break;
                case "armadillo": g.kind = Kind.Walker; g.size = 0.32f; g.shadows = true; g.speed = 0.5f; break;
                case "sloth": g.kind = Kind.Trunk; g.size = 0.45f; g.shadows = true; break;
                case "capybara": g.kind = Kind.Walker; g.size = 0.6f; g.shadows = true; g.speed = 0.35f; break;
                case "dart_frog": g.kind = Kind.Hopper; g.size = 0.07f; g.shadows = true; break;
                case "river_turtle": g.kind = Kind.Swimmer; g.size = 0.32f; g.shadows = true; g.speed = 0.22f; break;
                case "hummingbird": g.kind = Kind.Hover; g.size = 0.08f; g.wingFlapHz = 40f; g.wingAmp = 40f; break;
                case "neon_tetra": g.kind = Kind.School; g.size = 0.12f; g.speed = 1.1f; break;
                case "pink_dolphin": g.kind = Kind.Swimmer; g.size = 1.1f; g.shadows = true; g.speed = 0.45f; break;
                case "hoatzin": g.kind = Kind.Bird; g.size = 0.4f; g.shadows = true; BirdWings(g); g.wingFlapHz = 4f; break;
                case "giant_otter": g.kind = Kind.Swimmer; g.size = 0.8f; g.shadows = true; g.speed = 0.6f; break;
                case "jacana": g.kind = Kind.Walker; g.size = 0.22f; g.shadows = true; g.speed = 0.5f; break;
                case "caiman": g.kind = Kind.Swimmer; g.size = 1.1f; g.shadows = true; g.speed = 0.08f; break;
                case "scarlet_ibis": g.kind = Kind.Bird; g.size = 0.4f; g.shadows = true; BirdWings(g); g.wingFlapHz = 4f; break;
                case "strawberry_frog": g.kind = Kind.Hopper; g.size = 0.06f; g.shadows = true; break;
                case "amazon_kingfisher": g.kind = Kind.Bird; g.size = 0.24f; g.shadows = true; BirdWings(g); break;
                case "glasswing": ButterflyWings(g); break;
                case "scarlet_macaw": g.kind = Kind.Bird; g.size = 0.45f; g.shadows = true; BirdWings(g); g.wingFlapHz = 4f; break;
                case "blue_morpho": ButterflyWings(g); g.size *= 1.4f; break;
                case "basilisk": g.kind = Kind.Walker; g.size = 0.3f; g.shadows = true; g.speed = 1.2f; break;
                case "discus": g.kind = Kind.School; g.size = 0.2f; g.speed = 0.3f; break;
                case "arowana": g.kind = Kind.School; g.size = 0.6f; g.speed = 0.5f; break;
                case "jaguar": g.kind = Kind.Walker; g.size = 0.9f; g.shadows = true; g.speed = 0.4f; break;
                case "potoo": g.kind = Kind.Trunk; g.size = 0.3f; g.shadows = true; BirdWings(g); break;
                case "glass_shrimp": g.kind = Kind.Bottom; g.size = 0.06f; g.speed = 0.4f; break;
                // --- Coral Kingdom
                case "clownfish": g.kind = Kind.School; g.size = 0.1f; g.speed = 0.5f; break;
                case "blue_tang": g.kind = Kind.School; g.size = 0.2f; g.speed = 0.7f; break;
                case "hermit_crab": g.kind = Kind.Walker; g.size = 0.1f; g.shadows = true; g.speed = 0.25f; break;
                case "fairy_tern": g.kind = Kind.Bird; g.size = 0.24f; g.shadows = true; BirdWings(g); g.wingFlapHz = 5f; break;
                case "parrotfish": g.kind = Kind.School; g.size = 0.4f; g.speed = 0.45f; break;
                case "butterflyfish": g.kind = Kind.School; g.size = 0.16f; g.speed = 0.5f; break;
                case "starfish": g.kind = Kind.Bottom; g.size = 0.2f; g.speed = 0.03f; break;
                case "cleaner_shrimp": g.kind = Kind.Bottom; g.size = 0.07f; g.speed = 0.3f; break;
                case "sea_turtle": g.kind = Kind.Swimmer; g.size = 0.6f; g.shadows = true; g.speed = 0.3f; break;
                case "garden_eel": g.kind = Kind.Wiggle; g.size = 0.25f; g.speed = 0.2f; break;
                case "pufferfish": g.kind = Kind.School; g.size = 0.22f; g.speed = 0.25f; break;
                case "ghost_crab": g.kind = Kind.Walker; g.size = 0.1f; g.shadows = true; g.speed = 1.4f; break;
                case "seahorse": g.kind = Kind.Bottom; g.size = 0.14f; g.speed = 0.06f; break;
                case "dugong": g.kind = Kind.Swimmer; g.size = 1.2f; g.shadows = true; g.speed = 0.2f; break;
                case "pipefish": g.kind = Kind.Wiggle; g.size = 0.15f; g.speed = 0.3f; break;
                case "queen_conch": g.kind = Kind.Bottom; g.size = 0.2f; g.speed = 0.04f; break;
                case "eagle_ray": g.kind = Kind.School; g.size = 0.8f; g.shadows = true; g.speed = 0.35f; break;
                case "napoleon_wrasse": g.kind = Kind.School; g.size = 0.9f; g.shadows = true; g.speed = 0.25f; break;
                case "frigatebird": g.kind = Kind.Bird; g.size = 0.5f; g.shadows = true; BirdWings(g); g.wingFlapHz = 2f; break;
                case "mantis_shrimp": g.kind = Kind.Bottom; g.size = 0.12f; g.speed = 0.35f; break;
                case "manta_ray": g.kind = Kind.School; g.size = 1.6f; g.shadows = true; g.speed = 0.25f; break;
                case "mandarin_fish": g.kind = Kind.Bottom; g.size = 0.07f; g.speed = 0.25f; break;
                case "giant_clam": g.kind = Kind.Bottom; g.size = 0.5f; g.speed = 0.01f; break;
                case "nudibranch": g.kind = Kind.Bottom; g.size = 0.08f; g.speed = 0.05f; break;
                case "sergeant_major": g.kind = Kind.School; g.size = 0.12f; g.speed = 0.8f; break;
                case "blue_chromis": g.kind = Kind.School; g.size = 0.09f; g.speed = 1f; break;
                // --- Frozen Highlands
                case "arctic_char": g.kind = Kind.School; g.size = 0.4f; g.speed = 0.5f; break;
                case "wt_dipper": g.kind = Kind.Bird; g.size = 0.18f; g.shadows = true; BirdWings(g); break;
                case "ptarmigan": g.kind = Kind.Walker; g.size = 0.3f; g.shadows = true; g.speed = 0.4f; break;
                case "mountain_hare": g.kind = Kind.Walker; g.size = 0.32f; g.shadows = true; g.speed = 1.2f; break;
                case "grayling": g.kind = Kind.School; g.size = 0.32f; g.speed = 0.6f; break;
                case "lemming": g.kind = Kind.Walker; g.size = 0.1f; g.shadows = true; g.speed = 0.9f; break;
                case "snow_bunting": g.kind = Kind.Bird; g.size = 0.14f; g.shadows = true; BirdWings(g); break;
                case "arctic_tern": g.kind = Kind.Bird; g.size = 0.26f; g.shadows = true; BirdWings(g); g.wingFlapHz = 5f; break;
                case "atlantic_salmon": g.kind = Kind.School; g.size = 0.6f; g.speed = 0.7f; break;
                case "brown_bear": g.kind = Kind.Walker; g.size = 1.2f; g.shadows = true; g.speed = 0.25f; break;
                case "osprey": g.kind = Kind.Bird; g.size = 0.5f; g.shadows = true; BirdWings(g); g.wingFlapHz = 3f; break;
                case "stonefly": g.kind = Kind.Hover; g.size = 0.05f; g.wingFlapHz = 14f; g.wingAmp = 25f; break;
                case "ermine": g.kind = Kind.Walker; g.size = 0.25f; g.shadows = true; g.speed = 1.3f; break;
                case "wallcreeper": g.kind = Kind.Trunk; g.size = 0.16f; g.shadows = true; BirdWings(g); break;
                case "harlequin_duck": g.kind = Kind.Swimmer; g.size = 0.34f; g.shadows = true; BirdWings(g); break;
                case "alpine_newt": g.kind = Kind.Wiggle; g.size = 0.1f; g.speed = 0.5f; break;
                case "reindeer": g.kind = Kind.Walker; g.size = 1.0f; g.shadows = true; g.speed = 0.35f; break;
                case "arctic_fox": g.kind = Kind.Walker; g.size = 0.45f; g.shadows = true; g.speed = 0.9f; break;
                case "golden_eagle": g.kind = Kind.Bird; g.size = 0.6f; g.shadows = true; BirdWings(g); g.wingFlapHz = 2f; break;
                case "alpine_bumblebee": g.kind = Kind.Hover; g.size = 0.05f; g.wingFlapHz = 30f; g.wingAmp = 30f; break;
                case "snowy_owl": g.kind = Kind.Trunk; g.size = 0.45f; g.shadows = true; BirdWings(g); break;
                case "musk_ox": g.kind = Kind.Walker; g.size = 1.1f; g.shadows = true; g.speed = 0.15f; break;
                case "whooper_swan": g.kind = Kind.Swimmer; g.size = 0.7f; g.shadows = true; BirdWings(g); break;
                case "red_throated_loon": g.kind = Kind.Swimmer; g.size = 0.5f; g.shadows = true; BirdWings(g); break;
                // --- Mangrove World
                case "fiddler_crab": g.kind = Kind.Walker; g.size = 0.08f; g.shadows = true; g.speed = 0.4f; break;
                case "mudskipper": g.kind = Kind.Hopper; g.size = 0.14f; g.shadows = true; break;
                case "red_mangrove_crab": g.kind = Kind.Trunk; g.size = 0.08f; g.shadows = true; break;
                case "redshank": g.kind = Kind.Walker; g.size = 0.24f; g.shadows = true; g.speed = 0.6f; break;
                case "mangrove_periwinkle": g.kind = Kind.Trunk; g.size = 0.04f; break;
                case "roseate_spoonbill": g.kind = Kind.Bird; g.size = 0.45f; g.shadows = true; BirdWings(g); g.wingFlapHz = 4f; break;
                case "flamingo": g.kind = Kind.Walker; g.size = 0.7f; g.shadows = true; g.speed = 0.25f; break;
                case "stingray": g.kind = Kind.Bottom; g.size = 0.6f; g.speed = 0.15f; break;
                case "archerfish": g.kind = Kind.School; g.size = 0.2f; g.speed = 0.5f; break;
                case "manatee": g.kind = Kind.Swimmer; g.size = 1.4f; g.shadows = true; g.speed = 0.15f; break;
                case "lemon_shark": g.kind = Kind.School; g.size = 0.6f; g.speed = 0.4f; break;
                case "upside_down_jelly": g.kind = Kind.Bottom; g.size = 0.2f; g.speed = 0.01f; break;
                case "proboscis_monkey": g.kind = Kind.Trunk; g.size = 0.5f; g.shadows = true; break;
                case "collared_kingfisher": g.kind = Kind.Bird; g.size = 0.22f; g.shadows = true; BirdWings(g); break;
                case "fruit_bat": g.kind = Kind.Bird; g.size = 0.4f; g.shadows = true; BirdWings(g); g.wingFlapHz = 3f; break;
                case "green_iguana": g.kind = Kind.Trunk; g.size = 0.5f; g.shadows = true; break;
                case "lantern_crab": g.kind = Kind.Walker; g.size = 0.08f; g.speed = 0.3f; break;
                case "saltwater_croc": g.kind = Kind.Swimmer; g.size = 1.5f; g.shadows = true; g.speed = 0.05f; break;
                case "small_clawed_otter": g.kind = Kind.Swimmer; g.size = 0.5f; g.shadows = true; g.speed = 0.7f; break;
                case "brown_fish_owl": g.kind = Kind.Trunk; g.size = 0.4f; g.shadows = true; BirdWings(g); break;
                case "glow_shrimp": g.kind = Kind.Bottom; g.size = 0.05f; g.speed = 0.4f; break;
                case "goby": g.kind = Kind.Bottom; g.size = 0.08f; g.speed = 0.5f; break;
                // --- Amberfen
                case "azure_damselfly": g.kind = Kind.Hover; g.size = 0.045f; g.wingFlapHz = 18f; g.wingAmp = 30f; break;
                case "grass_frog": g.kind = Kind.Hopper; g.size = 0.2f; g.shadows = true; break;
                case "curlew": g.kind = Kind.Walker; g.size = 0.4f; g.shadows = true; g.speed = 0.4f; break;
                case "viviparous_lizard": g.kind = Kind.Walker; g.size = 0.12f; g.shadows = true; g.speed = 0.7f; break;
                case "great_diving_beetle": g.kind = Kind.Wiggle; g.size = 0.05f; g.speed = 0.6f; break;
                case "reed_warbler": g.kind = Kind.Bird; g.size = 0.13f; g.shadows = true; BirdWings(g); break;
                case "bittern": g.kind = Kind.Walker; g.size = 0.5f; g.shadows = true; g.speed = 0.15f; break;
                case "marsh_harrier": g.kind = Kind.Bird; g.size = 0.5f; g.shadows = true; BirdWings(g); g.wingFlapHz = 2.5f; break;
                case "bearded_reedling": g.kind = Kind.Bird; g.size = 0.14f; g.shadows = true; BirdWings(g); break;
                case "water_vole": g.kind = Kind.Swimmer; g.size = 0.18f; g.shadows = true; g.speed = 0.5f; break;
                case "axolotl": g.kind = Kind.Wiggle; g.size = 0.2f; g.speed = 0.3f; break;
                case "crested_newt": g.kind = Kind.Wiggle; g.size = 0.14f; g.speed = 0.45f; break;
                case "stickleback": g.kind = Kind.School; g.size = 0.07f; g.speed = 0.9f; break;
                case "pond_skater": g.kind = Kind.Skitter; g.size = 0.06f; break;
                case "common_crane": g.kind = Kind.Walker; g.size = 0.75f; g.shadows = true; g.speed = 0.2f; break;
                case "snipe": g.kind = Kind.Walker; g.size = 0.22f; g.shadows = true; g.speed = 0.3f; break;
                case "alcon_blue": ButterflyWings(g); g.size *= 0.6f; break;
                case "darter": g.kind = Kind.Hover; g.size = 0.05f; g.wingFlapHz = 20f; g.wingAmp = 30f; break;
                case "amber_beetle": g.kind = Kind.Walker; g.size = 0.06f; g.speed = 0.25f; break;
                case "short_eared_owl": g.kind = Kind.Bird; g.size = 0.38f; g.shadows = true; BirdWings(g); g.wingFlapHz = 3f; break;
                case "european_mink": g.kind = Kind.Swimmer; g.size = 0.3f; g.shadows = true; g.speed = 0.6f; break;
                case "black_stork": g.kind = Kind.Walker; g.size = 0.7f; g.shadows = true; g.speed = 0.2f; break;
                case "cistude": g.kind = Kind.Swimmer; g.size = 0.28f; g.shadows = true; g.speed = 0.25f; break;
                case "amber_firefly": g.kind = Kind.Cloud; g.size = 0.02f; g.body = AmbientMeshes.Dot(0.018f, new Color(1f, 0.75f, 0.3f)); break;
                case "roach": g.kind = Kind.School; g.size = 0.14f; g.speed = 0.7f; break;
                // --- Moonlit Lake
                case "night_heron": g.kind = Kind.Walker; g.size = 0.42f; g.shadows = true; g.speed = 0.15f; break;
                case "common_toad": g.kind = Kind.Hopper; g.size = 0.22f; g.shadows = true; break;
                case "muskrat": g.kind = Kind.Swimmer; g.size = 0.3f; g.shadows = true; g.speed = 0.4f; break;
                case "great_crested_grebe": g.kind = Kind.Swimmer; g.size = 0.4f; g.shadows = true; BirdWings(g); break;
                case "firefly": g.kind = Kind.Cloud; g.size = 0.02f; g.body = AmbientMeshes.Dot(0.018f, new Color(1.0f, 0.88f, 0.35f)); break;
                case "glow_worm": g.kind = Kind.Walker; g.size = 0.03f; g.body = AmbientMeshes.Dot(0.02f, new Color(0.55f, 1.0f, 0.4f)); g.speed = 0.05f; break;
                case "hawk_moth": ButterflyWings(g); g.size *= 1.3f; break;
                case "european_tree_frog": g.kind = Kind.Hopper; g.size = 0.1f; g.shadows = true; break;
                case "beaver": g.kind = Kind.Swimmer; g.size = 0.6f; g.shadows = true; g.speed = 0.3f; break;
                case "pike": g.kind = Kind.School; g.size = 0.7f; g.speed = 0.3f; break;
                case "raccoon": g.kind = Kind.Walker; g.size = 0.45f; g.shadows = true; g.speed = 0.4f; break;
                case "water_shrew": g.kind = Kind.Swimmer; g.size = 0.08f; g.shadows = true; g.speed = 0.8f; break;
                case "barn_owl": g.kind = Kind.Trunk; g.size = 0.36f; g.shadows = true; BirdWings(g); break;
                case "pipistrelle": g.kind = Kind.Bird; g.size = 0.12f; g.shadows = true; BirdWings(g); g.wingFlapHz = 9f; break;
                case "badger": g.kind = Kind.Walker; g.size = 0.6f; g.shadows = true; g.speed = 0.25f; break;
                case "lantern_jelly": g.kind = Kind.Wiggle; g.size = 0.08f; g.speed = 0.12f; break;
                case "wels_catfish": g.kind = Kind.Bottom; g.size = 1.2f; g.speed = 0.1f; break;
                case "eel": g.kind = Kind.Wiggle; g.size = 0.6f; g.speed = 0.3f; break;
                case "moon_stag": g.kind = Kind.Walker; g.size = 1.0f; g.shadows = true; g.speed = 0.15f; break;
                case "eagle_owl": g.kind = Kind.Trunk; g.size = 0.5f; g.shadows = true; BirdWings(g); break;
                case "nightjar": g.kind = Kind.Trunk; g.size = 0.25f; g.shadows = true; BirdWings(g); break;
                case "mirror_carp": g.kind = Kind.School; g.size = 0.5f; g.speed = 0.3f; break;
                case "mallard": g.kind = Kind.Swimmer; g.size = 0.32f; g.shadows = true; BirdWings(g); break;
                case "coot": g.kind = Kind.Swimmer; g.size = 0.3f; g.shadows = true; BirdWings(g); break;
                case "perch": g.kind = Kind.School; g.size = 0.18f; g.speed = 0.7f; break;
                case "bat": g.kind = Kind.Bird; g.size = 0.14f; g.shadows = true; BirdWings(g); g.wingFlapHz = 9f; break;
                // --- Deep Blue
                case "dolphin": g.kind = Kind.Swimmer; g.size = 0.7f; g.shadows = true; g.speed = 0.6f; break;
                case "flying_fish": g.kind = Kind.School; g.size = 0.25f; g.speed = 1.0f; break;
                case "leatherback": g.kind = Kind.Swimmer; g.size = 0.7f; g.shadows = true; g.speed = 0.25f; break;
                case "gannet": g.kind = Kind.Bird; g.size = 0.55f; g.shadows = true; BirdWings(g); g.wingFlapHz = 3f; break;
                case "sunfish": g.kind = Kind.School; g.size = 1.0f; g.speed = 0.1f; break;
                case "whale_shark": g.kind = Kind.School; g.size = 1.2f; g.speed = 0.15f; break;
                case "golden_jelly": g.kind = Kind.Wiggle; g.size = 0.15f; g.speed = 0.1f; break;
                case "reef_shark": g.kind = Kind.School; g.size = 0.9f; g.speed = 0.35f; break;
                case "nautilus": g.kind = Kind.Wiggle; g.size = 0.18f; g.speed = 0.15f; break;
                case "barracuda": g.kind = Kind.School; g.size = 0.5f; g.speed = 0.6f; break;
                case "sailfish": g.kind = Kind.School; g.size = 0.8f; g.speed = 0.8f; break;
                case "squid": g.kind = Kind.School; g.size = 0.35f; g.speed = 0.4f; break;
                case "hatchetfish": g.kind = Kind.School; g.size = 0.07f; g.speed = 0.5f; break;
                case "crown_jelly": g.kind = Kind.Wiggle; g.size = 0.14f; g.speed = 0.08f; break;
                case "dumbo_octopus": g.kind = Kind.Wiggle; g.size = 0.18f; g.speed = 0.1f; break;
                case "anglerfish": g.kind = Kind.School; g.size = 0.25f; g.speed = 0.1f; break;
                case "vampire_squid": g.kind = Kind.Wiggle; g.size = 0.2f; g.speed = 0.12f; break;
                case "viperfish": g.kind = Kind.School; g.size = 0.22f; g.speed = 0.25f; break;
                case "deep_glow_shrimp": g.kind = Kind.Bottom; g.size = 0.05f; g.speed = 0.4f; break;
                case "humpback_whale": g.kind = Kind.School; g.size = 1.3f; g.speed = 0.12f; break;
                case "sperm_whale": g.kind = Kind.School; g.size = 1.2f; g.speed = 0.08f; break;
                case "pilot_whale": g.kind = Kind.Swimmer; g.size = 0.7f; g.shadows = true; g.speed = 0.45f; break;
                case "singing_jelly": g.kind = Kind.Wiggle; g.size = 0.18f; g.speed = 0.1f; break;
                case "sardine": g.kind = Kind.School; g.size = 0.1f; g.speed = 1.0f; break;
                case "tuna": g.kind = Kind.School; g.size = 0.6f; g.speed = 0.8f; break;
                case "gull": g.kind = Kind.Bird; g.size = 0.35f; g.shadows = true; BirdWings(g); break;
                case "krill": g.kind = Kind.Cloud; g.size = 0.01f; g.body = AmbientMeshes.Dot(0.008f, new Color(1f, 0.55f, 0.45f)); break;
                case "lanternfish": g.kind = Kind.School; g.size = 0.08f; g.speed = 0.6f; break;
                case "deep_particles": g.kind = Kind.Cloud; g.size = 0.01f; g.body = AmbientMeshes.Dot(0.01f, new Color(0.5f, 0.9f, 1f)); break;
                case "brittle_star": g.kind = Kind.Bottom; g.size = 0.1f; g.speed = 0.03f; break;
                case "trevally": g.kind = Kind.School; g.size = 0.4f; g.speed = 0.7f; break;
                // --- The Forgotten Waters
                case "triops": g.kind = Kind.Bottom; g.size = 0.06f; g.speed = 0.3f; break;
                case "midwife_toad": g.kind = Kind.Hopper; g.size = 0.1f; g.shadows = true; break;
                case "little_owl": g.kind = Kind.Trunk; g.size = 0.2f; g.shadows = true; BirdWings(g); break;
                case "sculpin": g.kind = Kind.Bottom; g.size = 0.1f; g.speed = 0.3f; break;
                case "dormouse": g.kind = Kind.Trunk; g.size = 0.16f; g.shadows = true; break;
                case "viperine_snake": g.kind = Kind.Wiggle; g.size = 0.45f; g.shadows = true; g.speed = 0.35f; break;
                case "horseshoe_crab": g.kind = Kind.Bottom; g.size = 0.3f; g.speed = 0.08f; break;
                case "sturgeon": g.kind = Kind.School; g.size = 1.0f; g.speed = 0.2f; break;
                case "lungfish": g.kind = Kind.Wiggle; g.size = 0.6f; g.speed = 0.15f; break;
                case "bichir": g.kind = Kind.School; g.size = 0.3f; g.speed = 0.3f; break;
                case "olm": g.kind = Kind.Wiggle; g.size = 0.16f; g.speed = 0.2f; break;
                case "cave_shrimp": g.kind = Kind.Bottom; g.size = 0.04f; g.speed = 0.4f; break;
                case "horseshoe_bat": g.kind = Kind.Bird; g.size = 0.16f; g.shadows = true; BirdWings(g); g.wingFlapHz = 8f; break;
                case "coelacanth": g.kind = Kind.School; g.size = 0.9f; g.speed = 0.12f; break;
                case "chimaera": g.kind = Kind.School; g.size = 0.6f; g.speed = 0.15f; break;
                case "giant_isopod": g.kind = Kind.Bottom; g.size = 0.2f; g.speed = 0.05f; break;
                case "sea_lily": g.kind = Kind.Bottom; g.size = 0.2f; g.speed = 0.0f; break;
                case "meganeura": g.kind = Kind.Hover; g.size = 0.3f; g.wingFlapHz = 8f; g.wingAmp = 25f; break;
                case "water_watcher": g.kind = Kind.Swimmer; g.size = 1.0f; g.shadows = true; g.speed = 0.1f; break;
                case "sparrow": g.kind = Kind.Walker; g.size = 0.12f; g.shadows = true; g.speed = 0.6f; break;
                case "pale_fish": g.kind = Kind.School; g.size = 0.08f; g.speed = 0.4f; break;
                case "light_drops": g.kind = Kind.Cloud; g.size = 0.015f; g.body = AmbientMeshes.Dot(0.014f, new Color(1f, 0.95f, 0.65f)); break;
                // --- Skyfall Springs
                case "marmot": g.kind = Kind.Walker; g.size = 0.4f; g.shadows = true; g.speed = 0.4f; break;
                case "apollo": ButterflyWings(g); g.size *= 1.2f; break;
                case "alpine_accentor": g.kind = Kind.Walker; g.size = 0.14f; g.shadows = true; g.speed = 0.6f; break;
                case "alpine_salamander": g.kind = Kind.Walker; g.size = 0.12f; g.shadows = true; g.speed = 0.25f; break;
                case "rock_martin": g.kind = Kind.Bird; g.size = 0.14f; g.shadows = true; BirdWings(g); g.wingFlapHz = 7f; break;
                case "ibex": g.kind = Kind.Walker; g.size = 0.8f; g.shadows = true; g.speed = 0.3f; break;
                case "bearded_vulture": g.kind = Kind.Bird; g.size = 0.8f; g.shadows = true; BirdWings(g); g.wingFlapHz = 1.5f; break;
                case "chamois": g.kind = Kind.Walker; g.size = 0.6f; g.shadows = true; g.speed = 0.6f; break;
                case "cloud_swift": g.kind = Kind.Bird; g.size = 0.2f; g.shadows = true; BirdWings(g); g.wingFlapHz = 6f; break;
                case "alpine_swift": g.kind = Kind.Bird; g.size = 0.2f; g.shadows = true; BirdWings(g); g.wingFlapHz = 7f; break;
                case "snowfinch": g.kind = Kind.Bird; g.size = 0.14f; g.shadows = true; BirdWings(g); break;
                case "cloud_fish": g.kind = Kind.School; g.size = 0.12f; g.speed = 0.4f; break;
                case "ring_ouzel": g.kind = Kind.Walker; g.size = 0.2f; g.shadows = true; g.speed = 0.5f; break;
                case "goldenringed_dragonfly": g.kind = Kind.Hover; g.size = 0.07f; g.wingFlapHz = 18f; g.wingAmp = 30f; break;
                case "griffon_vulture": g.kind = Kind.Bird; g.size = 0.8f; g.shadows = true; BirdWings(g); g.wingFlapHz = 1.2f; break;
                case "rainbow_hummingbird": g.kind = Kind.Hover; g.size = 0.05f; g.wingFlapHz = 40f; g.wingAmp = 35f; break;
                case "peregrine_falcon": g.kind = Kind.Bird; g.size = 0.4f; g.shadows = true; BirdWings(g); g.wingFlapHz = 4f; break;
                case "capercaillie": g.kind = Kind.Walker; g.size = 0.6f; g.shadows = true; g.speed = 0.2f; break;
                case "tengmalms_owl": g.kind = Kind.Trunk; g.size = 0.22f; g.shadows = true; BirdWings(g); break;
                case "red_deer": g.kind = Kind.Walker; g.size = 1.0f; g.shadows = true; g.speed = 0.2f; break;
                case "alpine_chough": g.kind = Kind.Bird; g.size = 0.26f; g.shadows = true; BirdWings(g); break;
                case "grasshopper": g.kind = Kind.Hopper; g.size = 0.04f; break;
                case "rising_drops": g.kind = Kind.Cloud; g.size = 0.012f; g.body = AmbientMeshes.Dot(0.012f, new Color(0.75f, 0.95f, 1f)); break;
                case "golden_pollen": g.kind = Kind.Cloud; g.size = 0.01f; g.body = AmbientMeshes.Dot(0.01f, new Color(1f, 0.88f, 0.45f)); break;
                // --- Coral Kingdom (ajout : quête d'Alea)
                case "octopus": g.kind = Kind.Bottom; g.size = 0.2f; g.speed = 0.12f; break;
                case "crystal_fish":
                    g.kind = Kind.School; g.size = 0.22f; g.needsCrystals = true;
                    break;
                case "minnow":
                    g.kind = Kind.School; g.size = 0.2f;
                    break;
                case "bullhead": g.kind = Kind.Bottom; g.size = 0.14f; g.speed = 0.5f; break;
                case "crayfish": g.kind = Kind.Bottom; g.size = 0.12f; g.speed = 0.35f; break;
                case "strider": g.kind = Kind.Skitter; g.size = 0.06f; break;
                case "backswimmer": g.kind = Kind.Skitter; g.size = 0.04f; break;
                case "diving_beetle": g.kind = Kind.Skitter; g.size = 0.05f; break;
                case "tadpole": g.kind = Kind.Wiggle; g.size = 0.05f; break;
                case "newt": g.kind = Kind.Wiggle; g.size = 0.1f; g.speed = 0.5f; break;
                case "moorhen": g.kind = Kind.Swimmer; g.size = 0.32f; g.shadows = true; BirdWings(g); break;
                // --- insectes volants
                case "damselfly":
                    g.kind = Kind.Hover; g.size = 0.05f; g.wingFlapHz = 22f; g.wingAmp = 35f; break;
                case "mayfly":
                    g.kind = Kind.Hover; g.size = 0.03f; g.wingFlapHz = 15f; g.wingAmp = 50f; g.speed = 0.6f; break;
                case "bee":
                    g.kind = Kind.Flutter; g.size = 0.03f; g.wingFlapHz = 30f; g.wingAmp = 30f; g.speed = 1.2f; break;
                case "bumblebee":
                    g.kind = Kind.Flutter; g.size = 0.045f; g.wingFlapHz = 28f; g.wingAmp = 30f; g.speed = 0.8f; break;
                case "ladybird":
                    g.kind = Kind.Flutter; g.size = 0.025f; g.wingFlapHz = 25f; g.wingAmp = 35f; g.speed = 0.5f; break;
                case "peacock": ButterflyWings(g); break;
                case "brimstone": ButterflyWings(g); break;
                case "cabbage_white": ButterflyWings(g); break;
                case "blue_butterfly": ButterflyWings(g); g.size *= 0.7f; break;
                case "moth": ButterflyWings(g); break;
                case "grass_snake": g.kind = Kind.Wiggle; g.size = 0.5f; g.shadows = true; g.speed = 0.35f; break;
                case "wall_lizard": g.kind = Kind.Walker; g.size = 0.14f; g.shadows = true; g.speed = 0.7f; break;
                case "swift": g.kind = Kind.Bird; g.size = 0.17f; g.shadows = true; BirdWings(g); break;
                case "crag_martin": g.kind = Kind.Bird; g.size = 0.15f; g.shadows = true; BirdWings(g); break;
                case "midges": g.kind = Kind.Cloud; g.size = 0.01f; g.body = AmbientMeshes.Gnat(0.010f); break;
                // --- sol
                case "mouse": g.kind = Kind.Walker; g.size = 0.09f; g.shadows = true; g.speed = 0.9f; break;
                case "woodlouse": g.kind = Kind.Walker; g.size = 0.02f; g.speed = 0.06f; break;
                case "hedgehog": g.kind = Kind.Walker; g.size = 0.2f; g.shadows = true; g.extra = AmbientMeshes.LeafPile(0.35f); g.speed = 0.22f; break;
                case "stag_beetle": g.kind = Kind.Walker; g.size = 0.07f; g.shadows = true; g.speed = 0.08f; break;
                case "frog_ambient": g.kind = Kind.Hopper; g.size = 0.22f; g.shadows = true; break;
                case "common_frog": g.kind = Kind.Hopper; g.size = 0.24f; g.shadows = true; break;
                // --- oiseaux
                case "great_tit": g.kind = Kind.Bird; g.size = 0.14f; g.shadows = true; BirdWings(g); break;
                case "blue_tit": g.kind = Kind.Bird; g.size = 0.12f; g.shadows = true; BirdWings(g); break;
                case "blackbird": g.kind = Kind.Bird; g.size = 0.24f; g.shadows = true; BirdWings(g); break;
                case "jay": g.kind = Kind.Bird; g.size = 0.3f; g.shadows = true; BirdWings(g); break;
                case "chaffinch": g.kind = Kind.Bird; g.size = 0.14f; g.shadows = true; BirdWings(g); break;
                case "robin": g.kind = Kind.Bird; g.size = 0.14f; g.shadows = true; BirdWings(g); break;
                case "wagtail": g.kind = Kind.Bird; g.size = 0.18f; g.shadows = true; BirdWings(g); break;
                case "woodpecker": g.kind = Kind.Trunk; g.size = 0.22f; g.shadows = true; BirdWings(g); break;
                default:
                    Debug.LogWarning("[LOOMA] Faune d'ambiance : apparence inconnue « " + e.look + " » (ignorée).");
                    return null;
            }
            if (g.body == null)
            {
                g.form = g.size;
                if (g.kind == Kind.Bird) g.wingFlapHz = LoomaAnimalMotion.BeatRate(g.size);
            }
            else g.bodyMat = _mat;
            // lisibilité : vus de 10 à 15 m sur un petit écran, les petits animaux sont agrandis (style diorama)
            switch (g.kind)
            {
                case Kind.Skitter: case Kind.Hover: case Kind.Flutter: g.vis = 2.2f; break;
                case Kind.Wiggle: g.vis = e.look == "grass_snake" ? 1.3f : 1.9f; break;
                case Kind.School: g.vis = 2f; break;
                case Kind.Bottom: g.vis = 1.6f; break;
                case Kind.Bird: case Kind.Trunk: case Kind.Swimmer: g.vis = 1.5f; break;
                case Kind.Walker: g.vis = e.look == "woodlouse" ? 2.6f : e.look == "hedgehog" ? 1.3f : 1.7f; break;
                case Kind.Hopper: g.vis = 1.2f; break;
                case Kind.Cloud: g.vis = 1.6f; break;
            }
            // v0.9.3 : les petits animaux à découvrir sont un peu plus gros (lisibles sur téléphone)
            if (g.discoverable && LoomaDiscovery.InLevel(g.species) && g.size * g.vis < 0.35f) g.vis *= 1.3f;
            g.vis *= LoomaLevel.CreatureVisualScale; // v1.1 : animaux plus gros, bien visibles
            g.size *= g.vis;
            g.a = new Agent[count];
            g.centers = new Vector3[groups]; g.centerVel = new Vector3[groups]; g.waypoints = new Vector3[groups];
            if (g.extra != null) g.mExtra = new Matrix4x4[count];
            if (g.body != null) g.far = new Lod(g.body, count);
            else if (Application.isPlaying) _toSculpt.Enqueue(g); // en jeu : le niveau s'ouvre sans attendre, les formes arrivent juste après
            else Sculpt(g);
            for (int k = 0; k < groups; k++)
            {
                g.centers[k] = SpawnPoint(g.kind);
                g.waypoints[k] = g.centers[k];
            }
            for (int i = 0; i < count; i++)
            {
                ref Agent ag = ref g.a[i];
                ag.group = i % groups;
                ag.home = g.kind == Kind.School || g.kind == Kind.Cloud ? g.centers[ag.group] : (groups < count ? Near(g.centers[ag.group], g.kind, 2.5f) : SpawnPoint(g.kind));
                ag.pos = ag.home + (g.kind == Kind.School || g.kind == Kind.Cloud ? Random.insideUnitSphere * 0.4f : Vector3.zero);
                ag.target = ag.pos;
                ag.phase = Random.value * 10f;
                ag.timer = Random.Range(0f, 3f);
                ag.yaw = Random.Range(0f, 360f);
                ag.vel = Quaternion.Euler(0f, ag.yaw, 0f) * Vector3.forward * 0.1f;
                if (g.kind == Kind.Trunk) ag.pos = TrunkPoint(i);
                if (e.look == "hedgehog" || e.look == "crayfish") ag.hide = 1f; // cachés : sous les feuilles, sous une pierre
            }
            return g;
        }

        static void ButterflyWings(Group g) { g.kind = Kind.Flutter; g.size = 0.08f; g.wingFlapHz = 7f; g.wingAmp = 65f; g.speed = 0.6f; }

        static void BirdWings(Group g) { g.wingAmp = 48f; g.speed = 1f; }

        // ------------------------------------------------------------------ Lieux

        static Rect Area
        {
            get
            {
                var r = LoomaTerrainShape.WaterRect;
                var L = LoomaLayout.Current;
                float xMin = Mathf.Max(r.xMin - 2.5f, L.panMin.x - 3f), xMax = Mathf.Min(r.xMax + 2.5f, L.panMax.x + 3f);
                float zMin = Mathf.Max(r.yMin - 2.5f, L.panMin.y - 3f), zMax = Mathf.Min(r.yMax + 2.5f, L.panMax.y + 3f);
                return Rect.MinMaxRect(xMin, zMin, xMax, zMax);
            }
        }

        // hauteur du terrain mise en cache sur une grille (le calcul exact est cher : rivière, berges…)
        const float GridStep = 0.125f;
        static float[] _hGrid; static int _hN;
        static void BuildHeightGrid()
        {
            float half = LoomaTerrainShape.HalfSize;
            _hN = Mathf.CeilToInt(2f * half / GridStep) + 1;
            _hGrid = new float[_hN * _hN];
            for (int j = 0; j < _hN; j++)
                for (int i = 0; i < _hN; i++)
                    _hGrid[j * _hN + i] = LoomaTerrainShape.Height(-half + i * GridStep, -half + j * GridStep);
        }
        static float H(float x, float z)
        {
            if (_hGrid == null) return LoomaTerrainShape.Height(x, z);
            float half = LoomaTerrainShape.HalfSize;
            float fx = Mathf.Clamp((x + half) / GridStep, 0f, _hN - 1.001f), fz = Mathf.Clamp((z + half) / GridStep, 0f, _hN - 1.001f);
            int i = (int)fx, j = (int)fz; float tx = fx - i, tz = fz - j;
            int b = j * _hN + i;
            float h0 = Mathf.Lerp(_hGrid[b], _hGrid[b + 1], tx), h1 = Mathf.Lerp(_hGrid[b + _hN], _hGrid[b + _hN + 1], tx);
            return Mathf.Lerp(h0, h1, tz);
        }
        static float Depth(float x, float z) => LoomaTerrainShape.WaterLevel - H(x, z);
        static bool IsLand(float x, float z) => Depth(x, z) < -0.06f && LoomaTerrainShape.Normal(x, z).y > 0.8f;

        static bool NearWater(float x, float z, float max)
        {
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                if (Depth(x + Mathf.Cos(a) * max, z + Mathf.Sin(a) * max) > 0.02f) return true;
            }
            return false;
        }

        Vector3 SpawnPoint(Kind kind)
        {
            var area = Area;
            for (int i = 0; i < 400; i++)
            {
                float x = Random.Range(area.xMin, area.xMax), z = Random.Range(area.yMin, area.yMax);
                if (Accept(kind, x, z)) return Place(kind, x, z);
            }
            var c = LoomaTerrainShape.PoolCenter;
            return Place(kind, c.x, c.y);
        }

        Vector3 Near(Vector3 around, Kind kind, float radius)
        {
            for (int i = 0; i < 60; i++)
            {
                float x = around.x + Random.Range(-radius, radius), z = around.z + Random.Range(-radius, radius);
                if (Accept(kind, x, z)) return Place(kind, x, z);
            }
            return SpawnPoint(kind);
        }

        static bool Accept(Kind kind, float x, float z)
        {
            float d = Depth(x, z);
            switch (kind)
            {
                case Kind.School: return d > 0.3f && !LoomaFlow.IsBlocked(x, z);
                case Kind.Bottom: return d > 0.15f && d < 0.7f;
                case Kind.Skitter: case Kind.Swimmer: return d > 0.08f && !LoomaFlow.IsBlocked(x, z);
                case Kind.Wiggle: return d > 0.04f && d < 0.3f;
                case Kind.Hover: case Kind.Cloud: return d > 0.05f || (d > -0.4f && NearWater(x, z, 0.8f));
                case Kind.Flutter: return IsLand(x, z) && NearWater(x, z, 3.5f);
                case Kind.Hopper: return IsLand(x, z) && NearWater(x, z, 0.5f);
                case Kind.Walker: case Kind.Bird: return IsLand(x, z) && NearWater(x, z, 3f);
                default: return true;
            }
        }

        static Vector3 Place(Kind kind, float x, float z)
        {
            float wl = LoomaTerrainShape.WaterLevel, h = H(x, z), d = wl - h;
            switch (kind)
            {
                case Kind.School: return new Vector3(x, wl - 0.04f, z);
                case Kind.Bottom: return new Vector3(x, h + 0.01f, z);
                case Kind.Skitter: case Kind.Swimmer: return new Vector3(x, wl + 0.004f, z);
                case Kind.Wiggle: return new Vector3(x, Mathf.Lerp(h, wl, 0.4f), z);
                case Kind.Hover: return new Vector3(x, Mathf.Max(wl, h) + Random.Range(0.2f, 0.8f), z);
                case Kind.Cloud: return new Vector3(x, Mathf.Max(wl, h) + Random.Range(0.6f, 1.1f), z);
                case Kind.Flutter: return new Vector3(x, h + Random.Range(0.3f, 1.2f), z);
                default: return new Vector3(x, h, z);
            }
        }

        static bool InPan(Vector3 p, float margin)
        {
            var L = LoomaLayout.Current;
            if (L == null) return true;
            return p.x >= L.panMin.x - margin && p.x <= L.panMax.x + margin && p.z >= L.panMin.y - margin && p.z <= L.panMax.y + margin;
        }

        Vector3 TrunkPoint(int i)
        {
            var trees = _env != null ? _env.TreeBases : null;
            if (trees == null || trees.Count == 0) return SpawnPoint(Kind.Walker) + Vector3.up * 1.4f;
            // l'arbre le plus proche de l'eau parmi quelques-uns, pour qu'on le voie
            Vector3 best = trees[(i * 7) % trees.Count]; float bestD = 99f;
            for (int k = 0; k < trees.Count; k++)
            {
                var t = trees[(k + i * 5) % trees.Count];
                float dist = LoomaTerrainShape.PoolDistance01(t.x, t.z);
                if (!InPan(t, 1f)) dist += 10f; // v1.0 : un arbre où la caméra peut aller
                if (dist < bestD && dist > 1.15f) { bestD = dist; best = t; }
            }
            // v1.0 : aucun arbre dans la zone visible → sur un rocher/talus de la rive, là où la caméra peut aller
            if (!InPan(best, 1f))
            {
                var L = LoomaLayout.Current;
                for (int k = 0; k < 60; k++)
                {
                    Vector3 sp = SpawnPoint(Kind.Walker);
                    if (L == null || InPan(sp, 0f)) return sp + Vector3.up * 0.6f;
                }
                if (L != null) { float x = Mathf.Clamp(best.x, L.panMin.x, L.panMax.x), z = Mathf.Clamp(best.z, L.panMin.y, L.panMax.y); return new Vector3(x, H(x, z) + 0.6f, z); }
            }
            return best + Vector3.up * 1.5f;
        }

        // ------------------------------------------------------------------ Réactions

        void OnTap(Vector3 p, bool onWater) => Disturb(p, onWater ? 1f : 0.7f, true);
        void OnBrush(Vector3 p, float s) => Disturb(p, 0.45f + 0.4f * s, false); // le doigt passe : on s'écarte, puis on revient
        void OnWave(Vector3 p, float s, bool onWater) => Disturb(p, 1f + s * 1.5f, false);

        void Disturb(Vector3 p, float strength, bool tap)
        {
            _globalCalm = 0f;
            foreach (var g in _groups)
            {
                if (g.Hidden) continue;
                bool discovered = false;
                for (int k = 0; k < g.centers.Length; k++)
                {
                    float dc = Flat(g.centers[k] - p);
                    if (g.kind == Kind.School && dc < 3.2f * strength) g.centerVel[k] += Away(g.centers[k], p) * 2.2f;
                    if (g.kind == Kind.Cloud && dc < 1.6f) g.centerVel[k] += Away(g.centers[k], p) * 1.2f;
                }
                for (int i = 0; i < g.a.Length; i++)
                {
                    ref Agent ag = ref g.a[i];
                    float d = Flat(ag.pos - p);
                    if (g.calm >= 0f && d < 3f) g.calm = 0f;
                    // découverte : toucher près de l'animal (pas de collider : on compare la distance au point touché)
                    if (tap && g.discoverable && !discovered && d < Mathf.Max(0.5f, g.size * 2.5f) + (g.kind == Kind.Trunk ? 0.8f : 0f))
                    {
                        if (TryDiscover(g, ref ag)) discovered = true;
                    }
                    React(g, ref ag, p, d, strength);
                }
            }
        }

        /// <summary>Pouvoirs de révélation : position d'un animal de chaque espèce à découvrir pas encore trouvée ; fait sortir les animaux cachés.</summary>
        /// <summary>Fait sortir de sa cachette l'espèce qu'un personnage vient chercher (« Va chercher ! »).</summary>
        public void Unhide(SpeciesId id)
        {
            foreach (var g in _groups)
                if (g != null && g.discoverable && g.species == id)
                    for (int i = 0; i < g.a.Length; i++) g.a[i].hide = 0f;
        }

        public void Reveal(List<Vector3> positions, bool unhide)
        {
            positions.Clear();
            foreach (var g in _groups)
            {
                if (!g.discoverable || g.Hidden) continue;
                if (LoomaDiscovery.IsFound(g.species) || LoomaDiscovery.IsRareFound(g.species)) continue;
                if (unhide) for (int i = 0; i < g.a.Length; i++) g.a[i].hide = 0f;
                if (g.a.Length > 0) positions.Add(g.a[0].pos);
            }
        }

        bool TryDiscover(Group g, ref Agent ag)
        {
            string look = g.entry.look;
            if (look == "hedgehog" && ag.hide > 0.5f) { ag.hide = 0f; ag.state = 2; ag.timer = 1.2f; } // on écarte les feuilles : il sort
            else if (ag.hide > 0.6f) return false;
            if (g.kind == Kind.Bird && ag.state != 0) return false; // le toucher posé
            LoomaDiscovery.Discover(g.species);
            return true;
        }

        void React(Group g, ref Agent ag, Vector3 p, float d, float strength)
        {
            switch (g.kind)
            {
                case Kind.School:
                    if (d < 2.4f * strength) ag.vel += Away(ag.pos, p) * (2.6f - d) * 1.4f;
                    break;
                case Kind.Skitter: case Kind.Wiggle:
                    if (d < 1.3f * strength) ag.vel += Away(ag.pos, p) * 1.4f;
                    if (g.entry.look == "diving_beetle" && d < 1.3f) ag.state = 1; // plonge
                    break;
                case Kind.Bottom:
                    if (d < 1.4f * strength) { ag.vel += Away(ag.pos, p) * 0.8f; if (g.entry.look == "crayfish") ag.state = 1; }
                    break;
                case Kind.Bird:
                    if (ag.state == 0 && (d < 2.2f * strength || (strength > 1.4f && d < 4.5f)))
                    {
                        if (g.discoverable && g.entry.look == "robin" && d < 0.8f && strength < 1.2f) break; // le rouge-gorge est familier
                        FlyAway(g, ref ag);
                    }
                    break;
                case Kind.Swimmer:
                    if (d < 2.5f * strength) { ag.vel += Away(ag.pos, p) * 1.2f; ag.timer = 2f; }
                    break;
                case Kind.Walker:
                    if (d < 1.6f * strength && ag.state != 2)
                    {
                        if (g.entry.look == "hedgehog" && ag.hide < 0.5f) { ag.state = 3; ag.timer = 4f; } // se roule en boule
                        else if (g.entry.look == "mouse") { ag.state = 4; ag.target = Near(ag.pos + Away(ag.pos, p) * 2.5f, Kind.Walker, 1.2f); ag.timer = 8f; }
                    }
                    break;
                case Kind.Hopper:
                    if (d < 1.8f * strength && ag.state == 0) { ag.state = 1; ag.timer = 0f; ag.target = JumpTarget(ag.pos); }
                    break;
                case Kind.Flutter: case Kind.Hover:
                    if (d < 1.2f) { ag.target = ag.pos + Away(ag.pos, p) * 1.5f + Vector3.up * 0.5f; ag.timer = 1.5f; }
                    break;
            }
        }

        void OnDrag(Vector3 p, Vector3 v, bool onWater)
        {
            if (!onWater) return;
            float s = v.magnitude;
            _globalCalm = Mathf.Min(_globalCalm, 1f);
            foreach (var g in _groups)
            {
                if (g.kind != Kind.School) continue;
                for (int k = 0; k < g.centers.Length; k++)
                {
                    float d = Flat(g.centers[k] - p);
                    if (s > 0.15f && s < 2.2f && d < 5f && Depth(p.x, p.z) > 0.25f) g.waypoints[k] = p + v.normalized * 0.8f; // courant doux : le banc vient le remonter
                    else if (s >= 2.2f && d < 2.5f) g.centerVel[k] += Away(g.centers[k], p) * 1.5f;   // trop fort : il s'écarte
                }
            }
        }

        void FlyAway(Group g, ref Agent ag)
        {
            ag.state = 1;
            bool leave = Random.value < 0.55f;
            if (leave)
            {
                var a = Area;
                Vector3 dir = (ag.pos - new Vector3(a.center.x, 0f, a.center.y)); dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
                ag.target = ag.pos + dir.normalized * 14f + Vector3.up * 5f;
                ag.state = 2;
            }
            else ag.target = SpawnPoint(Kind.Bird);
            ag.vel = (ag.target - ag.pos).normalized * 2f + Vector3.up * 1.5f;
            ag.timer = 0f;
            if (g.size > 0.2f) LoomaAudio.Play("wings_flap", 0.5f, 0.1f);
        }

        Vector3 JumpTarget(Vector3 from)
        {
            for (int i = 0; i < 30; i++)
            {
                float a = Random.value * Mathf.PI * 2f, r = Random.Range(0.4f, 1.0f);
                float x = from.x + Mathf.Cos(a) * r, z = from.z + Mathf.Sin(a) * r;
                if (Depth(x, z) > 0.15f) return new Vector3(x, LoomaTerrainShape.WaterLevel - 0.2f, z);
            }
            return from + Vector3.down * 0.3f;
        }

        static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);
        static Vector3 Away(Vector3 from, Vector3 p) { var d = from - p; d.y = 0f; return d.sqrMagnitude < 1e-4f ? Random.insideUnitSphere.Flat() : d.normalized; }

        // ------------------------------------------------------------------ Simulation

        readonly Queue<Group> _toSculpt = new Queue<Group>();
        float _sculptTime;

        /// <summary>Donne sa forme au groupe (version légère) ; tant qu'il ne l'a pas, il vit sans être dessiné.</summary>
        void Sculpt(Group g)
        {
            g.animal = LoomaAnimals.Get(g.entry.look, g.form, true);
            if (g.animal == null) { Debug.LogWarning("[LOOMA] Faune d'ambiance : forme manquante « " + g.entry.look + " » (ignorée)."); return; }
            g.bodyMat = LoomaAnimalSkin.Body(g.animal);
            g.wingMat = LoomaAnimalSkin.Wing(g.animal);
            g.hip = g.animal.hip * g.form;
            // les oiseaux qui ne volent jamais ici gardent leurs ailes repliées, déjà sculptées sur le corps
            g.wings = g.animal.wing != null && (!g.animal.foldedInBody || g.kind == Kind.Bird || g.kind == Kind.Flutter || g.kind == Kind.Hover);
            g.far = new Lod(g.animal, g.wings, g.a.Length);
        }

        void Update()
        {
            if (_groups.Count == 0) return;
            // quelques millisecondes de sculpture par image, pas plus : le jeu reste fluide pendant que les animaux arrivent
            for (float t = Time.realtimeSinceStartup; _toSculpt.Count > 0 && Time.realtimeSinceStartup - t < 0.006f;)
            {
                float t0 = Time.realtimeSinceStartup;
                Sculpt(_toSculpt.Dequeue());
                _sculptTime += Time.realtimeSinceStartup - t0;
                _sculpted = Time.frameCount;
                if (_toSculpt.Count == 0) Debug.Log($"[LOOMA] Faune d'ambiance : {_groups.Count} formes sculptées en {_sculptTime * 1000f:0} ms, réparties sur plusieurs images.");
            }
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Step(dt, false);
            Draw(null);
        }

        /// <summary>Pour les captures hors Play : avance la simulation puis dessine pour la caméra donnée.</summary>
        /// <summary>
        /// 1 en vue immersive : la caméra est à quelques mètres, les animaux reprennent presque leur vraie taille
        /// (l'agrandissement sert à les voir de loin, en vue de jeu).
        /// </summary>
        public static float Closeness;

        public void EditorFrame(Camera cam, float seconds)
        {
            for (float t = 0f; t < seconds; t += 1f / 30f) Step(1f / 30f, true);
            Draw(cam);
        }

        /// <summary>Pour les captures de près : un animal visible du groupe, son cap et sa taille affichée quand Closeness vaut 1.</summary>
        public bool Portrait(int group, out string look, out Vector3 pos, out float yaw, out float size)
        {
            look = null; pos = default; yaw = 0f; size = 0f;
            if (group < 0 || group >= _groups.Count) return false;
            var g = _groups[group];
            look = g.entry.look;
            float real = g.size / g.vis;
            size = g.size / Mathf.Max(1f, g.vis * Mathf.Lerp(0.5f, 0.9f, Mathf.InverseLerp(0.08f, 0.35f, real)));
            for (int i = 0; i < g.a.Length; i++)
            {
                if (g.a[i].hide > 0.5f && look != "hedgehog" && look != "crayfish") continue;
                g.a[i].hide = 0f;
                pos = g.a[i].pos; yaw = g.a[i].yaw;
                return true;
            }
            return true;
        }

        void Step(float dt, bool all)
        {
            _frame++;
            _globalCalm += dt;
            if (_cam == null) _cam = Camera.main;
            Vector3 camPos = _cam != null ? _cam.transform.position : Vector3.zero;
            var flow = LoomaFlow.Instance;
            foreach (var g in _groups)
            {
                g.calm += dt;
                // centres de bancs / nuages
                for (int k = 0; k < g.centers.Length; k++)
                {
                    if (g.kind == Kind.School)
                    {
                        Vector3 c = g.centers[k];
                        if (Flat(g.waypoints[k] - c) < 0.4f || Random.value < dt * 0.08f) g.waypoints[k] = Near(c, Kind.School, 3.5f);
                        Vector3 to = g.waypoints[k] - c; to.y = 0f;
                        g.centerVel[k] = Vector3.Lerp(g.centerVel[k], to.normalized * 0.35f, dt * 0.8f);
                        Vector3 nc = c + g.centerVel[k] * dt;
                        if (flow != null) nc += flow.Sample3(c) * 0.25f * dt;
                        if (Depth(nc.x, nc.z) > 0.25f && !LoomaFlow.IsBlocked(nc.x, nc.z)) c = nc; else { g.centerVel[k] *= -0.5f; g.waypoints[k] = Near(c, Kind.School, 2.5f); }
                        g.centers[k] = c;
                    }
                    else if (g.kind == Kind.Cloud)
                    {
                        g.centerVel[k] = Vector3.Lerp(g.centerVel[k], Vector3.zero, dt * 0.5f);
                        g.centers[k] += g.centerVel[k] * dt;
                        g.centers[k] = Vector3.Lerp(g.centers[k], g.waypoints[k], dt * 0.15f);
                    }
                }
                g.nExtra = 0;
                if (g.far != null) g.far.nBody = g.far.nWing = 0;
                if (g.near != null) g.near.nBody = g.near.nWing = 0;
                for (int i = 0; i < g.a.Length; i++)
                {
                    ref Agent ag = ref g.a[i];
                    // loin de la caméra : mise à jour une image sur quatre
                    float stepDt = dt;
                    if (!all && (ag.pos - camPos).sqrMagnitude > 900f)
                    {
                        if (((_frame + i) & 3) != 0) { Emit(g, ref ag, 0f); continue; }
                        stepDt = dt * 4f;
                    }
                    ag.phase += stepDt;
                    Simulate(g, ref ag, stepDt, flow, i);
                    Emit(g, ref ag, stepDt);
                }
            }
        }

        void Simulate(Group g, ref Agent ag, float dt, LoomaFlow flow, int i)
        {
            float wl = LoomaTerrainShape.WaterLevel;
            switch (g.kind)
            {
                case Kind.School:
                {
                    int n = g.a.Length / g.centers.Length;
                    float ring = 0.12f * Mathf.Sqrt(n);
                    float ang = i * 2.399f + ag.phase * 0.25f;
                    Vector3 slot = g.centers[ag.group] + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * ring * Mathf.Sqrt((i % n + 1f) / n);
                    Vector3 steer = (slot - ag.pos) * 2.2f;
                    ag.vel = Vector3.Lerp(ag.vel, ag.vel + steer, dt * 3f);
                    ag.vel = Vector3.ClampMagnitude(ag.vel, 2.6f);
                    ag.vel *= 1f - dt * 0.9f;
                    Vector3 np = ag.pos + ag.vel * dt;
                    if (Depth(np.x, np.z) < 0.12f || LoomaFlow.IsBlocked(np.x, np.z)) { ag.vel = (g.centers[ag.group] - ag.pos).Flat().normalized * 0.6f; np = ag.pos + ag.vel * dt; }
                    np.y = wl - 0.035f - 0.015f * Mathf.Sin(ag.phase + i); // juste sous la surface : on les voit
                    // caméra basse : à cette hauteur ils semblent posés sur l'eau, on les fait nager plus bas
                    if (LoomaImmersion.Instance != null && LoomaImmersion.Instance.On) np.y -= Mathf.Min(0.24f, Depth(np.x, np.z) * 0.5f);
                    ag.pos = np;
                    break;
                }
                case Kind.Bottom:
                {
                    bool crayfish = g.entry.look == "crayfish";
                    if (crayfish)
                    {
                        // sous sa pierre ; sort quand l'eau est calme depuis 4 s, rentre si on la dérange
                        bool calm = _globalCalm > 4f && ag.state == 0;
                        ag.hide = Mathf.MoveTowards(ag.hide, calm ? 0f : 1f, dt * (calm ? 0.6f : 3f));
                        if (_globalCalm > 6f) ag.state = 0;
                        if (ag.hide > 0.9f) { ag.pos = Vector3.Lerp(ag.pos, ag.home, dt * 2f); break; }
                    }
                    ag.timer -= dt;
                    if (ag.timer <= 0f) { ag.target = Near(crayfish ? ag.home : ag.pos, Kind.Bottom, crayfish ? 0.5f : 1.2f); ag.timer = Random.Range(2f, 6f); }
                    Vector3 to = (ag.target - ag.pos).Flat();
                    ag.vel = Vector3.Lerp(ag.vel, to.normalized * g.speed * 0.25f * Mathf.Clamp01(to.magnitude * 3f), dt * 2f);
                    ag.vel *= 1f - dt * 1.5f;
                    Vector3 np = ag.pos + ag.vel * dt;
                    if (Depth(np.x, np.z) > 0.12f) ag.pos = np;
                    ag.pos.y = H(ag.pos.x, ag.pos.z) + 0.01f;
                    break;
                }
                case Kind.Skitter:
                {
                    bool beetle = g.entry.look == "diving_beetle";
                    ag.timer -= dt;
                    if (ag.timer <= 0f)
                    {
                        float a = Random.value * Mathf.PI * 2f;
                        ag.vel += new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(0.35f, 0.8f);
                        ag.timer = Random.Range(0.4f, 1.6f);
                        if (beetle && Random.value < 0.25f) ag.state = 1 - ag.state;
                    }
                    ag.vel.y = 0f;
                    ag.vel *= 1f - dt * 3f;
                    if (flow != null) ag.vel += flow.Sample3(ag.pos) * dt * 0.8f;
                    Vector3 np = ag.pos + ag.vel * dt;
                    if (Depth(np.x, np.z) < 0.06f || LoomaFlow.IsBlocked(np.x, np.z)) { ag.vel = (ag.home - ag.pos).Flat().normalized * 0.4f; np = ag.pos + ag.vel * dt; }
                    float y = g.entry.look == "backswimmer" ? wl - 0.015f : wl + 0.004f;
                    if (beetle && ag.state == 1) y = Mathf.Lerp(wl, H(np.x, np.z), 0.6f);
                    np.y = Mathf.Lerp(ag.pos.y, y, dt * 4f);
                    ag.pos = np;
                    break;
                }
                case Kind.Wiggle:
                {
                    ag.timer -= dt;
                    if (ag.timer <= 0f) { ag.target = Near(ag.home, Kind.Wiggle, 0.8f); ag.timer = Random.Range(1.5f, 4f); }
                    Vector3 to = (ag.target - ag.pos).Flat();
                    ag.vel = Vector3.Lerp(ag.vel, to.normalized * 0.12f * g.speed * 2f, dt * 1.5f);
                    ag.vel *= 1f - dt * 1.2f;
                    Vector3 np = ag.pos + ag.vel * dt;
                    if (Depth(np.x, np.z) > 0.03f) ag.pos = np;
                    float h = H(ag.pos.x, ag.pos.z);
                    ag.pos.y = Mathf.Lerp(h + 0.01f, wl - 0.01f, 0.35f + 0.15f * Mathf.Sin(ag.phase * 0.7f));
                    break;
                }
                case Kind.Hover:
                {
                    ag.timer -= dt;
                    if (ag.timer <= 0f) { ag.target = Near(ag.home, Kind.Hover, 2f); ag.timer = Random.Range(1f, 3.5f); }
                    Vector3 to = ag.target - ag.pos;
                    float sp = to.magnitude > 0.15f ? 1.8f * g.speed : 0.05f;
                    ag.vel = Vector3.Lerp(ag.vel, to.normalized * sp, dt * 4f);
                    ag.pos += ag.vel * dt + new Vector3(0f, Mathf.Sin(ag.phase * 3f) * 0.02f, 0f);
                    break;
                }
                case Kind.Flutter:
                {
                    ag.timer -= dt;
                    if (ag.timer <= 0f) { ag.target = Near(ag.home, Kind.Flutter, 2.8f); ag.timer = Random.Range(2f, 5f); }
                    Vector3 to = ag.target - ag.pos;
                    Vector3 meander = new Vector3(Mathf.Sin(ag.phase * 1.3f + i), Mathf.Sin(ag.phase * 2.1f) * 0.6f, Mathf.Cos(ag.phase * 1.1f + i)) * 0.35f;
                    ag.vel = Vector3.Lerp(ag.vel, (to.normalized + meander) * 0.5f * g.speed * Mathf.Clamp01(to.magnitude + 0.3f), dt * 2f);
                    ag.pos += ag.vel * dt;
                    float minY = H(ag.pos.x, ag.pos.z) + 0.15f;
                    if (ag.pos.y < minY) ag.pos.y = minY;
                    break;
                }
                case Kind.Cloud:
                {
                    Vector3 c = g.centers[ag.group];
                    float t = ag.phase * (0.8f + (i % 7) * 0.13f);
                    ag.pos = c + new Vector3(Mathf.Sin(t * 1.7f + i) * 0.3f, Mathf.Sin(t * 2.3f + i * 0.5f) * 0.18f, Mathf.Cos(t * 1.3f + i * 1.7f) * 0.3f);
                    break;
                }
                case Kind.Walker: SimulateWalker(g, ref ag, dt); break;
                case Kind.Hopper: SimulateHopper(g, ref ag, dt); break;
                case Kind.Bird: SimulateBird(g, ref ag, dt); break;
                case Kind.Swimmer:
                {
                    ag.timer -= dt;
                    if (ag.timer <= 0f) { ag.target = Near(ag.pos, Kind.Swimmer, 2.5f); ag.timer = Random.Range(3f, 7f); }
                    Vector3 to = (ag.target - ag.pos).Flat();
                    ag.vel = Vector3.Lerp(ag.vel, to.normalized * 0.18f * Mathf.Clamp01(to.magnitude), dt);
                    ag.vel *= 1f - dt * 0.8f;
                    Vector3 np = ag.pos + ag.vel * dt;
                    if (Depth(np.x, np.z) > 0.1f && !LoomaFlow.IsBlocked(np.x, np.z)) ag.pos = np; else ag.timer = 0f;
                    ag.pos.y = wl + 0.01f;
                    break;
                }
                case Kind.Trunk:
                {
                    // pic : tambourine sur le tronc par séries, de temps en temps
                    ag.timer -= dt;
                    if (ag.timer <= 0f)
                    {
                        ag.state = ag.state == 0 ? 1 : 0;
                        ag.timer = ag.state == 1 ? 1.4f : Random.Range(4f, 9f);
                        if (ag.state == 1) LoomaAudio.Play("woodpecker_drum", 0.6f, 0.05f);
                    }
                    break;
                }
            }
            if (g.kind != Kind.Trunk && g.kind != Kind.Cloud)
            {
                Vector3 v = ag.vel; v.y = 0f;
                if (v.sqrMagnitude > 0.0004f) ag.yaw = Mathf.LerpAngle(ag.yaw, Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, dt * 6f);
            }
        }

        void SimulateWalker(Group g, ref Agent ag, float dt)
        {
            string look = g.entry.look;
            if (look == "hedgehog" && ag.hide > 0.5f) { ag.pos = ag.home; return; } // sous son tas de feuilles
            ag.timer -= dt;
            switch (ag.state)
            {
                case 0: // pause, renifle
                    ag.vel *= 1f - dt * 6f;
                    if (ag.timer <= 0f) { ag.state = 1; ag.target = Near(ag.home, Kind.Walker, look == "mouse" ? 1.6f : 1.0f); ag.timer = 6f; }
                    break;
                case 1: case 2: case 4: // se déplace ; 4 = file se cacher
                {
                    Vector3 to = (ag.target - ag.pos).Flat();
                    float sp = g.speed * (ag.state == 4 ? 2.2f : 1f);
                    if (look == "mouse") sp *= 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(ag.phase * 5f)); // course saccadée
                    ag.vel = to.normalized * sp * Mathf.Clamp01(to.magnitude * 4f);
                    if (to.magnitude < 0.05f || ag.timer <= 0f)
                    {
                        if (ag.state == 4) { ag.hide = 1f; ag.state = 5; ag.timer = Random.Range(6f, 10f); }
                        else { ag.state = 0; ag.timer = Random.Range(1f, 4f); }
                    }
                    break;
                }
                case 3: // hérisson en boule
                    ag.vel = Vector3.zero;
                    if (ag.timer <= 0f) { ag.state = 0; ag.timer = 1f; }
                    break;
                case 5: // caché un moment, puis réapparaît ailleurs
                    ag.vel = Vector3.zero;
                    if (ag.timer <= 0f) { ag.pos = Near(ag.home, Kind.Walker, 2f); ag.hide = 0f; ag.state = 0; ag.timer = 2f; }
                    break;
            }
            Vector3 np = ag.pos + ag.vel * dt;
            if (!IsLand(np.x, np.z)) { ag.state = 0; ag.timer = 0.5f; np = ag.pos; }
            np.y = H(np.x, np.z);
            ag.pos = np;
        }

        void SimulateHopper(Group g, ref Agent ag, float dt)
        {
            float wl = LoomaTerrainShape.WaterLevel;
            switch (ag.state)
            {
                case 0: // assise au bord
                    ag.pos.y = H(ag.pos.x, ag.pos.z);
                    break;
                case 1: // saut dans l'eau
                {
                    ag.timer += dt * 2.2f;
                    float t = Mathf.Clamp01(ag.timer);
                    Vector3 p = Vector3.Lerp(ag.home, ag.target, t);
                    p.y = Mathf.Lerp(ag.home.y, ag.target.y, t) + Mathf.Sin(t * Mathf.PI) * 0.35f;
                    ag.vel = (ag.target - ag.home).Flat();
                    ag.pos = p;
                    if (t >= 1f) { ag.state = 2; ag.timer = Random.Range(7f, 14f); LoomaAudio.Play("splash", 0.35f, 0.15f); LoomaWater.Instance?.Disturb(new Vector3(p.x, wl, p.z), 0.18f, -0.05f); }
                    break;
                }
                case 2: // sous l'eau, puis remonte sur une autre rive
                    ag.timer -= dt;
                    ag.hide = 1f;
                    if (ag.timer <= 0f) { ag.home = Near(ag.home, Kind.Hopper, 3f); ag.pos = ag.home; ag.hide = 0f; ag.state = 0; ag.yaw = Random.Range(0f, 360f); }
                    break;
            }
            if (ag.state == 0)
            {
                // tourne le dos à la terre : regarde l'eau
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4f;
                    if (Depth(ag.pos.x + Mathf.Cos(a) * 0.6f, ag.pos.z + Mathf.Sin(a) * 0.6f) > 0.05f) { ag.vel = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.01f; break; }
                }
            }
        }

        void SimulateBird(Group g, ref Agent ag, float dt)
        {
            switch (ag.state)
            {
                case 0: // au sol : petits sauts, picore
                    ag.timer -= dt;
                    if (ag.timer <= 0f)
                    {
                        ag.target = Near(ag.pos, Kind.Bird, 0.45f);
                        ag.timer = Random.Range(0.5f, 1.6f);
                        if (Random.value < 0.06f) { FlyAway(g, ref ag); ag.state = 1; ag.target = SpawnPoint(Kind.Bird); break; }
                    }
                    Vector3 toG = (ag.target - ag.pos).Flat();
                    ag.vel = toG.magnitude > 0.03f ? toG.normalized * 0.6f : Vector3.zero;
                    ag.pos += ag.vel * dt;
                    float hop = ag.vel.sqrMagnitude > 0.01f && g.animal != null && !g.animal.bends ? Mathf.Abs(Mathf.Sin(ag.phase * 14f)) * 0.04f : 0f; // les échassiers marchent
                    ag.pos.y = H(ag.pos.x, ag.pos.z) + hop;
                    break;
                case 1: case 2: // vol vers un autre point (1) ou hors de l'écran (2)
                {
                    Vector3 to = ag.target - ag.pos;
                    float dist = to.magnitude;
                    Vector3 want = to.normalized * 3.2f * g.speed;
                    if (ag.state == 1 && dist < 2.5f) want *= Mathf.Max(0.25f, dist / 2.5f);
                    ag.vel = Vector3.Lerp(ag.vel, want, dt * 2.5f);
                    ag.pos += ag.vel * dt;
                    float ground = H(ag.pos.x, ag.pos.z);
                    if (ag.state == 1 && dist > 0.6f) ag.pos.y = Mathf.Max(ag.pos.y, ground + Mathf.Min(1.2f, dist * 0.4f));
                    if (ag.state == 1 && dist < 0.12f) { ag.state = 0; ag.timer = 1f; ag.pos.y = ground; }
                    if (ag.state == 2 && dist < 1f) { ag.state = 3; ag.hide = 1f; ag.timer = Random.Range(8f, 18f); }
                    break;
                }
                case 3: // parti : revient plus tard
                    ag.timer -= dt;
                    if (ag.timer <= 0f) { ag.target = SpawnPoint(Kind.Bird); ag.state = 1; ag.hide = 0f; ag.vel = (ag.target - ag.pos).normalized * 2f; }
                    break;
            }
        }

        // ------------------------------------------------------------------ Dessin

        void Emit(Group g, ref Agent ag, float dt)
        {
            if (g.far == null || (ag.hide >= 0.99f && g.extra == null)) return;
            // caméra basse : un animal collé à l'objectif remplirait l'écran sans qu'on le reconnaisse
            if (_cam != null && LoomaImmersion.Instance != null && LoomaImmersion.Instance.On && (ag.pos - _cam.transform.position).magnitude < 0.5f + g.size * 1.3f) return;
            float s = 1f;
            Quaternion rot = Quaternion.Euler(0f, ag.yaw, 0f);
            Vector3 pos = ag.pos;
            string look = g.entry.look;
            bool airborne = false;
            switch (g.kind)
            {
                case Kind.Cloud: // caméra basse : vus de près, les moucherons agrandis devenaient de gros points noirs
                    if (LoomaImmersion.Instance != null && LoomaImmersion.Instance.On) s = 0.3f;
                    break;
                case Kind.School:
                    rot *= Quaternion.Euler(0f, Mathf.Sin(ag.swim) * 2.5f, 0f);
                    break;
                case Kind.Wiggle: case Kind.Bottom:
                    rot *= Quaternion.Euler(0f, Mathf.Sin(ag.swim) * (g.kind == Kind.Wiggle ? 4f : 1.5f), 0f);
                    if (look == "crayfish") s = 1f - ag.hide;
                    break;
                case Kind.Hover: case Kind.Flutter:
                    airborne = true;
                    rot *= Quaternion.Euler(Mathf.Sin(ag.phase * 2f) * 6f, 0f, 0f);
                    break;
                case Kind.Walker:
                    if (look == "hedgehog" && ag.state == 3) { s = 0.85f; rot *= Quaternion.Euler(25f, 0f, 0f); }
                    if (look == "mouse") s = 1f - ag.hide;
                    if (look == "hedgehog" && g.extra != null) g.mExtra[g.nExtra++] = Matrix4x4.TRS(ag.home + Vector3.down * 0.02f, Quaternion.Euler(0f, ag.group * 47f, 0f), Vector3.one);
                    if (look == "hedgehog" && ag.hide > 0.5f) return;
                    break;
                case Kind.Hopper:
                    if (ag.hide > 0.5f) return;
                    rot *= Quaternion.Euler(ag.state == 1 ? -25f : 0f, 0f, 0f);
                    break;
                case Kind.Bird:
                    if (ag.hide > 0.5f) return;
                    airborne = ag.state == 1 || ag.state == 2;
                    if (!airborne && !g.animal.bends)
                    {
                        bool peck = ag.vel.sqrMagnitude < 0.01f && Mathf.Sin(ag.phase * 2.3f + ag.group) > 0.6f;
                        rot *= Quaternion.Euler(peck ? 28f : 0f, 0f, 0f);
                        if (look == "wagtail") rot *= Quaternion.Euler(Mathf.Sin(ag.phase * 9f) * 8f, 0f, 0f); // hoche la queue
                    }
                    else if (airborne) rot = Quaternion.LookRotation(ag.vel.sqrMagnitude > 0.01f ? ag.vel.normalized : rot * Vector3.forward) * Quaternion.Euler(-6f, 0f, 0f);
                    break;
                case Kind.Swimmer:
                    pos.y += Mathf.Sin(ag.phase * 3f) * 0.004f;
                    rot *= Quaternion.Euler(Mathf.Sin(ag.phase * 4f) * 5f, 0f, 0f);
                    break;
                case Kind.Trunk:
                {
                    // accroché au tronc, regarde vers le haut ; tambourine : la tête frappe
                    Vector3 toCam = (_cam != null ? _cam.transform.position : pos + Vector3.back) - pos; toCam.y = 0f;
                    Vector3 outDir = toCam.normalized;
                    pos += outDir * 0.17f;
                    if (g.animal != null && g.animal.upright) { rot = Quaternion.LookRotation(outDir) * Quaternion.Euler(0f, Mathf.Sin(ag.phase * 0.5f + ag.group) * 18f, 0f); break; } // perché, regarde autour de lui
                    rot = Quaternion.LookRotation(Vector3.up, outDir) * Quaternion.Euler(ag.state == 1 && look == "woodpecker" ? Mathf.Sin(ag.phase * 60f) * 10f : 0f, 0f, 0f);
                    break;
                }
            }
            if (s <= 0.02f) return;
            float zoom = 1f;
            if (Closeness > 0f && _cam != null)
            {
                float real = g.size / g.vis; // les tout petits (papillons, grenouilles) restent un peu agrandis, les grands non
                zoom = 1f / Mathf.Max(1f, g.vis * Mathf.Lerp(0.5f, 0.9f, Mathf.InverseLerp(0.08f, 0.35f, real)));
                // un animal au premier plan ne prend jamais plus d'une petite part de l'écran
                float dist = Vector3.Distance(ag.pos, _cam.transform.position);
                zoom *= Mathf.Clamp(0.2f * dist / Mathf.Max(0.01f, g.size * zoom), 0.75f, 1f);
                zoom = Mathf.Lerp(1f, zoom, Closeness);
            }
            s *= g.vis * zoom;
            var lod = Detail(g, ref ag, g.size * zoom);
            if (lod.aBody != null) lod.aBody[lod.nBody] = Move(g, ref ag, airborne, g.hip * s, g.size * zoom, dt);
            lod.mBody[lod.nBody++] = Matrix4x4.TRS(pos, rot, Vector3.one * s);
            if (lod.wing == null) return;
            // ailes : battement en vol ; au repos, déjà repliées sur le corps ou rabattues en arrière
            bool open = airborne || g.kind == Kind.Hover || g.kind == Kind.Flutter;
            if (!open && g.animal.foldedInBody) return;
            Vector3 wpos = pos + rot * new Vector3(0f, g.animal.wingY, g.animal.wingZ) * (g.size / g.vis * s);
            if (open)
            {
                float beat = ag.phase * g.wingFlapHz * Mathf.PI * 2f, flap = Mathf.Sin(beat) * g.wingAmp;
                bool glide = g.kind == Kind.Bird && (ag.vel.y < -0.2f || (g.size > 0.6f && Mathf.Sin(ag.phase * 0.9f + ag.group) > 0.3f));
                if (glide) flap = 9f; // plané à la descente, et de temps en temps chez les grands oiseaux
                lod.aWing[lod.nWing] = new Vector4(0f, 0f, 0f, glide ? 0.3f : LoomaAnimalMotion.WingLag(beat));
                lod.mWingR[lod.nWing] = Matrix4x4.TRS(wpos, rot * Quaternion.Euler(0f, 0f, flap), Vector3.one * s);
                lod.mWingL[lod.nWing] = Matrix4x4.TRS(wpos, rot * Quaternion.Euler(0f, 0f, -flap), Vector3.one * s);
            }
            else
            {
                lod.aWing[lod.nWing] = Vector4.zero;
                lod.mWingR[lod.nWing] = Matrix4x4.TRS(wpos, rot * Quaternion.Euler(-8f, 100f, -12f), Vector3.one * s * 0.8f);
                lod.mWingL[lod.nWing] = Matrix4x4.TRS(wpos, rot * Quaternion.Euler(-8f, -100f, 12f), Vector3.one * s * 0.8f);
            }
            lod.nWing++;
        }

        /// <summary>Version légère de loin, détaillée quand l'animal dépasse environ un douzième de la hauteur de l'écran.</summary>
        Lod Detail(Group g, ref Agent ag, float size)
        {
            if (g.animal == null || _cam == null) return g.far;
            float seen = size / Mathf.Max(0.01f, Vector3.Distance(ag.pos, _cam.transform.position)) / Mathf.Tan(_cam.fieldOfView * Mathf.Deg2Rad * 0.5f) * 0.5f;
            ag.near = seen > (ag.near ? 0.07f : 0.085f);
            if (!ag.near) return g.far;
            // une seule sculpture détaillée par image, pour ne pas bloquer le jeu (les captures n'attendent pas)
            if (g.near == null && (!Application.isPlaying || Time.frameCount != _sculpted))
            {
                _sculpted = Time.frameCount;
                g.near = new Lod(LoomaAnimals.Get(g.entry.look, g.form), g.wings, g.a.Length);
            }
            return g.near ?? g.far;
        }
        int _sculpted;

        /// <summary>Mouvement du corps pour le shader : foulée, ondulation, pattes en vol, cou qui se penche.</summary>
        static Vector4 Move(Group g, ref Agent ag, bool airborne, float hip, float size, float dt)
        {
            bool leap = g.kind == Kind.Hopper && ag.state == 1;
            bool perched = g.kind == Kind.Trunk || g.kind == Kind.Hopper;
            LoomaAnimalMotion.Stride(ref ag.stride, ref ag.amount, airborne || perched ? 0f : ag.vel.Flat().magnitude, hip, dt);
            ag.swim = Mathf.Repeat(ag.swim + dt * LoomaAnimalMotion.SwimRate(perched ? 0f : ag.vel.magnitude, size), Mathf.PI * 20f);
            float w = airborne || leap ? 1f : 0f;
            if (g.animal.flaps) w = Mathf.Sin(ag.swim * 0.6f);
            else if (g.animal.bends && !airborne)
            {
                // les longs cous descendent picorer ou pêcher pendant les pauses
                bool feed = ag.vel.sqrMagnitude < 0.01f && Mathf.Sin(ag.phase * 0.7f + ag.group * 1.9f) > 0.25f && g.kind != Kind.Trunk;
                ag.bend = Mathf.MoveTowards(ag.bend, feed ? 0.62f + 0.12f * Mathf.Sin(ag.phase * 5f) : 0f, dt * 1.4f);
                if (ag.bend > 0f) w = -1f - Mathf.SmoothStep(0f, 1f, ag.bend);
            }
            return new Vector4(ag.stride, ag.amount, ag.swim, w);
        }

        void Draw(Camera cam)
        {
            foreach (var g in _groups)
            {
                if (g.Hidden || g.far == null) continue;
                Draw(cam, g, g.far);
                if (g.near != null) Draw(cam, g, g.near);
                if (g.extra != null) Render(cam, g, _mat, null, g.extra, g.mExtra, g.nExtra);
            }
        }

        void Draw(Camera cam, Group g, Lod l)
        {
            if (l.nBody == 0) return;
            if (l.pBody != null) l.pBody.SetVectorArray(LoomaAnimalSkin.Anim, l.aBody);
            Render(cam, g, g.bodyMat, l.pBody, l.body, l.mBody, l.nBody);
            if (l.wing == null || l.nWing == 0) return;
            l.pWing.SetVectorArray(LoomaAnimalSkin.Anim, l.aWing);
            Render(cam, g, g.wingMat, l.pWing, l.wing, l.mWingR, l.nWing);
            Render(cam, g, g.wingMat, l.pWing, l.wingL, l.mWingL, l.nWing);
        }

        void Render(Camera cam, Group g, Material mat, MaterialPropertyBlock props, Mesh mesh, Matrix4x4[] m, int n)
        {
            if (mesh == null || n <= 0) return;
            var rp = new RenderParams(mat)
            {
                camera = cam, matProps = props, receiveShadows = true, worldBounds = _bounds,
                shadowCastingMode = g.shadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
            };
            Graphics.RenderMeshInstanced(rp, mesh, 0, m, Mathf.Min(1023, n)); // un groupe reste bien en dessous de la limite
        }

        /// <summary>Triangles dessinés (pour les mesures).</summary>
        public int Triangles
        {
            get
            {
                long t = 0;
                foreach (var g in _groups)
                {
                    t += Count(g.far) + Count(g.near);
                    if (g.extra != null) t += (long)g.nExtra * (g.extra.triangles.Length / 3);
                }
                return (int)t;
            }
        }

        static long Count(Lod l) => l == null ? 0 : (long)l.nBody * (l.body.triangles.Length / 3) + (l.wing != null ? 2L * l.nWing * (l.wing.triangles.Length / 3) : 0);
    }

    static class VecExt
    {
        public static Vector3 Flat(this Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
