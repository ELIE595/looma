using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Objet flottant : feuille emportée par le courant, ou nénuphar retenu par sa tige.
    /// Il suit la hauteur et la pente de l'eau (il danse sur les vagues).
    /// </summary>
    public class LoomaFloater : MonoBehaviour
    {
        public enum Kind { Leaf, LilyPad }

        public Kind kind;
        public Vector3 anchor;
        public float radius = 0.3f;

        static readonly List<LoomaFloater> Pads = new List<LoomaFloater>();

        Vector3 _vel;
        float _yaw, _yawVel;
        float _life;
        float _stuck;
        float _scale = 1f;

        public Vector3 TopPoint => transform.position + Vector3.up * 0.03f;

        void OnEnable() { if (kind == Kind.LilyPad) Pads.Add(this); }
        void OnDisable() { Pads.Remove(this); }

        public void Setup(Kind k, Vector3 anchorPos, float r)
        {
            if (kind == Kind.LilyPad) Pads.Remove(this);
            kind = k;
            anchor = anchorPos;
            radius = r;
            if (k == Kind.LilyPad && isActiveAndEnabled) Pads.Add(this);
            _yaw = Random.Range(0f, 360f);
            _life = Random.Range(25f, 70f);
            transform.position = anchorPos;
        }

        void Update()
        {
            var water = LoomaWater.Instance;
            var flow = LoomaFlow.Instance;
            if (water == null || flow == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Vector3 p = transform.position;
            Vector3 f = flow.Sample3(p);

            if (kind == Kind.Leaf)
            {
                _vel = Vector3.Lerp(_vel, f, dt * 2.5f);
                _yawVel = Mathf.Lerp(_yawVel, (f.x - f.z) * 40f, dt);
                _life -= dt;
                if (LoomaTerrainShape.WaterDepth(p.x, p.z) < 0.05f) _stuck += dt; else _stuck = 0f;
                bool respawn = _life <= 0f || _stuck > 2.5f || !LoomaTerrainShape.WaterRect.Contains(new Vector2(p.x, p.z));
                if (respawn)
                {
                    _scale = Mathf.MoveTowards(_scale, 0f, dt * 2f);
                    if (_scale <= 0f) Respawn();
                }
                else _scale = Mathf.MoveTowards(_scale, 1f, dt * 2f);
            }
            else
            {
                // Nénuphar : suit le courant mais revient vers son ancrage (tige)
                Vector3 toAnchor = anchor - p; toAnchor.y = 0f;
                _vel += (f * 1.6f - _vel) * dt * 1.2f + toAnchor * (dt * 0.9f);
                _vel *= 1f - dt * 0.8f;
                foreach (var o in Pads)
                {
                    if (o == this) continue;
                    Vector3 d = p - o.transform.position; d.y = 0f;
                    float min = radius + o.radius;
                    float m = d.magnitude;
                    if (m < min && m > 0.001f) _vel += d / m * (min - m) * dt * 12f;
                }
                _yawVel = Mathf.Lerp(_yawVel, Vector3.Cross(toAnchor, f).y * 30f, dt);
                if (LoomaTerrainShape.WaterDepth(p.x + _vel.x * dt, p.z + _vel.z * dt) < 0.12f) _vel = toAnchor.normalized * 0.2f;
            }

            p += _vel * dt;
            p.y = water.SurfaceY(p.x, p.z) + 0.01f;
            _yaw += _yawVel * dt;
            Vector3 n = water.SampleNormal(p.x, p.z);
            Quaternion tilt = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, n, 0.8f));
            transform.SetPositionAndRotation(p, tilt * Quaternion.Euler(0f, _yaw, 0f));
            if (kind == Kind.Leaf) transform.localScale = Vector3.one * _scale;
        }

        void Respawn()
        {
            Vector2 s = LoomaTerrainShape.SpringPos + Random.insideUnitCircle * 0.5f;
            transform.position = new Vector3(s.x, 0f, s.y);
            _vel = Vector3.zero;
            _life = Random.Range(30f, 70f);
            _stuck = 0f;
        }

        /// <summary>Poussée directe (vague).</summary>
        public void Push(Vector3 impulse) => _vel += impulse;

        public static IReadOnlyList<LoomaFloater> AllPads => Pads;
    }
}
