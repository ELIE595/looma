using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Petites formes provisoires de la faune d'ambiance (moins de 500 triangles chacune), toutes tournées vers +Z.
    /// Elles seront remplacées par les modèles de l'artiste 3D.
    /// </summary>
    public static class AmbientMeshes
    {
        static Color A0(Color c) { c.a = 0f; return c; }
        static Matrix4x4 M(Vector3 p, Vector3 s, float size, Quaternion? r = null) => Matrix4x4.TRS(p * size, r ?? Quaternion.identity, s * size);

        public static Mesh Dot(float size, Color c)
        {
            var mb = new MeshBuilder();
            mb.AddBlob(Matrix4x4.Scale(Vector3.one * size), 0, 0f, 1f, 1, true, (d, n) => A0(c));
            return mb.ToMesh("AMB_Dot");
        }

        public static Mesh Bullhead(float size)
        {
            var mb = new MeshBuilder();
            Color back = new Color(0.36f, 0.32f, 0.24f), belly = new Color(0.78f, 0.72f, 0.6f);
            mb.AddBlob(M(new Vector3(0f, 0.1f, 0.15f), new Vector3(0.3f, 0.18f, 0.3f), size), 1, 0.03f, 3f, 3, false, (d, n) => A0(d.y > -0.2f ? back : belly)); // grosse tête plate
            mb.AddTube(new Vector3(0f, 0.1f, 0f) * size, new Vector3(0f, 0.08f, -0.55f) * size, 0.13f * size, 0.03f * size, 6, A0(back), A0(back));
            for (int s = -1; s <= 1; s += 2)
                mb.AddBlob(M(new Vector3(0.22f * s, 0.06f, 0.08f), new Vector3(0.16f, 0.02f, 0.1f), size), 0, 0f, 1f, 4, true, (d, n) => A0(back)); // nageoires pectorales
            return mb.ToMesh("AMB_Bullhead");
        }

        public static Mesh Crayfish(float size)
        {
            var mb = new MeshBuilder();
            Color shell = new Color(0.45f, 0.38f, 0.26f), dark = new Color(0.3f, 0.25f, 0.17f);
            mb.AddBlob(M(new Vector3(0f, 0.1f, 0.1f), new Vector3(0.16f, 0.12f, 0.28f), size), 1, 0.02f, 4f, 5, false, (d, n) => A0(shell));
            mb.AddTube(new Vector3(0f, 0.09f, -0.1f) * size, new Vector3(0f, 0.06f, -0.5f) * size, 0.11f * size, 0.06f * size, 6, A0(shell), A0(dark));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 elbow = new Vector3(0.2f * s, 0.08f, 0.4f), claw = new Vector3(0.18f * s, 0.07f, 0.62f);
                mb.AddTube(new Vector3(0.1f * s, 0.08f, 0.25f) * size, elbow * size, 0.03f * size, 0.03f * size, 4, A0(dark), A0(dark));
                mb.AddBlob(M(claw, new Vector3(0.07f, 0.04f, 0.14f), size), 0, 0f, 1f, 6, true, (d, n) => A0(shell)); // pinces
                for (int k = 0; k < 3; k++)
                    mb.AddTube(new Vector3(0.1f * s, 0.07f, 0.1f - k * 0.1f) * size, new Vector3(0.26f * s, 0f, 0.05f - k * 0.12f) * size, 0.012f * size, 0.008f * size, 3, A0(dark), A0(dark));
                mb.AddTube(new Vector3(0.04f * s, 0.12f, 0.36f) * size, new Vector3(0.2f * s, 0.16f, 0.95f) * size, 0.008f * size, 0.004f * size, 3, A0(dark), A0(dark)); // antennes
            }
            return mb.ToMesh("AMB_Crayfish");
        }

        public static Mesh Strider(float size)
        {
            var mb = new MeshBuilder();
            Color c = new Color(0.18f, 0.16f, 0.12f);
            mb.AddTube(new Vector3(0f, 0.12f, -0.35f) * size, new Vector3(0f, 0.12f, 0.35f) * size, 0.06f * size, 0.04f * size, 4, A0(c), A0(c));
            for (int s = -1; s <= 1; s += 2)
            {
                mb.AddTube(new Vector3(0.03f * s, 0.12f, 0.25f) * size, new Vector3(0.25f * s, 0.02f, 0.5f) * size, 0.012f * size, 0.01f * size, 3, A0(c), A0(c));
                mb.AddTube(new Vector3(0.03f * s, 0.12f, 0.05f) * size, new Vector3(0.7f * s, 0f, 0.25f) * size, 0.012f * size, 0.01f * size, 3, A0(c), A0(c)); // longues pattes à ramer
                mb.AddTube(new Vector3(0.03f * s, 0.12f, -0.05f) * size, new Vector3(0.6f * s, 0f, -0.6f) * size, 0.012f * size, 0.01f * size, 3, A0(c), A0(c));
            }
            return mb.ToMesh("AMB_Strider");
        }

        public static Mesh Beetle(float size, Color shell, Color under, bool spots = false)
        {
            var mb = new MeshBuilder();
            mb.AddBlob(M(new Vector3(0f, 0.25f, 0f), new Vector3(0.38f, 0.25f, 0.5f), size), 1, 0f, 1f, 7, false,
                (d, n) => A0(d.y < -0.3f ? under : (spots && Mathf.Repeat(d.x * 3.1f + d.z * 2.3f, 1f) < 0.22f && d.y > 0.2f ? under : shell)));
            mb.AddBlob(M(new Vector3(0f, 0.22f, 0.48f), new Vector3(0.2f, 0.14f, 0.14f), size), 0, 0f, 1f, 8, false, (d, n) => A0(under));
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                    mb.AddTube(new Vector3(0.25f * s, 0.15f, 0.25f - k * 0.25f) * size, new Vector3(0.5f * s, 0f, 0.3f - k * 0.3f) * size, 0.03f * size, 0.02f * size, 3, A0(under), A0(under));
            return mb.ToMesh("AMB_Beetle");
        }

        public static Mesh Tadpole(float size, Color c, Color? belly = null)
        {
            var mb = new MeshBuilder();
            Color b = belly ?? c;
            mb.AddBlob(M(new Vector3(0f, 0f, 0.2f), new Vector3(0.22f, 0.18f, 0.28f), size), 1, 0f, 1f, 9, false, (d, n) => A0(d.y < -0.3f ? b : c));
            mb.AddTube(new Vector3(0f, 0f, 0f) * size, new Vector3(0f, 0f, -0.75f) * size, 0.12f * size, 0.01f * size, 4, A0(c), A0(c));
            mb.AddBlob(M(new Vector3(0f, 0.02f, -0.4f), new Vector3(0.015f, 0.12f, 0.35f), size), 0, 0f, 1f, 10, true, (d, n) => A0(c)); // nageoire de queue
            return mb.ToMesh("AMB_Tadpole");
        }

        /// <summary>Serpent (couleuvre) : corps long et fin en tubes, tête un peu plus large, collier clair.</summary>
        public static Mesh Snake(float size, Color c, Color collar)
        {
            var mb = new MeshBuilder();
            mb.AddBlob(M(new Vector3(0f, 0f, 0.46f), new Vector3(0.05f, 0.035f, 0.07f), size), 0, 0f, 1f, 21, false, (d, n) => A0(c));
            mb.AddTube(new Vector3(0f, 0f, 0.36f) * size, new Vector3(0f, 0f, 0.42f) * size, 0.035f * size, 0.04f * size, 6, A0(collar), A0(collar));
            mb.AddTube(new Vector3(0f, 0f, -0.55f) * size, new Vector3(0f, 0f, 0.37f) * size, 0.006f * size, 0.034f * size, 6, A0(c), A0(c));
            return mb.ToMesh("AMB_Snake");
        }

        /// <summary>Raie : disque aplati en losange, longue queue fine.</summary>
        public static Mesh Ray(float size, Color back, Color belly)
        {
            var mb = new MeshBuilder();
            mb.AddBlob(M(Vector3.zero, new Vector3(0.5f, 0.06f, 0.32f), size, Quaternion.Euler(0f, 45f, 0f) * Quaternion.identity), 1, 0f, 1f, 31, false, (d, n) => A0(d.y < 0f ? belly : back));
            mb.AddTube(new Vector3(0f, 0f, -0.25f) * size, new Vector3(0f, 0f, -0.95f) * size, 0.025f * size, 0.004f * size, 4, A0(back), A0(back));
            return mb.ToMesh("AMB_Ray");
        }

        /// <summary>Étoile de mer : cinq bras.</summary>
        public static Mesh Starfish(float size, Color c)
        {
            var mb = new MeshBuilder();
            mb.AddBlob(M(Vector3.zero, new Vector3(0.14f, 0.05f, 0.14f), size), 0, 0f, 1f, 32, false, (d, n) => A0(c));
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                mb.AddTube(Vector3.zero, d * 0.5f * size, 0.08f * size, 0.015f * size, 5, A0(c), A0(c * 0.9f), true);
            }
            return mb.ToMesh("AMB_Starfish");
        }

        /// <summary>Hippocampe : corps vertical courbé, tête allongée, queue enroulée.</summary>
        public static Mesh Seahorse(float size, Color c)
        {
            var mb = new MeshBuilder();
            Vector3 p0 = new Vector3(0f, -0.45f, -0.05f), p1 = new Vector3(0f, -0.2f, 0.05f), p2 = new Vector3(0f, 0.1f, 0.06f), p3 = new Vector3(0f, 0.35f, 0f);
            mb.AddTube(p0 * size, p1 * size, 0.03f * size, 0.07f * size, 6, A0(c), A0(c));
            mb.AddTube(p1 * size, p2 * size, 0.07f * size, 0.08f * size, 6, A0(c), A0(c));
            mb.AddTube(p2 * size, p3 * size, 0.08f * size, 0.06f * size, 6, A0(c), A0(c), true);
            mb.AddTube(p3 * size, new Vector3(0f, 0.38f, 0.25f) * size, 0.04f * size, 0.02f * size, 5, A0(c), A0(c), true);
            mb.AddTube(p0 * size, new Vector3(0f, -0.5f, 0.1f) * size, 0.03f * size, 0.01f * size, 4, A0(c), A0(c), true);
            return mb.ToMesh("AMB_Seahorse");
        }

        /// <summary>Bénitier : coquille ondulée entrouverte, manteau coloré.</summary>
        public static Mesh Clam(float size, Color shell, Color mantle)
        {
            var mb = new MeshBuilder();
            mb.AddBlob(M(new Vector3(0f, 0.12f, 0f), new Vector3(0.5f, 0.25f, 0.32f), size), 1, 0.08f, 6f, 33, false, (d, n) => A0(d.y > 0.35f ? mantle : shell));
            return mb.ToMesh("AMB_Clam");
        }

        /// <summary>Lézard des murailles : corps fin, quatre pattes, longue queue.</summary>
        public static Mesh Lizard(float size, Color c, Color belly)
        {
            var mb = new MeshBuilder();
            mb.AddBlob(M(new Vector3(0f, 0f, 0.05f), new Vector3(0.09f, 0.05f, 0.22f), size), 1, 0f, 1f, 22, false, (d, n) => A0(d.y < -0.3f ? belly : c));
            mb.AddBlob(M(new Vector3(0f, 0.01f, 0.32f), new Vector3(0.06f, 0.04f, 0.09f), size), 0, 0f, 1f, 23, false, (d, n) => A0(c));
            mb.AddTube(new Vector3(0f, 0f, -0.15f) * size, new Vector3(0f, 0f, -0.75f) * size, 0.04f * size, 0.005f * size, 4, A0(c), A0(c));
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { 0.18f, -0.1f })
                    mb.AddTube(new Vector3(sx * 0.05f, -0.01f, sz) * size, new Vector3(sx * 0.15f, -0.04f, sz + 0.03f) * size, 0.015f * size, 0.01f * size, 3, A0(c), A0(c));
            return mb.ToMesh("AMB_Lizard");
        }

        public static Mesh Stick(float size, Color c)
        {
            var mb = new MeshBuilder();
            mb.AddTube(new Vector3(0f, 0f, -1.1f) * size, new Vector3(0f, 0f, 0.15f) * size, 0.025f * size, 0.05f * size, 4, A0(c), A0(c));
            mb.AddBlob(M(new Vector3(0f, 0f, 0.22f), new Vector3(0.12f, 0.08f, 0.08f), size), 0, 0f, 1f, 11, false, (d, n) => A0(Mathf.Abs(d.x) > 0.5f ? new Color(0.08f, 0.08f, 0.1f) : c));
            return mb.ToMesh("AMB_Stick");
        }

        public static Mesh Bee(float size, bool bumble)
        {
            var mb = new MeshBuilder();
            Color y = bumble ? new Color(0.98f, 0.78f, 0.15f) : new Color(0.85f, 0.6f, 0.15f), k = new Color(0.1f, 0.08f, 0.06f);
            float fat = bumble ? 1.3f : 1f;
            mb.AddBlob(M(new Vector3(0f, 0f, -0.15f), new Vector3(0.28f, 0.26f, 0.42f) * fat, size), 1, bumble ? 0.06f : 0f, 6f, 12, false,
                (d, n) => A0(Mathf.Repeat(d.z * 2.2f + 0.5f, 1f) < 0.5f ? y : (bumble && d.z < -0.6f ? new Color(0.95f, 0.95f, 0.9f) : k)));
            mb.AddBlob(M(new Vector3(0f, 0.02f, 0.3f), new Vector3(0.2f, 0.2f, 0.2f) * fat, size), 0, 0f, 1f, 13, false, (d, n) => A0(bumble ? y : k));
            return mb.ToMesh(bumble ? "AMB_Bumblebee" : "AMB_Bee");
        }

        public static Mesh Mouse(float size)
        {
            var mb = new MeshBuilder();
            Color fur = new Color(0.55f, 0.42f, 0.3f), belly = new Color(0.9f, 0.86f, 0.78f), pink = new Color(0.9f, 0.62f, 0.6f);
            mb.AddBlob(M(new Vector3(0f, 0.22f, 0f), new Vector3(0.28f, 0.24f, 0.45f), size), 1, 0f, 1f, 14, false, (d, n) => A0(d.y < -0.4f ? belly : fur));
            mb.AddBlob(M(new Vector3(0f, 0.25f, 0.45f), new Vector3(0.18f, 0.17f, 0.24f), size), 1, 0f, 1f, 15, false, (d, n) => A0(d.z > 0.85f ? pink : fur));
            for (int s = -1; s <= 1; s += 2)
            {
                mb.AddBlob(M(new Vector3(0.13f * s, 0.42f, 0.38f), new Vector3(0.11f, 0.11f, 0.03f), size), 0, 0f, 1f, 16, false, (d, n) => A0(pink)); // grandes oreilles
                mb.AddBlob(M(new Vector3(0.1f * s, 0.3f, 0.6f), Vector3.one * 0.035f, size), 0, 0f, 1f, 17, false, (d, n) => A0(new Color(0.03f, 0.03f, 0.03f)));
            }
            mb.AddTube(new Vector3(0f, 0.15f, -0.4f) * size, new Vector3(0f, 0.05f, -1.2f) * size, 0.03f * size, 0.01f * size, 3, A0(pink), A0(pink));
            return mb.ToMesh("AMB_Mouse");
        }

        public static Mesh Hedgehog(float size)
        {
            var mb = new MeshBuilder();
            Color spine = new Color(0.42f, 0.33f, 0.24f), tip = new Color(0.85f, 0.8f, 0.7f), face = new Color(0.72f, 0.6f, 0.46f);
            mb.AddBlob(M(new Vector3(0f, 0.28f, -0.05f), new Vector3(0.4f, 0.3f, 0.5f), size), 1, 0.12f, 12f, 18, false,
                (d, n) => A0(Mathf.Repeat(d.x * 7f + d.y * 5f + d.z * 6f, 1f) < 0.3f ? tip : spine)); // piquants
            mb.AddBlob(M(new Vector3(0f, 0.2f, 0.45f), new Vector3(0.18f, 0.15f, 0.25f), size), 1, 0f, 1f, 19, false, (d, n) => A0(face));
            mb.AddBlob(M(new Vector3(0f, 0.2f, 0.7f), Vector3.one * 0.05f, size), 0, 0f, 1f, 20, false, (d, n) => A0(new Color(0.05f, 0.04f, 0.04f)));
            return mb.ToMesh("AMB_Hedgehog");
        }

        public static Mesh LeafPile(float size)
        {
            var mb = new MeshBuilder();
            Color[] cols = { new Color(0.62f, 0.38f, 0.14f), new Color(0.72f, 0.5f, 0.18f), new Color(0.45f, 0.3f, 0.14f), new Color(0.55f, 0.48f, 0.2f) };
            var rng = new System.Random(5);
            for (int i = 0; i < 9; i++)
            {
                float a = (float)rng.NextDouble() * 6.28f, r = (float)rng.NextDouble() * 0.6f;
                var c = cols[i % cols.Length];
                mb.AddBlob(M(new Vector3(Mathf.Cos(a) * r, 0.12f + (0.6f - r) * 0.25f, Mathf.Sin(a) * r), new Vector3(0.3f, 0.05f, 0.18f), size,
                    Quaternion.Euler((float)rng.NextDouble() * 30f - 15f, a * 57f, (float)rng.NextDouble() * 30f - 15f)), 0, 0f, 1f, 21 + i, true, (d, n) => A0(c));
            }
            return mb.ToMesh("AMB_LeafPile");
        }

        public static Mesh StagBeetle(float size)
        {
            var mb = new MeshBuilder();
            Color body = new Color(0.16f, 0.1f, 0.06f), jaws = new Color(0.5f, 0.2f, 0.1f);
            mb.AddBlob(M(new Vector3(0f, 0.2f, -0.15f), new Vector3(0.3f, 0.18f, 0.45f), size), 1, 0f, 1f, 30, false, (d, n) => A0(body));
            mb.AddBlob(M(new Vector3(0f, 0.2f, 0.32f), new Vector3(0.26f, 0.14f, 0.16f), size), 0, 0f, 1f, 31, false, (d, n) => A0(body));
            for (int s = -1; s <= 1; s += 2)
            {
                mb.AddTube(new Vector3(0.1f * s, 0.22f, 0.4f) * size, new Vector3(0.22f * s, 0.3f, 0.75f) * size, 0.04f * size, 0.03f * size, 4, A0(jaws), A0(jaws)); // « bois » du cerf-volant
                mb.AddTube(new Vector3(0.22f * s, 0.3f, 0.75f) * size, new Vector3(0.1f * s, 0.32f, 0.9f) * size, 0.03f * size, 0.01f * size, 4, A0(jaws), A0(jaws));
                for (int k = 0; k < 3; k++)
                    mb.AddTube(new Vector3(0.2f * s, 0.12f, 0.2f - k * 0.25f) * size, new Vector3(0.45f * s, 0f, 0.25f - k * 0.3f) * size, 0.025f * size, 0.02f * size, 3, A0(body), A0(body));
            }
            return mb.ToMesh("AMB_StagBeetle");
        }

        public static Mesh Bird(float size, Color back, Color belly, Color head, Color beak, float tail, Color? accent)
        {
            var mb = new MeshBuilder();
            mb.AddBlob(M(new Vector3(0f, 0.45f, 0f), new Vector3(0.3f, 0.3f, 0.42f), size, Quaternion.Euler(-12f, 0f, 0f)), 1, 0f, 1f, 40, false,
                (d, n) => A0(d.y < 0f || d.z > 0.6f ? belly : back));
            mb.AddBlob(M(new Vector3(0f, 0.75f, 0.32f), new Vector3(0.22f, 0.21f, 0.22f), size), 1, 0f, 1f, 41, false,
                (d, n) => A0(d.y > 0.25f ? head : (d.z > 0.3f && d.y < 0f ? belly : (accent.HasValue && d.y < -0.4f ? accent.Value : head))));
            mb.AddTube(new Vector3(0f, 0.74f, 0.5f) * size, new Vector3(0f, 0.72f, 0.64f) * size, 0.05f * size, 0.005f * size, 4, A0(beak), A0(beak));
            for (int s = -1; s <= 1; s += 2)
            {
                mb.AddBlob(M(new Vector3(0.11f * s, 0.8f, 0.44f), Vector3.one * 0.035f, size), 0, 0f, 1f, 42, false, (d, n) => A0(new Color(0.03f, 0.03f, 0.03f)));
                mb.AddTube(new Vector3(0.06f * s, 0.25f, 0.02f) * size, new Vector3(0.07f * s, 0f, 0.06f) * size, 0.02f * size, 0.015f * size, 3, A0(new Color(0.35f, 0.3f, 0.25f)), A0(new Color(0.35f, 0.3f, 0.25f)));
            }
            mb.AddBlob(M(new Vector3(0f, 0.5f, -0.35f - tail * 0.25f), new Vector3(0.12f, 0.03f, 0.25f + tail * 0.3f), size, Quaternion.Euler(-15f, 0f, 0f)), 0, 0f, 1f, 43, true,
                (d, n) => A0(accent.HasValue && d.z < -0.5f ? accent.Value : back)); // queue
            return mb.ToMesh("AMB_Bird");
        }

        public static Mesh BirdWing(float size, Color back, Color? accent)
        {
            var mb = new MeshBuilder();
            Color tip = Color.Lerp(back, Color.black, 0.35f);
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0.28f, 0f, -0.05f) * size, Quaternion.identity, new Vector3(0.3f, 0.03f, 0.18f) * size), 0, 0f, 1f, 44, true,
                (d, n) => A0(d.x > 0.4f ? tip : (accent.HasValue && d.x > -0.2f && d.x < 0.2f ? accent.Value : back)));
            return mb.ToMesh("AMB_BirdWing");
        }

        /// <summary>
        /// Copie d'un maillage avec une teinte (ex. grenouille rousse à partir de la grenouille verte). La teinte donne la couleur
        /// moyenne de l'animal, le maillage d'origine n'apporte que ses parties claires et sombres (ventre, taches, yeux).
        /// </summary>
        public static Mesh Recolor(Mesh src, Color tint)
        {
            var m = Object.Instantiate(src);
            var cols = m.colors;
            if (cols.Length == 0) return m;
            // Les couleurs des maillages sont en linéaire, la teinte non : les mélanger telles quelles délavait les animaux
            // (coatis et tatous presque blancs). Le mélange se fait donc dans l'espace de la teinte.
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            float mean = 0f;
            for (int i = 0; i < cols.Length; i++)
            {
                if (linear) { float al = cols[i].a; cols[i] = cols[i].gamma; cols[i].a = al; }
                mean += cols[i].grayscale;
            }
            mean = Mathf.Max(mean / cols.Length, 0.05f);
            // teintes sombres ou vives un peu retenues (la lumière du jeu les éclaircit), pelages clairs gardés clairs (hermine)
            float level = Mathf.Lerp(0.72f, 1f, Mathf.Min(tint.r, Mathf.Min(tint.g, tint.b)));
            for (int i = 0; i < cols.Length; i++)
            {
                float shade = Mathf.Min(1.15f, Mathf.Pow(cols[i].grayscale / mean, 0.6f));
                var c = Color.Lerp(cols[i], tint * (level * shade), 0.85f);
                if (linear) c = c.linear;
                c.a = cols[i].a;
                cols[i] = c;
            }
            m.colors = cols;
            return m;
        }
    }
}
