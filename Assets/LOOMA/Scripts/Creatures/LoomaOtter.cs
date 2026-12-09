using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Loutre : nage à fleur d'eau en se faufilant dans les chenaux entre les racines, se laisse porter par les
    /// courants que le joueur crée, flotte parfois sur le dos. Si on touche l'eau près d'elle, elle plonge et
    /// ressort plus loin.
    /// </summary>
    public class LoomaOtter : LoomaCreature
    {
        enum State { Swimming, BackFloat, Diving }

        public float size = 0.62f;

        State _state;
        Vector3 _target, _velocity;
        float _timer, _yaw, _roll, _depth;
        Transform _visual;

        public void Setup(Mesh mesh, Material mat)
        {
            species = SpeciesId.Otter;
            var v = new GameObject("Visual");
            v.transform.SetParent(transform, false);
            v.AddComponent<MeshFilter>().sharedMesh = mesh;
            v.AddComponent<MeshRenderer>().sharedMaterial = mat;
            _visual = v.transform;
            AddTouchCollider(size * 0.8f);
            transform.position = OpenWater(new Vector3(LoomaTerrainShape.PoolCenter.x, 0f, LoomaTerrainShape.PoolCenter.y), 6f);
            _target = OpenWater(transform.position, 3f);
            _timer = Random.Range(8f, 14f);
        }

        void OnEnable() => LoomaEvents.Tapped += OnTap;
        void OnDisable() => LoomaEvents.Tapped -= OnTap;

        void OnTap(Vector3 p, bool onWater)
        {
            if (!onWater || _state == State.Diving) return;
            float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(transform.position.x, transform.position.z));
            if (d < 1.6f && d > 0.4f) Dive();
        }

        public override void OnTouched()
        {
            base.OnTouched();
            LoomaAudio.Play("otter_squeak", 0.7f, 0.1f);
            if (_state == State.Swimming) { _state = State.BackFloat; _timer = 3f; } // se met sur le dos, curieuse
        }

        /// <summary>Point d'eau libre (assez profonde, pas dans un mur de racines) autour de « near ».</summary>
        static Vector3 OpenWater(Vector3 near, float radius)
        {
            for (int i = 0; i < 80; i++)
            {
                Vector2 o = Random.insideUnitCircle * radius;
                float x = near.x + o.x, z = near.z + o.y;
                if (LoomaTerrainShape.WaterDepth(x, z) > 0.35f && !LoomaFlow.IsBlocked(x, z)) return new Vector3(x, 0f, z);
            }
            return new Vector3(near.x, 0f, near.z);
        }

        void Dive()
        {
            _state = State.Diving;
            _timer = Random.Range(2.2f, 3.2f);
            _target = OpenWater(transform.position, 4f);
            LoomaWater.Instance?.Disturb(transform.position, 0.3f, -0.14f);
            LoomaAudio.Play("splash", 0.4f, 0.15f);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Vector3 p = transform.position;
            Vector3 to = _target - p; to.y = 0f;
            float surface = LoomaWater.Instance != null ? LoomaWater.Instance.SurfaceY(p.x, p.z) : 0f;
            switch (_state)
            {
                case State.Swimming:
                {
                    _timer -= dt;
                    if (to.magnitude < 0.4f) _target = OpenWater(p, 3f);
                    Vector3 want = to.normalized * 0.9f;
                    // les courants du joueur la portent
                    if (LoomaFlow.Instance != null) want += LoomaFlow.Instance.Sample3(p) * 0.8f;
                    _velocity = Vector3.Lerp(_velocity, want, dt * 1.5f);
                    _depth = Mathf.Lerp(_depth, 0.06f, dt * 3f);
                    _roll = Mathf.Lerp(_roll, 0f, dt * 3f);
                    if (_timer <= 0f) { _state = State.BackFloat; _timer = Random.Range(3f, 5f); }
                    if (Random.value < dt * 3f) LoomaWater.Instance?.Disturb(p - transform.forward * 0.3f, 0.18f, -0.025f); // sillage
                    break;
                }
                case State.BackFloat:
                    _timer -= dt;
                    _velocity = Vector3.Lerp(_velocity, LoomaFlow.Instance != null ? LoomaFlow.Instance.Sample3(p) : Vector3.zero, dt);
                    _roll = Mathf.Lerp(_roll, 180f, dt * 3f);
                    _depth = Mathf.Lerp(_depth, -0.02f, dt * 3f);
                    if (_timer <= 0f) { _state = State.Swimming; _timer = Random.Range(8f, 14f); }
                    break;
                case State.Diving:
                    _timer -= dt;
                    _velocity = Vector3.Lerp(_velocity, to.normalized * 1.6f, dt * 2f);
                    _depth = Mathf.Lerp(_depth, 0.45f, dt * 4f);
                    _roll = Mathf.Lerp(_roll, 0f, dt * 4f);
                    if (_timer <= 0f)
                    {
                        _state = State.Swimming;
                        _timer = Random.Range(8f, 14f);
                        LoomaWater.Instance?.Disturb(p, 0.28f, 0.1f);
                    }
                    break;
            }
            Vector3 np = p + _velocity * dt;
            // reste dans l'eau libre (ni sur la rive, ni dans les racines)
            if (LoomaTerrainShape.WaterDepth(np.x, np.z) < 0.25f || LoomaFlow.IsBlocked(np.x, np.z))
            {
                _velocity = -_velocity * 0.3f;
                _target = OpenWater(p, 3f);
                np = p;
            }
            np.y = surface - _depth - size * 0.15f;
            transform.position = np;
            if (_velocity.sqrMagnitude > 0.01f) _yaw = Mathf.MoveTowardsAngle(_yaw, Mathf.Atan2(_velocity.x, _velocity.z) * Mathf.Rad2Deg, dt * 160f);
            float undul = _state == State.Swimming ? Mathf.Sin(Time.time * 6f) * 6f : 0f;
            transform.rotation = Quaternion.Euler(undul + (_state == State.Diving ? 25f : 0f), _yaw, _roll);
        }
    }
}
