using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Salamandre tachetée : cachée sous un tas de feuilles humides au bord de l'étang. Les feuilles frémissent
    /// de temps en temps (indice). Quand on touche ou qu'on écarte la végétation près du tas, elle sort,
    /// fait quelques pas en ondulant, reste un moment visible, puis retourne sous les feuilles.
    /// </summary>
    public class LoomaSalamander : LoomaCreature
    {
        enum State { Hidden, Emerging, Out, Returning }

        public float size = 0.28f;

        State _state;
        Vector3 _home, _outPos;
        float _t, _timer, _hint, _yaw;
        float _auto;   // v0.9.3 : sort d'elle-même de temps en temps (les joueurs ne restent pas bloqués)
        Transform _visual, _leaves;
        Collider _col;

        public void Setup(Mesh mesh, Material skin, Material mat, Mesh leaf, Vector3 home)
        {
            species = SpeciesId.Salamander;
            _home = home;
            transform.position = home + Vector3.down * 0.12f;
            var v = new GameObject("Visual");
            v.transform.SetParent(transform, false);
            v.AddComponent<MeshFilter>().sharedMesh = mesh;
            v.AddComponent<MeshRenderer>().sharedMaterial = skin;
            _visual = v.transform;
            AddTouchCollider(size * 1.8f);
            _col = GetComponent<Collider>();
            _col.enabled = false;

            // tas de feuilles mortes (indépendant de l'animal)
            _leaves = new GameObject("SalamanderLeaves").transform;
            _leaves.SetParent(transform.parent, false);
            _leaves.position = home;
            for (int i = 0; i < 9; i++)
            {
                var l = new GameObject("Leaf");
                l.transform.SetParent(_leaves, false);
                float a = i * 2.4f;
                l.transform.localPosition = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.06f + 0.035f * i) + Vector3.up * (0.02f + 0.008f * (i % 3));
                l.transform.localRotation = Quaternion.Euler(Random.Range(-15f, 15f), Random.Range(0f, 360f), Random.Range(-15f, 15f));
                l.transform.localScale = Vector3.one * Random.Range(1.6f, 2.3f);
                l.AddComponent<MeshFilter>().sharedMesh = leaf;
                l.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            _hint = Random.Range(4f, 7f);
            _auto = Random.Range(8f, 14f); // première sortie assez tôt
            _yaw = Random.Range(0f, 360f);
            _state = State.Hidden;
            _visual.gameObject.SetActive(false);
        }

        void OnEnable() { LoomaEvents.Tapped += OnTap; LoomaEvents.Dragged += OnDrag; }
        void OnDisable() { LoomaEvents.Tapped -= OnTap; LoomaEvents.Dragged -= OnDrag; }

        float FlatDist(Vector3 p) => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(_home.x, _home.z));

        void OnTap(Vector3 p, bool onWater) { if (FlatDist(p) < 3f) Emerge(); }
        void OnDrag(Vector3 p, Vector3 v, bool onWater) { if (FlatDist(p) < 2f) Emerge(); }

        public override void OnTouched()
        {
            if (_state == State.Hidden) { Emerge(); return; }
            base.OnTouched();
            _timer = Mathf.Max(_timer, 4f); // reste un peu plus longtemps quand on la regarde
        }

        void Emerge()
        {
            if (_state != State.Hidden) return;
            _state = State.Emerging;
            _t = 0f;
            _visual.gameObject.SetActive(true);
            _col.enabled = true;
            // sort vers un endroit libre à 50-70 cm, du côté opposé à l'eau si possible
            Vector2 c = LoomaTerrainShape.PoolCenter;
            Vector2 away = (new Vector2(_home.x, _home.z) - c).normalized;
            Vector2 dir = (away + Random.insideUnitCircle * 0.8f).normalized;
            Vector2 q = new Vector2(_home.x, _home.z) + dir * Random.Range(0.5f, 0.7f);
            _outPos = new Vector3(q.x, LoomaTerrainShape.Height(q.x, q.y), q.y);
            if (_outPos.y < 0.02f) _outPos = _home;
            _yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            LoomaAudio.Play("leaves_rustle", 0.35f, 0.1f);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            // les feuilles frémissent : indice quand cachée, et quand elle passe dessous
            _hint -= dt;
            float shake = 0f;
            if (_state == State.Hidden && _hint < 0.6f) shake = Mathf.Sin(Time.time * 40f) * 4f;
            if (_state == State.Emerging || _state == State.Returning) shake = Mathf.Sin(Time.time * 30f) * 6f;
            if (_hint <= 0f) _hint = Random.Range(5f, 9f);
            _leaves.localRotation = Quaternion.Euler(shake * 0.4f, 0f, shake);

            if (_state == State.Hidden)
            {
                _auto -= dt;
                if (_auto <= 0f) { _auto = Random.Range(20f, 30f); Emerge(); }
            }
            switch (_state)
            {
                case State.Emerging:
                case State.Returning:
                {
                    bool back = _state == State.Returning;
                    _t += dt / 1.6f;
                    Vector3 a = back ? _outPos : _home + Vector3.down * 0.06f;
                    Vector3 b = back ? _home + Vector3.down * 0.12f : _outPos;
                    Vector3 p = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, _t));
                    p.y = Mathf.Max(p.y, LoomaTerrainShape.Height(p.x, p.z) - (back ? 0.12f * _t : 0.06f * (1f - _t)));
                    transform.position = p;
                    float yaw = back ? _yaw + 180f : _yaw;
                    transform.rotation = Quaternion.Euler(0f, yaw + Mathf.Sin(Time.time * 12f) * 5f, 0f); // ondule en marchant
                    if (_t >= 1f)
                    {
                        if (back)
                        {
                            _state = State.Hidden;
                            _visual.gameObject.SetActive(false);
                            _col.enabled = false;
                        }
                        else
                        {
                            _state = State.Out;
                            _timer = Random.Range(16f, 22f); // reste dehors longtemps
                        }
                    }
                    break;
                }
                case State.Out:
                    _timer -= dt;
                    transform.position = _outPos;
                    transform.rotation = Quaternion.Euler(0f, _yaw + Mathf.Sin(Time.time * 0.7f) * 10f, 0f);
                    _visual.localScale = new Vector3(1f, 1f + Mathf.Sin(Time.time * 2.4f) * 0.04f, 1f); // respire
                    if (_timer <= 0f) { _state = State.Returning; _t = 0f; }
                    break;
            }
        }
    }
}
