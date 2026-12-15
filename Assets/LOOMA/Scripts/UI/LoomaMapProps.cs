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
        /// <summary>Oiseaux qui tournent au-dessus des îles, nuages qui dérivent lentement.</summary>
        public static readonly List<(Transform t, Vector3 center, float radius, float speed, float phase)> Birds = new List<(Transform, Vector3, float, float, float)>();
        public static readonly List<(Transform t, Vector3 basePos, Vector3 dir, float phase)> Clouds = new List<(Transform, Vector3, Vector3, float)>();

        public static void Clear() { Blades.Clear(); Boats.Clear(); Birds.Clear(); Clouds.Clear(); }

        static readonly Color Stone = new Color(0.62f, 0.64f, 0.66f, 0f);
        static readonly Color StoneDark = new Color(0.45f, 0.47f, 0.50f, 0f);
        static readonly Color Rune = new Color(0.35f, 0.85f, 1f, 0f);
        static readonly Color CloudWhite = new Color(0.98f, 0.99f, 1f, 0f);
        static readonly Color CloudShade = new Color(0.80f, 0.88f, 0.97f, 0f);

        // ------------------------------------------------------------------ Village d'une île

        /// <summary>
        /// Ajoute un village à l'île de centre <paramref name="p"/> (dessus de l'herbe à p.y + top, mer à seaY).
        /// <paramref name="toCamera"/> : direction horizontale vers la caméra (le ponton et la barque sont placés de ce côté).
        /// </summary>
        public static void AddVillage(MeshBuilder b, Transform parent, Material mat, Vector3 p, float r, float top, float seaY,
                                      int index, string universe, Vector3 toCamera, System.Random rng, bool sky = false)
        {
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);
            Vector3 g = p + Vector3.up * top;
            Vector3 side = Vector3.Cross(Vector3.up, toCamera).normalized;

            // Côté caméra : escalier et ponton de bois qui descendent vers l'eau.
            Vector3 dockDir = (toCamera + side * (index % 2 == 0 ? 0.35f : -0.35f)).normalized;
            if (!sky) AddDock(b, g, dockDir, r, top, seaY);
            else AddWaterfall(b, parent, mat, p, r, top, dockDir, index); // île flottante : le lac déborde en cascade dans le vide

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
                case 1: if (sky) AddTower(b, lm); else AddLighthouse(b, lm); break;
                default: AddGarden(b, lm, -lmA * Mathf.Rad2Deg); break;
            }
            if (index % 3 != 2)
            {
                float gA = lmA + Mathf.PI * 0.55f * (index % 2 == 0 ? -1f : 1f);
                AddGarden(b, g + new Vector3(Mathf.Cos(gA), 0f, Mathf.Sin(gA)) * r * 0.7f, -gA * Mathf.Rad2Deg);
            }

            if (sky) return;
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

        // ------------------------------------------------------------------ Îles flottantes (accueil « bleu ciel », choix d'Elie du 15/12)

        /// <summary>Dessous rocheux d'une île flottante : blocs de roche irréguliers qui pendent sous l'herbe, pointe en bas.</summary>
        public static void AddFloatingRock(MeshBuilder b, Vector3 p, float r, int seed, Color rock)
        {
            Color top = rock, bottom = rock * 0.55f; bottom.a = 0f;
            Color Col(Vector3 d, Vector3 n) { var c = Color.Lerp(bottom, top, Mathf.Clamp01(d.y * 0.5f + 0.7f)); c.a = 0f; return c; }
            b.AddBlob(Matrix4x4.TRS(p + Vector3.down * 0.75f, Quaternion.identity, new Vector3(r * 0.98f, 0.95f, r * 0.98f)), 2, 0.22f, 2.3f, seed, true, Col);
            b.AddBlob(Matrix4x4.TRS(p + Vector3.down * 1.75f, Quaternion.Euler(0f, seed * 37f, 0f), new Vector3(r * 0.62f, 1.1f, r * 0.58f)), 2, 0.28f, 2.8f, seed + 1, true, Col);
            b.AddBlob(Matrix4x4.TRS(p + Vector3.down * 2.7f + new Vector3(0.12f, 0f, -0.08f), Quaternion.identity, new Vector3(r * 0.28f, 0.8f, r * 0.26f)), 1, 0.3f, 3f, seed + 2, true, Col);
            // quelques rochers suspendus sur les côtés
            for (int i = 0; i < 3; i++)
            {
                float a = seed * 1.3f + i * 2.1f;
                var rp = p + new Vector3(Mathf.Cos(a) * r * 0.85f, -1.15f - i * 0.25f, Mathf.Sin(a) * r * 0.85f);
                b.AddBlob(Matrix4x4.TRS(rp, Quaternion.identity, new Vector3(0.28f, 0.42f, 0.26f)), 1, 0.25f, 3f, seed + 5 + i, true, Col);
            }
        }

        /// <summary>Cascade : le lac déborde par le bord de l'île et tombe dans les nuages (bande d'eau, écume, brume).</summary>
        static void AddWaterfall(MeshBuilder b, Transform parent, Material mat, Vector3 p, float r, float top, Vector3 dir, int index)
        {
            var edge = p + dir * (r * 0.97f) + Vector3.up * (top - 0.02f);
            var q = Quaternion.LookRotation(dir, Vector3.up);
            Color w0 = new Color(0.85f, 0.97f, 1f, 0f), w1 = new Color(0.55f, 0.85f, 1f, 0f);
            // ruisseau sur l'herbe, du lac au bord
            var lake = p + new Vector3(0.15f, top + 0.03f, 0.1f);
            var mid = Vector3.Lerp(lake, edge, 0.5f);
            AddBox(b, mid + Vector3.up * 0.005f, new Vector3(0.22f, 0.02f, Vector3.Distance(new Vector3(lake.x, 0, lake.z), new Vector3(edge.x, 0, edge.z))), Quaternion.LookRotation(new Vector3(edge.x - lake.x, 0f, edge.z - lake.z), Vector3.up), w1, w1);
            // chute : plusieurs bandes légèrement décalées pour un rideau d'eau
            float h = 3.4f;
            for (int k = 0; k < 3; k++)
            {
                float off = (k - 1) * 0.07f;
                var c = edge + dir * (0.06f + k * 0.015f) + q * new Vector3(off, 0f, 0f) + Vector3.down * (h * 0.5f);
                AddBox(b, c, new Vector3(0.12f - k * 0.02f, h, 0.03f), q, k == 1 ? w0 : w1, w1);
            }
            // écume au bord et brume en bas (petits nuages)
            b.AddBlob(Matrix4x4.TRS(edge + dir * 0.08f, Quaternion.identity, new Vector3(0.22f, 0.08f, 0.16f)), 1, 0.2f, 3f, index, false, (d, n) => w0);
            AddCloudBlob(b, edge + dir * 0.1f + Vector3.down * (h + 0.1f), 0.55f, index + 40);
        }

        /// <summary>Pont suspendu de planches et de cordes entre deux îles flottantes (il fléchit un peu au milieu).</summary>
        public static void AddRopeBridge(MeshBuilder b, Vector3 from, Vector3 to, float r, float top)
        {
            var flat = new Vector3(to.x - from.x, 0f, to.z - from.z);
            var d = flat.normalized;
            var a = from + d * (r * 0.92f) + Vector3.up * (top - 0.02f);
            var e = to - d * (r * 0.92f) + Vector3.up * (top - 0.02f);
            var side = Vector3.Cross(Vector3.up, d).normalized;
            Color plank = new Color(0.62f, 0.44f, 0.26f, 0f), plankDark = new Color(0.45f, 0.30f, 0.17f, 0f);
            Color rope = new Color(0.82f, 0.72f, 0.52f, 0f);
            float span = Vector3.Distance(a, e), sag = 0.12f + span * 0.03f;
            Vector3 At(float t) => Vector3.Lerp(a, e, t) + Vector3.down * (sag * Mathf.Sin(t * Mathf.PI));
            int planks = Mathf.Max(6, Mathf.RoundToInt(span / 0.17f));
            for (int i = 0; i < planks; i++)
            {
                float t = (i + 0.5f) / planks;
                var tilt = Quaternion.LookRotation(At(Mathf.Min(1f, t + 0.02f)) - At(Mathf.Max(0f, t - 0.02f)), Vector3.up);
                AddBox(b, At(t), new Vector3(0.34f, 0.025f, 0.11f), tilt * Quaternion.Euler(0f, (i % 3 - 1) * 3f, 0f), i % 2 == 0 ? plank : plankDark, plankDark);
            }
            // poteaux aux deux bouts et cordes-garde-corps
            foreach (var end in new[] { a, e })
                for (int s = -1; s <= 1; s += 2)
                    b.AddTube(end + side * (s * 0.17f), end + side * (s * 0.17f) + Vector3.up * 0.26f, 0.025f, 0.022f, 5, plankDark, plank);
            for (int s = -1; s <= 1; s += 2)
            {
                int seg = 10;
                for (int k = 0; k < seg; k++)
                {
                    var p0 = At(k / (float)seg) + side * (s * 0.17f) + Vector3.up * (0.24f - 0.08f * Mathf.Sin(k / (float)seg * Mathf.PI));
                    var p1 = At((k + 1) / (float)seg) + side * (s * 0.17f) + Vector3.up * (0.24f - 0.08f * Mathf.Sin((k + 1) / (float)seg * Mathf.PI));
                    b.AddTube(p0, p1, 0.012f, 0.012f, 4, rope, rope, false);
                }
            }
        }

        /// <summary>Tour de pierre aux runes bleues (remplace le phare sur les îles flottantes).</summary>
        static void AddTower(MeshBuilder b, Vector3 basePos)
        {
            float h = 0.9f;
            b.AddTube(basePos, basePos + Vector3.up * h, 0.18f, 0.15f, 10, StoneDark, Stone, false);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                var cp = basePos + new Vector3(Mathf.Cos(a) * 0.15f, h + 0.05f, Mathf.Sin(a) * 0.15f);
                AddBox(b, cp, new Vector3(0.06f, 0.1f, 0.06f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), Stone, StoneDark);
            }
            for (int i = 0; i < 3; i++)
                AddBox(b, basePos + new Vector3(0f, 0.25f + i * 0.22f, -0.165f), new Vector3(0.05f, 0.09f, 0.012f), Quaternion.identity, Rune, Rune);
            AddHouse(b, basePos + new Vector3(0.24f, 0f, 0.14f), 0.22f, 0.18f, 0.16f, 30f, RoofTerracotta);
        }

        /// <summary>Petit nuage (boules blanches), dans le maillage commun.</summary>
        public static void AddCloudBlob(MeshBuilder b, Vector3 c, float size, int seed)
        {
            var rng = new System.Random(seed);
            int n = 4 + seed % 3;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f + (float)rng.NextDouble();
                float d = size * (0.35f + 0.4f * (float)rng.NextDouble());
                var bp = c + new Vector3(Mathf.Cos(a) * d, (float)rng.NextDouble() * size * 0.25f, Mathf.Sin(a) * d * 0.6f);
                float s = size * (0.45f + 0.3f * (float)rng.NextDouble());
                b.AddBlob(Matrix4x4.TRS(bp, Quaternion.identity, new Vector3(s, s * 0.62f, s * 0.8f)), 1, 0.08f, 2f, seed + i, false,
                          (d0, nrm) => Color.Lerp(CloudShade, CloudWhite, Mathf.Clamp01(d0.y * 0.8f + 0.6f)));
            }
        }

        /// <summary>Nuage qui dérive (objet à part).</summary>
        public static void AddDriftingCloud(Transform parent, Material mat, Vector3 pos, float size, Vector3 dir, int seed)
        {
            var cb = new MeshBuilder();
            AddCloudBlob(cb, Vector3.zero, size, seed);
            var go = Make("Cloud", cb, mat, parent);
            go.transform.position = pos;
            Clouds.Add((go.transform, pos, dir, seed * 0.77f));
        }

        /// <summary>Oiseau stylisé (deux ailes en V) qui tourne en rond au-dessus d'une île.</summary>
        public static void AddBird(Transform parent, Material mat, Vector3 center, float radius, float speed, float phase)
        {
            var bb = new MeshBuilder();
            Color body = new Color(0.98f, 0.98f, 1f, 0f);
            AddBox(bb, Vector3.zero, new Vector3(0.05f, 0.04f, 0.14f), Quaternion.identity, body, body);
            AddBox(bb, new Vector3(-0.1f, 0.03f, 0f), new Vector3(0.18f, 0.01f, 0.07f), Quaternion.Euler(0f, 0f, -20f), body, body);
            AddBox(bb, new Vector3(0.1f, 0.03f, 0f), new Vector3(0.18f, 0.01f, 0.07f), Quaternion.Euler(0f, 0f, 20f), body, body);
            var go = Make("Bird", bb, mat, parent);
            go.transform.position = center;
            Birds.Add((go.transform, center, radius, speed, phase));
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
            for (int i = 0; i < Birds.Count; i++)
            {
                var (tr, c, rad, sp, ph) = Birds[i];
                if (tr == null) continue;
                float a = t * sp + ph;
                tr.position = c + new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(t * 1.7f + ph) * 0.15f, Mathf.Sin(a) * rad);
                tr.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * Mathf.Sign(sp), Vector3.up)
                              * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 9f + ph) * 18f); // battement d'ailes
            }
            for (int i = 0; i < Clouds.Count; i++)
            {
                var (tr, bp, dir, ph) = Clouds[i];
                if (tr == null) continue;
                tr.position = bp + dir * Mathf.Sin(t * 0.05f + ph) * 2.5f + Vector3.up * Mathf.Sin(t * 0.3f + ph) * 0.08f;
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
