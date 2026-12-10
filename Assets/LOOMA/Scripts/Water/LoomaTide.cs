using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Marée de Mangrove World (provisoire) : la surface de l'eau monte et descend lentement (cycle de 4 min).
    /// À marée basse, les racines et la vase des berges apparaissent ; à marée haute, l'eau les recouvre.
    /// Le terrain cache naturellement l'eau là où il est plus haut, il suffit donc de déplacer la surface.
    /// </summary>
    public class LoomaTide : MonoBehaviour
    {
        public float period = 240f; // fiche : marée basse puis haute toutes les 2 minutes
        public float low = -0.12f, high = 0.1f;

        /// <summary>0 = marée basse, 1 = marée haute (lu par l'interface).</summary>
        public static float Level01 { get; private set; } = -1f;
        public static bool Active => Level01 >= 0f;

        float _offset, _shown;
        public static LoomaTide Instance { get; private set; }
        void Awake() { Instance = this; }

        /// <summary>Pouvoir de Tegra : inverse la marée (saute d'une demi-période).</summary>
        public void Force() { _offset += period * 0.5f; }

        void Update()
        {
            // Départ à mi-marée montante, puis cycle doux ; le changement forcé glisse vers la nouvelle marée.
            float t = 0.5f - 0.5f * Mathf.Cos(((Time.time + _shown) / period + 0.25f) * Mathf.PI * 2f);
            _shown = Mathf.MoveTowards(_shown, _offset, Time.deltaTime * period * 0.05f);
            Level01 = t;
            var p = transform.position;
            p.y = Mathf.Lerp(low, high, t);
            transform.position = p;
        }

        void OnDestroy() { Level01 = -1f; }
    }

    /// <summary>
    /// Eau d'Amberfen (provisoire) : trouble et ambrée au début du niveau, elle s'éclaircit à chaque espèce découverte,
    /// jusqu'à la couleur claire de la palette du niveau quand tout est trouvé.
    /// </summary>
    public class LoomaClearingWater : MonoBehaviour
    {
        Material _mat;
        Color _clearShallow, _clearDeep, _murkyShallow, _murkyDeep;
        float _clarity;

        public void Init(Material water)
        {
            _mat = water;
            _clearShallow = LoomaLayout.Current.palette.waterShallow;
            _clearDeep = LoomaLayout.Current.palette.waterDeep;
            _murkyShallow = new Color(0.55f, 0.42f, 0.18f, Mathf.Max(0.6f, _clearShallow.a));
            _murkyDeep = new Color(0.22f, 0.16f, 0.06f, Mathf.Max(0.95f, _clearDeep.a));
            _clarity = Target();
            Apply();
        }

        static float Target()
        {
            int total = LoomaDiscovery.Total + LoomaDiscovery.RareTotal;
            if (total <= 0) return 1f;
            return 0.15f + 0.85f * (LoomaDiscovery.Count + LoomaDiscovery.RareCount) / (float)total;
        }

        void Update()
        {
            if (_mat == null) return;
            float t = Target();
            if (Mathf.Abs(t - _clarity) < 0.001f) return;
            _clarity = Mathf.MoveTowards(_clarity, t, Time.deltaTime * 0.12f); // l'eau s'éclaircit en quelques secondes
            Apply();
        }

        void Apply()
        {
            _mat.SetColor("_ShallowColor", Color.Lerp(_murkyShallow, _clearShallow, _clarity));
            _mat.SetColor("_DeepColor", Color.Lerp(_murkyDeep, _clearDeep, _clarity));
        }
    }
}
