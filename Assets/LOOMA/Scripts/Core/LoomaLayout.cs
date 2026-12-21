using System;
using System.IO;
using UnityEngine;

namespace Looma
{
    /// <summary>Texte en trois langues (FR, EN, ES) dans les données d'un niveau.</summary>
    [Serializable]
    public class LoomaText
    {
        public string fr, en, es;
        public bool IsEmpty => string.IsNullOrEmpty(fr) && string.IsNullOrEmpty(en) && string.IsNullOrEmpty(es);
        public string Get()
        {
            string v = LoomaLoc.Current == LoomaLang.EN ? en : LoomaLoc.Current == LoomaLang.ES ? es : fr;
            return string.IsNullOrEmpty(v) ? (string.IsNullOrEmpty(fr) ? en : fr) : v;
        }
    }

    /// <summary>Palette et lumière d'un niveau (les valeurs par défaut sont celles de Stony 01).</summary>
    [Serializable]
    public class LoomaLevelPalette
    {
        public Color sunColor = new Color(1.0f, 0.91f, 0.76f);
        public float sunIntensity = 1.3f;
        public float shadowStrength = 0.75f;
        public Color ambientSky = new Color(0.56f, 0.70f, 0.72f);
        public Color ambientEquator = new Color(0.43f, 0.50f, 0.46f);
        public Color ambientGround = new Color(0.30f, 0.30f, 0.20f);
        public Color fogColor = new Color(0.74f, 0.86f, 0.82f);
        public float fogStart = 24f, fogEnd = 70f;
        public Color background = new Color(0.80f, 0.90f, 0.86f);
        public Color grassTint = new Color(0.60f, 0.88f, 0.52f);
        public Color waterShallow = new Color(0.40f, 0.93f, 0.86f, 0.30f);
        public Color waterDeep = new Color(0.04f, 0.46f, 0.50f, 0.80f);
    }

    /// <summary>
    /// Définition d'un niveau, pilotée par des données : univers, noms FR/EN/ES, terrain, eau, espèces, palette,
    /// découverte principale. Les fichiers JSON vivent dans Resources/LoomaLevels/&lt;univers&gt;_&lt;nn&gt;.json ; un fichier
    /// du même nom poussé plus tard par l'espace admin dans persistentDataPath/LoomaContent/levels/ le remplace,
    /// sans republier le jeu. LoomaTerrainShape lit toujours la définition courante.
    /// </summary>
    [Serializable]
    public class LoomaLayout
    {
        public string id;                // ex. « stony_03 »
        public string universe = "stony";
        public LoomaText universeName = new LoomaText();
        public LoomaText title = new LoomaText();
        public LoomaText completeText = new LoomaText();
        public LoomaText mainDiscovery = new LoomaText(); // ce que le niveau fait découvrir (fiche de mission)
        public int number;
        public string scene;             // nom de la scène Unity du niveau
        public string levelKey;          // titre du niveau (LoomaLoc)
        public string completeKey;       // texte de l'écran de fin
        public string nextScene;         // scène du niveau suivant (null = dernier niveau prêt)
        public int decorFrom;            // zone cachée (niveau 07) : numéro du niveau dont elle reprend la scène et le décor ; 0 = lui-même

        /// <summary>Numéro qui décide du décor propre à un niveau (ponts, lotus, truites…) : celui du niveau d'origine pour une zone cachée.</summary>
        public int DecorNumber => decorFrom > 0 ? decorFrom : number;
        public bool IsHiddenZone => number > LoomaProgress.LevelsPerUniverse;

        // Eau courante : de la source (cascade) jusqu'au bassin
        public Vector2[] streamPath;
        public float widthStart, widthEnd;
        public float bedDepth;           // profondeur du lit sous la surface
        public float streamSpeed;        // courant naturel (m/s)
        public float[] rapids = new float[0]; // petits rapides : positions le long du tracé (0..1)
        public int fordSegment;          // segment du tracé où passe le gué de pierres plates
        public int fordStones = 3;

        public Vector2 poolCenter, poolRadii;
        public float poolDepth = 1.45f;
        public Rect waterRect;
        public float fallHeight = 1.3f;

        // Tronc mort (habitat de l'escargot)
        public Vector3 logA, logB;

        // Caméra de départ
        public Vector3 camTarget;
        public float camYaw, camDistance;
        public Vector2 panMin, panMax;

