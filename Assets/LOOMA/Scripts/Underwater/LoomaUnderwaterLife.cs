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
        public enum Look { Fish, LongFish, Ray, Crayfish, Crab, Shrimp, Beetle, Larva, Newt, Jelly, Star, Clam, Squid, Nautilus, Slug, Seahorse }

        public struct Entry
        {
            public SpeciesId id; public LoomaAquaticCritter.Kind kind; public Look look; public float size; public int count;
            public Entry(SpeciesId id, LoomaAquaticCritter.Kind kind, Look look, float size, int count = 1) { this.id = id; this.kind = kind; this.look = look; this.size = size; this.count = count; }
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
                    new Entry(SpeciesId.Stickleback, Sw, Look.Fish, 0.13f, 3), new Entry(SpeciesId.GreatDivingBeetle, Br, Look.Beetle, 0.16f),
                    new Entry(SpeciesId.Crayfish, Bo, Look.Crayfish, 0.26f), new Entry(SpeciesId.Sculpin, Bo, Look.Fish, 0.17f) };
                case "dimerss": return new[] {
                    new Entry(SpeciesId.Koi, Sw, Look.Fish, 0.45f, 2), new Entry(SpeciesId.Loach, Bo, Look.LongFish, 0.2f),
                    new Entry(SpeciesId.SawaganiCrab, Bo, Look.Crab, 0.16f), new Entry(SpeciesId.GiantSalamander, Br, Look.Newt, 0.6f) };
                case "wild_jungle": return new[] {
                    new Entry(SpeciesId.NeonTetra, Sw, Look.Fish, 0.08f, 6), new Entry(SpeciesId.Discus, Sw, Look.Fish, 0.22f),
                    new Entry(SpeciesId.Arowana, Sw, Look.LongFish, 0.6f), new Entry(SpeciesId.Shrimp, Bo, Look.Shrimp, 0.12f) };
                case "coral_kingdom": return new[] {
                    new Entry(SpeciesId.Seahorse, Ho, Look.Seahorse, 0.16f), new Entry(SpeciesId.Starfish, Se, Look.Star, 0.3f),
                    new Entry(SpeciesId.Nudibranch, Bo, Look.Slug, 0.14f), new Entry(SpeciesId.GiantClam, Se, Look.Clam, 0.45f) };
                case "frozen_highlands": return new[] {
                    new Entry(SpeciesId.ArcticChar, Sw, Look.Fish, 0.4f), new Entry(SpeciesId.Grayling, Sw, Look.Fish, 0.35f),
                    new Entry(SpeciesId.Stonefly, Bo, Look.Larva, 0.14f), new Entry(SpeciesId.AlpineNewt, Br, Look.Newt, 0.22f) };
                case "mangrove_world": return new[] {
                    new Entry(SpeciesId.Archerfish, Sw, Look.Fish, 0.22f, 2), new Entry(SpeciesId.UpsideDownJellyfish, Se, Look.Jelly, 0.22f),
                    new Entry(SpeciesId.Stingray, Sw, Look.Ray, 0.55f), new Entry(SpeciesId.LanternCrab, Bo, Look.Crab, 0.18f) };
                case "amberfen": return new[] {
                    new Entry(SpeciesId.Axolotl, Br, Look.Newt, 0.3f), new Entry(SpeciesId.CrestedNewt, Br, Look.Newt, 0.22f),
                    new Entry(SpeciesId.Stickleback, Sw, Look.Fish, 0.13f, 3), new Entry(SpeciesId.GreatDivingBeetle, Br, Look.Beetle, 0.16f) };
                case "moonlit_lake": return new[] {
                    new Entry(SpeciesId.Pike, Sw, Look.LongFish, 0.7f), new Entry(SpeciesId.WelsCatfish, Bo, Look.LongFish, 0.8f),
                    new Entry(SpeciesId.Eel, Sw, Look.LongFish, 0.55f), new Entry(SpeciesId.LanternJelly, Je, Look.Jelly, 0.14f, 3) };
                case "deep_blue": return new[] {
                    new Entry(SpeciesId.Nautilus, Sw, Look.Nautilus, 0.3f), new Entry(SpeciesId.Squid, Sw, Look.Squid, 0.35f),
                    new Entry(SpeciesId.GoldenJelly, Je, Look.Jelly, 0.25f, 2), new Entry(SpeciesId.Hatchetfish, Sw, Look.Fish, 0.1f, 4) };
                case "forgotten_waters": return new[] {
                    new Entry(SpeciesId.Olm, Br, Look.Newt, 0.28f), new Entry(SpeciesId.CaveShrimp, Bo, Look.Shrimp, 0.12f, 2),
                    new Entry(SpeciesId.Triops, Bo, Look.Larva, 0.14f), new Entry(SpeciesId.HorseshoeCrab, Bo, Look.Crab, 0.4f) };
                case "skyfall_springs": return new[] {
                    new Entry(SpeciesId.CloudFish, Sw, Look.Fish, 0.25f, 3), new Entry(SpeciesId.Grayling, Sw, Look.Fish, 0.35f),
                    new Entry(SpeciesId.Stonefly, Bo, Look.Larva, 0.14f), new Entry(SpeciesId.AlpineNewt, Br, Look.Newt, 0.22f) };
                default: return new[] {
                    new Entry(SpeciesId.Stickleback, Sw, Look.Fish, 0.13f, 3), new Entry(SpeciesId.Crayfish, Bo, Look.Crayfish, 0.26f) };
            }
        }

        /// <summary>Crée les animaux sous l'eau. Renvoie les espèces réellement placées (il faut un peu de profondeur).</summary>
        public static List<SpeciesId> Spawn(Transform parent, string universe, Material lit, Material unlit, int seed)
        {
            var placed = new List<SpeciesId>();
            var rng = new System.Random(seed * 53 + 11);
            var homes = DeepPoints(rng, 24);
            if (homes.Count == 0) return placed;
            int h = 0;
            foreach (var e in SpeciesFor(universe))
            {
                var info = LoomaDiscovery.Info(e.id);
                float size = Mathf.Max(e.size * VisualScale, MinVisualSize); // plus gros que nature : lisibles sur un écran de téléphone
                Mesh body = null, tail = null, shell = null; float pivot = 0f;
                bool translucent = false;
                Color c = info.color;
                switch (e.look)
                {
                    case Look.Fish:
                    case Look.LongFish:
                    case Look.Seahorse:
                        LoomaCreatureMeshes.BuildFish(size, Color.Lerp(c, Color.black, 0.35f), Color.Lerp(c, Color.white, 0.6f), c, e.id == SpeciesId.Sculpin || e.id == SpeciesId.Koi || e.id == SpeciesId.ArcticChar, e.id.GetHashCode(),
                            out body, out tail, out pivot);
                        break;
                    case Look.Ray: body = LoomaUnderwaterMeshes.BuildRay(size, c); break;
                    case Look.Crayfish: body = LoomaUnderwaterMeshes.BuildCrayfish(size, c); break;
                    case Look.Crab: body = LoomaUnderwaterMeshes.BuildCrab(size, c); break;
                    case Look.Shrimp: body = LoomaUnderwaterMeshes.Tinted(LoomaCreatureMeshes.BuildShrimp(size), c, 0.6f); break;
                    case Look.Beetle: body = LoomaUnderwaterMeshes.BuildBeetle(size, c, false); break;
                    case Look.Larva: body = LoomaUnderwaterMeshes.BuildBeetle(size, c, true); break;
                    case Look.Newt: body = LoomaUnderwaterMeshes.Tinted(LoomaCreatureMeshes.BuildSalamander(size), c, 0.85f); break;
                    case Look.Jelly: body = LoomaUnderwaterMeshes.BuildJelly(size, c); translucent = true; break;
                    case Look.Star: body = LoomaUnderwaterMeshes.BuildStar(size, c); break;
                    case Look.Clam:
                        body = LoomaUnderwaterMeshes.BuildShellHalf(size, new Color(0.75f, 0.72f, 0.62f), c, false);
                        shell = LoomaUnderwaterMeshes.BuildShellHalf(size, new Color(0.78f, 0.75f, 0.65f), c, true);
                        break;
                    case Look.Squid: body = LoomaUnderwaterMeshes.BuildCephalopod(size, c, false); break;
                    case Look.Nautilus: body = LoomaUnderwaterMeshes.BuildCephalopod(size, c, true); break;
                    case Look.Slug: body = LoomaUnderwaterMeshes.BuildSeaSlug(size, c); break;
                }
                if (body == null) continue;
                Material mat = lit;
                if (translucent && unlit != null)
                {
                    mat = new Material(unlit) { name = "LOOMA_Jelly" };
                    mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.85f));
                }
                Vector3 home = homes[h++ % homes.Count];
                for (int k = 0; k < e.count; k++)
                {
                    var go = new GameObject("Aqua_" + e.id);
                    go.transform.SetParent(parent, false);
                    // espèces allongées : poisson étiré (anguille, brochet, loche) en attendant les vrais modèles
                    if (e.look == Look.LongFish) go.transform.localScale = new Vector3(0.6f, 0.6f, 1.5f);
                    Vector3 p = home + new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 0.6f * k;
                    var cr = go.AddComponent<LoomaAquaticCritter>();
                    cr.Setup(e.id, e.kind, body, mat, size, p, tail, pivot, shell);
                    if (e.look == Look.Seahorse) go.transform.rotation = Quaternion.Euler(-75f, 0f, 0f);
                }
                placed.Add(e.id);
            }
            return placed;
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
