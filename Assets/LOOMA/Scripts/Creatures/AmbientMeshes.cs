using UnityEngine;

namespace Looma
{
    /// <summary>Points lumineux (lucioles, pollen, krill) et tas de feuilles. Les animaux sont sculptés dans LoomaAnimals.</summary>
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

        /// <summary>Moucheron : thorax, abdomen, tête et deux ailes pâles, une centaine de triangles.</summary>
        public static Mesh Gnat(float size)
        {
            var mb = new MeshBuilder();
            void Part(Vector3 p, Vector3 r, Vector3 turn, Color c) => mb.AddBlob(Matrix4x4.TRS(p * size, Quaternion.Euler(turn), r * size), 0, 0f, 1f, 1, false, (d, n) => A0(c));
            Color dark = new Color(0.20f, 0.17f, 0.14f), pale = new Color(0.72f, 0.74f, 0.74f);
            Part(Vector3.zero, new Vector3(0.26f, 0.28f, 0.34f), Vector3.zero, dark);
            Part(new Vector3(0f, -0.08f, -0.55f), new Vector3(0.15f, 0.15f, 0.50f), new Vector3(-12f, 0f, 0f), new Color(0.34f, 0.28f, 0.20f));
            Part(new Vector3(0f, -0.04f, 0.38f), new Vector3(0.17f, 0.17f, 0.15f), Vector3.zero, dark);
            for (int s = -1; s <= 1; s += 2) Part(new Vector3(s * 0.45f, 0.26f, -0.25f), new Vector3(0.50f, 0.02f, 0.20f), new Vector3(0f, s * 35f, s * 18f), pale);
            return mb.ToMesh("AMB_Gnat");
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
    }
}
