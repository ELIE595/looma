using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Gammare : se cache dans un creux entre les racines immergées. Quand un courant assez fort arrive jusqu'à
    /// son creux (le joueur doit le guider entre les murs de racines) ou qu'on touche juste au-dessus, il sort
    /// et sautille sur le fond pour manger, puis retourne se cacher. Un petit frémissement trahit sa cachette.
    /// </summary>
    public class LoomaShrimp : LoomaCreature
    {
        public float size = 0.12f;
        public float currentToWake = 0.38f;

        Vector3 _home, _target;
        bool _out;
        float _timer, _hint, _yaw;
        float _auto = 10f; // v0.9.3 : sort de lui-même toutes les 20-30 s
        Transform _visual;
        Collider _col;

        public void Setup(Mesh mesh, Material mat, Vector3 home)
        {
            species = SpeciesId.Shrimp;
            _home = home;
            transform.position = home;
            var v = new GameObject("Visual");
            v.transform.SetParent(transform, false);
            v.AddComponent<MeshFilter>().sharedMesh = mesh;
            v.AddComponent<MeshRenderer>().sharedMaterial = mat;
            _visual = v.transform;
            AddTouchCollider(0.35f); // grande zone : l'animal est minuscule
            _col = GetComponent<Collider>();
            _col.enabled = false;
            _visual.gameObject.SetActive(false);
            _hint = Random.Range(2f, 6f);
        }

        void OnEnable() => LoomaEvents.Tapped += OnTap;
        void OnDisable() => LoomaEvents.Tapped -= OnTap;

        void OnTap(Vector3 p, bool onWater)
        {
            if (!_out && Vector2.Distance(new Vector2(p.x, p.z), new Vector2(_home.x, _home.z)) < 2f) ComeOut();
        }

        public override void OnTouched()
        {
            if (!_out) { ComeOut(); return; }
            base.OnTouched();
            _timer = Mathf.Max(_timer, 3f);
        }

        void ComeOut()
        {
            _out = true;
            _timer = Random.Range(14f, 20f);
            _visual.gameObject.SetActive(true);
            _col.enabled = true;
            _target = NewSpot();
        }

        Vector3 NewSpot()
        {
            for (int i = 0; i < 20; i++)
            {
                Vector2 o = Random.insideUnitCircle * 0.7f;
                float x = _home.x + o.x, z = _home.z + o.y;
                float h = LoomaTerrainShape.Height(x, z);
                if (h < -0.2f) return new Vector3(x, h + 0.03f, z);
            }
            return _home;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (!_out)
            {
                // le courant guidé jusqu'ici l'attire dehors
                if (LoomaFlow.Instance != null && LoomaFlow.Instance.Speed(_home) > currentToWake) { ComeOut(); return; }
                _auto -= dt;
                if (_auto <= 0f) { _auto = Random.Range(20f, 30f); ComeOut(); return; }
                _hint -= dt;
                if (_hint <= 0f)
                {
                    _hint = Random.Range(4f, 7f);
                    LoomaWater.Instance?.Disturb(new Vector3(_home.x, 0f, _home.z), 0.12f, -0.015f); // frémissement trahissant la cachette
                }
                return;
            }
            _timer -= dt;
            Vector3 p = transform.position;
            Vector3 goal = _timer > 0f ? _target : _home;
            Vector3 d = goal - p;
            if (d.magnitude < 0.05f)
            {
                if (_timer > 0f) _target = NewSpot();
                else { _out = false; _visual.gameObject.SetActive(false); _col.enabled = false; return; }
            }
            // petits sauts sur le fond, portés par le courant
            float hop = Mathf.Abs(Mathf.Sin(Time.time * 7f));
            p += Vector3.ClampMagnitude(d, (0.12f + hop * 0.25f) * dt);
            if (LoomaFlow.Instance != null) p += LoomaFlow.Instance.Sample3(p) * 0.05f * dt;
            p.y = LoomaTerrainShape.Height(p.x, p.z) + 0.03f + hop * 0.03f;
            transform.position = p;
            if (new Vector2(d.x, d.z).sqrMagnitude > 0.0001f) _yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _visual.localScale = new Vector3(1f, 1f, 1f + Mathf.Sin(Time.time * 14f) * 0.08f);
        }
    }
}
