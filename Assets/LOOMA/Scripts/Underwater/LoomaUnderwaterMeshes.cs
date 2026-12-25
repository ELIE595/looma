using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Maillages provisoires du monde sous l'eau (plantes aquatiques, petits animaux du fond, bulles, particules).
    /// Comme le reste du prototype : formes simples générées par le code, en attendant les modèles Blender / artiste 3D.
    /// Les animaux regardent vers +Z, le ventre à l'origine. Alpha des couleurs = poids du balancement (shader de végétation).
    /// </summary>
    public static class LoomaUnderwaterMeshes
    {
        static Color A(Color c, float a = 0f) { c.a = a; return c; }
        static Color Dark(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        static Color Light(Color c, float k) => Color.Lerp(c, Color.white, k);

        // ------------------------------------------------------------------ Plantes (ajoutées à un MeshBuilder commun)

        /// <summary>Touffe de rubans (vallisnérie, zostère, varech) : longs brins souples qui ondulent.</summary>
        public static void AddRibbonClump(MeshBuilder mb, Vector3 basePos, float height, int blades, float width, Color baseC, Color tipC, System.Random rng)
        {
            for (int b = 0; b < blades; b++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float len = height * (0.65f + 0.35f * (float)rng.NextDouble());
                mb.AddBlade(basePos + d * (0.03f + 0.08f * (float)rng.NextDouble()), Vector3.up + d * 0.12f, d * (0.12f + 0.2f * (float)rng.NextDouble()),
                    len, width, 7, baseC, tipC, 2.2f, t => 0.75f + 0.25f * Mathf.Sin(t * Mathf.PI) - t * 0.35f);
            }
        }

        /// <summary>Potamot : tige fine et feuilles ovales alternées, la dernière à plat près de la surface.</summary>
        public static void AddPondweed(MeshBuilder mb, Vector3 basePos, float height, Color stemC, Color leafC, System.Random rng)
        {
            int stems = 2 + rng.Next(3);
            for (int s = 0; s < stems; s++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                var lean = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.08f + 0.12f * (float)rng.NextDouble());
                float h = height * (0.6f + 0.4f * (float)rng.NextDouble());
                Vector3 p0 = basePos + lean * 0.4f;
                Vector3 p1 = basePos + Vector3.up * h + lean * h;
                mb.AddTube(p0, p1, 0.008f, 0.005f, 4, A(stemC, 0.1f), A(stemC, 1.2f));
                int leaves = 4 + rng.Next(3);
                for (int l = 1; l <= leaves; l++)
                {
                    float t = l / (float)(leaves + 1);
                    Vector3 c = Vector3.Lerp(p0, p1, t);
                    float la = a + l * 2.4f;
                    var dir = new Vector3(Mathf.Cos(la), 0.35f, Mathf.Sin(la)).normalized;
                    Color lc = Color.Lerp(Dark(leafC, 0.8f), leafC, t);
                    mb.AddBlade(c, dir, Vector3.up * 0.15f, 0.09f + 0.05f * t, 0.05f, 3, lc, Light(lc, 0.15f), 1.2f * t + 0.2f, MeshBuilder.LeafProfile);
                }
            }
        }

        /// <summary>Myriophylle : tige avec des verticilles de fines aiguilles (aspect plumeux).</summary>
        public static void AddMilfoil(MeshBuilder mb, Vector3 basePos, float height, Color c0, Color c1, System.Random rng)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            var lean = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.15f;
            Vector3 top = basePos + Vector3.up * height + lean * height;
            mb.AddTube(basePos, top, 0.007f, 0.004f, 4, A(c0, 0.1f), A(c1, 1.3f));
            int whorls = Mathf.Clamp(Mathf.RoundToInt(height / 0.07f), 4, 12);
            for (int w = 1; w <= whorls; w++)
            {
                float t = w / (float)(whorls + 1);
                Vector3 c = Vector3.Lerp(basePos, top, t);
                float r = Mathf.Lerp(0.07f, 0.035f, t);
                for (int k = 0; k < 4; k++)
                {
                    float ka = k * Mathf.PI * 0.5f + w * 0.6f;
                    var d = new Vector3(Mathf.Cos(ka), 0.25f, Mathf.Sin(ka));
                    mb.AddBlade(c, d, Vector3.up * 0.3f, r, 0.012f, 2, Color.Lerp(c0, c1, t), c1, 1.3f * t + 0.1f, MeshBuilder.GrassProfile);
                }
            }
        }

        /// <summary>Tige de nénuphar, du fond jusque sous la feuille flottante (légère courbe).</summary>
        public static void AddLilyStem(MeshBuilder mb, Vector3 bed, Vector3 top, Color c)
        {
            Vector3 mid = Vector3.Lerp(bed, top, 0.5f) + new Vector3(0.12f, 0f, -0.08f);
            mb.AddTube(bed, mid, 0.012f, 0.01f, 5, A(c, 0f), A(c, 0.5f));
            mb.AddTube(mid, top, 0.01f, 0.009f, 5, A(c, 0.5f), A(c, 1f));
        }

        /// <summary>Anémone / gorgonie de lagon : pied, couronne de tentacules souples.</summary>
        public static void AddAnemone(MeshBuilder mb, Vector3 basePos, float size, Color c, System.Random rng)
        {
            mb.AddTube(basePos, basePos + Vector3.up * size * 0.35f, size * 0.16f, size * 0.2f, 7, A(Dark(c, 0.6f)), A(c, 0.1f));
            Vector3 crown = basePos + Vector3.up * size * 0.35f;
            int n = 12;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f + (float)rng.NextDouble() * 0.3f;
                var d = new Vector3(Mathf.Cos(a), 0.9f, Mathf.Sin(a));
                mb.AddBlade(crown + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * size * 0.12f, d, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.5f,
                    size * 0.55f, size * 0.07f, 4, c, Light(c, 0.45f), 1.6f, MeshBuilder.GrassProfile);
            }
        }

        /// <summary>Éventail de mer : grand disque dressé, finement nervuré par la couleur.</summary>
        public static void AddSeaFan(MeshBuilder mb, Vector3 basePos, float size, Color c, float yaw)
        {
            var m = Matrix4x4.TRS(basePos + Vector3.up * size * 0.55f, Quaternion.Euler(0f, yaw, 90f), Vector3.one);
            mb.AddDisc(m, size * 0.55f, 14, 0f, 0f, Dark(c, 0.7f), c, 0.6f);
            var m2 = Matrix4x4.TRS(basePos + Vector3.up * size * 0.55f, Quaternion.Euler(0f, yaw + 180f, 90f), Vector3.one);
            mb.AddDisc(m2, size * 0.55f, 14, 0f, 0f, Dark(c, 0.7f), c, 0.6f);
            mb.AddTube(basePos, basePos + Vector3.up * size * 0.25f, size * 0.05f, size * 0.03f, 4, A(Dark(c, 0.5f)), A(Dark(c, 0.6f)));
        }

        /// <summary>Concrétion de grotte (stalagmite immergée) avec un liseré d'algues lumineuses.</summary>
        public static void AddCaveSpire(MeshBuilder mb, Vector3 basePos, float size, Color rock, Color glow)
        {
            mb.AddTube(basePos, basePos + Vector3.up * size, size * 0.22f, size * 0.03f, 6, A(rock), A(Light(rock, 0.2f)));
            AddGlowTufts(mb, basePos, size, glow);
        }

        static void AddGlowTufts(MeshBuilder mb, Vector3 basePos, float size, Color glow)
        {
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.7f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                mb.AddBlade(basePos + d * size * 0.2f, Vector3.up + d * 0.4f, d * 0.2f, size * 0.35f, 0.02f, 3, glow, Light(glow, 0.5f), 1f, MeshBuilder.GrassProfile);
            }
        }

        /// <summary>Moule d'eau douce entrouverte posée sur le fond (décor fixe).</summary>
        public static void AddMusselShell(MeshBuilder mb, Vector3 pos, float size, float yaw, Color c)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            mb.AddBlob(Matrix4x4.TRS(pos + Vector3.up * size * 0.12f, rot * Quaternion.Euler(0f, 0f, 12f), new Vector3(size * 0.32f, size * 0.12f, size * 0.55f)), 1, 0.04f, 3f, 3,
                false, (d, n) => A(Color.Lerp(Dark(c, 0.6f), c, d.y * 0.5f + 0.5f)));
            mb.AddBlob(Matrix4x4.TRS(pos + Vector3.up * size * 0.12f, rot * Quaternion.Euler(0f, 0f, -12f), new Vector3(size * 0.32f, size * 0.12f, size * 0.55f)), 1, 0.04f, 3f, 4,
                false, (d, n) => A(Color.Lerp(Dark(c, 0.55f), Light(c, 0.1f), d.y * 0.5f + 0.5f)));
        }

        /// <summary>Branche morte immergée, couverte d'un léger feutrage d'algues.</summary>
        public static void AddSunkenBranch(MeshBuilder mb, Vector3 a, Vector3 b, float r, Color bark, Color moss, System.Random rng)
        {
            mb.AddTube(a, b, r, r * 0.6f, 6, A(bark), A(Color.Lerp(bark, moss, 0.5f)));
            Vector3 mid = Vector3.Lerp(a, b, 0.55f);
            Vector3 side = Vector3.Cross(b - a, Vector3.up).normalized;
            mb.AddTube(mid, mid + side * 0.25f + Vector3.up * 0.12f, r * 0.45f, r * 0.2f, 5, A(bark), A(moss));
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, (float)rng.NextDouble()) + Vector3.up * r * 0.8f;
                mb.AddBlade(p, Vector3.up, side * 0.1f, 0.06f + 0.05f * (float)rng.NextDouble(), 0.02f, 2, moss, Light(moss, 0.2f), 0.8f, MeshBuilder.GrassProfile);
            }
        }

        // ------------------------------------------------------------------ Bulles et particules

        public static Mesh BuildBubble()
        {
            var mb = new MeshBuilder();
            mb.AddBlob(Matrix4x4.identity, 1, 0f, 1f, 0, false, (d, n) => new Color(1f, 1f, 1f, 0.25f + 0.6f * Mathf.Clamp01(d.y * 0.5f + 0.5f)));
            return mb.ToMesh("LOOMA_Bubble");
        }

        /// <summary>Particules en suspension (plancton, débris) : petits losanges dans le volume d'eau.</summary>
        public static Mesh BuildMotes(int count, System.Random rng, out int placed)
        {
            var mb = new MeshBuilder();
            Rect r = LoomaTerrainShape.WaterRect;
            placed = 0;
            for (int i = 0; i < count * 8 && placed < count; i++)
            {
                float x = Mathf.Lerp(r.xMin, r.xMax, (float)rng.NextDouble());
                float z = Mathf.Lerp(r.yMin, r.yMax, (float)rng.NextDouble());
                float depth = LoomaTerrainShape.WaterDepth(x, z);
                if (depth < 0.15f) continue;
                float y = LoomaTerrainShape.WaterLevel - depth * (0.08f + 0.85f * (float)rng.NextDouble());
                float s = 0.006f + 0.012f * (float)rng.NextDouble();
                var c = new Color(1f, 1f, 0.92f, 0.25f + 0.45f * (float)rng.NextDouble());
                Vector3 p = new Vector3(x, y, z);
                int v0 = mb.AddVertex(p + Vector3.up * s, Vector3.up, c);
                int v1 = mb.AddVertex(p + Vector3.right * s, Vector3.up, c);
                int v2 = mb.AddVertex(p + Vector3.down * s, Vector3.up, c);
                int v3 = mb.AddVertex(p + Vector3.left * s, Vector3.up, c);
                int v4 = mb.AddVertex(p + Vector3.forward * s, Vector3.up, c);
                int v5 = mb.AddVertex(p + Vector3.back * s, Vector3.up, c);
                mb.AddTriangle(v0, v1, v2); mb.AddTriangle(v0, v2, v3);
                mb.AddTriangle(v0, v4, v2); mb.AddTriangle(v0, v2, v5);
                placed++;
            }
            return mb.ToMesh("LOOMA_Motes");
        }

    }
}
