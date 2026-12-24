using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Looma
{
    /// <summary>Ambiance du monde sous l'eau selon l'univers (plantes, couleurs, espèces).</summary>
    public enum AquaTheme { Fresh, Reef, Ocean, Cave, Mangrove }

    /// <summary>
    /// Herbiers sous l'eau (toujours présents, visibles à travers l'eau depuis la surface et de près en plongée) :
    /// vallisnérie en rubans, potamots, myriophylles, tiges de nénuphars, moules et branches immergées en eau douce ;
    /// anémones, éventails et zostères au lagon ; varech au large ; concrétions et algues lumineuses dans la grotte.
    /// Tout est fusionné en deux maillages (végétation qui ondule + décor fixe) : deux appels de rendu.
    /// </summary>
    public static class LoomaUnderwaterFlora
    {
        public static AquaTheme ThemeFor(string universe)
        {
            switch (universe)
            {
                case "coral_kingdom": return AquaTheme.Reef;
                case "deep_blue": return AquaTheme.Ocean;
                case "forgotten_waters": return AquaTheme.Cave;
                case "mangrove_world": return AquaTheme.Mangrove;
                default: return AquaTheme.Fresh;
            }
        }

        /// <summary>Construit les herbiers. Renvoie les points d'où montent des bulles d'oxygène (photosynthèse).</summary>
        public static List<Vector3> Build(Transform parent, Material foliage, Material props, AquaTheme theme, int seed, IList<Vector3> lilyAnchors, bool light)
        {
            var rng = new System.Random(seed * 101 + 7);
            var plants = new MeshBuilder();
            var deco = new MeshBuilder();
            var oxygen = new List<Vector3>();
            Rect r = LoomaTerrainShape.WaterRect;
            float wl = LoomaTerrainShape.WaterLevel;

            int budget = light ? 70 : 120;          // touffes au plus (profil navigateur allégé : moins)
            float cell = light ? 0.75f : 0.55f;     // une touffe au plus par case
            var used = new HashSet<long>();
            int placed = 0;
            for (int i = 0; i < budget * 12 && placed < budget; i++)
            {
                float x = Mathf.Lerp(r.xMin, r.xMax, (float)rng.NextDouble());
                float z = Mathf.Lerp(r.yMin, r.yMax, (float)rng.NextDouble());
                float depth = LoomaTerrainShape.WaterDepth(x, z);
                if (depth < 0.18f) continue;
                if (depth > 1.7f && rng.NextDouble() < 0.88) continue; // la fosse reste dégagée : on y nage, et on doit voir son paysage
                long key = ((long)Mathf.FloorToInt(x / cell) << 32) ^ (uint)Mathf.FloorToInt(z / cell);
                if (!used.Add(key)) continue;
                float bed = wl - depth;
                var p = new Vector3(x, bed - 0.01f, z);
                float room = Mathf.Min(depth - 0.1f, theme == AquaTheme.Ocean ? 3.4f : 2.1f); // jamais au-dessus de la surface
                float pick = (float)rng.NextDouble();
                switch (theme)
                {
                    case AquaTheme.Fresh:
                        if (depth > 0.55f && pick < 0.45f)
                            LoomaUnderwaterMeshes.AddRibbonClump(plants, p, room * 0.95f, 6 + rng.Next(5), 0.035f, new Color(0.12f, 0.33f, 0.16f), new Color(0.42f, 0.70f, 0.30f), rng);
                        else if (pick < 0.75f)
                            LoomaUnderwaterMeshes.AddPondweed(plants, p, Mathf.Min(room, 0.9f), new Color(0.22f, 0.36f, 0.16f), new Color(0.48f, 0.62f, 0.22f), rng);
                        else
                            LoomaUnderwaterMeshes.AddMilfoil(plants, p, Mathf.Min(room * 0.85f, 0.75f), new Color(0.16f, 0.38f, 0.22f), new Color(0.50f, 0.74f, 0.36f), rng);
                        break;
                    case AquaTheme.Mangrove:
                        if (pick < 0.6f)
                            LoomaUnderwaterMeshes.AddRibbonClump(plants, p, Mathf.Min(room, 0.5f), 8 + rng.Next(6), 0.022f, new Color(0.25f, 0.36f, 0.14f), new Color(0.58f, 0.66f, 0.30f), rng);
                        else
                            LoomaUnderwaterMeshes.AddMilfoil(plants, p, Mathf.Min(room, 0.55f), new Color(0.30f, 0.34f, 0.14f), new Color(0.62f, 0.60f, 0.26f), rng);
                        break;
                    case AquaTheme.Reef:
                    {
                        Color[] reef = { new Color(1f, 0.45f, 0.55f), new Color(0.55f, 0.40f, 0.95f), new Color(1f, 0.70f, 0.30f), new Color(0.35f, 0.85f, 0.70f) };
                        Color c = reef[rng.Next(reef.Length)];
                        if (pick < 0.35f) LoomaUnderwaterMeshes.AddAnemone(plants, p, Mathf.Min(room, 0.35f + 0.2f * (float)rng.NextDouble()), c, rng);
                        else if (pick < 0.6f) LoomaUnderwaterMeshes.AddSeaFan(plants, p, Mathf.Min(room, 0.5f), c, (float)rng.NextDouble() * 180f);
                        else LoomaUnderwaterMeshes.AddRibbonClump(plants, p, Mathf.Min(room, 0.4f), 9 + rng.Next(6), 0.02f, new Color(0.18f, 0.42f, 0.22f), new Color(0.48f, 0.78f, 0.38f), rng);
                        break;
                    }
                    case AquaTheme.Ocean:
                        if (pick < 0.7f)
                            LoomaUnderwaterMeshes.AddRibbonClump(plants, p, room * 0.98f, 4 + rng.Next(3), 0.07f, new Color(0.30f, 0.24f, 0.08f), new Color(0.66f, 0.52f, 0.18f), rng);
                        else
                            LoomaUnderwaterMeshes.AddAnemone(plants, p, Mathf.Min(room, 0.3f), new Color(0.95f, 0.55f, 0.35f), rng);
                        break;
                    case AquaTheme.Cave:
                        if (pick < 0.45f)
                            LoomaUnderwaterMeshes.AddCaveSpire(deco, p, Mathf.Min(room * 0.8f, 0.2f + 0.5f * (float)rng.NextDouble()), new Color(0.62f, 0.62f, 0.60f), new Color(0.35f, 0.95f, 0.90f));
                        else
                            LoomaUnderwaterMeshes.AddRibbonClump(plants, p, Mathf.Min(room, 0.45f), 5 + rng.Next(4), 0.025f, new Color(0.20f, 0.42f, 0.45f), new Color(0.55f, 0.98f, 0.92f), rng);
                        break;
                }
                if (theme != AquaTheme.Cave && rng.NextDouble() < 0.35) oxygen.Add(p + Vector3.up * Mathf.Min(room * 0.6f, 0.5f));
                placed++;
            }

            // Tiges des nénuphars : de la feuille flottante jusqu'au fond
            if (theme == AquaTheme.Fresh && lilyAnchors != null)
                foreach (var a in lilyAnchors)
                {
                    float depth = LoomaTerrainShape.WaterDepth(a.x, a.z);
                    if (depth < 0.2f) continue;
                    LoomaUnderwaterMeshes.AddLilyStem(plants, new Vector3(a.x + 0.1f, wl - depth, a.z - 0.05f), new Vector3(a.x, wl - 0.03f, a.z), new Color(0.38f, 0.48f, 0.22f));
                }

            // Décor fixe du fond : moules, coquilles, branches immergées
            int shells = light ? 8 : 14, branches = theme == AquaTheme.Fresh || theme == AquaTheme.Mangrove ? (light ? 2 : 4) : 0;
            Color shellC = theme == AquaTheme.Reef ? new Color(0.95f, 0.82f, 0.70f) : new Color(0.30f, 0.28f, 0.22f);
            for (int i = 0, n = 0; i < 400 && n < shells; i++)
            {
                float x = Mathf.Lerp(r.xMin, r.xMax, (float)rng.NextDouble()), z = Mathf.Lerp(r.yMin, r.yMax, (float)rng.NextDouble());
                float depth = LoomaTerrainShape.WaterDepth(x, z);
                if (depth < 0.3f) continue;
                LoomaUnderwaterMeshes.AddMusselShell(deco, new Vector3(x, wl - depth, z), 0.12f + 0.06f * (float)rng.NextDouble(), (float)rng.NextDouble() * 360f, shellC);
                n++;
            }
            for (int i = 0, n = 0; i < 300 && n < branches; i++)
            {
                float x = Mathf.Lerp(r.xMin, r.xMax, (float)rng.NextDouble()), z = Mathf.Lerp(r.yMin, r.yMax, (float)rng.NextDouble());
                float depth = LoomaTerrainShape.WaterDepth(x, z);
                if (depth < 0.45f) continue;
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, len = 0.6f + 0.6f * (float)rng.NextDouble();
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 p0 = new Vector3(x, wl - depth + 0.03f, z), p1 = p0 + d * len;
                float d1 = LoomaTerrainShape.WaterDepth(p1.x, p1.z);
                if (d1 < 0.25f) continue;
                p1.y = wl - d1 + 0.12f;
                LoomaUnderwaterMeshes.AddSunkenBranch(deco, p0, p1, 0.04f, LoomaPalette.Bark, new Color(0.35f, 0.50f, 0.22f), rng);
                n++;
            }

            Spawn(parent, "UnderwaterPlants", plants, foliage);
            Spawn(parent, "UnderwaterBed", deco, theme == AquaTheme.Cave ? foliage : props);
            return oxygen;
        }

        static void Spawn(Transform parent, string name, MeshBuilder mb, Material mat)
        {
            if (mb.VertexCount == 0 || mat == null) return;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("LOOMA_" + name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off; // sous l'eau : pas d'ombre portée (coût et lisibilité)
            mr.receiveShadows = true;
        }
    }
}
