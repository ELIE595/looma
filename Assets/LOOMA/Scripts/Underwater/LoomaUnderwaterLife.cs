using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Faune cachée sous l'eau, par univers : 3 à 4 espèces que l'on voit vraiment en plongeant.
    /// Ce sont des découvertes bonus (carnet + Éclats), elles ne changent ni les étoiles ni la réussite du niveau.
    /// Si une de ces espèces fait déjà partie du niveau, la toucher compte normalement.
    /// </summary>
    public static class LoomaUnderwaterLife
    {
        public struct Entry
        {
            public SpeciesId id; public LoomaAquaticCritter.Kind kind; public float size; public int count;
            public Entry(SpeciesId id, LoomaAquaticCritter.Kind kind, float size, int count = 1) { this.id = id; this.kind = kind; this.size = size; this.count = count; }
        }

        /// <summary>Agrandissement des animaux sous l'eau (retour d'Elie v0.9.7 : trop petits à l'écran).</summary>
        public const float VisualScale = 1.8f;

        /// <summary>Taille minimale à l'écran : les plus petites espèces (larves, crevettes, tétras) restent repérables.</summary>
        public const float MinVisualSize = 0.3f;

        const LoomaAquaticCritter.Kind Sw = LoomaAquaticCritter.Kind.Swimmer, Bo = LoomaAquaticCritter.Kind.Bottom, Br = LoomaAquaticCritter.Kind.Breather,
            Je = LoomaAquaticCritter.Kind.Jelly, Ho = LoomaAquaticCritter.Kind.Hover, Se = LoomaAquaticCritter.Kind.Sessile;

        /// <summary>Espèces de la plongée pour un univers (noms et anecdotes déjà traduits dans LoomaLoc).</summary>
        public static Entry[] SpeciesFor(string universe)
        {
            switch (universe)
            {
                case "stony": return new[] {
                    new Entry(SpeciesId.Stickleback, Sw, 0.13f, 3), new Entry(SpeciesId.GreatDivingBeetle, Br, 0.16f),
                    new Entry(SpeciesId.Crayfish, Bo, 0.26f), new Entry(SpeciesId.Sculpin, Bo, 0.17f) };
                case "dimerss": return new[] {
                    new Entry(SpeciesId.Koi, Sw, 0.45f, 2), new Entry(SpeciesId.Loach, Bo, 0.26f),
                    new Entry(SpeciesId.SawaganiCrab, Bo, 0.16f), new Entry(SpeciesId.GiantSalamander, Br, 0.6f) };
                case "wild_jungle": return new[] {
                    new Entry(SpeciesId.NeonTetra, Sw, 0.08f, 6), new Entry(SpeciesId.Discus, Sw, 0.22f),
                    new Entry(SpeciesId.Arowana, Sw, 0.78f), new Entry(SpeciesId.Shrimp, Bo, 0.12f) };
                case "coral_kingdom": return new[] {
                    new Entry(SpeciesId.Seahorse, Ho, 0.16f), new Entry(SpeciesId.Starfish, Se, 0.3f),
                    new Entry(SpeciesId.Nudibranch, Bo, 0.14f), new Entry(SpeciesId.GiantClam, Se, 0.45f) };
                case "frozen_highlands": return new[] {
                    new Entry(SpeciesId.ArcticChar, Sw, 0.4f), new Entry(SpeciesId.Grayling, Sw, 0.35f),
                    new Entry(SpeciesId.Stonefly, Bo, 0.14f), new Entry(SpeciesId.AlpineNewt, Br, 0.22f) };
                case "mangrove_world": return new[] {
                    new Entry(SpeciesId.Archerfish, Sw, 0.22f, 2), new Entry(SpeciesId.UpsideDownJellyfish, Se, 0.22f),
                    new Entry(SpeciesId.Stingray, Sw, 0.55f), new Entry(SpeciesId.LanternCrab, Bo, 0.18f) };
                case "amberfen": return new[] {
                    new Entry(SpeciesId.Axolotl, Br, 0.3f), new Entry(SpeciesId.CrestedNewt, Br, 0.22f),
                    new Entry(SpeciesId.Stickleback, Sw, 0.13f, 3), new Entry(SpeciesId.GreatDivingBeetle, Br, 0.16f) };
                case "moonlit_lake": return new[] {
                    new Entry(SpeciesId.Pike, Sw, 0.91f), new Entry(SpeciesId.WelsCatfish, Bo, 1.04f),
                    new Entry(SpeciesId.Eel, Sw, 0.72f), new Entry(SpeciesId.LanternJelly, Je, 0.14f, 3) };
                case "deep_blue": return new[] {
                    new Entry(SpeciesId.Nautilus, Sw, 0.3f), new Entry(SpeciesId.Squid, Sw, 0.35f),
                    new Entry(SpeciesId.GoldenJelly, Je, 0.25f, 2), new Entry(SpeciesId.Hatchetfish, Sw, 0.1f, 4) };
                case "forgotten_waters": return new[] {
                    new Entry(SpeciesId.Olm, Br, 0.28f), new Entry(SpeciesId.CaveShrimp, Bo, 0.12f, 2),
                    new Entry(SpeciesId.Triops, Bo, 0.14f), new Entry(SpeciesId.HorseshoeCrab, Bo, 0.4f) };
                case "skyfall_springs": return new[] {
                    new Entry(SpeciesId.CloudFish, Sw, 0.25f, 3), new Entry(SpeciesId.Grayling, Sw, 0.35f),
                    new Entry(SpeciesId.Stonefly, Bo, 0.14f), new Entry(SpeciesId.AlpineNewt, Br, 0.22f) };
                default: return new[] {
                    new Entry(SpeciesId.Stickleback, Sw, 0.13f, 3), new Entry(SpeciesId.Crayfish, Bo, 0.26f) };
            }
        }

        /// <summary>Crée les animaux sous l'eau. Renvoie les espèces réellement placées (il faut un peu de profondeur).</summary>
        public static List<SpeciesId> Spawn(Transform parent, string universe, int seed)
        {
            var placed = new List<SpeciesId>();
            var rng = new System.Random(seed * 53 + 11);
            var homes = DeepPoints(rng, 24);
            if (homes.Count == 0) return placed;
            int h = 0;
            foreach (var e in SpeciesFor(universe))
            {
                float size = Mathf.Max(e.size * VisualScale, MinVisualSize); // plus gros que nature : lisibles sur un écran de téléphone
                var form = LoomaAnimals.Get(LookOf(e.id), size);
                if (form == null) { Debug.LogWarning("[LOOMA] Vie sous l'eau : forme manquante pour " + e.id); continue; }
                Vector3 home = homes[h++ % homes.Count];
                for (int k = 0; k < e.count; k++)
                {
                    var go = new GameObject("Aqua_" + e.id);
                    go.transform.SetParent(parent, false);
                    Vector3 p = home + new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.6f * k;
                    var cr = go.AddComponent<LoomaAquaticCritter>();
                    cr.Setup(e.id, e.kind, form, size, p);
                }
                placed.Add(e.id);
            }
            return placed;
        }

        /// <summary>Nom de la forme dans LoomaAnimals : « AlpineNewt » devient « alpine_newt ».</summary>
        static string LookOf(SpeciesId id)
        {
            switch (id)
            {
                case SpeciesId.Sculpin: return "bullhead";
                case SpeciesId.SawaganiCrab: return "sawagani";
                case SpeciesId.UpsideDownJellyfish: return "upside_down_jelly";
            }
            var sb = new System.Text.StringBuilder();
            foreach (char c in id.ToString())
            {
                if (char.IsUpper(c) && sb.Length > 0) sb.Append('_');
                sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        /// <summary>Points du fond assez profonds (bassin d'abord), écartés les uns des autres.</summary>
        static List<Vector3> DeepPoints(System.Random rng, int want)
        {
            var list = new List<Vector3>();
            Rect r = LoomaTerrainShape.WaterRect;
            for (int pass = 0; pass < 2 && list.Count < want; pass++)
            {
                float minDepth = pass == 0 ? 0.55f : 0.3f;
                for (int i = 0; i < 1500 && list.Count < want; i++)
                {
                    float x = Mathf.Lerp(r.xMin, r.xMax, (float)rng.NextDouble()), z = Mathf.Lerp(r.yMin, r.yMax, (float)rng.NextDouble());
                    float depth = LoomaTerrainShape.WaterDepth(x, z);
                    if (depth < minDepth) continue;
                    var p = new Vector3(x, LoomaTerrainShape.WaterLevel - depth, z);
                    bool far = true;
                    foreach (var q in list) if ((q - p).sqrMagnitude < 1.2f) { far = false; break; }
                    if (far) list.Add(p);
                }
            }
            return list;
        }
    }
}
