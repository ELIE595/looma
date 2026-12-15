using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Petits villages des îles de la carte du monde (demande d'Elie du 14/12/2026 : « des îles miniatures vivantes »).
    /// Maisons aux toits chauds, moulin, phare, ponton et escalier de bois, potager, barques sur l'eau.
    /// Formes simples construites par code (concept_review), dans l'attente des vrais modèles Blender.
    /// Les éléments qui bougent (ailes du moulin, barques) sont des objets à part, animés par <see cref="Animate"/>.
    /// </summary>
    public static class LoomaMapProps
    {
        // Couleurs (alpha 0 = pas de vent dans le shader LOOMA)
        static readonly Color Wall = new Color(0.95f, 0.90f, 0.80f, 0f);
        static readonly Color WallShade = new Color(0.86f, 0.80f, 0.70f, 0f);
        static readonly Color RoofTerracotta = new Color(0.80f, 0.40f, 0.25f, 0f);
        static readonly Color RoofThatch = new Color(0.85f, 0.65f, 0.35f, 0f);
        static readonly Color Wood = new Color(0.55f, 0.36f, 0.22f, 0f);
        static readonly Color WoodDark = new Color(0.40f, 0.26f, 0.16f, 0f);
        static readonly Color Soil = new Color(0.45f, 0.32f, 0.20f, 0f);
        static readonly Color Crop = new Color(0.35f, 0.62f, 0.25f, 0f);
        static readonly Color White = new Color(0.96f, 0.96f, 0.93f, 0f);
        static readonly Color Red = new Color(0.78f, 0.25f, 0.20f, 0f);
        static readonly Color Sail = new Color(0.98f, 0.95f, 0.88f, 0f);

        /// <summary>Objets animés : ailes de moulin (rotation) et barques (balancement).</summary>
        public static readonly List<Transform> Blades = new List<Transform>();
        public static readonly List<(Transform t, Vector3 basePos, float phase)> Boats = new List<(Transform, Vector3, float)>();

        public static void Clear() { Blades.Clear(); Boats.Clear(); }

        // ------------------------------------------------------------------ Village d'une île

        /// <summary>
        /// Ajoute un village à l'île de centre <paramref name="p"/> (dessus de l'herbe à p.y + top, mer à seaY).
        /// <paramref name="toCamera"/> : direction horizontale vers la caméra (le ponton et la barque sont placés de ce côté).
        /// </summary>
        public static void AddVillage(MeshBuilder b, Transform parent, Material mat, Vector3 p, float r, float top, float seaY,
                                      int index, string universe, Vector3 toCamera, System.Random rng)
        {
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);
            Vector3 g = p + Vector3.up * top;
            Vector3 side = Vector3.Cross(Vector3.up, toCamera).normalized;

            // Côté caméra : escalier et ponton de bois qui descendent vers l'eau.
            Vector3 dockDir = (toCamera + side * (index % 2 == 0 ? 0.35f : -0.35f)).normalized;
            AddDock(b, g, dockDir, r, top, seaY);

            // Maisons sur l'arrière et les côtés (le lac est au centre, la caméra voit les façades).
            int houses = 2 + index % 2;
            float baseAng = Mathf.Atan2(-toCamera.z, -toCamera.x);
            for (int h = 0; h < houses; h++)
            {
                float a = baseAng + (h - (houses - 1) * 0.5f) * 0.95f + R(-0.12f, 0.12f);
                float d = r * R(0.62f, 0.74f);
                var hp = g + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * d;
                float yaw = -a * Mathf.Rad2Deg + 90f + R(-12f, 12f);
                bool thatch = (index + h) % 3 == 0;
                AddHouse(b, hp, R(0.30f, 0.38f), R(0.24f, 0.30f), R(0.20f, 0.26f), yaw, thatch ? RoofThatch : RoofTerracotta);
            }

            // Un repère par île : phare, moulin ou potager.
            float lmA = baseAng + Mathf.PI * 0.5f * (index % 2 == 0 ? 1f : -1f) + R(-0.2f, 0.2f);
            var lm = g + new Vector3(Mathf.Cos(lmA), 0f, Mathf.Sin(lmA)) * r * 0.66f;
            switch (index % 3)
            {
                case 0: AddWindmill(b, parent, mat, lm, toCamera); break;
                case 1: AddLighthouse(b, lm); break;
                default: AddGarden(b, lm, -lmA * Mathf.Rad2Deg); break;
            }
            if (index % 3 != 2)
            {
                float gA = lmA + Mathf.PI * 0.55f * (index % 2 == 0 ? -1f : 1f);
                AddGarden(b, g + new Vector3(Mathf.Cos(gA), 0f, Mathf.Sin(gA)) * r * 0.7f, -gA * Mathf.Rad2Deg);
            }

            // Barque près du ponton (et une deuxième, voile blanche, sur les îles paires).
            var boatPos = g + dockDir * (r * 1.55f) + side * 0.35f;
            boatPos.y = seaY + 0.03f;
            AddBoat(parent, mat, boatPos, Mathf.Atan2(dockDir.x, dockDir.z) * Mathf.Rad2Deg + 70f, false, index);
            if (index % 2 == 0)
            {
                var sp = g - side * (r * 1.7f) + toCamera * 0.4f;
                sp.y = seaY + 0.03f;
                AddBoat(parent, mat, sp, R(0f, 360f), true, index + 7);
            }
        }

        // ------------------------------------------------------------------ Éléments

        static void AddHouse(MeshBuilder b, Vector3 basePos, float w, float d, float h, float yaw, Color roof)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            AddBox(b, basePos + Vector3.up * h * 0.5f, new Vector3(w, h, d), q, Wall, WallShade);
            AddGable(b, basePos + Vector3.up * h, w * 1.18f, d * 1.22f, h * 0.75f, q, roof);
            // porte et cheminée
            AddBox(b, basePos + q * new Vector3(0f, h * 0.3f, -d * 0.5f - 0.005f), new Vector3(w * 0.22f, h * 0.6f, 0.01f), q, WoodDark, WoodDark);
            AddBox(b, basePos + q * new Vector3(w * 0.28f, h * 1.45f, d * 0.15f), new Vector3(0.05f, 0.16f, 0.05f), q, WallShade * 0.8f, WallShade * 0.8f);
        }

        static void AddLighthouse(MeshBuilder b, Vector3 basePos)
        {
            float h = 0.95f;
            for (int i = 0; i < 4; i++)
            {
                float y0 = h * i / 4f, y1 = h * (i + 1) / 4f;
                Color c = i % 2 == 0 ? White : Red;
                b.AddTube(basePos + Vector3.up * y0, basePos + Vector3.up * y1, Mathf.Lerp(0.15f, 0.10f, i / 4f), Mathf.Lerp(0.15f, 0.10f, (i + 1) / 4f), 10, c, c);
            }
            var lamp = new Color(1f, 0.92f, 0.6f, 0f);
            b.AddTube(basePos + Vector3.up * h, basePos + Vector3.up * (h + 0.12f), 0.09f, 0.09f, 10, lamp, lamp);
            b.AddTube(basePos + Vector3.up * (h + 0.12f), basePos + Vector3.up * (h + 0.26f), 0.13f, 0.01f, 10, Red, Red);
            // petite maison du gardien
            AddHouse(b, basePos + new Vector3(0.2f, 0f, 0.12f), 0.22f, 0.18f, 0.16f, 30f, RoofTerracotta);
        }

        static void AddWindmill(MeshBuilder b, Transform parent, Material mat, Vector3 basePos, Vector3 toCamera)
        {
            float h = 0.62f;
            b.AddTube(basePos, basePos + Vector3.up * h, 0.17f, 0.11f, 10, WallShade, Wall);
            b.AddTube(basePos + Vector3.up * h, basePos + Vector3.up * (h + 0.2f), 0.14f, 0.01f, 10, RoofThatch, RoofThatch);
            // ailes : objet à part qui tourne, tourné vers la caméra
            var bl = new MeshBuilder();
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0f, 0f, i * 90f);
                AddBox(bl, q * new Vector3(0f, 0.22f, 0f), new Vector3(0.025f, 0.44f, 0.015f), q, Wood, Wood);
                AddBox(bl, q * new Vector3(0.05f, 0.26f, 0f), new Vector3(0.08f, 0.3f, 0.008f), q, Sail, Sail);
            }
            AddBox(bl, Vector3.zero, new Vector3(0.05f, 0.05f, 0.05f), Quaternion.identity, WoodDark, WoodDark);
            var go = Make("WindmillBlades", bl, mat, parent);
            go.transform.position = basePos + Vector3.up * (h - 0.04f) + toCamera.normalized * 0.16f;
            go.transform.rotation = Quaternion.LookRotation(-toCamera.normalized, Vector3.up);
            Blades.Add(go.transform);
        }

        static void AddGarden(MeshBuilder b, Vector3 c, float yaw)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            AddBox(b, c + Vector3.up * 0.012f, new Vector3(0.42f, 0.025f, 0.3f), q, Soil, Soil);
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 3; j++)
                {
                    var lp = c + q * new Vector3(-0.15f + i * 0.1f, 0.045f, -0.09f + j * 0.09f);
                    AddBox(b, lp, new Vector3(0.06f, 0.05f, 0.06f), q * Quaternion.Euler(0f, 45f, 0f), Crop, Crop * 1.1f);
                }
            // petite barrière
            for (int i = 0; i < 5; i++)
                b.AddTube(c + q * new Vector3(-0.23f + i * 0.115f, 0f, -0.18f), c + q * new Vector3(-0.23f + i * 0.115f, 0.08f, -0.18f), 0.008f, 0.008f, 4, Wood, Wood);
            AddBox(b, c + q * new Vector3(0f, 0.06f, -0.18f), new Vector3(0.48f, 0.012f, 0.012f), q, Wood, Wood);
        }

        static void AddDock(MeshBuilder b, Vector3 g, Vector3 dir, float r, float top, float seaY)
        {
            var q = Quaternion.LookRotation(dir, Vector3.up);
            float deckY = seaY + 0.1f - g.y; // relatif au dessus de l'herbe
            // escalier : du bord de l'herbe jusqu'au ponton
            int steps = 6;
            for (int s = 0; s < steps; s++)
            {
                float t = (s + 0.5f) / steps;
                var sp = g + dir * Mathf.Lerp(r * 0.82f, r * 1.12f, t) + Vector3.up * Mathf.Lerp(-0.02f, deckY + 0.02f, t);
                AddBox(b, sp, new Vector3(0.22f, 0.035f, 0.07f), q, Wood, WoodDark);
            }
            // ponton
            float d0 = r * 1.12f, d1 = r * 1.6f;
            for (int s = 0; s < 6; s++)
            {
                float dd = Mathf.Lerp(d0, d1, (s + 0.5f) / 6f);
                AddBox(b, g + dir * dd + Vector3.up * deckY, new Vector3(0.26f, 0.03f, (d1 - d0) / 6f * 0.9f), q, s % 2 == 0 ? Wood : Wood * 0.92f, WoodDark);
            }
            foreach (float sx in new[] { -0.12f, 0.12f })
                foreach (float dd in new[] { d0 + 0.05f, d1 - 0.03f })
                {
                    var pp = g + dir * dd + q * new Vector3(sx, 0f, 0f);
                    b.AddTube(pp + Vector3.up * (deckY - 0.35f), pp + Vector3.up * (deckY + 0.08f), 0.02f, 0.02f, 5, WoodDark, Wood);
                }
        }

        static void AddBoat(Transform parent, Material mat, Vector3 pos, float yaw, bool sail, int seed)
        {
            var bb = new MeshBuilder();
            AddBox(bb, new Vector3(0f, 0.03f, 0f), new Vector3(0.14f, 0.06f, 0.36f), Quaternion.identity, Wood, WoodDark);
            AddBox(bb, new Vector3(0f, 0.035f, 0.2f), new Vector3(0.08f, 0.05f, 0.06f), Quaternion.Euler(0f, 45f, 0f), Wood, WoodDark);
            AddBox(bb, new Vector3(0f, 0.065f, 0f), new Vector3(0.1f, 0.01f, 0.06f), Quaternion.identity, WoodDark, WoodDark);
            if (sail)
            {
                bb.AddTube(new Vector3(0f, 0.05f, 0.02f), new Vector3(0f, 0.42f, 0.02f), 0.01f, 0.008f, 4, WoodDark, WoodDark);
                int a = bb.AddVertex(new Vector3(0f, 0.4f, 0.03f), Vector3.right, Sail);
                int c = bb.AddVertex(new Vector3(0f, 0.08f, 0.03f), Vector3.right, Sail);
                int d = bb.AddVertex(new Vector3(0f, 0.08f, -0.16f), Vector3.right, Sail);
                bb.AddTriangle(a, c, d); bb.AddTriangle(a, d, c);
            }
            var go = Make("Boat", bb, mat, parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Boats.Add((go.transform, pos, seed * 1.7f));
        }

        // ------------------------------------------------------------------ Animation (appelée par LoomaApp.Update)

        public static void Animate(float t)
        {
            for (int i = 0; i < Blades.Count; i++)
                if (Blades[i] != null) Blades[i].Rotate(0f, 0f, -40f * Time.unscaledDeltaTime, Space.Self);
            for (int i = 0; i < Boats.Count; i++)
            {
                var (tr, bp, ph) = Boats[i];
                if (tr == null) continue;
                tr.position = bp + new Vector3(Mathf.Sin(t * 0.25f + ph) * 0.06f, Mathf.Sin(t * 1.6f + ph) * 0.018f, 0f);
                var e = tr.eulerAngles;
                tr.rotation = Quaternion.Euler(Mathf.Sin(t * 1.3f + ph) * 4f, e.y, Mathf.Sin(t * 1.1f + ph * 2f) * 5f);
            }
        }

        // ------------------------------------------------------------------ Primitives

        static GameObject Make(string name, MeshBuilder b, Material mat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh(name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Pavé centré en <paramref name="c"/>, faces plates ; le dessus prend la couleur claire.</summary>
        public static void AddBox(MeshBuilder b, Vector3 c, Vector3 size, Quaternion q, Color light, Color shade)
        {
            Vector3 h = size * 0.5f;
            Quad(b, c, q, Vector3.up, Vector3.right, Vector3.forward, h.y, h.x, h.z, light);
            Quad(b, c, q, Vector3.down, Vector3.right, Vector3.back, h.y, h.x, h.z, shade * 0.8f);
            Quad(b, c, q, Vector3.forward, Vector3.left, Vector3.up, h.z, h.x, h.y, light);
            Quad(b, c, q, Vector3.back, Vector3.right, Vector3.up, h.z, h.x, h.y, shade);
            Quad(b, c, q, Vector3.right, Vector3.forward, Vector3.up, h.x, h.z, h.y, shade);
            Quad(b, c, q, Vector3.left, Vector3.back, Vector3.up, h.x, h.z, h.y, light);
        }

        static void Quad(MeshBuilder b, Vector3 c, Quaternion q, Vector3 n, Vector3 u, Vector3 v, float dn, float du, float dv, Color col)
        {
            Vector3 N = q * n, U = q * u * du, V = q * v * dv, C = c + N * dn;
            int i0 = b.AddVertex(C - U - V, N, col), i1 = b.AddVertex(C + U - V, N, col);
            int i2 = b.AddVertex(C + U + V, N, col), i3 = b.AddVertex(C - U + V, N, col);
            b.AddTriangle(i0, i2, i1); b.AddTriangle(i0, i3, i2);
        }

        /// <summary>Toit à deux pans (faîtage le long de l'axe x local), posé sur <paramref name="baseC"/>.</summary>
        static void AddGable(MeshBuilder b, Vector3 baseC, float w, float d, float rh, Quaternion q, Color roof)
        {
            Vector3 X = q * Vector3.right * (w * 0.5f), Z = q * Vector3.forward * (d * 0.5f), Y = Vector3.up * rh;
            Vector3 l0 = baseC - X - Z, r0 = baseC + X - Z, l1 = baseC - X + Z, r1 = baseC + X + Z, lt = baseC - X + Y, rt = baseC + X + Y;
            Color dark = roof * 0.82f; dark.a = 0f;
            Face(b, l0, r0, rt, lt, roof);       // pan avant
            Face(b, r1, l1, lt, rt, dark);       // pan arrière
            Tri(b, l1, l0, lt, Wall);            // pignons
            Tri(b, r0, r1, rt, WallShade);
        }

        static void Face(MeshBuilder b, Vector3 a, Vector3 c, Vector3 d, Vector3 e, Color col)
        {
            Vector3 n = Vector3.Cross(c - a, e - a).normalized;
            if (n.y < 0f) n = -n;
            int i0 = b.AddVertex(a, n, col), i1 = b.AddVertex(c, n, col), i2 = b.AddVertex(d, n, col), i3 = b.AddVertex(e, n, col);
            b.AddTriangle(i0, i1, i2); b.AddTriangle(i0, i2, i3);
        }

        static void Tri(MeshBuilder b, Vector3 a, Vector3 c, Vector3 d, Color col)
        {
            Vector3 n = Vector3.Cross(c - a, d - a).normalized;
            int i0 = b.AddVertex(a, n, col), i1 = b.AddVertex(c, n, col), i2 = b.AddVertex(d, n, col);
            b.AddTriangle(i0, i1, i2);
        }
    }
}
