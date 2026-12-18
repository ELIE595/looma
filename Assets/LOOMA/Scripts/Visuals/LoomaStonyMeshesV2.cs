using UnityEngine;

namespace Looma
{
    // Géométrie propre à la vitrine. Les sommets alpha pilotent le vent du shader LOOMA.
    public static class LoomaStonyMeshesV2
    {
        static Color Alpha(Color c, float a) { c.a = a; return c; }

        static void Leaf(MeshBuilder b, Vector3 start, Vector3 direction, float length, float width,
            float arch, Color baseColor, Color tipColor, float wind, int segments)
        {
            Vector3 forward = direction.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
            if (side.sqrMagnitude < 0.1f) side = Vector3.right;
            int first = b.VertexCount;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float widthAt = width * Mathf.Pow(Mathf.Max(0.005f, Mathf.Sin(t * Mathf.PI)), 0.72f);
                Vector3 center = start + forward * (length * t) + Vector3.up * (arch * Mathf.Sin(t * Mathf.PI));
                Vector3 tangent = forward * length + Vector3.up * (arch * Mathf.PI * Mathf.Cos(t * Mathf.PI));
                Vector3 normal = Vector3.Cross(tangent, side).normalized;
                if (normal.y < 0) normal = -normal;
                Color c = Color.Lerp(baseColor, tipColor, t);
                float a = wind * (0.15f + 0.85f * t * t);
                b.AddVertex(center - side * widthAt, (normal - side * 0.30f).normalized, Alpha(c * 0.88f, a));
                b.AddVertex(center + Vector3.up * widthAt * 0.20f, normal, Alpha(Color.Lerp(c, tipColor, 0.22f), a));
                b.AddVertex(center + side * widthAt, (normal + side * 0.30f).normalized, Alpha(c, a));
            }
            for (int i = 0; i < segments; i++)
            {
                int n = first + i * 3;
                b.AddTriangle(n, n + 3, n + 1); b.AddTriangle(n + 1, n + 3, n + 4);
                b.AddTriangle(n + 1, n + 4, n + 2); b.AddTriangle(n + 2, n + 4, n + 5);
            }
        }

        public static Mesh Fern(int seed)
        {
            var rng = new System.Random(seed);
            var b = new MeshBuilder();
            Color stem = new Color(0.28f, 0.45f, 0.18f, 0);
            Color root = new Color(0.15f, 0.39f, 0.21f);
            Color tip = new Color(0.51f, 0.73f, 0.29f);
            for (int f = 0; f < 8; f++)
            {
                float a = (f / 8f + (float)rng.NextDouble() * 0.035f) * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 side = new Vector3(-dir.z, 0, dir.x);
                float size = 0.70f + (float)rng.NextDouble() * 0.32f;
                Vector3 previous = Vector3.zero;
                for (int j = 1; j <= 7; j++)
                {
                    float t = j / 7f;
                    Vector3 p = dir * (size * 0.78f * t * t) + Vector3.up * (size * Mathf.Sin(t * 2.1f) * 0.70f);
                    b.AddTube(previous, p, 0.010f * (1f - t * 0.7f), 0.008f * (1f - t * 0.8f), 4, stem, stem);
                    if (j >= 2)
                    {
                        float length = size * (0.08f + 0.16f * Mathf.Sin(t * Mathf.PI));
                        for (int s = -1; s <= 1; s += 2)
                            Leaf(b, p, side * s + dir * 0.65f + Vector3.up * 0.12f,
                                length, length * 0.19f, length * 0.13f, root, tip, t * 0.75f, 3);
                    }
                    previous = p;
                }
            }
            return b.ToMesh("Stony01_Fern_v2");
        }

