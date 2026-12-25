using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Looma
{
    /// <summary>
    /// Petit générateur de maillages procéduraux (rochers, troncs, herbes, feuilles...).
    /// Convention : l'alpha de la couleur de sommet = poids du vent (0 = fixe, 1 = bouge beaucoup).
    /// Ces maillages sont des placeholders de prototype, en attendant les modèles Blender / artiste 3D.
    /// </summary>
    public class MeshBuilder
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<int> Triangles = new List<int>();

        public int VertexCount => Vertices.Count;

        public int AddVertex(Vector3 p, Vector3 n, Color c)
        {
            Vertices.Add(p);
            Normals.Add(n);
            Colors.Add(c);
            return Vertices.Count - 1;
        }

        public void AddTriangle(int a, int b, int c)
        {
            Triangles.Add(a);
            Triangles.Add(b);
            Triangles.Add(c);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.indexFormat = Vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(Vertices);
            mesh.SetNormals(Normals);
            // Les couleurs sont écrites en sRGB : en espace linéaire (URP par défaut), on les convertit.
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
            {
                var lin = new List<Color>(Colors.Count);
                foreach (var c in Colors) lin.Add(c.linear);
                mesh.SetColors(lin);
            }
            else mesh.SetColors(Colors);
            mesh.SetTriangles(Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ------------------------------------------------------------------ Icosphère

        static readonly Dictionary<int, (List<Vector3> v, List<int> t)> IcoCache = new Dictionary<int, (List<Vector3>, List<int>)>();

        internal static (List<Vector3> v, List<int> t) GetIco(int subdiv)
        {
            if (IcoCache.TryGetValue(subdiv, out var cached)) return cached;
            float p = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var v = new List<Vector3>
            {
                new Vector3(-1, p, 0), new Vector3(1, p, 0), new Vector3(-1, -p, 0), new Vector3(1, -p, 0),
                new Vector3(0, -1, p), new Vector3(0, 1, p), new Vector3(0, -1, -p), new Vector3(0, 1, -p),
                new Vector3(p, 0, -1), new Vector3(p, 0, 1), new Vector3(-p, 0, -1), new Vector3(-p, 0, 1),
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var t = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            for (int s = 0; s < subdiv; s++)
            {
                var mid = new Dictionary<long, int>();
                var nt = new List<int>(t.Count * 4);
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (mid.TryGetValue(key, out int idx)) return idx;
                    v.Add(((v[a] + v[b]) * 0.5f).normalized);
                    mid[key] = v.Count - 1;
                    return v.Count - 1;
                }
                for (int i = 0; i < t.Count; i += 3)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    nt.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                t = nt;
            }
            IcoCache[subdiv] = (v, t);
            return (v, t);
        }

        /// <summary>
        /// Sphère déformée (rocher, boule de feuillage, corps d'animal...).
        /// colorFn reçoit (direction locale unitaire, normale monde) et renvoie la couleur (alpha = vent).
        /// </summary>
        public void AddBlob(Matrix4x4 m, int subdiv, float noiseAmp, float noiseFreq, int seed, bool flat,
            Func<Vector3, Vector3, Color> colorFn)
        {
            var (bv, bt) = GetIco(subdiv);
            var local = new Vector3[bv.Count];
            float ox = seed * 13.37f, oz = seed * 7.91f;
            for (int i = 0; i < bv.Count; i++)
            {
                Vector3 d = bv[i];
                float n = 0f;
                if (noiseAmp > 0f)
                {
                    n = Mathf.PerlinNoise(d.x * noiseFreq + ox, d.y * noiseFreq + oz) +
                        Mathf.PerlinNoise(d.z * noiseFreq + oz, d.x * noiseFreq + ox) - 1f;
                }
                local[i] = d * (1f + n * noiseAmp);
            }
            var world = new Vector3[local.Length];
            for (int i = 0; i < local.Length; i++) world[i] = m.MultiplyPoint3x4(local[i]);

            if (flat)
            {
                for (int i = 0; i < bt.Count; i += 3)
                {
                    int a = bt[i], b = bt[i + 1], c = bt[i + 2];
                    Vector3 fn = Vector3.Cross(world[b] - world[a], world[c] - world[a]).normalized;
                    Vector3 centerDir = ((bv[a] + bv[b] + bv[c]) / 3f).normalized;
                    Color col = colorFn(centerDir, fn);
                    int ia = AddVertex(world[a], fn, col);
                    int ib = AddVertex(world[b], fn, col);
                    int ic = AddVertex(world[c], fn, col);
                    AddTriangle(ia, ib, ic);
                }
            }
            else
            {
                var normals = new Vector3[world.Length];
                for (int i = 0; i < bt.Count; i += 3)
                {
                    int a = bt[i], b = bt[i + 1], c = bt[i + 2];
                    Vector3 fn = Vector3.Cross(world[b] - world[a], world[c] - world[a]);
                    normals[a] += fn; normals[b] += fn; normals[c] += fn;
                }
                int baseIdx = Vertices.Count;
                for (int i = 0; i < world.Length; i++)
                {
                    Vector3 n = normals[i].normalized;
                    AddVertex(world[i], n, colorFn(bv[i], n));
                }
                for (int i = 0; i < bt.Count; i += 3)
                    AddTriangle(baseIdx + bt[i], baseIdx + bt[i + 1], baseIdx + bt[i + 2]);
            }
        }

        // ------------------------------------------------------------------ Cylindre effilé

        public void AddTube(Vector3 a, Vector3 b, float ra, float rb, int segments, Color ca, Color cb, bool capTop = false)
        {
            Vector3 axis = (b - a).normalized;
            Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 side2 = Vector3.Cross(axis, side);
            int start = Vertices.Count;
            for (int i = 0; i <= segments; i++)
            {
                float ang = i / (float)segments * Mathf.PI * 2f;
                Vector3 dir = side * Mathf.Cos(ang) + side2 * Mathf.Sin(ang);
                AddVertex(a + dir * ra, dir, ca);
                AddVertex(b + dir * rb, dir, cb);
            }
            for (int i = 0; i < segments; i++)
            {
                int i0 = start + i * 2, i1 = i0 + 1, i2 = i0 + 2, i3 = i0 + 3;
                AddTriangle(i0, i1, i2);
                AddTriangle(i2, i1, i3);
            }
            if (capTop)
            {
                int c = AddVertex(b, axis, cb);
                int ring = Vertices.Count;
                for (int i = 0; i <= segments; i++)
                {
                    float ang = i / (float)segments * Mathf.PI * 2f;
                    Vector3 dir = side * Mathf.Cos(ang) + side2 * Mathf.Sin(ang);
                    AddVertex(b + dir * rb, axis, cb);
                }
                for (int i = 0; i < segments; i++) AddTriangle(c, ring + i + 1, ring + i);
            }
        }

        // ------------------------------------------------------------------ Brins et feuilles

        /// <summary>
        /// Brin courbé (herbe, roseau, feuille de fougère). widthProfile(t) donne la largeur relative le long du brin.
        /// Le shader dessine les deux faces (Cull Off) pour la végétation.
        /// </summary>
        public void AddBlade(Vector3 basePos, Vector3 up, Vector3 bend, float length, float width, int segments,
            Color baseColor, Color tipColor, float swayTip, Func<float, float> widthProfile)
        {
            up = up.normalized;
            Vector3 side = Vector3.Cross(up, bend.sqrMagnitude > 1e-4f ? bend.normalized : Vector3.forward);
            if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
            side.Normalize();
            int start = Vertices.Count;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 c = basePos + up * (length * t) + bend * (length * t * t);
                Vector3 tangent = (up * length + bend * (2f * length * t)).normalized;
                Vector3 n = Vector3.Cross(side, tangent).normalized;
                n = Vector3.Lerp(n, Vector3.up, 0.55f).normalized; // éclairage plus doux, style « peint »
                float w = width * widthProfile(t) * 0.5f;
                Color col = Color.Lerp(baseColor, tipColor, t);
                col.a = swayTip * Mathf.Pow(t, 1.5f);
                AddVertex(c - side * w, n, col);
                AddVertex(c + side * w, n, col);
            }
            for (int i = 0; i < segments; i++)
            {
                int i0 = start + i * 2;
                AddTriangle(i0, i0 + 2, i0 + 1);
                AddTriangle(i0 + 1, i0 + 2, i0 + 3);
            }
        }

        public static float GrassProfile(float t) => Mathf.Pow(1f - t, 0.8f) + 0.02f;
        public static float LeafProfile(float t) => Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 0.95f + 0.03f)), 0.7f);

        // ------------------------------------------------------------------ Disques

        /// <summary>Disque légèrement bombé, avec une encoche optionnelle (nénuphar).</summary>
        public void AddDisc(Matrix4x4 m, float radius, int segments, float notchAngle, float cup, Color center, Color edge, float sway)
        {
            Vector3 up = m.MultiplyVector(Vector3.up).normalized;
            center.a = 0f;
            int c = AddVertex(m.MultiplyPoint3x4(new Vector3(0f, cup, 0f)), up, center);
            int start = Vertices.Count;
            float a0 = notchAngle * 0.5f, a1 = Mathf.PI * 2f - notchAngle * 0.5f;
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)segments);
                var p = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                Color e = edge; e.a = sway;
                AddVertex(m.MultiplyPoint3x4(p), up, e);
            }
            if (notchAngle > 0f)
            {
                for (int i = 0; i < segments; i++) AddTriangle(c, start + i + 1, start + i);
            }
            else
            {
                for (int i = 0; i < segments; i++) AddTriangle(c, start + i + 1, start + i);
            }
        }

        /// <summary>Anneau plat (indicateur d'appui long).</summary>
        public void AddRing(float inner, float outer, int segments, Color color)
        {
            int start = Vertices.Count;
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Color ci = color; ci.a = 0f;
                AddVertex(d * inner, Vector3.up, ci);
                AddVertex(d * outer, Vector3.up, color);
            }
            for (int i = 0; i < segments; i++)
            {
                int i0 = start + i * 2;
                AddTriangle(i0, i0 + 1, i0 + 2);
                AddTriangle(i0 + 2, i0 + 1, i0 + 3);
            }
        }
    }
}
