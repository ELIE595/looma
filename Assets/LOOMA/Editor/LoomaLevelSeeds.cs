using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Looma.EditorTools
{
    /// <summary>
    /// Graines des définitions de niveaux, écrites en C# pour l'équipe, exportées en JSON dans
    /// Resources/LoomaLevels (la source lue par le jeu et modifiable par l'espace admin).
    /// L'export n'écrase jamais un fichier existant, sauf avec « forcer ».
    /// </summary>
    public static class LoomaLevelSeeds
    {
        public const string Folder = "Assets/LOOMA/Resources/LoomaLevels";

        public static IEnumerable<LoomaLayout> All()
        {
            yield return Stony01();
            yield return Stony02();
            yield return Stony03();
            yield return Stony04();
        }

        [MenuItem("LOOMA/Données/Exporter les niveaux manquants en JSON", priority = 60)]
        public static void ExportMissing() => Export(false);

        public static void BatchExport() => Export(System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-loomaForce") >= 0);

        public static void Export(bool force)
        {
            Directory.CreateDirectory(Folder);
            int written = 0;
            foreach (var l in All())
            {
                string path = Path.Combine(Folder, l.id + ".json");
                if (File.Exists(path) && !force) continue;
                File.WriteAllText(path, l.ToJson());
                written++;
            }
            AssetDatabase.Refresh();
            Debug.Log($"[LOOMA] Niveaux exportés en JSON : {written} fichier(s) dans {Folder}.");
        }

        /// <summary>Stony 01 « The Green Entrance » : petit ruisseau, cascade, bassin aux nénuphars.</summary>
        public static LoomaLayout Stony01() => new LoomaLayout
        {
            id = "stony_01", scene = "Stony_01_TheGreenEntrance", universe = "stony", music = "music_chemin_de_la_repentance", universeName = new LoomaText { fr = "STONY", en = "STONY", es = "STONY" },
            title = new LoomaText { fr = "01 — The Green Entrance", en = "01 — The Green Entrance", es = "01 — The Green Entrance" },
            completeText = new LoomaText { fr = "Tu as découvert toutes les espèces de The Green Entrance.", en = "You discovered every species in The Green Entrance.", es = "Descubriste todas las especies de The Green Entrance." },
            mainDiscovery = new LoomaText { fr = "Toucher l'eau fait naître des vagues qui réveillent la vie du bassin.", en = "Touching the water makes waves that wake up the life of the pool.", es = "Tocar el agua crea olas que despiertan la vida del estanque." },
            number = 1, levelKey = "level", completeKey = "complete_body", nextScene = "Stony_02_LittleRiver",
            streamPath = new[]
            {
                new Vector2(-8.6f, 9.0f), new Vector2(-6.6f, 7.3f), new Vector2(-4.6f, 7.5f), new Vector2(-2.7f, 5.7f),
                new Vector2(-1.5f, 3.4f), new Vector2(-0.3f, 1.6f), new Vector2(1.0f, 0.2f),
            },
            widthStart = 0.7f, widthEnd = 1.1f, bedDepth = 0.42f, streamSpeed = 0.55f, fordSegment = 3,
            poolCenter = new Vector2(1.2f, -1.6f), poolRadii = new Vector2(4.4f, 3.4f),
            waterRect = Rect.MinMaxRect(-10.8f, -6.6f, 7.4f, 11.2f), fallHeight = 1.3f,
            logA = new Vector3(5.6f, 0f, 2.2f), logB = new Vector3(8.4f, 0f, 0.4f),
            camTarget = new Vector3(0.6f, 0f, -0.8f), camYaw = -18f, camDistance = 11f,
            panMin = new Vector2(-7f, -5.5f), panMax = new Vector2(7f, 7.5f),
            species = new[] { "Frog", "Minnow", "Trout", "Dragonfly", "Butterfly", "Snail" },
            minnows = 7, trout = 2, dragonflies = 2, butterflies = 3, kingfishers = 0, lilyPads = 11, reeds = 24, frog = true,
        };

        /// <summary>
        /// Stony 02 « Little River » : une petite rivière plus large et plus vive qui serpente sur tout le diorama,
        /// avec deux petits rapides, un gué de pierres plates et un calme bassin d'arrivée.
        /// </summary>
        public static LoomaLayout Stony02() => new LoomaLayout
        {
            id = "stony_02", scene = "Stony_02_LittleRiver", universe = "stony", universeName = new LoomaText { fr = "STONY", en = "STONY", es = "STONY" },
            title = new LoomaText { fr = "02 — Little River", en = "02 — Little River", es = "02 — Little River" },
            completeText = new LoomaText { fr = "Tu as découvert toutes les espèces de Little River.", en = "You discovered every species in Little River.", es = "Descubriste todas las especies de Little River." },
            mainDiscovery = new LoomaText { fr = "Le courant porte les poissons ; le martin-pêcheur plonge quand on touche l'eau près de lui.", en = "The current carries the fish; the kingfisher dives when you touch the water near him.", es = "La corriente lleva a los peces; el martín pescador se zambulle cuando tocas el agua cerca de él." },
            number = 2, levelKey = "level_02", completeKey = "complete_body_02", nextScene = "Stony_03_TheHiddenPond",
            streamPath = new[]
            {
                new Vector2(-9.8f, 9.6f), new Vector2(-7.2f, 8.2f), new Vector2(-4.4f, 9.0f), new Vector2(-1.6f, 8.0f),
                new Vector2(-0.4f, 5.6f), new Vector2(-2.2f, 3.2f), new Vector2(-4.6f, 1.6f), new Vector2(-5.0f, -1.0f),
                new Vector2(-3.0f, -3.0f), new Vector2(0.2f, -3.2f), new Vector2(2.8f, -2.0f), new Vector2(4.6f, -3.0f),
            },
            widthStart = 1.25f, widthEnd = 1.7f, bedDepth = 0.6f, streamSpeed = 0.95f,
            rapids = new[] { 0.3f, 0.66f }, fordSegment = 5, fordStones = 4,
            poolCenter = new Vector2(6.6f, -4.4f), poolRadii = new Vector2(3.0f, 2.5f), poolDepth = 1.35f,
            waterRect = Rect.MinMaxRect(-12.0f, -7.6f, 10.4f, 11.6f), fallHeight = 1.0f,
            logA = new Vector3(3.2f, 0f, 3.6f), logB = new Vector3(6.0f, 0f, 2.2f),
            camTarget = new Vector3(-0.8f, 0f, 0.4f), camYaw = -12f, camDistance = 13f,
            panMin = new Vector2(-8f, -6f), panMax = new Vector2(8f, 8f),
            species = new[] { "Trout", "Minnow", "Kingfisher", "Dragonfly", "Snail" },
            minnows = 8, trout = 3, dragonflies = 3, butterflies = 2, kingfishers = 1, lilyPads = 0, reeds = 30, frog = false,
        };

        /// <summary>
        /// Stony 03 « The Hidden Pond » : un étang caché, calme et profond, au milieu d'un sous-bois dense.
        /// Un mince filet d'eau l'alimente ; l'eau est presque immobile, les ondulations y portent loin.
        /// </summary>
        public static LoomaLayout Stony03() => new LoomaLayout
        {
            id = "stony_03", scene = "Stony_03_TheHiddenPond", universe = "stony", universeName = new LoomaText { fr = "STONY", en = "STONY", es = "STONY" },
            title = new LoomaText { fr = "03 — The Hidden Pond", en = "03 — The Hidden Pond", es = "03 — The Hidden Pond" },
            completeText = new LoomaText { fr = "Tu as découvert toutes les espèces de l'étang caché.", en = "You discovered every species of the hidden pond.", es = "Descubriste todas las especies del estanque escondido." },
            mainDiscovery = new LoomaText { fr = "Dans l'eau calme, les ondulations portent loin et révèlent les animaux cachés.", en = "In still water, ripples travel far and reveal hidden animals.", es = "En el agua tranquila, las ondas llegan lejos y revelan a los animales escondidos." },
            number = 3, levelKey = "level_03", completeKey = "complete_body_03", nextScene = "Stony_04_LivingRoots",
            streamPath = new[]
            {
                new Vector2(-8.2f, 9.2f), new Vector2(-6.4f, 7.6f), new Vector2(-4.6f, 6.4f), new Vector2(-3.0f, 4.6f),
                new Vector2(-1.8f, 3.0f),
            },
            widthStart = 0.6f, widthEnd = 0.9f, bedDepth = 0.35f, streamSpeed = 0.25f, fordSegment = 1, fordStones = 3,
            poolCenter = new Vector2(0.6f, -0.4f), poolRadii = new Vector2(5.4f, 4.3f), poolDepth = 1.6f,
            waterRect = Rect.MinMaxRect(-11f, -6.6f, 7.8f, 11f), fallHeight = 0.7f,
            logA = new Vector3(4.6f, 0f, 4.6f), logB = new Vector3(7.2f, 0f, 2.8f),
            camTarget = new Vector3(0.4f, 0f, -0.6f), camYaw = -14f, camDistance = 12.5f,
            panMin = new Vector2(-7f, -6f), panMax = new Vector2(7f, 7.5f),
            species = new[] { "Turtle", "Frog", "Salamander", "Heron", "Butterfly" },
            minnows = 6, trout = 0, dragonflies = 2, butterflies = 4, kingfishers = 0, lilyPads = 18, reeds = 36, frog = true,
            turtles = 1, herons = 1, salamanders = 1, baskingRocks = 2,
            waterDamping = 0.994f, shadedGlade = true,
            palette = new LoomaLevelPalette
            {
                sunColor = new Color(1.0f, 0.86f, 0.62f), sunIntensity = 1.05f, shadowStrength = 0.85f,
                ambientSky = new Color(0.46f, 0.62f, 0.52f), ambientEquator = new Color(0.36f, 0.48f, 0.34f),
                ambientGround = new Color(0.22f, 0.26f, 0.16f), fogColor = new Color(0.62f, 0.76f, 0.62f),
                fogStart = 18f, fogEnd = 55f,
            },
        };

        /// <summary>
        /// Stony 04 « Living Roots » : un grand bassin peu profond traversé par des murs de racines immergées.
        /// Le joueur guide les courants entre les racines pour faire sortir les gammares cachés.
        /// </summary>
        public static LoomaLayout Stony04() => new LoomaLayout
        {
            id = "stony_04", scene = "Stony_04_LivingRoots", universe = "stony",
            universeName = new LoomaText { fr = "STONY", en = "STONY", es = "STONY" },
            title = new LoomaText { fr = "04 — Living Roots", en = "04 — Living Roots", es = "04 — Living Roots" },
            completeText = new LoomaText { fr = "Tu as découvert toutes les espèces des racines vivantes.", en = "You discovered every species of the living roots.", es = "Descubriste todas las especies de las raíces vivas." },
            mainDiscovery = new LoomaText { fr = "Glisse le doigt pour guider le courant entre les racines : il réveille ceux qui s'y cachent.", en = "Slide your finger to guide the current between the roots: it wakes those hiding there.", es = "Desliza el dedo para guiar la corriente entre las raíces: despierta a quienes se esconden." },
            number = 4, levelKey = "level_04", completeKey = "complete_body_04", nextScene = null,
            streamPath = new[] { new Vector2(-9.0f, 9.0f), new Vector2(-7.0f, 7.6f), new Vector2(-5.6f, 5.8f), new Vector2(-4.4f, 4.0f) },
            widthStart = 0.8f, widthEnd = 1.0f, bedDepth = 0.45f, streamSpeed = 0.45f, fordSegment = 1, fordStones = 3,
            poolCenter = new Vector2(0.8f, -0.8f), poolRadii = new Vector2(6.2f, 4.6f), poolDepth = 1.0f,
            waterRect = Rect.MinMaxRect(-11f, -6.8f, 8.6f, 11f), fallHeight = 0.9f,
            logA = new Vector3(6.2f, 0f, 5.0f), logB = new Vector3(8.6f, 0f, 3.0f),
            camTarget = new Vector3(0.6f, 0f, -0.8f), camYaw = -14f, camDistance = 13f,
            panMin = new Vector2(-7.5f, -6f), panMax = new Vector2(7.5f, 7.5f),
            species = new[] { "Otter", "Squirrel", "Shrimp", "Minnow" },
            minnows = 8, trout = 0, dragonflies = 2, butterflies = 2, kingfishers = 0, lilyPads = 5, reeds = 26, frog = false,
            otters = 1, squirrels = 1, shrimpPockets = 3, rootWalls = 5,
            palette = new LoomaLevelPalette { grassTint = new Color(0.55f, 0.84f, 0.48f), ambientSky = new Color(0.52f, 0.68f, 0.64f) },
        };
    }
}
