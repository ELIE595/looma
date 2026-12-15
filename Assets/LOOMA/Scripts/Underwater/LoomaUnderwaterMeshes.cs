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

        // ------------------------------------------------------------------ Animaux du fond (provisoires)

        /// <summary>Écrevisse : carapace, abdomen segmenté, deux pinces, antennes.</summary>
        public static Mesh BuildCrayfish(float size, Color c)
        {
            var mb = new MeshBuilder();
            Color dark = Dark(c, 0.55f), light = Light(c, 0.25f);
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.1f, 0.12f) * size, Quaternion.identity, new Vector3(0.13f, 0.1f, 0.22f) * size), 1, 0.03f, 4f, 1, false, (d, n) => A(Color.Lerp(dark, c, d.y * 0.5f + 0.5f)));
            for (int i = 0; i < 5; i++)
            {
                float z = -0.1f - i * 0.08f;
                float r = Mathf.Lerp(0.1f, 0.05f, i / 4f);
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.08f, z) * size, Quaternion.identity, new Vector3(r, r * 0.75f, 0.06f) * size), 1, 0f, 1f, 10 + i, false, (d, n) => A(Color.Lerp(dark, light, d.y * 0.5f + 0.5f)));
            }
            mb.AddDisc(Matrix4x4.TRS(new Vector3(0f, 0.06f, -0.5f) * size, Quaternion.identity, Vector3.one), 0.09f * size, 8, 0f, 0f, c, dark, 0f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                // pince
                Vector3 sh = new Vector3(0.1f * sd, 0.08f, 0.25f) * size, el = new Vector3(0.2f * sd, 0.08f, 0.42f) * size;
                mb.AddTube(sh, el, 0.025f * size, 0.03f * size, 4, A(dark), A(c));
                mb.AddBlob(Matrix4x4.TRS(el + new Vector3(0f, 0f, 0.1f) * size, Quaternion.Euler(0f, 12f * sd, 0f), new Vector3(0.06f, 0.035f, 0.12f) * size), 1, 0f, 1f, 20, false, (d, n) => A(Color.Lerp(c, light, d.z * 0.5f + 0.5f)));
                // antennes
                mb.AddTube(new Vector3(0.03f * sd, 0.12f, 0.33f) * size, new Vector3(0.22f * sd, 0.2f, 0.85f) * size, 0.006f * size, 0.002f * size, 3, A(dark), A(c));
                // œil
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.04f * sd, 0.15f, 0.32f) * size, Quaternion.identity, Vector3.one * 0.02f * size), 0, 0f, 1f, 30, false, (d, n) => A(new Color(0.05f, 0.04f, 0.04f)));
                for (int k = 0; k < 4; k++)
                    mb.AddTube(new Vector3(0.08f * sd, 0.06f, 0.18f - k * 0.07f) * size, new Vector3(0.17f * sd, 0f, 0.16f - k * 0.07f) * size, 0.01f * size, 0.006f * size, 3, A(dark), A(c));
            }
            return mb.ToMesh("LOOMA_Crayfish");
        }

        /// <summary>Crabe : carapace large et plate, pinces, pattes en éventail.</summary>
        public static Mesh BuildCrab(float size, Color c)
        {
            var mb = new MeshBuilder();
            Color dark = Dark(c, 0.55f), light = Light(c, 0.3f);
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.1f, 0f) * size, Quaternion.identity, new Vector3(0.3f, 0.11f, 0.22f) * size), 1, 0.03f, 3f, 2, false, (d, n) => A(Color.Lerp(dark, c, d.y * 0.5f + 0.5f)));
            for (int sd = -1; sd <= 1; sd += 2)
            {
                mb.AddTube(new Vector3(0.18f * sd, 0.1f, 0.12f) * size, new Vector3(0.28f * sd, 0.12f, 0.3f) * size, 0.035f * size, 0.04f * size, 4, A(dark), A(c));
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.3f * sd, 0.13f, 0.38f) * size, Quaternion.Euler(0f, -20f * sd, 0f), new Vector3(0.09f, 0.06f, 0.11f) * size), 1, 0f, 1f, 5, false, (d, n) => A(Color.Lerp(c, light, d.y * 0.5f + 0.5f)));
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.07f * sd, 0.2f, 0.2f) * size, Quaternion.identity, Vector3.one * 0.03f * size), 0, 0f, 1f, 6, false, (d, n) => A(new Color(0.05f, 0.05f, 0.05f)));
                for (int k = 0; k < 4; k++)
                {
                    float z = 0.08f - k * 0.08f;
                    Vector3 hip = new Vector3(0.25f * sd, 0.09f, z) * size, knee = new Vector3(0.42f * sd, 0.14f, z - 0.03f) * size, foot = new Vector3(0.5f * sd, 0f, z - 0.06f) * size;
                    mb.AddTube(hip, knee, 0.022f * size, 0.018f * size, 3, A(dark), A(c));
                    mb.AddTube(knee, foot, 0.018f * size, 0.008f * size, 3, A(c), A(light));
                }
            }
            return mb.ToMesh("LOOMA_Crab");
        }

        /// <summary>Coléoptère aquatique (dytique) ou larve du fond : élytres ovales bordées de clair, pattes-rames.</summary>
        public static Mesh BuildBeetle(float size, Color c, bool larva)
        {
            var mb = new MeshBuilder();
            Color rim = Light(c, 0.55f), dark = Dark(c, 0.45f);
            if (larva)
            {
                for (int i = 0; i < 6; i++)
                {
                    float z = 0.3f - i * 0.12f, r = Mathf.Lerp(0.1f, 0.05f, i / 5f);
                    mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.07f, z) * size, Quaternion.identity, new Vector3(r, r * 0.6f, 0.08f) * size), 1, 0f, 1f, 40 + i, false, (d, n) => A(Color.Lerp(dark, c, d.y * 0.5f + 0.5f)));
                }
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    mb.AddTube(new Vector3(0.02f * sd, 0.06f, -0.4f) * size, new Vector3(0.1f * sd, 0.07f, -0.75f) * size, 0.008f * size, 0.002f * size, 3, A(c), A(rim));
                    mb.AddTube(new Vector3(0.03f * sd, 0.08f, 0.38f) * size, new Vector3(0.12f * sd, 0.12f, 0.6f) * size, 0.006f * size, 0.002f * size, 3, A(c), A(rim));
                    for (int k = 0; k < 3; k++)
                        mb.AddTube(new Vector3(0.06f * sd, 0.05f, 0.25f - k * 0.08f) * size, new Vector3(0.16f * sd, 0f, 0.24f - k * 0.08f) * size, 0.01f * size, 0.005f * size, 3, A(dark), A(c));
                }
                return mb.ToMesh("LOOMA_Larva");
            }
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.1f, -0.02f) * size, Quaternion.identity, new Vector3(0.2f, 0.09f, 0.32f) * size), 2, 0f, 1f, 7, false,
                (d, n) => A(Mathf.Abs(d.x) > 0.82f ? rim : Color.Lerp(dark, c, d.y * 0.5f + 0.5f)));
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.09f, 0.33f) * size, Quaternion.identity, new Vector3(0.12f, 0.07f, 0.08f) * size), 1, 0f, 1f, 8, false, (d, n) => A(Color.Lerp(dark, rim, Mathf.Abs(d.x))));
            for (int sd = -1; sd <= 1; sd += 2)
            {
                mb.AddTube(new Vector3(0.14f * sd, 0.07f, 0.12f) * size, new Vector3(0.28f * sd, 0.03f, 0.26f) * size, 0.012f * size, 0.008f * size, 3, A(dark), A(dark));
                mb.AddTube(new Vector3(0.15f * sd, 0.07f, 0f) * size, new Vector3(0.3f * sd, 0.03f, 0.02f) * size, 0.012f * size, 0.008f * size, 3, A(dark), A(dark));
                // patte-rame frangée (nage)
                mb.AddDisc(Matrix4x4.TRS(new Vector3(0.3f * sd, 0.06f, -0.2f) * size, Quaternion.Euler(0f, 30f * sd, 0f), new Vector3(1f, 1f, 0.35f)), 0.14f * size, 6, 0f, 0f, dark, rim, 0f);
            }
            return mb.ToMesh("LOOMA_Beetle");
        }

        /// <summary>Méduse : ombrelle translucide et tentacules (alpha = transparence, matériau non éclairé).</summary>
        public static Mesh BuildJelly(float size, Color c)
        {
            var mb = new MeshBuilder();
            Color bell = A(Light(c, 0.35f), 0.55f), rim = A(c, 0.75f), tent = A(Light(c, 0.5f), 0.4f);
            mb.AddBlob(Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.5f, 0.38f, 0.5f) * size), 2, 0.03f, 3f, 9, false,
                (d, n) => d.y < -0.05f ? A(rim, 0f) : Color.Lerp(rim, bell, d.y));
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.02f, 0f) * size, Quaternion.identity, new Vector3(0.18f, 0.15f, 0.18f) * size), 1, 0f, 1f, 11, false, (d, n) => A(Light(c, 0.1f), 0.8f));
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                mb.AddBlade(d * size * 0.32f, Vector3.down, d * 0.12f + Vector3.forward * 0.05f, size * (0.8f + 0.4f * Mathf.Sin(i * 1.7f)), 0.04f * size, 5, tent, A(tent, 0.1f), 0f, MeshBuilder.GrassProfile);
            }
            return mb.ToMesh("LOOMA_Jelly");
        }

        /// <summary>Étoile de mer : cinq bras charnus à plat.</summary>
        public static Mesh BuildStar(float size, Color c)
        {
            var mb = new MeshBuilder();
            Color dark = Dark(c, 0.7f), light = Light(c, 0.3f);
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.05f, 0f) * size, Quaternion.identity, new Vector3(0.14f, 0.06f, 0.14f) * size), 1, 0f, 1f, 12, false, (d, n) => A(Color.Lerp(dark, light, d.y)));
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * 360f;
                var rot = Quaternion.Euler(0f, a, 0f);
                mb.AddBlob(Matrix4x4.TRS(rot * new Vector3(0f, 0.04f, 0.25f) * size, rot, new Vector3(0.08f, 0.045f, 0.26f) * size), 1, 0.08f, 5f, 13 + i, false,
                    (d, n) => A(Mathf.PerlinNoise(d.x * 9f, d.z * 9f) > 0.62f ? light : Color.Lerp(dark, c, d.y * 0.5f + 0.5f)));
            }
            return mb.ToMesh("LOOMA_Starfish");
        }

        /// <summary>Valve de bénitier ou de moule (une moitié, charnière à l'origine, ouverture vers +Y quand on la fait pivoter).</summary>
        public static Mesh BuildShellHalf(float size, Color outer, Color lip, bool top)
        {
            var mb = new MeshBuilder();
            float s = top ? 1f : -1f;
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.06f * s, 0.32f) * size, Quaternion.identity, new Vector3(0.42f, 0.1f, 0.32f) * size), 2, 0.05f, 6f, top ? 21 : 22, false,
                (d, n) => A(d.y * s < -0.2f ? lip : Color.Lerp(Dark(outer, 0.7f), outer, Mathf.Repeat(d.x * 4f, 1f))));
            return mb.ToMesh(top ? "LOOMA_ShellTop" : "LOOMA_ShellBottom");
        }

        /// <summary>Céphalopode (calmar, nautile, poulpe) : manteau, gros yeux, bras qui traînent.</summary>
        public static Mesh BuildCephalopod(float size, Color c, bool shell)
        {
            var mb = new MeshBuilder();
            Color dark = Dark(c, 0.6f), light = Light(c, 0.35f);
            if (shell)
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.25f, -0.08f) * size, Quaternion.identity, new Vector3(0.18f, 0.28f, 0.28f) * size), 2, 0f, 1f, 23, false,
                    (d, n) => A(Mathf.Repeat(Mathf.Atan2(d.y, d.z) * 1.6f, 1f) < 0.35f ? new Color(0.55f, 0.28f, 0.15f) : new Color(0.97f, 0.93f, 0.85f)));
            else
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.18f, -0.25f) * size, Quaternion.identity, new Vector3(0.14f, 0.14f, 0.42f) * size), 2, 0.02f, 3f, 24, false,
                    (d, n) => A(Color.Lerp(light, c, d.y * 0.5f + 0.5f)));
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.18f, 0.18f) * size, Quaternion.identity, new Vector3(0.13f, 0.12f, 0.13f) * size), 1, 0f, 1f, 25, false, (d, n) => A(Color.Lerp(dark, c, d.y * 0.5f + 0.5f)));
            for (int sd = -1; sd <= 1; sd += 2)
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.11f * sd, 0.22f, 0.22f) * size, Quaternion.identity, Vector3.one * 0.045f * size), 1, 0f, 1f, 26, false, (d, n) => A(d.z > 0.3f ? new Color(0.05f, 0.05f, 0.08f) : Color.white));
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                Vector3 o = new Vector3(Mathf.Cos(a) * 0.07f, 0.18f + Mathf.Sin(a) * 0.07f, 0.26f) * size;
                Vector3 e = o + new Vector3(Mathf.Cos(a) * 0.08f, Mathf.Sin(a) * 0.08f - 0.04f, 0.42f) * size;
                mb.AddTube(o, e, 0.025f * size, 0.006f * size, 4, A(c), A(light));
            }
            return mb.ToMesh(shell ? "LOOMA_Nautilus" : "LOOMA_Squid");
        }

        /// <summary>Raie : grand disque aplati qui ondule, longue queue fine.</summary>
        public static Mesh BuildRay(float size, Color c)
        {
            var mb = new MeshBuilder();
            Color light = Light(c, 0.6f);
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.05f, 0f) * size, Quaternion.identity, new Vector3(0.5f, 0.06f, 0.4f) * size), 2, 0.02f, 2f, 27, false,
                (d, n) => { var col = d.y < 0f ? light : (Mathf.PerlinNoise(d.x * 8f, d.z * 8f) > 0.65f ? light : c); col.a = Mathf.Abs(d.x) * 1.2f; return col; });
            mb.AddTube(new Vector3(0f, 0.05f, -0.35f) * size, new Vector3(0f, 0.05f, -1.05f) * size, 0.03f * size, 0.004f * size, 4, A(c), A(c));
            for (int sd = -1; sd <= 1; sd += 2)
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.08f * sd, 0.1f, 0.22f) * size, Quaternion.identity, Vector3.one * 0.025f * size), 0, 0f, 1f, 28, false, (d, n) => A(new Color(0.05f, 0.05f, 0.05f)));
            return mb.ToMesh("LOOMA_Ray");
        }

        /// <summary>Limace de mer (nudibranche) : corps mou coloré, panache de branchies à l'arrière.</summary>
        public static Mesh BuildSeaSlug(float size, Color c)
        {
            var mb = new MeshBuilder();
            Color rim = new Color(1f, 0.85f, 0.25f), white = new Color(0.96f, 0.96f, 1f);
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.06f, 0f) * size, Quaternion.identity, new Vector3(0.14f, 0.07f, 0.42f) * size), 2, 0.02f, 3f, 29, false,
                (d, n) => A(Mathf.Abs(d.x) > 0.85f ? rim : (Mathf.PerlinNoise(d.x * 6f + 3f, d.z * 6f) > 0.7f ? white : c)));
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 1.2f, Mathf.Sin(a));
                mb.AddBlade(new Vector3(0f, 0.1f, -0.28f) * size, d, Vector3.back * 0.2f, 0.14f * size, 0.035f * size, 3, white, rim, 0f, MeshBuilder.LeafProfile);
            }
            for (int sd = -1; sd <= 1; sd += 2)
                mb.AddTube(new Vector3(0.04f * sd, 0.1f, 0.33f) * size, new Vector3(0.06f * sd, 0.22f, 0.4f) * size, 0.015f * size, 0.008f * size, 3, A(c), A(rim));
            return mb.ToMesh("LOOMA_SeaSlug");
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

        /// <summary>Recolore un maillage existant (teinte multipliée), pour décliner un animal provisoire.</summary>
        public static Mesh Tinted(Mesh src, Color tint, float amount)
        {
            var m = Object.Instantiate(src);
            m.name = src.name + "_Tint";
            var cols = m.colors;
            Color lt = QualitySettings.activeColorSpace == ColorSpace.Linear ? tint.linear : tint;
            for (int i = 0; i < cols.Length; i++)
            {
                float a = cols[i].a;
                var c = Color.Lerp(cols[i], cols[i] * lt * 1.6f, amount);
                c.a = a;
                cols[i] = c;
            }
            m.colors = cols;
            return m;
        }
    }
}
