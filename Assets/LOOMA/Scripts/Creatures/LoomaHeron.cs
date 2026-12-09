using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Héron cendré : marche lentement dans l'eau peu profonde du bord de l'étang, s'immobilise, puis pêche
    /// d'un coup de bec (petite éclaboussure). Si on touche trop près de lui, il s'envole un peu plus loin.
    /// </summary>
    public class LoomaHeron : LoomaCreature
    {
        enum State { Walking, Waiting, Striking, Flying }

        public float size = 0.9f;

        State _state;
        Vector3 _target, _from;
        float _t, _timer, _yaw;
        Transform _neck;

        public void Setup(Mesh body, Mesh neck, Material mat)
        {
            species = SpeciesId.Heron;
            var b = new GameObject("Body");
            b.transform.SetParent(transform, false);
            b.AddComponent<MeshFilter>().sharedMesh = body;
            b.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var n = new GameObject("Neck");
            n.transform.SetParent(transform, false);
            n.transform.localPosition = new Vector3(0f, 1.28f, 0.28f) * size;
            n.AddComponent<MeshFilter>().sharedMesh = neck;
            n.AddComponent<MeshRenderer>().sharedMaterial = mat;
            _neck = n.transform;
            var col = gameObject.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.1f, 0f) * size;
            col.height = 2.2f * size;
            col.radius = 0.45f * size;
            transform.position = ShallowPoint(Vector3.zero, false);
            _target = ShallowPoint(transform.position, true);
            _state = State.Walking;
        }

        void OnEnable() => LoomaEvents.Tapped += OnTap;
        void OnDisable() => LoomaEvents.Tapped -= OnTap;

        void OnTap(Vector3 p, bool onWater)
        {
            if (_state == State.Flying || _state == State.Striking) return;
            float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(transform.position.x, transform.position.z));
            if (d < 1.4f && d > 0.5f) FlyAway();
        }

        public override void OnTouched()
        {
            base.OnTouched();
            LoomaAudio.Play("heron_call", 0.7f, 0.06f);
            if (_state == State.Walking) { _state = State.Waiting; _timer = 1.5f; }
        }

        /// <summary>Point d'eau peu profonde (5 à 30 cm) au bord de l'étang, près de « near » si demandé.</summary>
        static Vector3 ShallowPoint(Vector3 near, bool close)
        {
            Vector2 c = LoomaTerrainShape.PoolCenter, r = LoomaTerrainShape.PoolRadii;
            for (int i = 0; i < 400; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), k = Random.Range(0.85f, 1.2f);
                float x = c.x + Mathf.Cos(a) * r.x * k, z = c.y + Mathf.Sin(a) * r.y * k;
                if (close && Vector2.Distance(new Vector2(x, z), new Vector2(near.x, near.z)) > 2.6f) continue;
                float d = LoomaTerrainShape.WaterDepth(x, z);
                if (d > 0.05f && d < 0.3f) return new Vector3(x, LoomaTerrainShape.Height(x, z), z);
            }
            return close ? near : new Vector3(c.x + r.x, 0f, c.y);
        }

        void FlyAway()
        {
            _state = State.Flying;
            _from = transform.position;
            _target = ShallowPoint(_from, false);
            if (Vector3.Distance(_from, _target) < 3f) _target = ShallowPoint(_from, false);
            _t = 0f;
            LoomaAudio.Play("heron_call", 0.8f, 0.06f);
            LoomaWater.Instance?.Disturb(_from, 0.4f, -0.08f);
        }

        void Face(Vector3 d, float dt, float speed)
        {
            if (new Vector2(d.x, d.z).sqrMagnitude < 0.0001f) return;
            _yaw = Mathf.MoveTowardsAngle(_yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * speed);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            switch (_state)
            {
                case State.Walking:
                {
                    Vector3 p = transform.position, d = _target - p;
                    Face(d, dt, 60f);
                    // pas lents et réguliers, petit balancement du cou
                    float step = Mathf.Max(0f, Mathf.Sin(Time.time * 3f)) * 0.35f * dt;
                    p += Vector3.ClampMagnitude(new Vector3(d.x, 0f, d.z), step);
                    p.y = Mathf.Max(LoomaTerrainShape.Height(p.x, p.z), -0.3f);
                    transform.position = p;
                    _neck.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 3f) * 6f, 0f, 0f);
                    if (step > 0f && Random.value < dt * 2f) LoomaWater.Instance?.Disturb(new Vector3(p.x, 0f, p.z), 0.15f, -0.03f);
                    if (new Vector2(d.x, d.z).magnitude < 0.15f) { _state = State.Waiting; _timer = Random.Range(2.5f, 5f); }
                    break;
                }
                case State.Waiting:
                    _timer -= dt;
                    _neck.localRotation = Quaternion.Slerp(_neck.localRotation, Quaternion.Euler(18f, 0f, 0f), dt * 2f); // guette l'eau
                    if (_timer <= 0f)
                    {
                        if (Random.value < 0.6f) { _state = State.Striking; _t = 0f; }
                        else { _target = ShallowPoint(transform.position, true); _state = State.Walking; }
                    }
                    break;
                case State.Striking:
                {
                    _t += dt / 0.6f;
                    float k = _t < 0.3f ? _t / 0.3f : 1f - (_t - 0.3f) / 0.7f; // vite en bas, remonte plus lentement
                    _neck.localRotation = Quaternion.Euler(Mathf.Lerp(18f, 95f, Mathf.Clamp01(k)), 0f, 0f);
                    if (_t >= 0.3f && _t - dt / 0.6f < 0.3f)
                    {
                        Vector3 tip = transform.position + transform.forward * 0.5f * size;
                        LoomaWater.Instance?.Disturb(new Vector3(tip.x, 0f, tip.z), 0.22f, -0.12f);
                        LoomaAudio.Play("splash", 0.25f, 0.2f);
                    }
                    if (_t >= 1f) { _target = ShallowPoint(transform.position, true); _state = State.Walking; }
                    break;
                }
                case State.Flying:
                {
                    float dist = Mathf.Max(1f, Vector3.Distance(_from, _target));
                    _t += dt * 2.2f / dist;
                    float k = Mathf.SmoothStep(0f, 1f, _t);
                    transform.position = Vector3.Lerp(_from, _target, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * (1.2f + dist * 0.15f);
                    Face(_target - _from, dt, 240f);
                    // cou replié en vol, battements suggérés par un roulis
                    _neck.localRotation = Quaternion.Euler(-30f, 0f, 0f);
                    transform.rotation = Quaternion.Euler(0f, _yaw, Mathf.Sin(Time.time * 9f) * 10f * Mathf.Sin(k * Mathf.PI));
                    if (_t >= 1f)
                    {
                        transform.position = _target;
                        transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                        LoomaWater.Instance?.Disturb(_target, 0.3f, -0.06f);
                        _state = State.Waiting;
                        _timer = 3f;
                    }
                    break;
                }
            }
        }
    }
}
