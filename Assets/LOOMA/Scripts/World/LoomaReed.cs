using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Touffe de roseaux sur la rive : ressort amorti qui réagit au courant, aux vagues, au doigt et au vent.
    /// Les libellules peuvent se poser au sommet.
    /// </summary>
    public class LoomaReed : MonoBehaviour
    {
        public static readonly List<LoomaReed> All = new List<LoomaReed>();

        public float height = 1.1f;
        public float stiffness = 28f;
        public float dampingRatio = 4.5f;

        Vector2 _tilt, _tiltVel;
        float _phase;

        public Vector3 TipPosition => transform.position + transform.rotation * (Vector3.up * height * 0.95f);

        void OnEnable() { All.Add(this); LoomaEvents.WaveReleased += OnWave; LoomaEvents.Tapped += OnTap; LoomaEvents.Brushed += OnBrush; }
        void OnDisable() { All.Remove(this); LoomaEvents.WaveReleased -= OnWave; LoomaEvents.Tapped -= OnTap; LoomaEvents.Brushed -= OnBrush; }

        // le doigt passe près des roseaux en faisant glisser la carte : ils se couchent un peu puis se redressent
        void OnBrush(Vector3 p, float s)
        {
            Vector3 d = transform.position - p; d.y = 0f;
            float dist = d.magnitude;
            if (dist > 1.8f || dist < 0.001f) return;
            _tiltVel += new Vector2(d.x, d.z) / dist * (1f - dist / 1.8f) * (0.5f + 0.9f * s);
        }

        void Start() { _phase = Random.Range(0f, 10f); }

        void OnWave(Vector3 p, float strength, bool onWater)
        {
            Vector3 d = transform.position - p; d.y = 0f;
            float dist = d.magnitude;
            float range = 2f + 3f * strength;
            if (dist > range || dist < 0.001f) return;
            float k = (1f - dist / range) * (1.5f + 2.5f * strength);
            _tiltVel += new Vector2(d.x, d.z) / dist * k;
        }

        void OnTap(Vector3 p, bool onWater)
        {
            Vector3 d = transform.position - p; d.y = 0f;
            float dist = d.magnitude;
            if (dist > 1.4f || dist < 0.001f) return;
            _tiltVel += new Vector2(d.x, d.z) / dist * (1f - dist / 1.4f) * 1.6f;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Vector3 p = transform.position;
            Vector2 force = Vector2.zero;

            var flow = LoomaFlow.Instance;
            if (flow != null) force += flow.Sample(p.x, p.z) * 0.35f;

            var water = LoomaWater.Instance;
            if (water != null)
            {
                Vector3 n = water.SampleNormal(p.x, p.z);
                force += new Vector2(n.x, n.z) * 1.2f;
            }

            // vent
            float t = Time.time + _phase;
            force += new Vector2(0.8f, 0.6f) * (Mathf.Sin(t * 1.3f) * 0.05f + 0.03f);

            // doigt qui glisse tout près
            Vector4 touch = Shader.GetGlobalVector("_LoomaTouch");
            if (touch.w > 0.01f)
            {
                Vector2 d = new Vector2(p.x - touch.x, p.z - touch.z);
                float dist = d.magnitude;
                if (dist < 1.3f && dist > 0.001f) force += d / dist * (1f - dist / 1.3f) * touch.w * 0.6f;
            }

            Vector2 acc = (force - _tilt) * stiffness - _tiltVel * dampingRatio;
            _tiltVel += acc * dt;
            _tilt += _tiltVel * dt;
            _tilt = Vector2.ClampMagnitude(_tilt, 0.9f);

            float angle = _tilt.magnitude * 40f;
            Vector3 axis = Vector3.Cross(Vector3.up, new Vector3(_tilt.x, 0f, _tilt.y));
            transform.rotation = axis.sqrMagnitude > 1e-6f ? Quaternion.AngleAxis(angle, axis.normalized) : Quaternion.identity;
        }

        /// <summary>Maillage d'une touffe de roseaux avec massettes (placeholder procédural).</summary>
        public static Mesh BuildMesh(int seed, out float height)
        {
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
            var mb = new MeshBuilder();
            height = R(0.9f, 1.3f);
            int blades = 7 + rng.Next(4);
            Color baseC = new Color(0.22f, 0.40f, 0.20f, 0f);
            Color tipC = new Color(0.55f, 0.70f, 0.32f, 0f);
            for (int i = 0; i < blades; i++)
            {
                float a = R(0f, Mathf.PI * 2f);
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float len = height * R(0.65f, 1f);
                // Le ressort du script fait plier toute la touffe : faible vent dans le shader
                mb.AddBlade(d * R(0f, 0.08f), Vector3.up + d * 0.08f, d * R(0.05f, 0.25f), len, R(0.04f, 0.06f), 5, baseC, tipC, 0.25f, MeshBuilder.GrassProfile);
            }
            int heads = 2 + rng.Next(2);
            for (int i = 0; i < heads; i++)
            {
                Vector3 b = new Vector3(R(-0.06f, 0.06f), 0f, R(-0.06f, 0.06f));
                Vector3 top = b + Vector3.up * height * R(0.85f, 1.05f);
                Color stem = new Color(0.35f, 0.50f, 0.25f, 0f);
                mb.AddTube(b, top, 0.012f, 0.01f, 4, stem, stem);
                Color brown = new Color(0.40f, 0.24f, 0.14f, 0f);
                mb.AddTube(top - Vector3.up * 0.18f, top, 0.035f, 0.035f, 6, brown, brown, true);
            }
            return mb.ToMesh("LOOMA_Reed_" + seed);
        }
    }
}
