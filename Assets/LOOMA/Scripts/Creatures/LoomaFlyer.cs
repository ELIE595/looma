using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Insecte volant. Libellule : vol en piqué au-dessus de l'eau, vol stationnaire, se pose sur les roseaux.
    /// Papillon : vol papillonnant entre les fleurs, se pose et ouvre/ferme ses ailes.
    /// Les deux s'éloignent quand on touche ou qu'une vague arrive près d'eux.
    /// </summary>
    public class LoomaFlyer : LoomaCreature
    {
        public enum Kind { Dragonfly, Butterfly }

        public Kind kind;
        readonly List<Transform> _wingsL = new List<Transform>();
        readonly List<Transform> _wingsR = new List<Transform>();
        List<Vector3> _flowers;

        Vector3 _target, _vel;
        float _hover, _landed, _phase, _flap;
        LoomaReed _reed;
        bool _isLanded;

        public void Setup(Kind k, Mesh body, Mesh wing, Material bodyMat, Material wingMat, List<Vector3> flowers, float wingSpread)
        {
            kind = k;
            species = k == Kind.Dragonfly ? SpeciesId.Dragonfly : SpeciesId.Butterfly;
            _flowers = flowers;
            gameObject.AddComponent<MeshFilter>().sharedMesh = body;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = bodyMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            int pairs = k == Kind.Dragonfly ? 2 : 1;
            for (int i = 0; i < pairs; i++)
            {
                float z = k == Kind.Dragonfly ? (i == 0 ? 0.06f : 0.01f) : 0f;
                _wingsL.Add(MakeWing("WingL" + i, wing, wingMat, new Vector3(-0.01f, 0.02f, z), true));
                _wingsR.Add(MakeWing("WingR" + i, wing, wingMat, new Vector3(0.01f, 0.02f, z), false));
            }
            AddTouchCollider(k == Kind.Dragonfly ? 0.45f : 0.4f);
            _phase = Random.Range(0f, 10f);
            PickTarget();
        }

        Transform MakeWing(string name, Mesh mesh, Material mat, Vector3 pos, bool left)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = left ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            var holder = new GameObject("Mesh");
            holder.transform.SetParent(go.transform, false);
            holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = holder.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        void OnEnable() { LoomaEvents.Tapped += OnTap; LoomaEvents.WaveReleased += OnWave; }
        void OnDisable() { LoomaEvents.Tapped -= OnTap; LoomaEvents.WaveReleased -= OnWave; }

        void OnTap(Vector3 p, bool w) { if (Vector3.Distance(p, transform.position) < 1.6f) Scare(p); }
        void OnWave(Vector3 p, float s, bool w) { if (Vector3.Distance(p, transform.position) < 2.5f + 2f * s) Scare(p); }

        public override void OnTouched()
        {
            base.OnTouched();
            Scare(transform.position + Random.insideUnitSphere);
        }

        void Scare(Vector3 from)
        {
            _isLanded = false;
            _reed = null;
            _landed = 0f;
            Vector3 away = transform.position - from; away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
            _target = transform.position + away.normalized * 2.5f + Vector3.up * 0.6f;
            ClampTarget();
            _hover = 0f;
        }

        void ClampTarget()
        {
            float lim = LoomaTerrainShape.HalfSize - 1f;
            _target.x = Mathf.Clamp(_target.x, -lim, lim);
            _target.z = Mathf.Clamp(_target.z, -lim, lim);
            float ground = Mathf.Max(LoomaTerrainShape.Height(_target.x, _target.z), 0f);
            _target.y = Mathf.Clamp(_target.y, ground + 0.35f, ground + 2.2f);
        }

        void PickTarget()
        {
            if (kind == Kind.Dragonfly)
            {
                // se poser sur un roseau de temps en temps
                if (LoomaReed.All.Count > 0 && Random.value < 0.35f)
                {
                    _reed = LoomaReed.All[Random.Range(0, LoomaReed.All.Count)];
                    _target = _reed.TipPosition;
                    return;
                }
                Rect r = LoomaTerrainShape.WaterRect;
                for (int i = 0; i < 12; i++)
                {
                    float x = Random.Range(r.xMin, r.xMax), z = Random.Range(r.yMin, r.yMax);
                    if (LoomaTerrainShape.IsWater(x, z, 0.1f))
                    {
                        _target = new Vector3(x, Random.Range(0.35f, 1.1f), z);
                        _hover = Random.Range(0.4f, 1.6f);
                        return;
                    }
                }
                _target = transform.position;
            }
            else
            {
                if (_flowers != null && _flowers.Count > 0 && Random.value < 0.5f)
                {
                    // fleur proche de préférence
                    Vector3 best = _flowers[Random.Range(0, _flowers.Count)];
                    for (int i = 0; i < 6; i++)
                    {
                        var f = _flowers[Random.Range(0, _flowers.Count)];
                        if (Vector3.Distance(f, transform.position) < Vector3.Distance(best, transform.position)) best = f;
                    }
                    _target = best;
                    _landed = -1f; // signal : se poser en arrivant
                    return;
                }
                _target = transform.position + new Vector3(Random.Range(-3f, 3f), Random.Range(-0.3f, 0.6f), Random.Range(-3f, 3f));
                ClampTarget();
            }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Vector3 p = transform.position;
            float t = Time.time + _phase;

            if (_isLanded)
            {
                if (_reed != null) transform.position = _reed.TipPosition;
                _landed -= dt;
                if (_landed <= 0f) { _isLanded = false; _reed = null; PickTarget(); }
                Flap(dt, kind == Kind.Dragonfly ? 0f : 0.25f, kind == Kind.Dragonfly ? 0f : 1.2f);
                return;
            }

            Vector3 goal = _reed != null ? _reed.TipPosition : _target;
            Vector3 to = goal - p;
            float dist = to.magnitude;

            if (kind == Kind.Dragonfly)
            {
                if (dist > 0.08f)
                {
                    Vector3 desired = to / dist * Mathf.Min(3.2f, dist * 4f);
                    _vel = Vector3.Lerp(_vel, desired, dt * 5f);
                }
                else
                {
                    _vel = Vector3.Lerp(_vel, Vector3.zero, dt * 8f);
                    if (_reed != null) { _isLanded = true; _landed = Random.Range(3f, 7f); }
                    else
                    {
                        _hover -= dt;
                        if (_hover <= 0f) PickTarget();
                    }
                }
                p += _vel * dt;
                p.y += Mathf.Sin(t * 7f) * 0.003f;
                Flap(dt, 1f, 38f);
            }
            else
            {
                Vector3 desired = dist > 0.05f ? to / dist * Mathf.Min(1.1f, dist * 2f) : Vector3.zero;
                desired += new Vector3(Mathf.Sin(t * 2.1f), Mathf.Sin(t * 5.3f) * 1.4f, Mathf.Cos(t * 1.7f)) * 0.35f;
                _vel = Vector3.Lerp(_vel, desired, dt * 2.5f);
                p += _vel * dt;
                if (dist < 0.12f)
                {
                    if (_landed < 0f) { _isLanded = true; _landed = Random.Range(3f, 6f); p = goal; }
                    else PickTarget();
                }
                Flap(dt, 1f, 9f);
            }

            float ground = Mathf.Max(LoomaTerrainShape.Height(p.x, p.z), LoomaTerrainShape.WaterLevel);
            if (!_isLanded) p.y = Mathf.Max(p.y, ground + 0.12f);
            transform.position = p;

            Vector3 flat = new Vector3(_vel.x, 0f, _vel.z);
            if (flat.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), dt * (kind == Kind.Dragonfly ? 10f : 3f));
        }

        void Flap(float dt, float amplitude, float freq)
        {
            _flap += dt * freq;
            float a;
            if (kind == Kind.Dragonfly) a = Mathf.Sin(_flap) * 25f * amplitude;
            else a = amplitude >= 1f ? (Mathf.Sin(_flap) * 0.5f + 0.5f) * 75f - 10f : (Mathf.Sin(_flap) * 0.5f + 0.5f) * 60f * amplitude + 20f;
            for (int i = 0; i < _wingsL.Count; i++)
            {
                float off = i == 0 ? 0f : 12f;
                _wingsL[i].localRotation = Quaternion.Euler(0f, 180f, -(a + off));
                _wingsR[i].localRotation = Quaternion.Euler(0f, 0f, a + off);
            }
        }
    }
}