        public static Mesh BankLeaves(int seed)
        {
            var rng = new System.Random(seed);
            var b = new MeshBuilder();
            for (int i = 0; i < 10; i++)
            {
                float a = (i / 10f + (float)rng.NextDouble() * 0.04f) * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0.45f + (float)rng.NextDouble() * 0.75f, Mathf.Sin(a));
                float len = 0.42f + (float)rng.NextDouble() * 0.37f;
                Leaf(b, Vector3.up * 0.015f, d, len, len * 0.16f, len * 0.21f,
                    new Color(0.12f, 0.36f, 0.24f), new Color(0.37f, 0.68f, 0.36f), 0.9f, 6);
            }
            return b.ToMesh("Stony01_BankLeaves_v2");
        }

        public static Mesh Grass(int seed)
        {
            var rng = new System.Random(seed);
            var b = new MeshBuilder();
            for (int i = 0; i < 15; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 start = dir * ((float)rng.NextDouble() * 0.15f);
                b.AddBlade(start, Vector3.up, dir * 0.52f, 0.18f + (float)rng.NextDouble() * 0.30f,
                    0.025f + (float)rng.NextDouble() * 0.018f, 3,
                    new Color(0.22f, 0.39f, 0.16f), new Color(0.57f, 0.68f, 0.28f), 0.8f, MeshBuilder.GrassProfile);
            }
            return b.ToMesh("Stony01_Grass_v2");
        }

        public static Mesh Lily(float radius, bool flower, int seed)
        {
            var b = new MeshBuilder();
            var rng = new System.Random(seed);
            Color center = new Color(0.19f, 0.43f, 0.24f, 0);
            Color edge = new Color(0.40f, 0.62f, 0.27f, 0);
            const int rings = 5, segments = 38;
            int first = b.VertexCount;
            for (int r = 0; r <= rings; r++)
            {
                float t = Mathf.Max(0.003f, r / (float)rings);
                for (int j = 0; j <= segments; j++)
                {
                    float a = Mathf.Lerp(0.28f, Mathf.PI * 2f - 0.28f, j / (float)segments);
                    float ripple = 1f + 0.025f * Mathf.Sin(a * 7f + seed) + 0.018f * Mathf.Sin(a * 13f);
                    float rad = radius * t * ripple;
                    float y = radius * (0.025f * t + 0.065f * Mathf.Pow(t, 5f));
                    Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    Color c = Color.Lerp(center, edge, t * 0.83f);
                    if (j % 3 == 0) c = Color.Lerp(c, new Color(0.55f, 0.69f, 0.32f, 0), 0.16f * t);
                    c.a = 0;
                    b.AddVertex(d * rad + Vector3.up * y, (Vector3.up - d * (0.22f * Mathf.Pow(t, 4f))).normalized, c);
                }
            }
            for (int r = 0; r < rings; r++)
            for (int j = 0; j < segments; j++)
            {
                int n = first + r * (segments + 1) + j;
                b.AddTriangle(n, n + segments + 1, n + 1);
                b.AddTriangle(n + 1, n + segments + 1, n + segments + 2);
            }
            // Nervures en relief, fines et ramifiées vers le bord du limbe.
            Color vein = new Color(0.54f, 0.68f, 0.32f, 0);
            for (int v = 0; v < 14; v++)
            {
                float a = Mathf.Lerp(0.42f, Mathf.PI * 2f - 0.42f, v / 13f);
                Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                Vector3 side = new Vector3(d.z, 0, -d.x);
                int start = b.VertexCount;
                for (int s = 0; s <= 4; s++)
                {
                    float t = 0.08f + s / 4f * 0.80f;
                    float y = radius * (0.025f * t + 0.065f * Mathf.Pow(t, 5f) + 0.007f);
                    Vector3 p = d * (radius * t) + Vector3.up * y;
                    float w = radius * 0.008f * (1f - t);
                    b.AddVertex(p - side * w, Vector3.up, vein);
                    b.AddVertex(p + side * w, Vector3.up, vein);
                }
                for (int s = 0; s < 4; s++)
                {
                    int n = start + s * 2;
                    b.AddTriangle(n, n + 2, n + 1); b.AddTriangle(n + 1, n + 2, n + 3);
                }
            }
            if (flower)
            {
                for (int layer = 0; layer < 2; layer++)
                {
                    int count = layer == 0 ? 8 : 6;
                    for (int j = 0; j < count; j++)
                    {
                        float a = (j + layer * 0.5f) / count * Mathf.PI * 2f;
                        Vector3 d = new Vector3(Mathf.Cos(a), layer == 0 ? 0.55f : 1.5f, Mathf.Sin(a));
                        Leaf(b, Vector3.up * (0.018f + layer * 0.012f), d,
                            radius * (layer == 0 ? 0.38f : 0.27f), radius * 0.10f, radius * 0.055f,
                            new Color(0.93f, 0.54f, 0.64f), new Color(1f, 0.90f, 0.88f), 0, 5);
                    }
                }
                b.AddBlob(Matrix4x4.TRS(Vector3.up * radius * 0.16f, Quaternion.identity,
                    Vector3.one * radius * 0.075f), 1, 0, 1, seed, false, (d, n) => new Color(0.96f, 0.73f, 0.24f, 0));
            }
            return b.ToMesh("Stony01_Lily_v2");
        }

        public static Mesh Frog(float size)
        {
            var b = new MeshBuilder();
            Color dorsal = new Color(0.27f, 0.53f, 0.20f, 0);
            Color belly = new Color(0.79f, 0.78f, 0.47f, 0);
            Color gold = new Color(0.83f, 0.62f, 0.23f, 0);
            Color dark = new Color(0.075f, 0.10f, 0.055f, 0);
            Color Skin(Vector3 d, Vector3 n)
            {
                float top = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.40f, 0.20f, d.y));
                Color c = Color.Lerp(belly, dorsal, top);
                if (d.y > 0.2f && Mathf.PerlinNoise(d.x * 7f + 4f, d.z * 7f) > 0.63f)
                    c = Color.Lerp(c, dark, 0.57f);
                if (d.y > -0.05f && d.y < 0.25f && Mathf.Abs(d.x) > 0.66f)
                    c = Color.Lerp(c, dark, 0.36f);
                c.a = 0; return c;
            }
            void Blob(Vector3 p, Vector3 scale, Quaternion rot, System.Func<Vector3, Vector3, Color> color, int seed)
            {
                b.AddBlob(Matrix4x4.TRS(p * size, rot, scale * size), 2, 0.025f, 2f, seed, false, color);
            }
            Blob(new Vector3(0, 0.30f, -0.04f), new Vector3(0.48f, 0.29f, 0.60f), Quaternion.Euler(-12, 0, 0), Skin, 1);
            Blob(new Vector3(0, 0.39f, 0.40f), new Vector3(0.43f, 0.23f, 0.32f), Quaternion.identity, Skin, 2);
            for (int s = -1; s <= 1; s += 2)
            {
                Blob(new Vector3(0.20f * s, 0.56f, 0.47f), Vector3.one * 0.12f, Quaternion.identity, (d, n) => gold, 3);
                Blob(new Vector3(0.22f * s, 0.59f, 0.55f), new Vector3(0.068f, 0.066f, 0.055f), Quaternion.identity, (d, n) => dark, 4);
                Blob(new Vector3(0.22f * s, 0.62f, 0.585f), Vector3.one * 0.018f, Quaternion.identity,
                    (d, n) => new Color(0.95f, 0.93f, 0.76f, 0), 5);
                Blob(new Vector3(0.42f * s, 0.17f, -0.24f), new Vector3(0.17f, 0.15f, 0.38f),
                    Quaternion.Euler(0, 25f * s, 0), Skin, 6);
                b.AddTube(new Vector3(0.27f * s, 0.26f, 0.32f) * size,
                    new Vector3(0.34f * s, 0.04f, 0.46f) * size, 0.052f * size, 0.042f * size, 6, dorsal, dorsal);
                for (int toe = -1; toe <= 1; toe++)
                    b.AddTube(new Vector3(0.34f * s, 0.04f, 0.46f) * size,
                        new Vector3((0.34f + toe * 0.055f) * s, 0.018f, 0.55f + (toe == 0 ? 0.025f : 0)) * size,
                        0.021f * size, 0.012f * size, 5, dorsal, gold);
            }
            return b.ToMesh("Stony01_Frog_v2");
        }

        public static Mesh SnailBody(float size)
        {
            var b = new MeshBuilder();
            Color skin = new Color(0.57f, 0.50f, 0.32f, 0);
            Color eye = new Color(0.09f, 0.08f, 0.045f, 0);
            b.AddBlob(Matrix4x4.TRS(new Vector3(0, 0.06f, 0.05f) * size, Quaternion.identity,
                new Vector3(0.12f, 0.07f, 0.42f) * size), 2, 0.03f, 3, 7, false,
                (d, n) => Color.Lerp(skin, new Color(0.75f, 0.66f, 0.43f, 0), Mathf.Clamp01(d.y) * 0.7f));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 basePoint = new Vector3(0.035f * s, 0.10f, 0.37f) * size;
                Vector3 mid = new Vector3(0.065f * s, 0.19f, 0.42f) * size;
                Vector3 end = new Vector3(0.09f * s, 0.27f, 0.49f) * size;
                b.AddTube(basePoint, mid, 0.015f * size, 0.010f * size, 5, skin, skin);
                b.AddTube(mid, end, 0.010f * size, 0.008f * size, 5, skin, skin);
                b.AddBlob(Matrix4x4.TRS(end, Quaternion.identity, Vector3.one * (0.022f * size)),
                    1, 0, 1, 9, false, (d, n) => eye);
            }
            return b.ToMesh("Stony01_SnailBody_v2");
        }

        public static Mesh SnailShell(float size)
        {
            var b = new MeshBuilder();
            Color amber = new Color(0.78f, 0.53f, 0.20f, 0);
            Color dark = new Color(0.31f, 0.15f, 0.055f, 0);
            b.AddBlob(Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.12f, 0.22f, 0.22f) * size),
                3, 0, 1, 11, false, (d, n) =>
                {
                    float r = Mathf.Sqrt(d.y * d.y + d.z * d.z);
                    float a = Mathf.Atan2(d.y, d.z);
                    float band = Mathf.Pow(Mathf.Clamp01(Mathf.Cos(a + 9.2f * Mathf.Log(Mathf.Max(r, 0.04f)))), 8f);
                    return Color.Lerp(amber, dark, band * 0.75f);
                });
            Color ridge = new Color(0.59f, 0.32f, 0.10f, 0);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 previous = Vector3.zero;
                for (int i = 0; i <= 64; i++)
                {
                    float t = i / 64f, a = t * Mathf.PI * 4.2f;
                    float r = 0.055f * Mathf.Exp(Mathf.Log(0.97f / 0.055f) * t);
                    Vector3 p = new Vector3(side * 0.121f * Mathf.Sqrt(1f - r * r),
                        0.221f * r * Mathf.Sin(a), 0.221f * r * Mathf.Cos(a)) * size;
                    if (i > 0) b.AddTube(previous, p, 0.0045f * size, 0.0045f * size, 4, ridge, ridge);
                    previous = p;
                }
            }
            return b.ToMesh("Stony01_SnailShell_v2");
        }

        public static Mesh DragonflyBody(float size)
        {
            var b = new MeshBuilder();
            Color blue = new Color(0.07f, 0.50f, 0.66f, 0);
            Color band = new Color(0.075f, 0.18f, 0.19f, 0);
            Color eye = new Color(0.34f, 0.59f, 0.35f, 0);
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Lerp(-0.90f, 0.05f, i / 9f);
                float z = Mathf.Lerp(-0.90f, 0.05f, (i + 1) / 9f);
                float r = Mathf.Lerp(0.024f, 0.052f, i / 9f);
                b.AddTube(new Vector3(0, 0, a) * size, new Vector3(0, 0, z) * size,
                    r * size, (r + 0.003f) * size, 6, blue, blue);
                b.AddTube(new Vector3(0, 0, z - 0.018f) * size, new Vector3(0, 0, z) * size,
                    (r + 0.004f) * size, (r + 0.004f) * size, 6, band, band);
            }
            b.AddBlob(Matrix4x4.TRS(new Vector3(0, 0, 0.15f) * size, Quaternion.identity,
                new Vector3(0.085f, 0.085f, 0.14f) * size), 2, 0, 1, 12, false, (d, n) => blue);
            b.AddBlob(Matrix4x4.TRS(new Vector3(0, 0.01f, 0.33f) * size, Quaternion.identity,
                new Vector3(0.09f, 0.065f, 0.065f) * size), 1, 0, 1, 13, false, (d, n) => band);
            for (int s = -1; s <= 1; s += 2)
                b.AddBlob(Matrix4x4.TRS(new Vector3(0.065f * s, 0.025f, 0.34f) * size, Quaternion.identity,
                    new Vector3(0.045f, 0.062f, 0.060f) * size), 1, 0, 1, 14, false, (d, n) => eye);
            return b.ToMesh("Stony01_DragonflyBody_v2");
        }

        public static Mesh DragonflyWing(float length, float width)
        {
            var b = new MeshBuilder();
            Color membrane = new Color(0.52f, 0.86f, 0.87f, 0.48f);
            Color vein = new Color(0.17f, 0.40f, 0.37f, 0.94f);
            Vector3 Point(float t, float across)
            {
                float w = width * Mathf.Pow(Mathf.Max(0.005f, Mathf.Sin(t * Mathf.PI)), 0.72f);
                return new Vector3(length * t, length * 0.025f * Mathf.Sin(t * Mathf.PI),
                    -length * 0.11f * t * t + w * across);
            }
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 12f;
                b.AddVertex(Point(t, -1), Vector3.up, membrane);
                b.AddVertex(Point(t, 0), Vector3.up, membrane);
                b.AddVertex(Point(t, 1), Vector3.up, membrane);
            }
            for (int i = 0; i < 12; i++)
            {
                int n = i * 3;
                b.AddTriangle(n, n + 3, n + 1); b.AddTriangle(n + 1, n + 3, n + 4);
                b.AddTriangle(n + 1, n + 4, n + 2); b.AddTriangle(n + 2, n + 4, n + 5);
                b.AddTube(Point(i / 12f, 0), Point((i + 1) / 12f, 0), length * 0.003f, length * 0.003f, 3, vein, vein);
            }
            for (int i = 2; i <= 9; i++)
            for (int s = -1; s <= 1; s += 2)
                b.AddTube(Point(i / 12f, 0), Point((i + 1.1f) / 12f, s),
                    length * 0.0025f, length * 0.0025f, 3, vein, vein);
            return b.ToMesh("Stony01_DragonflyWing_v2");
        }

    }
}
