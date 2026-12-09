using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Forme du niveau Stony 01 « The Green Entrance » : un diorama carré avec une source,
    /// un ruisseau qui serpente et un petit bassin. Toute la géographie du niveau vient d'ici
    /// (terrain, masque de l'eau, placement des plantes, déplacement des poissons).
    /// </summary>
    public static class LoomaTerrainShape
    {
        public const float HalfSize = 13f;      // le diorama fait 26 x 26 unités (1 unité ≈ 1 m)
        public const float WaterLevel = 0f;
        public const float SkirtBottom = -3.2f; // bas des falaises du diorama

        // Tracé du ruisseau, de la source (début) jusqu'au bassin (fin).
        public static readonly Vector2[] StreamPath =
        {
            new Vector2(-8.6f, 9.0f),
            new Vector2(-6.6f, 7.3f),
            new Vector2(-4.6f, 7.5f),
            new Vector2(-2.7f, 5.7f),
            new Vector2(-1.5f, 3.4f),
            new Vector2(-0.3f, 1.6f),
            new Vector2(1.0f, 0.2f),
        };

        public static readonly Vector2 PoolCenter = new Vector2(1.2f, -1.6f);
        public static readonly Vector2 PoolRadii = new Vector2(4.4f, 3.4f);
        public static Vector2 SpringPos => StreamPath[0];

        // Petite cascade à la source : un rebord rocheux derrière la source, l'eau tombe dans le début du ruisseau.
        public static Vector2 FallBackDir => (StreamPath[0] - StreamPath[1]).normalized; // de la source vers le rebord
        public const float FallHeight = 1.3f;
        public static Vector3 FallLip { get { var b = SpringPos + FallBackDir * 0.85f; return new Vector3(b.x, FallHeight, b.y); } }
        public static Vector3 FallFoot { get { var b = SpringPos + FallBackDir * 0.2f; return new Vector3(b.x, WaterLevel, b.y); } }

        // Rectangle couvert par la simulation d'eau (doit englober ruisseau + bassin).
        public static readonly Rect WaterRect = Rect.MinMaxRect(-10.8f, -6.6f, 7.4f, 11.2f);

        static float[] _segLen;
        static float _totalLen;

        public static float Fbm(float x, float z)
        {
            float v = 0f, amp = 0.5f, freq = 1f, norm = 0f;
            for (int i = 0; i < 3; i++)
            {
                v += Mathf.PerlinNoise(x * freq + 17.1f * i, z * freq + 9.3f * i) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2.03f;
            }
            return v / norm;
        }

        static void EnsureLengths()
        {
            if (_segLen != null) return;
            _segLen = new float[StreamPath.Length - 1];
            _totalLen = 0f;
            for (int i = 0; i < _segLen.Length; i++)
            {
                _segLen[i] = Vector2.Distance(StreamPath[i], StreamPath[i + 1]);
                _totalLen += _segLen[i];
            }
        }

        /// <summary>Distance au tracé du ruisseau. t = position le long du tracé (0 = source, 1 = bassin).</summary>
        public static float DistanceToStream(float x, float z, out float t, out Vector2 tangent)
        {
            EnsureLengths();
            var p = new Vector2(x, z);
            float best = float.MaxValue;
            float acc = 0f;
            t = 0f;
            tangent = Vector2.right;
            for (int i = 0; i < _segLen.Length; i++)
            {
                Vector2 a = StreamPath[i], b = StreamPath[i + 1];
                Vector2 ab = b - a;
                float u = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-5f));
                float d = Vector2.Distance(p, a + ab * u);
                if (d < best)
                {
                    best = d;
                    t = (acc + u * _segLen[i]) / _totalLen;
                    tangent = ab.normalized;
                }
                acc += _segLen[i];
            }
            return best;
        }

        public static float PoolDistance01(float x, float z)
        {
            float px = (x - PoolCenter.x) / PoolRadii.x;
            float pz = (z - PoolCenter.y) / PoolRadii.y;
            return Mathf.Sqrt(px * px + pz * pz);
        }

        /// <summary>Hauteur du sol (lit de la rivière compris) en un point.</summary>
        public static float Height(float x, float z)
        {
            float n = Fbm(x * 0.12f + 11.3f, z * 0.12f + 5.7f);
            float h = 0.42f + n * 0.45f;

            // Collines à l'arrière (nord) et sur les côtés : effet de diorama étagé.
            float back = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4f, 13f, z));
            h += back * 1.35f * (0.6f + 0.4f * Fbm(x * 0.25f, z * 0.25f));
            float side = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, 13f, Mathf.Abs(x)));
            h += side * 0.6f;

            float bedNoise = (Fbm(x * 0.6f + 3f, z * 0.6f + 1f) - 0.5f) * 0.18f;

            // Ruisseau
            float dStream = DistanceToStream(x, z, out float t, out _);
            float width = Mathf.Lerp(0.7f, 1.1f, t);
            float streamMask = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(width * 0.55f, width + 0.9f, dStream));
            if (streamMask > 0f)
            {
                float streamBed = -0.42f - 0.08f * Mathf.Sin(t * 12f) + bedNoise;
                h = Mathf.Lerp(h, streamBed, streamMask);
            }

            // Bassin
            float pd = PoolDistance01(x, z);
            float poolMask = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 1.25f, pd));
            if (poolMask > 0f)
            {
                float poolBed = -1.45f * (1f - 0.55f * pd * pd) + bedNoise;
                h = Mathf.Lerp(h, Mathf.Min(h, poolBed), poolMask);
            }

            // Rebord de la cascade : paroi raide derrière la source, sommet à FallHeight
            Vector2 fb = FallBackDir;
            Vector2 rel = new Vector2(x - StreamPath[0].x, z - StreamPath[0].y);
            float along = Vector2.Dot(rel, fb);
            float lateral = Mathf.Abs(rel.x * -fb.y + rel.y * fb.x);
            if (along > 0.3f && along < 3.6f && lateral < 2.6f)
            {
                float wall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.9f, along))
                           * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.6f, 3.6f, along)));
                float sideMask = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.3f, 2.6f, lateral));
                float top = FallHeight + 0.08f + (Fbm(x * 1.3f, z * 1.3f) - 0.5f) * 0.2f;
                h = Mathf.Max(h, Mathf.Lerp(h, top, wall * sideMask));
            }
            return h;
        }

        public static Vector3 Normal(float x, float z, float e = 0.15f)
        {
            float hl = Height(x - e, z), hr = Height(x + e, z);
            float hd = Height(x, z - e), hu = Height(x, z + e);
            return new Vector3(hl - hr, 2f * e, hd - hu).normalized;
        }

        public static float WaterDepth(float x, float z) => WaterLevel - Height(x, z);
        public static bool IsWater(float x, float z, float minDepth = 0.02f) => WaterDepth(x, z) > minDepth;
        public static bool InsideIsland(float x, float z, float margin = 0.3f) =>
            Mathf.Abs(x) < HalfSize - margin && Mathf.Abs(z) < HalfSize - margin;

        /// <summary>Lance un rayon contre le terrain et la surface de l'eau (marche le long du rayon).</summary>
        public static bool Raycast(Ray ray, out Vector3 hit, out bool onWater, float maxDist = 80f)
        {
            hit = Vector3.zero;
            onWater = false;
            const float step = 0.08f;
            // On saute directement à l'altitude max du terrain (≈ 3 m) pour gagner du temps.
            float start = 0f;
            if (ray.origin.y > 3.2f && ray.direction.y < -1e-4f)
                start = (ray.origin.y - 3.2f) / -ray.direction.y;
            Vector3 prev = ray.origin + ray.direction * start;
            for (float d = start + step; d < maxDist + start; d += step)
            {
                Vector3 p = ray.origin + ray.direction * d;
                if (!InsideIsland(p.x, p.z, -0.5f) && p.y < -1f) return false;
                float ground = Height(p.x, p.z);
                float surface = Mathf.Max(ground, WaterLevel);
                if (p.y <= surface)
                {
                    // affinage simple entre prev et p
                    Vector3 a = prev, b = p;
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 m = (a + b) * 0.5f;
                        float s = Mathf.Max(Height(m.x, m.z), WaterLevel);
                        if (m.y <= s) b = m; else a = m;
                    }
                    hit = b;
                    onWater = Height(b.x, b.z) < WaterLevel - 0.02f;
                    if (onWater) hit.y = WaterLevel;
                    return InsideIsland(hit.x, hit.z, 0f);
                }
                prev = p;
            }
            return false;
        }
    }
}
