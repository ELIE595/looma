using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Cistude : se dore au soleil sur un rocher de l'étang. Si on touche l'eau près d'elle ou qu'une vague arrive,
    /// elle glisse dans l'eau, nage sous la surface, montre la tête pour respirer, puis remonte sur un rocher.
    /// </summary>
    public class LoomaTurtle : LoomaCreature
    {
        enum State { Basking, Sliding, Swimming, Climbing }

        public float size = 0.36f;

        readonly List<Vector3> _rocks = new List<Vector3>();
        State _state;
        int _rock;
        Vector3 _from, _to, _swimTarget;
        float _t, _timer, _yaw, _breath;
        Transform _visual;

        public void Setup(Mesh mesh, Material mat, IEnumerable<Vector3> rocks)
        {
            species = SpeciesId.Turtle;
            _rocks.AddRange(rocks);
            var v = new GameObject("Visual");
            v.transform.SetParent(transform, false);
            v.AddComponent<MeshFilter>().sharedMesh = mesh;
            v.AddComponent<MeshRenderer>().sharedMaterial = mat;
            _visual = v.transform;
            AddTouchCollider(size * 1.6f);
            transform.position = _rocks.Count > 0 ? _rocks[0] : new Vector3(LoomaTerrainShape.PoolCenter.x, 0.05f, LoomaTerrainShape.PoolCenter.y);
            _yaw = Random.Range(0f, 360f);
            _state = State.Basking;
        }

        void OnEnable() { LoomaEvents.Tapped += OnTap; LoomaEvents.WaveReleased += OnWave; }
        void OnDisable() { LoomaEvents.Tapped -= OnTap; LoomaEvents.WaveReleased -= OnWave; }

        void OnTap(Vector3 p, bool onWater)
        {
            if (_state == State.Basking && FlatDist(p) < 1.8f && FlatDist(p) > 0.5f) Slide();
        }

        void OnWave(Vector3 p, float strength, bool onWater)
        {
            if (_state == State.Basking && FlatDist(p) < 2.5f + 3f * strength) Slide();
        }

        float FlatDist(Vector3 p) => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(transform.position.x, transform.position.z));

        public override void OnTouched()
        {
            base.OnTouched();
            _breath = 1f; // rentre un peu la tête, surprise
        }

        void Slide()
        {
            _state = State.Sliding;
            _from = transform.position;
            Vector2 c = LoomaTerrainShape.PoolCenter;
            Vector3 dir = new Vector3(c.x - _from.x, 0f, c.y - _from.z).normalized;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            _to = new Vector3(_from.x, -0.35f, _from.z) + dir * 0.7f;
            _yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            _t = 0f;
            LoomaAudio.Play("splash", 0.35f, 0.15f);
        }

        Vector3 NewSwimTarget()
        {
            for (int i = 0; i < 40; i++)
            {
                Vector2 c = LoomaTerrainShape.PoolCenter, r = LoomaTerrainShape.PoolRadii;
                Vector2 o = Random.insideUnitCircle * 0.75f;
                float x = c.x + o.x * r.x, z = c.y + o.y * r.y;
                float d = LoomaTerrainShape.WaterDepth(x, z);
                if (d > 0.6f) return new Vector3(x, -Mathf.Min(0.45f, d * 0.4f), z);
            }
            return new Vector3(LoomaTerrainShape.PoolCenter.x, -0.4f, LoomaTerrainShape.PoolCenter.y);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _breath = Mathf.MoveTowards(_breath, 0f, dt);
            switch (_state)
            {
                case State.Basking:
                {
                    // respiration lente, se tourne un peu vers le soleil de temps en temps
                    float s = 1f + Mathf.Sin(Time.time * 1.3f) * 0.015f;
                    _visual.localScale = new Vector3(1f, s, 1f - _breath * 0.08f);
                    _yaw += Mathf.Sin(Time.time * 0.21f + 1.3f) * dt * 4f;
                    transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                    break;
                }
                case State.Sliding:
                {
                    _t += dt / 0.7f;
                    transform.position = Vector3.Lerp(_from, _to, _t * _t);
                    transform.rotation = Quaternion.Euler(Mathf.Lerp(0f, 25f, _t), _yaw, 0f);
                    if (_t >= 1f)
                    {
                        LoomaWater.Instance?.Disturb(new Vector3(_to.x, 0f, _to.z), 0.3f, -0.1f);
                        _state = State.Swimming;
                        _timer = Random.Range(6f, 10f);
                        _swimTarget = NewSwimTarget();
                    }
                    break;
                }
                case State.Swimming:
                {
                    _timer -= dt;
                    Vector3 p = transform.position;
                    Vector3 d = _swimTarget - p;
                    if (d.magnitude < 0.3f) _swimTarget = NewSwimTarget();
                    // remonte respirer à la fin : la tête affleure
                    if (_timer < 2f) _swimTarget.y = -0.08f;
                    Vector3 step = Vector3.ClampMagnitude(d, 0.45f * dt);
                    transform.position = p + step;
                    if (new Vector2(d.x, d.z).sqrMagnitude > 0.01f)
                        _yaw = Mathf.MoveTowardsAngle(_yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * 90f);
                    transform.rotation = Quaternion.Euler(0f, _yaw, Mathf.Sin(Time.time * 3f) * 6f);
                    _visual.localScale = Vector3.one;
                    if (_timer <= 0f && _rocks.Count > 0)
                    {
                        if (_rocks.Count > 1 && Random.value < 0.5f) _rock = (_rock + 1) % _rocks.Count;
                        _state = State.Climbing;
                        _from = transform.position;
                        _to = _rocks[_rock];
                        _t = 0f;
                        LoomaWater.Instance?.Disturb(new Vector3(_from.x, 0f, _from.z), 0.2f, 0.05f);
                    }
                    break;
                }
                case State.Climbing:
                {
                    float dist = Mathf.Max(0.5f, Vector3.Distance(_from, _to));
                    _t += dt * 0.5f / dist;
                    float k = Mathf.SmoothStep(0f, 1f, _t);
                    transform.position = Vector3.Lerp(_from, _to, k);
                    Vector3 d = _to - _from;
                    _yaw = Mathf.MoveTowardsAngle(_yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * 120f);
                    transform.rotation = Quaternion.Euler(-12f * Mathf.Sin(k * Mathf.PI), _yaw, 0f);
                    if (_t >= 1f)
                    {
                        transform.position = _to;
                        _state = State.Basking;
                    }
                    break;
                }
            }
        }
    }
}
