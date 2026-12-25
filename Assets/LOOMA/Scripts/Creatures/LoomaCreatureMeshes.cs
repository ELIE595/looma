using UnityEngine;

namespace Looma
{
    /// <summary>Nénuphars et feuilles mortes. Les animaux sont sculptés dans LoomaAnimals.</summary>
    public static class LoomaCreatureMeshes
    {
        static Color A0(Color c) { c.a = 0f; return c; }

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
