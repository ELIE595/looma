using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Repère d'aide (v0.9.3, demande d'Elie : « les animaux faciles à trouver, les gens sont trop bloqués »).
    /// Après 20 s sans nouvelle découverte, un doux scintillement apparaît dans le monde, au-dessus d'un animal obligatoire
    /// pas encore trouvé : une petite étoile dorée qui flotte et un anneau léger au sol. Il s'efface dès que l'animal est trouvé
    /// et passe à un autre animal 20 s plus tard. Rien dans l'interface : tout est dans la scène 3D.
    /// </summary>
    public class LoomaFindHelper : MonoBehaviour
    {
        public float delay = 20f;

        float _idle;
        bool _active;
        SpeciesId _target;
        Transform _star, _ring;
        Material _mat;
        float _fade;
        Vector3 _pos;

        public void Init(Material unlit)
        {
            _mat = new Material(unlit);
            _star = MakePart("HelperStar", BuildStar(), _mat).transform;
            var rb = new MeshBuilder();
            rb.AddRing(0.82f, 1f, 48, Color.white);
            _ring = MakePart("HelperRing", rb.ToMesh("LOOMA_HelperRing"), _mat).transform;
            Show(false);
            LoomaDiscovery.Discovered += OnDiscovered;
        }

        void OnDestroy() => LoomaDiscovery.Discovered -= OnDiscovered;

        GameObject MakePart(string name, Mesh m, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        /// <summary>Petite étoile en losange (deux pyramides), visible sous tous les angles.</summary>
        static Mesh BuildStar()
        {
            var m = new Mesh { name = "LOOMA_HelperStar" };
            float r = 0.09f, h = 0.16f;
            var v = new Vector3[] { new Vector3(0, h, 0), new Vector3(0, -h, 0), new Vector3(r, 0, 0), new Vector3(0, 0, r), new Vector3(-r, 0, 0), new Vector3(0, 0, -r) };
            m.vertices = v;
            m.triangles = new[] { 0, 3, 2, 0, 4, 3, 0, 5, 4, 0, 2, 5, 1, 2, 3, 1, 3, 4, 1, 4, 5, 1, 5, 2 };
            var c = new Color[v.Length]; for (int i = 0; i < c.Length; i++) c[i] = Color.white;
            m.colors = c;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        void OnDiscovered(SpeciesInfo s)
        {
            _idle = 0f;
            if (_active && s.id == _target) _active = false; // trouvé : le repère s'efface
        }

        void Show(bool on)
        {
            _star.gameObject.SetActive(on);
            _ring.gameObject.SetActive(on);
        }

        void Update()
        {
            if (LoomaDiscovery.IsComplete) { _active = false; }
            else if (!_active)
            {
                _idle += Time.deltaTime;
                if (_idle >= delay) _active = PickTarget();
            }
            if (_active && !Locate(_target, out _pos)) _active = false;

            _fade = Mathf.MoveTowards(_fade, _active ? 1f : 0f, Time.deltaTime * 1.5f);
            if (_fade <= 0f) { if (_star.gameObject.activeSelf) Show(false); return; }
            if (!_star.gameObject.activeSelf) Show(true);

            float t = Time.time;
            _star.position = _pos + Vector3.up * (0.75f + Mathf.Sin(t * 2.2f) * 0.08f);
            _star.rotation = Quaternion.Euler(0f, t * 90f, 0f);
            _star.localScale = Vector3.one * (1f + Mathf.Sin(t * 5f) * 0.12f);
            float k = Mathf.Repeat(t * 0.6f, 1f);                     // anneau qui s'ouvre doucement, en boucle
            _ring.position = new Vector3(_pos.x, _pos.y + 0.04f, _pos.z);
            _ring.localScale = Vector3.one * Mathf.Lerp(0.25f, 0.8f, k);
            var c = new Color(1f, 0.86f, 0.45f, 0.85f * _fade * (1f - k * 0.7f));
            _mat.SetColor("_BaseColor", c);
        }

        /// <summary>Choisit la prochaine espèce obligatoire non trouvée, à tour de rôle.</summary>
        bool PickTarget()
        {
            var all = LoomaDiscovery.All;
            if (all == null || all.Length == 0) return false;
            int start = System.Array.FindIndex(all, s => s.id == _target) + 1;
            for (int k = 0; k < all.Length; k++)
            {
                var s = all[(start + k) % all.Length];
                if (LoomaDiscovery.IsFound(s.id) || !Locate(s.id, out _pos)) continue;
                _target = s.id;
                return true;
            }
            return false;
        }

        static bool Locate(SpeciesId id, out Vector3 pos)
        {
            pos = default;
            float best = float.MaxValue;
            var cam = Camera.main;
            foreach (var c in FindObjectsByType<LoomaCreature>(FindObjectsSortMode.None))
            {
                if (c.species != id) continue;
                // le plus proche du centre de l'écran (moins de défilement pour le joueur)
                float d = cam != null ? ((Vector2)cam.WorldToViewportPoint(c.transform.position) - new Vector2(0.5f, 0.5f)).sqrMagnitude : 0f;
                if (cam != null && cam.transform.InverseTransformPoint(c.transform.position).z < 0f) d += 100f; // derrière soi (caméra basse)
                if (d < best) { best = d; pos = c.transform.position; }
            }
            if (best < float.MaxValue) return true;
            return LoomaAmbientFauna.Instance != null && LoomaAmbientFauna.Instance.HintPosition(id, out pos);
        }
    }
}
