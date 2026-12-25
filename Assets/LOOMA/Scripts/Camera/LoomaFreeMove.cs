using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Déplacement libre de la vue immersive (demande d'Elie, 24/12/2026 : « aller où je veux », comme dans GTA).
    /// On marche en suivant le relief, on contourne arbres et maisons, on monte pour voir d'en haut,
    /// on entre dans l'eau et on nage jusqu'au fond, sans changement de mode ni coupure.
    /// Ici, seulement la position ; l'orientation reste au <see cref="LoomaCameraRig"/>.
    /// </summary>
    public class LoomaFreeMove
    {
        const float EyeLand = 1.15f, EyeBed = 0.38f; // hauteur minimale de l'œil au-dessus du sol, au-dessus du fond
        const float WadeDepth = 0.9f;                // à partir de cette profondeur, on peut être sous l'eau
        const float Ceiling = 26f;
        const float Bubble = 0.45f;                  // rayon de la bulle libre autour de l'œil, sous l'eau

        /// <summary>Position de l'œil.</summary>
        public Vector3 Position;
        /// <summary>Faux tant que la vue d'ouverture du niveau n'a pas été quittée.</summary>
        public bool Moved { get; private set; }
        public Vector3 Velocity => _vel;
        public bool Gliding => _glide;
        /// <summary>Obstacles à contourner : x, z, rayon, hauteur du sommet.</summary>
        public readonly List<Vector4> Solids = new List<Vector4>();

        Vector3 _vel, _goal;
        float _y;            // hauteur voulue, que l'œil rejoint en douceur
        bool _glide, _glideEnds;
        float _glideTime;
        /// <summary>Vrai pendant le retour automatique à la vue d'ouverture.</summary>
        public bool GoingHome => _glide && _glideEnds;

        public void Reset() { Moved = false; _glide = false; _vel = Vector3.zero; }

        /// <summary>Se placer sans transition (ouverture, captures).</summary>
        public void Place(Vector3 p, bool moved)
        {
            Position = p; _y = p.y; _vel = Vector3.zero; _glide = false; Moved = moved;
        }

        /// <summary>Élan vers l'avant ou l'arrière (pincer, molette).</summary>
        public void Push(Vector3 velocity)
        {
            Moved = true; _glide = false;
            _vel = Vector3.ClampMagnitude(_vel + velocity, 14f);
        }

        /// <summary>Aller tout seul jusqu'à un point. endsHome : à l'arrivée, la vue d'ouverture est rétablie.</summary>
        public void Glide(Vector3 goal, bool endsHome = false)
        {
            Moved = true; _glide = true; _glideEnds = endsHome; _goal = goal; _glideTime = 0f;
        }

        /// <summary>Hauteur minimale de l'œil : au-dessus du sol, et de moins en moins haut à mesure que l'eau devient profonde.</summary>
        static float Floor(float x, float z)
        {
            float depth = LoomaImmersion.WaterDepthAt(x, z);
            return LoomaImmersion.VistaHeight(x, z) + Mathf.Lerp(EyeLand, EyeBed, Mathf.Clamp01(depth / WadeDepth));
        }

        /// <summary>Hauteur de l'œil quand la bulle qui l'entoure repose sur le fond : près d'une paroi, on reste à distance au lieu de voir à travers.</summary>
        public static float Low(float x, float z)
        {
            float low = Floor(x, z);
            if (LoomaImmersion.WaterDepthAt(x, z) <= WadeDepth * 0.6f) return low;
            low = Mathf.Max(low, LoomaImmersion.VistaHeight(x, z) + Bubble);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 0.25f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                low = Mathf.Max(low, LoomaImmersion.VistaHeight(x + c * 0.28f, z + s * 0.28f) + Bubble * 0.89f);
                low = Mathf.Max(low, LoomaImmersion.VistaHeight(x + c * 0.54f, z + s * 0.54f) + Bubble * 0.49f);
            }
            return low;
        }

        /// <summary>Distance libre devant l'œil sous l'eau, à sa hauteur (3 m au plus).</summary>
        float Open(Vector3 p, float yaw)
        {
            Vector3 d = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            for (float t = 0.5f; t < 3f; t += 0.3f)
            {
                Vector3 q = p + d * t;
                if (LoomaImmersion.VistaHeight(q.x, q.z) > p.y - 0.15f || Gap(q) < -0.05f) return t;
            }
            return 3f;
        }

        /// <summary>Quand on nage vers une paroi, le regard tourne doucement vers l'eau libre (x : lacet, y : tangage, en degrés par seconde).</summary>
        public Vector2 Steer { get; private set; }
        float _steerYaw, _steerTimer;

        void Guide(Vector3 p, bool swims, float yaw, float pitch, float dt)
        {
            if (!swims || p.y > LoomaTerrainShape.WaterLevel - 0.4f || pitch < -40f) { Steer = Vector2.zero; _steerYaw = 0f; _steerTimer = 0f; return; }
            _steerTimer -= dt;
            if (_steerTimer <= 0f)
            {
                _steerTimer = 0.1f;
                float ahead = Open(p, yaw), want = 0f;
                if (ahead < 2.3f)
                {
                    float best = ahead;
                    for (int i = 1; i <= 5; i++)
                        for (int side = -1; side <= 1; side += 2)
                        {
                            // on garde le même côté d'une mesure à l'autre, sinon la vue hésiterait
                            float open = Open(p, yaw + side * i * 32f) - i * 0.12f + (side * _steerYaw > 0f ? 0.6f : 0f);
                            if (open > best + 0.2f) { best = open; want = side; }
                        }
                    want *= Mathf.Lerp(85f, 25f, Mathf.InverseLerp(0.8f, 2.3f, ahead));
                }
                _steerYaw = want;
            }
            // au ras du fond, le regard suit la pente : il montre ce qu'il y a au-dessus, pas seulement le sable
            float up = 0f;
            if (p.y - LoomaImmersion.VistaHeight(p.x, p.z) < 1.2f)
            {
                Vector3 f = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 1.5f;
                float climb = Mathf.Atan2(LoomaImmersion.VistaHeight(p.x + f.x, p.z + f.z) + 0.6f - p.y, 1.5f) * Mathf.Rad2Deg;
                float goal = Mathf.Clamp(4f - climb, -32f, 5f);
                if (pitch > goal) up = -Mathf.Min(45f, (pitch - goal) * 2.5f);
            }
            Steer = Vector2.Lerp(Steer, new Vector2(_steerYaw, up), 1f - Mathf.Exp(-dt * 6f));
        }

        /// <summary>Ce qui porte le marcheur : le sol, ou la surface de l'eau.</summary>
        static float Support(float x, float z)
            => LoomaImmersion.WaterDepthAt(x, z) > 0f ? LoomaTerrainShape.WaterLevel : Mathf.Max(LoomaImmersion.VistaHeight(x, z), -2f);

        public void Step(float dt, Vector2 stick, float rise, float yaw, float pitch)
        {
            if (stick.sqrMagnitude > 0.0004f || Mathf.Abs(rise) > 0.01f) { Moved = true; _glide = false; }
            if (!Moved || dt <= 0f) return;

            Vector3 p = Position;
            float surf = LoomaTerrainShape.WaterLevel, depth = LoomaImmersion.WaterDepthAt(p.x, p.z);
            bool water = depth > WadeDepth * 0.6f, under = water && p.y < surf;
            float support = Support(p.x, p.z), alt = _y - support;

            Vector3 want;
            if (_glide)
            {
                Vector3 to = _goal - p;
                float flat = new Vector2(to.x, to.z).magnitude;
                // on passe d'abord au-dessus des berges, puis on descend ; et on remonte avant de sortir de l'eau
                if (_goal.y < surf && !under && flat > 1.2f) to.y = Mathf.Max(surf + 1.1f, Floor(p.x, p.z)) - p.y;
                if (_glideEnds && !under && flat > 3f) to.y = Mathf.Max(_goal.y, support + Mathf.Min(7f, flat * 0.6f)) - p.y; // retour par-dessus les arbres
                if (_glideEnds && !under && to.y > 1.2f && flat > 3f) { to.x *= 0.12f; to.z *= 0.12f; } // on monte d'abord, sans frôler les feuillages
                want = Vector3.ClampMagnitude(to * 1.7f, under ? 2.6f : Mathf.Lerp(5f, 11f, Mathf.InverseLerp(8f, 30f, to.magnitude)));
                _glideTime += dt;
                if ((flat < 0.03f && Mathf.Abs(to.y) < 0.03f) || _glideTime > 14f)
                {
                    _glide = false;
                    if (_glideEnds) { Reset(); return; }
                }
            }
            else
            {
                float push = Mathf.Min(1f, stick.magnitude);
                Vector2 s = stick.sqrMagnitude > 1f ? stick.normalized : stick;
                Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
                Vector3 ahead = heading * Vector3.forward;
                // sous l'eau on nage où l'on regarde ; au-dessus, regarder l'eau et avancer fait plonger
                bool dive = water && !under && alt < 3.5f && pitch > 15f && s.y > 0.1f;
                if (under || dive) ahead = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
                float speed = under ? 2.2f : Mathf.Lerp(3.8f, 12f, Mathf.InverseLerp(3f, 20f, alt));
                want = (ahead * s.y + heading * Vector3.right * s.x) * (speed * Mathf.Lerp(0.6f, 1f, push));
                want.y += rise * (under ? 1.6f : Mathf.Lerp(2.4f, 8f, Mathf.InverseLerp(2f, 20f, alt)));
            }
            if (!_glide && rise < -0.1f && p.y - support < 2.4f)
            {
                // descendre depuis l'herbe ou le bord : on rejoint l'eau profonde ; contre une pente : on glisse vers le plus profond
                _shoreTimer -= dt;
                if (_shoreTimer <= 0f) { _shoreTimer = 0.15f; _toWater = depth < 0.6f && WaterNear(p, out Vector3 w) ? w : Vector3.zero; }
                if (depth < 0.6f && _toWater != Vector3.zero) want += _toWater * (2.4f * -rise);
                else if (depth > -0.4f)
                {
                    float slide = depth < 1f ? 1f : Mathf.InverseLerp(0.6f, 0.1f, _y - Low(p.x, p.z));
                    const float e = 0.5f;
                    var down = new Vector3(LoomaImmersion.WaterDepthAt(p.x + e, p.z) - LoomaImmersion.WaterDepthAt(p.x - e, p.z), 0f, LoomaImmersion.WaterDepthAt(p.x, p.z + e) - LoomaImmersion.WaterDepthAt(p.x, p.z - e));
                    want += Vector3.ClampMagnitude(down * 3f, 1f) * (1.6f * -rise * slide);
                }
            }
            else _shoreTimer = 0f;
            _vel = Vector3.Lerp(_vel, want, 1f - Mathf.Exp(-dt * (want.sqrMagnitude > _vel.sqrMagnitude ? 6f : 4.5f)));
            if (_vel.sqrMagnitude < 1e-5f) _vel = Vector3.zero;

            Vector3 q = p + new Vector3(_vel.x, 0f, _vel.z) * dt;
            _y += _vel.y * dt;
            q = SlideAround(q, under, dt);
            // la marche suit le relief ; de haut, on survole sans être secoué par les bosses
            if (!under && !_glide) _y += (Support(q.x, q.z) - support) * (1f - Mathf.InverseLerp(4f, 12f, alt));

            float floor = Low(q.x, q.z), climb = 2.6f * dt;
            if (under && floor - _y > climb)
            {
                // pente trop raide pour la gravir d'un coup : on la longe et on s'en écarte
                const float e = 0.12f;
                var up = new Vector3(Low(q.x + e, q.z) - Low(q.x - e, q.z), 0f, Low(q.x, q.z + e) - Low(q.x, q.z - e)) / (2f * e);
                float steep = up.magnitude;
                if (steep > 0.05f)
                {
                    Vector3 n = -up / steep;
                    q += n * Mathf.Min((floor - _y - climb) / steep, Mathf.Max(0.05f, _vel.magnitude * dt * 1.5f));
                    float into = Vector3.Dot(_vel, n);
                    if (into < 0f) _vel -= n * into;
                    q = Around(q, true, 0.34f, 0.05f);
                    floor = Low(q.x, q.z);
                }
            }
            Guide(p, under && !_glide && stick.y > 0.3f, yaw, pitch, dt);
            if (LoomaImmersion.WaterDepthAt(q.x, q.z) > WadeDepth * 0.6f && _y > surf - 0.24f && _y < surf + 0.32f && !_glide)
            {
                // l'œil ne reste pas coupé en deux par la surface : il finit de plonger ou de sortir
                float dir = floor > surf - 0.24f ? 1f : Mathf.Abs(_vel.y) > 0.05f ? Mathf.Sign(_vel.y) : _y > surf ? 1f : -1f;
                _y += dir * 0.9f * dt;
            }
            if (_y < floor) { _y = under ? Mathf.Max(Mathf.Min(floor, _y + climb), LoomaImmersion.VistaHeight(q.x, q.z) + 0.34f) : floor; if (_vel.y < 0f) _vel.y = 0f; }
            if (_y > Ceiling) { _y = Ceiling; if (_vel.y > 0f) _vel.y = 0f; }
            q.y = Mathf.Max(Mathf.Lerp(p.y, _y, 1f - Mathf.Exp(-dt * 9f)), under ? LoomaImmersion.VistaHeight(q.x, q.z) + 0.32f : floor - 0.25f);
            Position = q;
        }

        Vector3 _toWater;
        float _shoreTimer;

        /// <summary>Direction de l'eau profonde la plus proche (moins de 7 m), de préférence sans arbre ni rocher sur le chemin.</summary>
        bool WaterNear(Vector3 p, out Vector3 dir)
        {
            dir = Vector3.zero;
            float best = 99f;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f, cost = 0f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (float r = 0.5f; r <= 7f; r += 0.5f)
                {
                    Vector3 q = p + d * r;
                    cost += Room(q) < 0.4f ? 2.5f : 0.5f;
                    if (LoomaImmersion.WaterDepthAt(q.x, q.z) < 0.6f) continue;
                    if (cost < best) { best = cost; dir = d; }
                    break;
                }
            }
            return best < 99f;
        }

        /// <summary>Place libre autour d'un point sous l'eau (négatif : dans un obstacle).</summary>
        public float Room(Vector3 p)
        {
            float room = 9f;
            foreach (var s in Solids) if (p.y <= s.w) room = Mathf.Min(room, new Vector2(p.x - s.x, p.z - s.y).magnitude - s.z);
            foreach (var b in LoomaWaterBed.Balls) room = Mathf.Min(room, (p - (Vector3)b).magnitude - b.w);
            return room;
        }

        /// <summary>Distance gardée autour d'un gros élément sous l'eau : plus il est gros, plus on le contourne de loin, pour le voir en entier.</summary>
        static float Berth(float radius) => 0.45f + Mathf.Min(0.4f, radius * 0.5f);

        /// <summary>Comme Room, une fois la distance de contournement enlevée.</summary>
        float Gap(Vector3 p)
        {
            float gap = 9f;
            foreach (var s in Solids) if (p.y <= s.w) gap = Mathf.Min(gap, new Vector2(p.x - s.x, p.z - s.y).magnitude - s.z - Berth(s.z));
            foreach (var b in LoomaWaterBed.Balls) gap = Mathf.Min(gap, (p - (Vector3)b).magnitude - b.w - 0.5f);
            return gap;
        }

        Vector3 SlideAround(Vector3 q, bool under, float dt)
        {
            float most = Mathf.Max(0.12f, _vel.magnitude * dt * 1.2f);
            if (!under) return Bounded(Around(q, false, 0.4f, most));
            // d'abord au large des gros éléments, en douceur ; puis jamais à moins de 0,34 m, même coincé entre deux
            q = Around(q, true, -1f, Mathf.Max(0.05f, _vel.magnitude * dt * 1.2f));
            for (int i = 0; i < 4; i++) q = Around(q, true, 0.34f, 0.04f);
            return Bounded(q);
        }

        /// <summary>Écarte l'œil des obstacles. margin négatif : distance de contournement propre à chaque élément.</summary>
        Vector3 Around(Vector3 q, bool under, float margin, float most)
        {
            if (under)
                foreach (var b in LoomaWaterBed.Balls)
                {
                    Vector3 o = q - (Vector3)b;
                    float r = b.w + (margin < 0f ? 0.5f : margin), d = o.magnitude;
                    if (d >= r || d < 1e-3f) continue;
                    Vector3 n = o / d, push = n * Mathf.Min(r - d, most);
                    q += push; _y += push.y;
                    float into = Vector3.Dot(_vel, n);
                    if (into < 0f) _vel -= n * into;
                }
            foreach (var s in Solids)
            {
                if (q.y > s.w) continue;
                float dx = q.x - s.x, dz = q.z - s.y, r = s.z + (margin < 0f ? Berth(s.z) : margin), d2 = dx * dx + dz * dz;
                if (d2 >= r * r) continue;
                float d = Mathf.Sqrt(d2);
                Vector3 n = d > 1e-3f ? new Vector3(dx / d, 0f, dz / d) : Vector3.back;
                // on ressort en douceur plutôt que d'un coup (départ déjà dans un feuillage)
                q += n * Mathf.Min(r - d, most);
                float into = Vector3.Dot(_vel, n);
                if (into < 0f) _vel -= n * into;
            }
            return q;
        }

        Vector3 Bounded(Vector3 q)
        {
            float bound = LoomaImmersion.WalkRadius, far = Mathf.Sqrt(q.x * q.x + q.z * q.z);
            if (far > bound)
            {
                Vector3 n = new Vector3(q.x / far, 0f, q.z / far);
                q.x = n.x * bound; q.z = n.z * bound;
                float outward = Vector3.Dot(_vel, n);
                if (outward > 0f) _vel -= n * outward;
            }
            return q;
        }
    }
}