        // Population
        public LoomaAmbientEntry[] ambient;   // faune d'ambiance (bancs, insectes, oiseaux…) et espèces rares
        public string[] species;         // noms des espèces à découvrir (SpeciesId)
        public int minnows, trout, dragonflies, butterflies, kingfishers, lilyPads, reeds;
        public bool frog;
        public int turtles, herons, salamanders, baskingRocks;
        public int otters, squirrels, shrimpPockets;
        public bool troutLeap;
        public int crystals;
        public int petals;               // Dimerss : pétales de cerisier qui flottent et rendent les courants visibles             // Stony 06 : grappes de cristaux à allumer (3 allumées = poisson de cristal)           // Stony 05 : une vague au pied de la cascade fait sauter les truites jusqu'en haut
        public int rootWalls;            // racines immergées : murs de racines qui guident les courants

        // Ambiance
        public float waterDamping = 0.986f; // plus proche de 1 = les ondulations portent plus loin (eau calme)
        public bool shadedGlade;            // sous-bois : rayons doux, canopée dense
        public LoomaLevelPalette palette = new LoomaLevelPalette();
        public string music;                // morceau propre au niveau (ex. « music_chemin_de_la_repentance ») ; vide = thème de l'univers

        [NonSerialized] SpeciesId[] _ids;
        public SpeciesId[] SpeciesIds
        {
            get
            {
                if (_ids != null) return _ids;
                var list = new System.Collections.Generic.List<SpeciesId>();
                foreach (var n in species ?? new string[0])
                    if (Enum.TryParse(n, out SpeciesId v)) list.Add(v);
                    else Debug.LogWarning("[LOOMA] Espèce inconnue dans " + id + " : " + n);
                return _ids = list.ToArray();
            }
        }

        public string Title => !title.IsEmpty ? title.Get() : LoomaLoc.Get(levelKey);
        public string CompleteText => !completeText.IsEmpty ? completeText.Get() : LoomaLoc.Get(completeKey);
        public string UniverseName => !universeName.IsEmpty ? universeName.Get() : LoomaLoc.Get("world");

        static LoomaLayout _current;
        public static LoomaLayout Current
        {
            get => _current ?? (_current = Load("stony", 1));
            set => _current = value;
        }

        public static string IdFor(string universe, int number) => $"{universe}_{number:00}";

        /// <summary>Ordre des univers dans le jeu (aussi l'ordre de déblocage sur la carte du monde).</summary>
        public static readonly string[] UniverseOrder =
        {
            "stony", "dimerss", "wild_jungle", "coral_kingdom", "frozen_highlands", "mangrove_world",
            "amberfen", "moonlit_lake", "deep_blue", "forgotten_waters", "skyfall_springs",
        };

        /// <summary>Dossier où l'espace admin dépose les définitions mises à jour à distance.</summary>
        public static string OverrideFolder => Path.Combine(Application.persistentDataPath, "LoomaContent", "levels");

        public static bool Exists(string universe, int number)
        {
            string id = IdFor(universe, number);
            try { if (File.Exists(Path.Combine(OverrideFolder, id + ".json"))) return true; } catch { }
            return Resources.Load<TextAsset>("LoomaLevels/" + id) != null;
        }

        /// <summary>Espèces rares (bonus) : les lignes de faune d'ambiance qui ont une espèce à découvrir.</summary>
        public SpeciesId[] RareIds
        {
            get
            {
                var l = new System.Collections.Generic.List<SpeciesId>();
                if (ambient != null) foreach (var e in ambient)
                    if (e != null && !string.IsNullOrEmpty(e.discover) && Enum.TryParse(e.discover, out SpeciesId sp) && !l.Contains(sp)
                        && (species == null || Array.IndexOf(species, e.discover) < 0)) l.Add(sp); // une espèce principale n'est pas « rare »
                return l.ToArray();
            }
        }

        public static LoomaLayout Load(string universe, int number)
        {
            string id = IdFor(universe, number);
            string json = null;
            try
            {
                string over = Path.Combine(OverrideFolder, id + ".json");
                if (File.Exists(over)) json = File.ReadAllText(over);
            }
            catch (Exception e) { Debug.LogWarning("[LOOMA] Mise à jour de niveau illisible : " + e.Message); }
            if (json == null)
            {
                var ta = Resources.Load<TextAsset>("LoomaLevels/" + id);
                if (ta != null) json = ta.text;
            }
            if (json == null)
            {
                Debug.LogError("[LOOMA] Définition de niveau introuvable : " + id);
                if (id != "stony_01") return Load("stony", 1);
                return new LoomaLayout { id = id, number = 1, streamPath = new[] { new Vector2(-8f, 9f), new Vector2(1f, 0f) }, species = new string[0] };
            }
            var layout = FromJson(json);
            if (string.IsNullOrEmpty(layout.id)) layout.id = id;
            return layout;
        }

        public static LoomaLayout FromJson(string json) => JsonUtility.FromJson<LoomaLayout>(json);
        public string ToJson() => JsonUtility.ToJson(this, true);
    }
}
