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
