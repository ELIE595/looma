using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Maillages procéduraux provisoires des animaux (placeholders lisibles).
    /// Les modèles définitifs viendront de l'artiste 3D (choix validé) : il suffira de remplacer ces maillages.
    /// Tous les animaux regardent vers +Z.
    /// </summary>
    public static class LoomaCreatureMeshes
    {
        static Color A0(Color c) { c.a = 0f; return c; }

        // ------------------------------------------------------------------ Poissons

        /// <summary>Corps de poisson (tour) + nageoires. Le maillage de queue est séparé pour l'animer.</summary>
        public static void BuildFish(float length, Color back, Color belly, Color accent, bool spots, int seed,
            out Mesh body, out Mesh tail, out float tailPivotZ)
        {
            var mb = new MeshBuilder();
            const int rings = 12, segs = 10;
            float half = length * 0.5f;
            var rng = new System.Random(seed);
            int start = mb.VertexCount;
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;             // 0 = queue, 1 = tête
                float z = Mathf.Lerp(-half * 0.75f, half, t);
                float prof = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f));
                float ry = length * 0.16f * prof + 0.004f;  // hauteur
                float rx = length * 0.085f * prof + 0.003f; // largeur
                for (int s = 0; s <= segs; s++)
                {
                    float a = s / (float)segs * Mathf.PI * 2f;
                    float cy = Mathf.Cos(a), cx = Mathf.Sin(a);
                    var p = new Vector3(cx * rx, cy * ry, z);
                    var n = new Vector3(cx / Mathf.Max(rx, 1e-3f), cy / Mathf.Max(ry, 1e-3f), 0f).normalized;
                    float up = cy * 0.5f + 0.5f;
                    Color c = Color.Lerp(belly, back, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.75f, up)));
                    // bande latérale colorée
                    c = Color.Lerp(c, accent, Mathf.Clamp01(1f - Mathf.Abs(cy) * 3.5f) * 0.6f);
                    if (spots && up > 0.35f)
                    {
                        float sp = Mathf.PerlinNoise(z * 40f + seed, a * 3f);
                        if (sp > 0.68f) c = Color.Lerp(c, new Color(0.25f, 0.12f, 0.08f), 0.8f);
                        if (sp < 0.12f && up < 0.75f) c = Color.Lerp(c, new Color(0.85f, 0.25f, 0.15f), 0.8f);
                    }
                    // œil
                    if (t > 0.86f && t < 0.93f && Mathf.Abs(cy) < 0.35f && up > 0.45f) c = new Color(0.05f, 0.05f, 0.06f);
                    mb.AddVertex(p, n, A0(c));
                }
            }
            for (int r = 0; r < rings; r++)
            for (int s = 0; s < segs; s++)
            {
                int i0 = start + r * (segs + 1) + s, i1 = i0 + 1, i2 = i0 + segs + 1, i3 = i2 + 1;
                mb.AddTriangle(i0, i1, i2);
                mb.AddTriangle(i2, i1, i3);
            }
            // nageoire dorsale
            Color fin = A0(Color.Lerp(back, accent, 0.4f));
            int f0 = mb.AddVertex(new Vector3(0f, length * 0.14f, -length * 0.05f), Vector3.right, fin);
            int f1 = mb.AddVertex(new Vector3(0f, length * 0.14f, length * 0.18f), Vector3.right, fin);
            int f2 = mb.AddVertex(new Vector3(0f, length * 0.24f, -length * 0.02f), Vector3.right, fin);
            mb.AddTriangle(f0, f2, f1);
            mb.AddTriangle(f0, f1, f2);
            // nageoires pectorales
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                int p0 = mb.AddVertex(new Vector3(sgn * length * 0.07f, -length * 0.04f, length * 0.2f), Vector3.up, fin);
                int p1 = mb.AddVertex(new Vector3(sgn * length * 0.16f, -length * 0.08f, length * 0.08f), Vector3.up, fin);
                int p2 = mb.AddVertex(new Vector3(sgn * length * 0.07f, -length * 0.06f, length * 0.06f), Vector3.up, fin);
                mb.AddTriangle(p0, p1, p2);
                mb.AddTriangle(p0, p2, p1);
            }
            body = mb.ToMesh("LOOMA_FishBody");

            // queue (pivot à l'origine, s'étend vers -Z)
            var tb = new MeshBuilder();
            Color tc = A0(Color.Lerp(back, accent, 0.5f));
            float tl = length * 0.32f;
            int q0 = tb.AddVertex(new Vector3(0f, 0f, 0.02f * length), Vector3.right, tc);
            int q1 = tb.AddVertex(new Vector3(0f, length * 0.17f, -tl), Vector3.right, tc);
            int q2 = tb.AddVertex(new Vector3(0f, 0f, -tl * 0.7f), Vector3.right, tc);
            int q3 = tb.AddVertex(new Vector3(0f, -length * 0.17f, -tl), Vector3.right, tc);
            tb.AddTriangle(q0, q1, q2); tb.AddTriangle(q0, q2, q1);
            tb.AddTriangle(q0, q2, q3); tb.AddTriangle(q0, q3, q2);
            tail = tb.ToMesh("LOOMA_FishTail");
            tailPivotZ = -half * 0.72f;
            _ = rng;
        }

        // ------------------------------------------------------------------ Grenouille

        public static Mesh BuildFrog(float size)
        {
            var mb = new MeshBuilder();
            Color green = new Color(0.42f, 0.72f, 0.28f);
            Color belly = new Color(0.90f, 0.92f, 0.68f);
            Color dark = new Color(0.20f, 0.42f, 0.16f);
            System.Func<Vector3, Vector3, Color> skin = (dir, n) =>
            {
                Color c = Color.Lerp(belly, green, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.3f, 0.2f, dir.y)));
                if (dir.y > 0.3f && Mathf.PerlinNoise(dir.x * 6f + 3f, dir.z * 6f) > 0.68f) c = dark;
                return A0(c);
            };
            // corps
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.32f, 0f) * size, Quaternion.Euler(-15f, 0f, 0f), new Vector3(0.55f, 0.36f, 0.62f) * size), 2, 0.04f, 2f, 1, false, skin);
            // tête
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.42f, 0.42f) * size, Quaternion.identity, new Vector3(0.46f, 0.26f, 0.34f) * size), 2, 0.02f, 2f, 2, false, skin);
            // yeux
            for (int s = -1; s <= 1; s += 2)
            {
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.2f * s, 0.62f, 0.48f) * size, Quaternion.identity, Vector3.one * 0.13f * size), 1, 0f, 1f, 3, false, (d, n) => A0(green));
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.24f * s, 0.66f, 0.55f) * size, Quaternion.identity, Vector3.one * 0.075f * size), 1, 0f, 1f, 4, false,
                    (d, n) => A0(d.z > 0.3f ? new Color(0.03f, 0.03f, 0.03f) : new Color(0.95f, 0.85f, 0.35f)));
            }
            // pattes arrière (repliées) et avant
            for (int s = -1; s <= 1; s += 2)
            {
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.42f * s, 0.18f, -0.22f) * size, Quaternion.Euler(0f, 25f * s, 0f), new Vector3(0.18f, 0.16f, 0.42f) * size), 1, 0.05f, 2f, 5, false, skin);
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.5f * s, 0.05f, 0.05f) * size, Quaternion.identity, new Vector3(0.16f, 0.05f, 0.26f) * size), 1, 0f, 2f, 6, false, (d, n) => A0(green));
                mb.AddTube(new Vector3(0.28f * s, 0.25f, 0.32f) * size, new Vector3(0.32f * s, 0.02f, 0.45f) * size, 0.06f * size, 0.05f * size, 6, A0(green), A0(green));
            }
            return mb.ToMesh("LOOMA_Frog");
        }

        // ------------------------------------------------------------------ Libellule et papillon

        /// <summary>Martin-pêcheur posé (regarde vers +Z, pattes à l'origine) : dos bleu turquoise, ventre orange, long bec noir.</summary>
        public static Mesh BuildKingfisher(float size)
        {
            var mb = new MeshBuilder();
            Color blue = new Color(0.08f, 0.55f, 0.80f);
            Color cyan = new Color(0.25f, 0.85f, 0.95f);
            Color orange = new Color(0.95f, 0.50f, 0.15f);
            Color white = new Color(0.96f, 0.95f, 0.88f);
            Color dark = new Color(0.06f, 0.06f, 0.07f);
            System.Func<Vector3, Vector3, Color> body = (d, n) =>
            {
                Color c = Color.Lerp(orange, blue, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.25f, 0.15f, d.y)));
                if (d.y > 0.35f && Mathf.Abs(d.x) < 0.35f) c = Color.Lerp(c, cyan, 0.75f); // bande turquoise du dos
                return A0(c);
            };
            // corps penché, tête ronde, queue courte
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.55f, 0f) * size, Quaternion.Euler(-30f, 0f, 0f), new Vector3(0.36f, 0.36f, 0.62f) * size), 2, 0.02f, 2f, 21, false, body);
            System.Func<Vector3, Vector3, Color> head = (d, n) =>
            {
                Color c = d.y > 0.05f ? blue : orange;
                if (d.y > 0.25f && Mathf.PerlinNoise(d.x * 9f + 2f, d.z * 9f) > 0.6f) c = cyan; // tête mouchetée
                if (Mathf.Abs(d.x) > 0.7f && d.y < 0.2f && d.y > -0.35f && d.z < 0.2f) c = white; // tache blanche du cou
                return A0(c);
            };
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.92f, 0.22f) * size, Quaternion.identity, Vector3.one * 0.3f * size), 2, 0f, 2f, 22, false, head);
            mb.AddTube(new Vector3(0f, 0.9f, 0.45f) * size, new Vector3(0f, 0.86f, 0.95f) * size, 0.07f * size, 0.008f * size, 6, A0(dark), A0(dark));
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.36f, -0.5f) * size, Quaternion.Euler(30f, 0f, 0f), new Vector3(0.16f, 0.05f, 0.3f) * size), 1, 0f, 1f, 23, false, (d, n) => A0(blue));
            // yeux
            for (int sd = -1; sd <= 1; sd += 2)
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.24f * sd, 0.96f, 0.32f) * size, Quaternion.identity, Vector3.one * 0.05f * size), 1, 0f, 1f, 24, false, (d, n) => A0(dark));
            // pattes rouges courtes
            for (int sd = -1; sd <= 1; sd += 2)
                mb.AddTube(new Vector3(0.08f * sd, 0.3f, 0.05f) * size, new Vector3(0.08f * sd, 0f, 0.08f) * size, 0.03f * size, 0.025f * size, 4, A0(new Color(0.85f, 0.25f, 0.2f)), A0(new Color(0.85f, 0.25f, 0.2f)));
            return mb.ToMesh("LOOMA_Kingfisher");
        }

        /// <summary>Cistude (tortue d'eau douce) : carapace bombée sombre à points jaunes, tête et pattes. Regarde vers +Z.</summary>
        public static Mesh BuildTurtle(float size)
        {
            var mb = new MeshBuilder();
            Color shell = new Color(0.22f, 0.24f, 0.14f);
            Color spot = new Color(0.86f, 0.74f, 0.26f);
            Color skin = new Color(0.20f, 0.22f, 0.16f);
            Color belly = new Color(0.78f, 0.68f, 0.34f);
            System.Func<Vector3, Vector3, Color> shellCol = (d, n) =>
            {
                if (d.y < -0.15f) return A0(belly);
                Color c = shell;
                if (Mathf.PerlinNoise(d.x * 11f + 4f, d.z * 11f + 1f) > 0.72f) c = spot;          // petits points jaunes
                if (Mathf.Abs(Mathf.Sin(d.x * 6f)) < 0.08f || Mathf.Abs(Mathf.Sin(d.z * 5f)) < 0.08f) c *= 0.7f; // écailles
                return A0(c);
            };
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.22f, 0f) * size, Quaternion.identity, new Vector3(0.62f, 0.3f, 0.78f) * size), 2, 0.02f, 3f, 31, false, shellCol);
            System.Func<Vector3, Vector3, Color> skinCol = (d, n) =>
                A0(Mathf.PerlinNoise(d.x * 14f, d.z * 14f + 2f) > 0.65f ? spot : skin);
            // tête et cou
            mb.AddTube(new Vector3(0f, 0.2f, 0.62f) * size, new Vector3(0f, 0.26f, 0.9f) * size, 0.11f * size, 0.1f * size, 6, A0(skin), A0(skin));
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.27f, 0.98f) * size, Quaternion.identity, new Vector3(0.15f, 0.12f, 0.2f) * size), 1, 0f, 2f, 32, false, skinCol);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.09f * sd, 0.32f, 1.04f) * size, Quaternion.identity, Vector3.one * 0.035f * size), 1, 0f, 1f, 33, false, (d, n) => A0(new Color(0.9f, 0.6f, 0.1f)));
                // pattes avant et arrière (palmées, aplaties)
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.55f * sd, 0.1f, 0.45f) * size, Quaternion.Euler(0f, 30f * sd, 0f), new Vector3(0.22f, 0.07f, 0.14f) * size), 1, 0f, 2f, 34, false, skinCol);
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.5f * sd, 0.1f, -0.5f) * size, Quaternion.Euler(0f, -30f * sd, 0f), new Vector3(0.2f, 0.07f, 0.13f) * size), 1, 0f, 2f, 35, false, skinCol);
            }
            mb.AddTube(new Vector3(0f, 0.18f, -0.72f) * size, new Vector3(0f, 0.14f, -0.95f) * size, 0.06f * size, 0.01f * size, 5, A0(skin), A0(skin));
            return mb.ToMesh("LOOMA_Turtle");
        }

        /// <summary>Héron cendré debout (regarde vers +Z, pieds à l'origine) : corps gris, cou blanc en S, bec jaune.</summary>
        public static Mesh BuildHeronBody(float size)
        {
            var mb = new MeshBuilder();
            Color grey = new Color(0.62f, 0.66f, 0.70f);
            Color dark = new Color(0.22f, 0.24f, 0.28f);
            Color white = new Color(0.94f, 0.94f, 0.92f);
            Color yellow = new Color(0.95f, 0.78f, 0.25f);
            Color leg = new Color(0.62f, 0.52f, 0.34f);
            System.Func<Vector3, Vector3, Color> body = (d, n) =>
            {
                Color c = d.y > 0.2f ? grey : Color.Lerp(white, grey, 0.4f);
                if (d.y > 0.1f && Mathf.Abs(d.x) > 0.75f) c = dark; // bord des ailes
                return A0(c);
            };
            // pattes longues
            for (int sd = -1; sd <= 1; sd += 2)
                mb.AddTube(new Vector3(0.07f * sd, 0f, 0f) * size, new Vector3(0.07f * sd, 0.95f, -0.05f) * size, 0.022f * size, 0.03f * size, 4, A0(leg), A0(leg));
            // corps ovale penché
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 1.15f, -0.1f) * size, Quaternion.Euler(-25f, 0f, 0f), new Vector3(0.24f, 0.28f, 0.55f) * size), 2, 0.03f, 2f, 41, false, body);
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 1.0f, -0.55f) * size, Quaternion.Euler(-40f, 0f, 0f), new Vector3(0.14f, 0.05f, 0.22f) * size), 1, 0f, 1f, 42, false, (d, n) => A0(dark));
            return mb.ToMesh("LOOMA_Heron_Body");
        }

        /// <summary>Cou et tête du héron (origine à la base du cou, regarde vers +Z) : séparés pour le coup de bec.</summary>
        public static Mesh BuildHeronNeck(float size)
        {
            var mb = new MeshBuilder();
            Color white = new Color(0.94f, 0.94f, 0.92f);
            Color grey = new Color(0.70f, 0.73f, 0.76f);
            Color black = new Color(0.08f, 0.08f, 0.1f);
            Color yellow = new Color(0.95f, 0.78f, 0.25f);
            Vector3 a = Vector3.zero, b = new Vector3(0f, 0.28f, 0.1f) * size, c = new Vector3(0f, 0.5f, 0.02f) * size;
            mb.AddTube(a, b, 0.07f * size, 0.05f * size, 6, A0(white), A0(white));
            mb.AddTube(b, c, 0.05f * size, 0.045f * size, 6, A0(white), A0(white));
            mb.AddBlob(Matrix4x4.TRS(c + new Vector3(0f, 0.03f, 0.04f) * size, Quaternion.identity, new Vector3(0.07f, 0.075f, 0.1f) * size), 1, 0f, 1f, 43, false,
                (d, n) => A0(d.y > 0.4f && Mathf.Abs(d.x) < 0.5f ? black : white));      // bandeau noir du dessus
            mb.AddTube(c + new Vector3(0f, 0.04f, -0.06f) * size, c + new Vector3(0f, 0.08f, -0.22f) * size, 0.012f * size, 0.004f * size, 4, A0(black), A0(black)); // aigrette
            mb.AddTube(c + new Vector3(0f, 0.02f, 0.12f) * size, c + new Vector3(0f, 0.0f, 0.36f) * size, 0.028f * size, 0.004f * size, 5, A0(yellow), A0(yellow));
            for (int sd = -1; sd <= 1; sd += 2)
                mb.AddBlob(Matrix4x4.TRS(c + new Vector3(0.05f * sd, 0.045f, 0.08f) * size, Quaternion.identity, Vector3.one * 0.016f * size), 1, 0f, 1f, 44, false, (d, n) => A0(black));
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.18f, 0.06f) * size, Quaternion.identity, new Vector3(0.05f, 0.12f, 0.05f) * size), 1, 0f, 1f, 45, false, (d, n) => A0(grey));
            return mb.ToMesh("LOOMA_Heron_Neck");
        }

        /// <summary>Salamandre tachetée : corps noir luisant à grandes taches jaunes, regarde vers +Z.</summary>
        public static Mesh BuildSalamander(float size)
        {
            var mb = new MeshBuilder();
            Color black = new Color(0.05f, 0.05f, 0.06f);
            Color yellow = new Color(0.98f, 0.78f, 0.10f);
            System.Func<Vector3, Vector3, Color> skin = (d, n) =>
                A0(d.y > -0.1f && Mathf.PerlinNoise(d.x * 4f + 7f, d.z * 4f + 3f) > 0.58f ? yellow : black);
            int segs = 6;
            for (int i = 0; i < segs; i++)
            {
                float t = i / (float)(segs - 1);
                float z = Mathf.Lerp(0.45f, -0.35f, t);
                float r = Mathf.Lerp(0.11f, 0.075f, t);
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.08f, z) * size, Quaternion.identity, new Vector3(r, r * 0.75f, 0.12f) * size), 1, 0.02f, 3f, 50 + i, false, skin);
            }
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.09f, 0.6f) * size, Quaternion.identity, new Vector3(0.12f, 0.08f, 0.13f) * size), 1, 0f, 2f, 57, false, skin);
            mb.AddTube(new Vector3(0f, 0.07f, -0.45f) * size, new Vector3(0f, 0.04f, -0.95f) * size, 0.06f * size, 0.01f * size, 5, A0(black), A0(black));
            for (int sd = -1; sd <= 1; sd += 2)
            {
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.08f * sd, 0.13f, 0.66f) * size, Quaternion.identity, Vector3.one * 0.035f * size), 1, 0f, 1f, 58, false, (d, n) => A0(black));
                mb.AddTube(new Vector3(0.08f * sd, 0.06f, 0.32f) * size, new Vector3(0.2f * sd, 0f, 0.42f) * size, 0.03f * size, 0.025f * size, 4, A0(black), A0(yellow));
                mb.AddTube(new Vector3(0.07f * sd, 0.06f, -0.2f) * size, new Vector3(0.2f * sd, 0f, -0.28f) * size, 0.03f * size, 0.025f * size, 4, A0(black), A0(yellow));
            }
            return mb.ToMesh("LOOMA_Salamander");
        }

        /// <summary>Loutre (regarde vers +Z, ventre à l'origine) : long corps brun, gorge claire, petite tête ronde, queue épaisse.</summary>
        public static Mesh BuildOtter(float size)
        {
            var mb = new MeshBuilder();
            Color brown = new Color(0.40f, 0.27f, 0.17f);
            Color dark = new Color(0.25f, 0.17f, 0.11f);
            Color cream = new Color(0.86f, 0.76f, 0.60f);
            System.Func<Vector3, Vector3, Color> fur = (d, n) => A0(d.y < -0.3f ? Color.Lerp(brown, cream, 0.35f) : brown);
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.16f, 0f) * size, Quaternion.identity, new Vector3(0.2f, 0.17f, 0.55f) * size), 2, 0.03f, 3f, 61, false, fur);
            System.Func<Vector3, Vector3, Color> head = (d, n) => A0(d.y < 0.05f && d.z > -0.2f ? cream : brown);
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.22f, 0.55f) * size, Quaternion.identity, new Vector3(0.15f, 0.13f, 0.17f) * size), 2, 0f, 2f, 62, false, head);
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.2f, 0.7f) * size, Quaternion.identity, new Vector3(0.07f, 0.05f, 0.05f) * size), 1, 0f, 1f, 63, false, (d, n) => A0(d.z > 0.5f ? dark : cream));
            for (int sd = -1; sd <= 1; sd += 2)
            {
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.08f * sd, 0.29f, 0.62f) * size, Quaternion.identity, Vector3.one * 0.022f * size), 1, 0f, 1f, 64, false, (d, n) => A0(new Color(0.03f, 0.03f, 0.03f)));
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.12f * sd, 0.32f, 0.5f) * size, Quaternion.identity, new Vector3(0.035f, 0.035f, 0.02f) * size), 1, 0f, 1f, 65, false, (d, n) => A0(dark));
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.15f * sd, 0.05f, 0.32f) * size, Quaternion.identity, new Vector3(0.06f, 0.05f, 0.08f) * size), 1, 0f, 1f, 66, false, (d, n) => A0(dark));
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.15f * sd, 0.05f, -0.32f) * size, Quaternion.identity, new Vector3(0.07f, 0.05f, 0.1f) * size), 1, 0f, 1f, 67, false, (d, n) => A0(dark));
            }
            mb.AddTube(new Vector3(0f, 0.14f, -0.45f) * size, new Vector3(0f, 0.08f, -1.0f) * size, 0.1f * size, 0.025f * size, 6, A0(brown), A0(dark));
            return mb.ToMesh("LOOMA_Otter");
        }

        /// <summary>Écureuil roux assis (regarde vers +Z, pattes à l'origine), grande queue en panache relevée.</summary>
        public static Mesh BuildSquirrel(float size)
        {
            var mb = new MeshBuilder();
            Color red = new Color(0.80f, 0.40f, 0.16f);
            Color redDark = new Color(0.60f, 0.27f, 0.10f);
            Color cream = new Color(0.95f, 0.88f, 0.74f);
            System.Func<Vector3, Vector3, Color> fur = (d, n) => A0(d.z > 0.35f && d.y < 0.3f ? cream : red);
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.32f, 0f) * size, Quaternion.Euler(-35f, 0f, 0f), new Vector3(0.2f, 0.3f, 0.2f) * size), 2, 0.02f, 3f, 71, false, fur);
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.62f, 0.1f) * size, Quaternion.identity, new Vector3(0.14f, 0.13f, 0.16f) * size), 2, 0f, 2f, 72, false, (d, n) => A0(d.z > 0.5f && d.y < 0f ? cream : red));
            for (int sd = -1; sd <= 1; sd += 2)
            {
                mb.AddTube(new Vector3(0.07f * sd, 0.72f, 0.06f) * size, new Vector3(0.09f * sd, 0.85f, 0.04f) * size, 0.035f * size, 0.01f * size, 4, A0(red), A0(redDark)); // oreilles à pinceau
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.07f * sd, 0.66f, 0.22f) * size, Quaternion.identity, Vector3.one * 0.025f * size), 1, 0f, 1f, 73, false, (d, n) => A0(new Color(0.03f, 0.03f, 0.03f)));
                mb.AddTube(new Vector3(0.08f * sd, 0.36f, 0.14f) * size, new Vector3(0.05f * sd, 0.42f, 0.24f) * size, 0.03f * size, 0.025f * size, 4, A0(red), A0(red)); // pattes avant qui tiennent une noisette
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.1f * sd, 0.07f, 0.02f) * size, Quaternion.identity, new Vector3(0.06f, 0.07f, 0.14f) * size), 1, 0f, 1f, 74, false, (d, n) => A0(red));
            }
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.43f, 0.27f) * size, Quaternion.identity, Vector3.one * 0.04f * size), 1, 0f, 1f, 75, false, (d, n) => A0(new Color(0.55f, 0.36f, 0.18f)));
            // panache : chapelet de boules qui remonte dans le dos
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                Vector3 c = new Vector3(0f, Mathf.Lerp(0.15f, 0.85f, t), Mathf.Lerp(-0.2f, -0.32f, Mathf.Sin(t * Mathf.PI)) + (t > 0.8f ? 0.1f : 0f)) * size;
                float r = Mathf.Lerp(0.12f, 0.16f, Mathf.Sin(t * Mathf.PI));
                mb.AddBlob(Matrix4x4.TRS(c, Quaternion.identity, new Vector3(r * 0.9f, r, r) * size), 1, 0.12f, 4f, 76 + i, false, (d, n) => A0(Color.Lerp(redDark, red, d.y * 0.5f + 0.5f)));
            }
            return mb.ToMesh("LOOMA_Squirrel");
        }

        /// <summary>Gammare : petite crevette d'eau douce courbée, translucide rosée (regarde vers +Z).</summary>
        public static Mesh BuildShrimp(float size)
        {
            var mb = new MeshBuilder();
            Color pink = new Color(0.92f, 0.62f, 0.55f);
            Color amber = new Color(0.80f, 0.55f, 0.35f);
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f, ang = Mathf.Lerp(-0.6f, 1.2f, t);
                Vector3 c = new Vector3(0f, 0.12f + Mathf.Sin(ang) * 0.1f, Mathf.Lerp(0.35f, -0.35f, t)) * size;
                float r = Mathf.Lerp(0.1f, 0.06f, t);
                mb.AddBlob(Matrix4x4.TRS(c, Quaternion.Euler(ang * 40f, 0f, 0f), new Vector3(r, r * 0.9f, 0.09f) * size), 1, 0f, 1f, 81 + i, false, (d, n) => A0(Color.Lerp(amber, pink, d.y * 0.5f + 0.5f)));
            }
            for (int sd = -1; sd <= 1; sd += 2)
            {
                mb.AddTube(new Vector3(0.03f * sd, 0.16f, 0.42f) * size, new Vector3(0.18f * sd, 0.3f, 0.95f) * size, 0.012f * size, 0.004f * size, 3, A0(amber), A0(pink));
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.05f * sd, 0.17f, 0.4f) * size, Quaternion.identity, Vector3.one * 0.022f * size), 1, 0f, 1f, 88, false, (d, n) => A0(new Color(0.08f, 0.05f, 0.05f)));
                for (int k = 0; k < 3; k++)
                    mb.AddTube(new Vector3(0.04f * sd, 0.07f, 0.2f - k * 0.15f) * size, new Vector3(0.1f * sd, 0f, 0.22f - k * 0.15f) * size, 0.01f * size, 0.005f * size, 3, A0(pink), A0(pink));
            }
            return mb.ToMesh("LOOMA_Shrimp");
        }

        public static Mesh BuildDragonflyBody(float size)
        {
            var mb = new MeshBuilder();
            Color blue = A0(new Color(0.15f, 0.55f, 0.85f));
            Color green = A0(new Color(0.30f, 0.75f, 0.45f));
            mb.AddTube(new Vector3(0f, 0f, -0.9f) * size, new Vector3(0f, 0f, 0.05f) * size, 0.03f * size, 0.055f * size, 6, blue, blue);
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0f, 0.15f) * size, Quaternion.identity, new Vector3(0.09f, 0.09f, 0.14f) * size), 1, 0f, 1f, 1, false, (d, n) => green);
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.01f, 0.33f) * size, Quaternion.identity, new Vector3(0.1f, 0.08f, 0.08f) * size), 1, 0f, 1f, 2, false,
                (d, n) => A0(Mathf.Abs(d.x) > 0.5f ? new Color(0.1f, 0.25f, 0.3f) : new Color(0.3f, 0.75f, 0.45f)));
            return mb.ToMesh("LOOMA_DragonflyBody");
        }

        /// <summary>Aile plate, attache à l'origine, s'étend vers +X.</summary>
        public static Mesh BuildWing(float length, float width, Color color, bool butterfly)
        {
            var mb = new MeshBuilder();
            int c = mb.AddVertex(Vector3.zero, Vector3.up, color);
            const int segs = 10;
            int start = mb.VertexCount;
            for (int i = 0; i <= segs; i++)
            {
                float a = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, i / (float)segs);
                float r = butterfly ? (0.75f + 0.25f * Mathf.Cos(a * 2f)) : 1f;
                var p = new Vector3(Mathf.Cos(a) * length * r, 0f, Mathf.Sin(a) * width * r);
                Color e = color;
                if (butterfly) e = Color.Lerp(color, new Color(0.35f, 0.22f, 0.10f, color.a), Mathf.Clamp01((r - 0.8f) * 3f) * 0.4f);
                mb.AddVertex(p, Vector3.up, e);
            }
            for (int i = 0; i < segs; i++) mb.AddTriangle(c, start + i + 1, start + i);
            return mb.ToMesh(butterfly ? "LOOMA_ButterflyWing" : "LOOMA_DragonflyWing");
        }

        public static Mesh BuildButterflyBody(float size)
        {
            var mb = new MeshBuilder();
            Color dark = A0(new Color(0.22f, 0.18f, 0.12f));
            mb.AddTube(new Vector3(0f, 0f, -0.25f) * size, new Vector3(0f, 0f, 0.2f) * size, 0.03f * size, 0.04f * size, 6, dark, dark, true);
            mb.AddTube(new Vector3(0.02f, 0.02f, 0.2f) * size, new Vector3(0.1f, 0.12f, 0.42f) * size, 0.006f * size, 0.006f * size, 3, dark, dark);
            mb.AddTube(new Vector3(-0.02f, 0.02f, 0.2f) * size, new Vector3(-0.1f, 0.12f, 0.42f) * size, 0.006f * size, 0.006f * size, 3, dark, dark);
            return mb.ToMesh("LOOMA_ButterflyBody");
        }

        // ------------------------------------------------------------------ Escargot

        public static void BuildSnail(float size, out Mesh body, out Mesh shell)
        {
            var mb = new MeshBuilder();
            Color skin = A0(new Color(0.78f, 0.70f, 0.55f));
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.06f, 0.05f) * size, Quaternion.identity, new Vector3(0.12f, 0.07f, 0.42f) * size), 1, 0.03f, 2f, 1, false, (d, n) => skin);
            for (int s = -1; s <= 1; s += 2)
            {
                mb.AddTube(new Vector3(0.04f * s, 0.1f, 0.38f) * size, new Vector3(0.08f * s, 0.26f, 0.48f) * size, 0.012f * size, 0.01f * size, 4, skin, skin);
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0.08f * s, 0.27f, 0.48f) * size, Quaternion.identity, Vector3.one * 0.022f * size), 0, 0f, 1f, 2, false, (d, n) => A0(new Color(0.15f, 0.12f, 0.1f)));
            }
            body = mb.ToMesh("LOOMA_SnailBody");

            var sb = new MeshBuilder();
            Color y = new Color(0.95f, 0.80f, 0.40f);
            Color br = new Color(0.45f, 0.26f, 0.12f);
            sb.AddBlob(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, 90f), new Vector3(0.22f, 0.12f, 0.22f) * size), 2, 0.02f, 2f, 3, false, (d, n) =>
            {
                float ang = Mathf.Atan2(d.z, d.y);
                float band = Mathf.Sin(ang * 3f + Mathf.Sqrt(d.y * d.y + d.z * d.z) * 12f);
                return A0(band > 0.55f ? br : y);
            });
            shell = sb.ToMesh("LOOMA_SnailShell");
        }

        // ------------------------------------------------------------------ Nénuphar et feuille

        public static Mesh BuildLilyPad(float radius, bool flower, int seed)
        {
            var mb = new MeshBuilder();
            var rng = new System.Random(seed);
            // Feuille de nénuphar plus naturelle : vert olive varié, nervures rayonnantes, bord légèrement relevé
            // et teinté de bronze sur certaines feuilles (au lieu d'un disque vert pomme uni).
            float hueJitter = (float)rng.NextDouble();
            Color baseC = Color.Lerp(new Color(0.20f, 0.42f, 0.18f), new Color(0.30f, 0.48f, 0.16f), hueJitter);
            Color lightC = Color.Lerp(baseC, new Color(0.46f, 0.62f, 0.26f), 0.55f);
            Color veinC = Color.Lerp(baseC, new Color(0.55f, 0.68f, 0.34f), 0.6f);
            Color rimC = rng.NextDouble() < 0.4 ? new Color(0.48f, 0.30f, 0.16f) : Color.Lerp(baseC, new Color(0.12f, 0.28f, 0.12f), 0.5f);
            const int seg = 30, rings = 4;
            const float notch = 0.5f;
            Vector3 up = Vector3.up;
            Color c0 = lightC; c0.a = 0f;
            int center = mb.AddVertex(new Vector3(0f, 0.016f, 0f), up, c0);
            int start = mb.VertexCount;
            float a0 = notch * 0.5f, a1 = Mathf.PI * 2f - notch * 0.5f;
            for (int r = 1; r <= rings; r++)
            {
                float rt = r / (float)rings;
                for (int i = 0; i <= seg; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)seg);
                    float wob = 1f + (Mathf.PerlinNoise(seed * 0.37f + a * 1.3f, 3.1f) - 0.5f) * 0.08f * rt;
                    float rad = radius * rt * wob;
                    float lift = rt > 0.9f ? 0.012f : 0.016f * (1f - rt); // léger creux, bord relevé
                    var pos = new Vector3(Mathf.Cos(a) * rad, lift + (rt >= 1f ? 0.01f : 0f), Mathf.Sin(a) * rad);
                    bool vein = i % 3 == 0 && r < rings;
                    Color col = Color.Lerp(lightC, baseC, rt * 0.85f);
                    if (vein) col = Color.Lerp(col, veinC, 0.7f * (1f - rt * 0.5f));
                    if (r == rings) col = Color.Lerp(col, rimC, 0.65f);
                    col.a = 0f;
                    mb.AddVertex(pos, up, col);
                }
            }
            int row = seg + 1;
            for (int i = 0; i < seg; i++) mb.AddTriangle(center, start + i + 1, start + i);
            for (int r = 0; r < rings - 1; r++)
            for (int i = 0; i < seg; i++)
            {
                int inA = start + r * row + i, inB = inA + 1;
                int outA = inA + row, outB = outA + 1;
                mb.AddTriangle(inA, inB, outB);
                mb.AddTriangle(inA, outB, outA);
            }
            if (flower)
            {
                Color petal = rng.NextDouble() < 0.5 ? new Color(0.98f, 0.95f, 0.97f) : new Color(0.97f, 0.70f, 0.80f);
                for (int i = 0; i < 8; i++)
                {
                    float a = i / 8f * 360f;
                    var m = Matrix4x4.TRS(new Vector3(0f, 0.04f, 0f), Quaternion.Euler(-35f, a, 0f), Vector3.one);
                    var mm = m * Matrix4x4.TRS(new Vector3(0f, 0f, 0.07f), Quaternion.identity, new Vector3(0.035f, 0.012f, 0.08f));
                    mb.AddBlob(mm, 1, 0f, 1f, i, false, (d, n) => A0(petal));
                }
                mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, 0.06f, 0f), Quaternion.identity, Vector3.one * 0.035f), 1, 0f, 1f, 9, false, (d, n) => A0(new Color(1f, 0.82f, 0.25f)));
            }
            return mb.ToMesh("LOOMA_LilyPad");
        }

        public static Mesh BuildLeaf(int seed)
        {
            var rng = new System.Random(seed);
            var mb = new MeshBuilder();
            Color[] cols = { new Color(0.85f, 0.65f, 0.25f), new Color(0.55f, 0.70f, 0.28f), new Color(0.80f, 0.45f, 0.20f), new Color(0.35f, 0.60f, 0.30f) };
            Color c = cols[rng.Next(cols.Length)];
            c.a = 0f;
            mb.AddBlade(new Vector3(0f, 0f, -0.07f), Vector3.forward, Vector3.up * 0.05f, 0.15f, 0.08f, 4, c, c, 0f, MeshBuilder.LeafProfile);
            return mb.ToMesh("LOOMA_Leaf");
        }
    }
}
