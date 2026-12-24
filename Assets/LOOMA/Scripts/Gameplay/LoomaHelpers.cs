using System.Collections.Generic;
using UnityEngine;
using K = Looma.LoomaUIKit;
using T = Looma.LoomaTheme;
using Icon = Looma.LoomaUITextures.Icon;

namespace Looma
{
    /// <summary>
    /// « Va le chercher ! » (demande d'Elie, 15/12/2026) : le joueur demande à un personnage de son équipe d'aller chercher
    /// l'animal qu'il ne trouve pas. Un petit avatar du personnage apparaît devant la caméra, court jusqu'à l'animal
    /// (il saute par-dessus l'eau), s'arrête à côté, saute et le montre du bras ; une étoile dorée brille au-dessus de l'animal.
    /// La caméra suit doucement le coureur (sauf si le joueur reprend la carte au doigt).
    ///
    /// Bouton rond en bas à droite (portrait du prochain personnage, au-dessus des pouvoirs s'il y en a) : un toucher ouvre
    /// la liste des animaux encore à trouver ; on choisit, le personnage part. Petit temps de recharge entre deux appels.
    /// Équipe : les personnages gagnés (mission finie) ; tant qu'aucun n'est gagné, Stony et Dimerss servent de guides.
    /// Le personnage choisi par le joueur (écran « Choisis ton personnage ») passe en tête.
    /// Les avatars sont des figurines simples, en attendant les modèles 3D animés des personnages.
    /// </summary>
    public class LoomaHelpers : MonoBehaviour
    {
        public float cooldown = 12f;

        /// <summary>Zones d'interface (bouton et liste), en pixels écran IMGUI : les gestes y sont ignorés.</summary>
        public static readonly List<Rect> UiRects = new List<Rect>();

        Material _body, _unlit;
        LoomaCameraRig _rig;
        readonly List<LoomaMissions.Character> _team = new List<LoomaMissions.Character>();
        readonly List<LoomaHelperRunner> _runners = new List<LoomaHelperRunner>();
        int _next;
        float _ready;
        bool _open;
        bool _follow;
        float _failAt = -99f;

        public void Init(Material creatures, Material unlit, LoomaCameraRig rig)
        {
            _body = creatures; _unlit = unlit; _rig = rig;
            foreach (var c in LoomaMissions.All) if (LoomaMissions.IsComplete(c)) _team.Add(c);
            if (_team.Count == 0)
                foreach (var c in LoomaMissions.All) if (c.name == "Stony" || c.name == "Dimerss") _team.Add(c);
            // le personnage choisi par le joueur part toujours en premier
            var me = LoomaPlayerChoice.Current;
            if (me != null) { _team.Remove(me); _team.Insert(0, me); }
        }

        void OnDisable() { UiRects.Clear(); }

        // ------------------------------------------------------------------ Ce qu'il reste à trouver

        static List<SpeciesInfo> Missing()
        {
            var list = new List<SpeciesInfo>();
            foreach (var s in LoomaDiscovery.All) if (!LoomaDiscovery.IsFound(s.id)) list.Add(s);
            foreach (var s in LoomaDiscovery.Rare) if (!LoomaDiscovery.IsRareFound(s.id)) list.Add(s);
            return list;
        }

        static bool IsRare(SpeciesId id) { foreach (var s in LoomaDiscovery.Rare) if (s.id == id) return true; return false; }

        /// <summary>Position de l'animal de cette espèce le plus proche de <paramref name="near"/> (les cachés sortent).</summary>
        public static bool Locate(SpeciesId id, Vector3 near, out Vector3 pos)
        {
            pos = default;
            float best = float.MaxValue;
            foreach (var c in FindObjectsByType<LoomaCreature>(FindObjectsSortMode.None))
            {
                if (c.species != id || !c.isActiveAndEnabled) continue;
                float d = (c.transform.position - near).sqrMagnitude;
                if (d < best) { best = d; pos = c.transform.position; }
            }
            if (best < float.MaxValue) return true;
            var fauna = LoomaAmbientFauna.Instance;
            if (fauna == null) return false;
            fauna.Unhide(id);
            return fauna.HintPosition(id, out pos);
        }

        // ------------------------------------------------------------------ Envoi d'un personnage

        void Send(SpeciesInfo s)
        {
            if (_team.Count == 0) return;
            var cam = _rig != null ? _rig.Camera : Camera.main;
            Vector3 look = _rig != null ? _rig.target : Vector3.zero;
            if (!Locate(s.id, look, out var animal)) { LoomaAudio.Play("ui_back", 0.6f); _failAt = Time.time; return; }

            var ch = _team[_next % _team.Count];
            _next++;
            // un seul coureur par personnage : s'il était déjà parti, il repart vers le nouvel animal
            LoomaHelperRunner runner = null;
            foreach (var r in _runners) if (r != null && r.Character == ch) runner = r;
            if (runner == null)
            {
                runner = new GameObject("Helper_" + ch.name).AddComponent<LoomaHelperRunner>();
                runner.transform.SetParent(transform, false);
                runner.Build(ch, _body, _unlit, StartPoint(cam, animal));
                _runners.Add(runner);
            }
            runner.Go(s.id, animal);
            _ready = Time.time + cooldown;
            _follow = true;
            LoomaAudio.Play("reward", 0.6f, 0.03f);
        }

        /// <summary>Point de départ : sur la terre ferme, en bas de l'écran (devant le joueur), sinon près de l'animal.</summary>
        static Vector3 StartPoint(Camera cam, Vector3 animal)
        {
            if (cam != null)
            {
                foreach (var vy in new[] { 0.22f, 0.32f, 0.45f, 0.6f })
                    foreach (var vx in new[] { 0.5f, 0.35f, 0.65f, 0.2f, 0.8f })
                    {
                        var ray = cam.ViewportPointToRay(new Vector3(vx, vy, 0f));
                        if (LoomaTerrainShape.Raycast(ray, out var hit, out bool onWater) && !onWater && LoomaHelperRunner.IsLand(hit.x, hit.z))
                            return new Vector3(hit.x, LoomaTerrainShape.Height(hit.x, hit.z), hit.z);
                    }
            }
            return LoomaHelperRunner.NearestLand(animal, animal + Vector3.back * 3f);
        }

        // ------------------------------------------------------------------ Caméra qui suit le coureur

        void LateUpdate()
        {
            _runners.RemoveAll(r => r == null);
            if (_rig == null || !_follow) return;
            if (_rig.Held || LoomaDive.Active || (_rig.Immersed && _rig.Free.Moved)) { _follow = false; return; } // le joueur reprend la main
            LoomaHelperRunner lead = null;
            foreach (var r in _runners) if (r.Showing && (lead == null || r.StartedAt > lead.StartedAt)) lead = r;
            if (lead == null) { _follow = false; return; }
            Vector3 p = lead.FocusPoint;
            Vector3 goal = new Vector3(Mathf.Clamp(p.x, _rig.panMin.x, _rig.panMax.x), _rig.target.y, Mathf.Clamp(p.z, _rig.panMin.y, _rig.panMax.y));
            _rig.target = Vector3.Lerp(_rig.target, goal, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 1.6f));
        }

        // ------------------------------------------------------------------ Interface

        static readonly Dictionary<string, Texture2D> _portraits = new Dictionary<string, Texture2D>();
        public static Texture2D PortraitOf(LoomaMissions.Character c)
        {
            if (c == null || string.IsNullOrEmpty(c.portrait)) return null;
            if (!_portraits.TryGetValue(c.portrait, out var t)) _portraits[c.portrait] = t = Resources.Load<Texture2D>(c.portrait);
            return t;
        }

        static readonly string[] Title = { "Qui doit-on chercher ?", "Who should we look for?", "¿A quién buscamos?" };
        static readonly string[] Label = { "Va chercher !", "Go find it!", "¡Búscalo!" };
        static readonly string[] Goes = { "{0} y va !", "{0} is on it!", "¡{0} va!" };
        static readonly string[] NotNow = { "Pas visible pour l'instant…", "Not around right now…", "No está a la vista ahora…" };

        void OnGUI()
        {
            UiRects.Clear();
            if (LoomaSplash.Active || LoomaHud.ModalOpen || LoomaHud.Paused) { _open = false; return; }
            GUI.depth = 6;
            foreach (var r in _runners) if (r != null) r.DrawBubble();
            if (_team.Count == 0 || LoomaDive.Active || LoomaDive.CameraUnderwater || Missing().Count == 0) { _open = false; return; }
            T.UpdateScale();
            var safe = T.Safe;
            var e = Event.current;

            // même colonne que les pouvoirs (en bas à droite), juste au-dessus d'eux
            float pd = T.U(64f), gap = T.U(30f);
            int powers = LoomaPowers.CountFor(LoomaLayout.Current != null ? LoomaLayout.Current.universe : "");
            float x = safe.xMax - T.U(14f) - pd, y = safe.yMax - T.U(40f) - pd - powers * (pd + gap);
            var br = new Rect(x, y, pd, pd);
            UiRects.Add(K.Grow(br, T.U(10f)));

            float left = _ready - Time.time;
            bool ok = left <= 0f;
            var ch = _team[_next % _team.Count];

            // liste des animaux encore à trouver, au-dessus du bouton
            if (_open)
            {
                var missing = Missing();
                if (missing.Count == 0) _open = false;
                else
                {
                    float rowH = T.U(40f), w = T.U(236f), pad = T.U(10f);
                    int n = Mathf.Min(missing.Count, 7);
                    float h = pad * 2f + T.U(28f) + n * (rowH + T.U(6f));
                    var pr = new Rect(br.xMax - w, br.y - T.U(10f) - h, w, h);
                    if (pr.y < safe.y + T.U(70f)) { pr.y = safe.y + T.U(70f); }
                    UiRects.Add(pr);
                    if (e.type == EventType.MouseDown && !pr.Contains(e.mousePosition) && !br.Contains(e.mousePosition)) { _open = false; e.Use(); }
                    else
                    {
                        K.Panel(pr, K.Surface.Glass, 18f);
                        K.Text(new Rect(pr.x + pad, pr.y + pad, pr.width - pad * 2f, T.U(24f)), Title[(int)LoomaLoc.Current], T.SizeBody, K.Weight.Bold, T.Text);
                        float ry = pr.y + pad + T.U(30f);
                        for (int i = 0; i < n; i++)
                        {
                            var s = missing[i];
                            var rr = new Rect(pr.x + pad, ry, pr.width - pad * 2f, rowH);
                            bool rare = IsRare(s.id);
                            if (K.GlassButton(rr, LoomaLoc.Get(s.key), rare ? Icon.Star : Icon.Leaf, true, false, "helper_" + s.id, T.SizeBody))
                            {
                                _open = false;
                                Send(s);
                                K.ResetAge("helper_goes");
                            }
                            ry += rowH + T.U(6f);
                        }
                    }
                }
            }

            // bouton rond : portrait du personnage qui partira, badge « boussole », anneau de recharge
            if (K.ButtonLogic(br, "helper_btn", out float p, ok)) _open = !_open;
            var r0 = K.Scale(br, 1f - 0.08f * p);
            if (ok) K.Glow(r0, T.A(T.Secondary, 0.3f + 0.15f * Mathf.Sin(Time.unscaledTime * 3f)), pd * 0.5f / T.K, 12f);
            var c = GUI.color;
            if (!ok) GUI.color = new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f, c.a);
            K.Avatar(r0, PortraitOf(ch), ch.name.Substring(0, 1));
            GUI.color = c;
            float bd = pd * 0.34f;
            var badge = new Rect(r0.xMax - bd * 0.85f, r0.yMax - bd * 0.95f, bd, bd);
            K.Tex(K.Grow(badge, T.U(2f)), LoomaUITextures.Disc(), T.Background);
            K.Tex(badge, LoomaUITextures.Disc(), ok ? T.Secondary : T.Stone);
            K.IconAt(K.Scale(badge, 0.62f), Icon.Compass, T.TextDark);
            if (!ok)
            {
                K.Tex(K.Grow(r0, T.U(4f)), LoomaUITextures.Ring(1f - left / Mathf.Max(0.01f, cooldown), 128, 0.08f), T.Secondary);
                K.Text(r0, Mathf.CeilToInt(left).ToString(), 20f, K.Weight.Bold, Color.white, TextAnchor.MiddleCenter, true);
            }

            // étiquette sous le bouton : au début du niveau, puis « Stony y va ! » juste après un envoi
            string label = Label[(int)LoomaLoc.Current];
            float la = 1f - Mathf.Clamp01((Time.timeSinceLevelLoad - 6f) / 0.8f);
            if (_runners.Count > 0 && K.Age("helper_goes") < 2.5f)
            {
                var last = _runners[_runners.Count - 1];
                if (last != null) { label = string.Format(Goes[(int)LoomaLoc.Current], last.Character.name); la = 1f - Mathf.Clamp01((K.Age("helper_goes") - 2f) / 0.5f); }
            }
            if (Time.time - _failAt < 2.5f) { label = NotNow[(int)LoomaLoc.Current]; la = 1f - Mathf.Clamp01((Time.time - _failAt - 2f) / 0.5f); }
            if (la > 0.01f)
            {
                float cw = Mathf.Max(pd, K.ChipWidth(label, T.U(20f)));
                var kc = GUI.color; GUI.color = new Color(kc.r, kc.g, kc.b, kc.a * la);
                K.Chip(new Rect(Mathf.Min(br.center.x - cw * 0.5f, safe.xMax - cw - T.U(4f)), br.yMax + T.U(2f), cw, T.U(20f)), label, T.A(T.Background, 0.75f), T.Text);
                GUI.color = kc;
            }
        }
    }

    /// <summary>
    /// Un petit avatar coureur : figurine aux couleurs du personnage (tenue = couleur du personnage), jambes et bras animés.
    /// Court vers l'animal, saute par-dessus l'eau, s'arrête à côté et le montre ; fête la découverte puis repart.
    /// </summary>
    public class LoomaHelperRunner : MonoBehaviour
    {
        enum Phase { Run, Show, Cheer, Leave }

        public LoomaMissions.Character Character { get; private set; }
        public float StartedAt { get; private set; }
        public bool Showing => _phase == Phase.Run || (_phase == Phase.Show && _t < 2.5f);
        public Vector3 FocusPoint => _phase == Phase.Run ? transform.position : Vector3.Lerp(transform.position, _animal, 0.5f);

        const float Speed = 2.4f, Height = 0.55f;

        Transform _root, _legL, _legR, _armL, _armR, _star;
        Material _starMat;
        Phase _phase;
        SpeciesId _species;
        Vector3 _animal, _dest;
        float _t, _cycle, _retrack, _scale, _wasOverWater;
        bool _inWater;

        public static bool IsLand(float x, float z) => LoomaTerrainShape.InsideIsland(x, z, 0.4f) && !LoomaTerrainShape.IsWater(x, z, 0.0f);

        /// <summary>Le point de terre ferme le plus proche de <paramref name="target"/>, en revenant vers <paramref name="from"/>.</summary>
        public static Vector3 NearestLand(Vector3 target, Vector3 from)
        {
            var dir = from - target; dir.y = 0f;
            float len = dir.magnitude;
            if (len > 0.01f)
            {
                dir /= len;
                for (float d = 0f; d <= len; d += 0.1f)
                {
                    var q = target + dir * d;
                    if (IsLand(q.x, q.z)) return Ground(q);
                }
            }
            for (float rad = 0.4f; rad <= 4f; rad += 0.3f)
                for (int a = 0; a < 16; a++)
                {
                    float ang = a * Mathf.PI / 8f;
                    var q = target + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * rad;
                    if (IsLand(q.x, q.z)) return Ground(q);
                }
            return Ground(from);
        }

        static Vector3 Ground(Vector3 p) => new Vector3(p.x, Mathf.Max(LoomaTerrainShape.Height(p.x, p.z), LoomaTerrainShape.WaterLevel), p.z);

        // ------------------------------------------------------------------ Figurine

        public void Build(LoomaMissions.Character ch, Material body, Material unlit, Vector3 start)
        {
            Character = ch;
            transform.position = Ground(start);
            _root = new GameObject("Body").transform;
            _root.SetParent(transform, false);

            Color outfit = new Color(0.25f, 0.75f, 0.55f);
            if (!string.IsNullOrEmpty(ch.accent_color)) ColorUtility.TryParseHtmlString(ch.accent_color, out outfit);
            int num = 0; if (ch.code != null && ch.code.Length >= 6) int.TryParse(ch.code.Substring(4), out num);
            bool girl = num >= 1 && num <= 10;
            float tone = Mathf.Repeat(num * 0.37f, 1f);
            Color skin = Color.Lerp(new Color(0.30f, 0.18f, 0.11f), new Color(0.46f, 0.29f, 0.18f), tone);
            Color hair = new Color(0.07f, 0.05f, 0.05f);
            Color pants = Color.Lerp(outfit, new Color(0.12f, 0.13f, 0.18f), 0.65f);
            Color shoe = new Color(0.95f, 0.95f, 0.93f);
            Color trim = Color.Lerp(outfit, Color.white, 0.45f);

            float H = Height;
            // tronc + tête + cheveux (un seul maillage)
            var mb = new MeshBuilder();
            mb.AddTube(new Vector3(0f, H * 0.36f, 0f), new Vector3(0f, H * 0.62f, 0f), H * 0.16f, H * 0.13f, 10, outfit, trim, true);
            mb.AddTube(new Vector3(0f, H * 0.33f, 0f), new Vector3(0f, H * 0.40f, 0f), H * 0.165f, H * 0.165f, 10, pants, pants);
            mb.AddTube(new Vector3(0f, H * 0.62f, 0f), new Vector3(0f, H * 0.68f, 0f), H * 0.05f, H * 0.05f, 6, skin, skin);
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, H * 0.80f, 0f), Quaternion.identity, Vector3.one * H * 0.15f), 2, 0f, 1f, 0, false, (d, n) => skin);
            // cheveux : calotte (et chignon pour les filles), visage dégagé vers l'avant (+z)
            mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, H * 0.85f, -H * 0.02f), Quaternion.identity, new Vector3(1.06f, 0.9f, 1.06f) * H * 0.15f), 2, 0.06f, 3f, num, false,
                (d, n) => d.z > 0.35f && d.y < 0.55f ? new Color(0, 0, 0, 0) : hair);
            if (girl) mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, H * 1.0f, -H * 0.06f), Quaternion.identity, Vector3.one * H * 0.075f), 1, 0.05f, 3f, num, false, (d, n) => hair);
            // yeux
            foreach (float sx in new[] { -1f, 1f })
                mb.AddBlob(Matrix4x4.TRS(new Vector3(sx * H * 0.05f, H * 0.81f, H * 0.138f), Quaternion.identity, Vector3.one * H * 0.022f), 1, 0f, 1f, 0, false, (d, n) => new Color(0.05f, 0.04f, 0.04f));
            var mesh = mb.ToMesh("LOOMA_Helper_" + ch.name);
            RemoveHidden(mesh);
            Part("Torso", mesh, body, _root);

            // jambes et bras : pivots aux hanches et aux épaules
            _legL = Limb("LegL", new Vector3(-H * 0.07f, H * 0.34f, 0f), H * 0.34f, H * 0.055f, pants, shoe, body, true);
            _legR = Limb("LegR", new Vector3(H * 0.07f, H * 0.34f, 0f), H * 0.34f, H * 0.055f, pants, shoe, body, true);
            _armL = Limb("ArmL", new Vector3(-H * 0.18f, H * 0.6f, 0f), H * 0.26f, H * 0.04f, outfit, skin, body, false);
            _armR = Limb("ArmR", new Vector3(H * 0.18f, H * 0.6f, 0f), H * 0.26f, H * 0.04f, outfit, skin, body, false);

            // étoile dorée au-dessus de l'animal montré
            _starMat = new Material(unlit);
            _star = Part("Star", BuildStar(), _starMat, transform).transform;
            _star.SetParent(transform.parent, true);
            _star.gameObject.SetActive(false);

            _scale = 0f;
            transform.localScale = Vector3.one * 0.01f;
        }

        /// <summary>Les sommets marqués alpha = 0 (visage sous la calotte de cheveux) sont retirés du maillage.</summary>
        static void RemoveHidden(Mesh m)
        {
            var cols = m.colors; var tris = m.triangles;
            var keep = new List<int>(tris.Length);
            for (int i = 0; i < tris.Length; i += 3)
                if (cols[tris[i]].a > 0.01f || cols[tris[i + 1]].a > 0.01f || cols[tris[i + 2]].a > 0.01f)
                { keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]); }
            for (int i = 0; i < cols.Length; i++) cols[i].a = 0f; // alpha = vent dans le shader : la figurine ne bouge pas au vent
            m.colors = cols;
            m.triangles = keep.ToArray();
        }

        Transform Limb(string name, Vector3 pivot, float len, float r, Color top, Color end, Material mat, bool foot)
        {
            var piv = new GameObject(name).transform;
            piv.SetParent(_root, false);
            piv.localPosition = pivot;
            var mb = new MeshBuilder();
            mb.AddTube(Vector3.zero, Vector3.down * len * 0.8f, r, r * 0.9f, 7, top, top);
            if (foot) mb.AddBlob(Matrix4x4.TRS(new Vector3(0f, -len * 0.92f, r * 0.6f), Quaternion.identity, new Vector3(r * 1.3f, r * 0.9f, r * 2f)), 1, 0f, 1f, 0, false, (d, n) => end);
            else mb.AddBlob(Matrix4x4.TRS(Vector3.down * len * 0.88f, Quaternion.identity, Vector3.one * r * 1.25f), 1, 0f, 1f, 0, false, (d, n) => end);
            var m = mb.ToMesh("LOOMA_Helper_" + name);
            RemoveHidden(m);
            Part("Mesh", m, mat, piv);
            return piv;
        }

        static GameObject Part(string name, Mesh m, Material mat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.receiveShadows = false;
            return go;
        }

        static Mesh BuildStar()
        {
            var m = new Mesh { name = "LOOMA_HelperRunnerStar" };
            float r = 0.11f, h = 0.19f;
            var v = new[] { new Vector3(0, h, 0), new Vector3(0, -h, 0), new Vector3(r, 0, 0), new Vector3(0, 0, r), new Vector3(-r, 0, 0), new Vector3(0, 0, -r) };
            m.vertices = v;
            m.triangles = new[] { 0, 3, 2, 0, 4, 3, 0, 5, 4, 0, 2, 5, 1, 2, 3, 1, 3, 4, 1, 4, 5, 1, 5, 2 };
            var c = new Color[v.Length]; for (int i = 0; i < c.Length; i++) c[i] = Color.white;
            m.colors = c;
            m.RecalculateNormals();
            return m;
        }

        // ------------------------------------------------------------------ Comportement

        public void Go(SpeciesId species, Vector3 animal)
        {
            _species = species;
            _animal = animal;
            _phase = Phase.Run;
            _t = 0f; _retrack = 0f;
            StartedAt = Time.time;
            _dest = Destination();
            LoomaDiscovery.Discovered -= OnDiscovered;
            LoomaDiscovery.Discovered += OnDiscovered;
        }

        void OnDestroy()
        {
            LoomaDiscovery.Discovered -= OnDiscovered;
            if (_star != null) Destroy(_star.gameObject);
        }

        void OnDiscovered(SpeciesInfo s)
        {
            if (s.id != _species || _phase == Phase.Leave) return;
            _phase = Phase.Cheer; _t = 0f;
        }

        /// <summary>À côté de l'animal, sur la terre ferme (s'il nage, sur la rive la plus proche).</summary>
        Vector3 Destination()
        {
            var me = transform.position;
            var flat = new Vector3(_animal.x, 0f, _animal.z);
            var dir = new Vector3(me.x - _animal.x, 0f, me.z - _animal.z);
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.back;
            dir.Normalize();
            var beside = flat + dir * 0.45f;
            _inWater = LoomaTerrainShape.IsWater(_animal.x, _animal.z, 0.05f);
            if (IsLand(beside.x, beside.z)) return Ground(beside);
            return NearestLand(flat, new Vector3(me.x, 0f, me.z));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            // apparition / disparition en « pop »
            float want = _phase == Phase.Leave ? 0f : 1f;
            _scale = Mathf.MoveTowards(_scale, want, dt * (want > 0f ? 3f : 2.5f));
            float pop = want > 0f ? K.EaseOutBack(_scale) : _scale;
            transform.localScale = Vector3.one * Mathf.Max(0.01f, pop);
            if (_phase == Phase.Leave && _scale <= 0f) { Destroy(gameObject); return; }

            // l'animal bouge : on le suit
            if (_phase == Phase.Run || _phase == Phase.Show)
            {
                _retrack -= dt;
                if (_retrack <= 0f)
                {
                    _retrack = 0.4f;
                    if (LoomaHelpers.Locate(_species, _animal, out var a)) { _animal = a; if (_phase == Phase.Run || (Flat(a - transform.position).magnitude > 1.4f)) { _dest = Destination(); if (_phase == Phase.Show && Flat(_dest - transform.position).magnitude > 0.6f) { _phase = Phase.Run; } } }
                    else { _phase = Phase.Leave; }
                }
            }

            switch (_phase)
            {
                case Phase.Run: Run(dt); break;
                case Phase.Show: Show(); if (_t > 25f) _phase = Phase.Leave; break;
                case Phase.Cheer: Cheer(); if (_t > 2.2f) { _phase = Phase.Leave; LoomaAudio.Play("ui_back", 0.4f); } break;
                case Phase.Leave: Pose(0f, 0f, 0f, 0f); break;
            }
            UpdateStar(dt);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void Run(float dt)
        {
            var pos = transform.position;
            var to = Flat(_dest - pos);
            float dist = to.magnitude;
            if (dist < 0.05f)
            {
                _phase = Phase.Show; _t = 0f;
                LoomaAudio.Play("discovery", 0.5f, 0.04f);
                return;
            }
            var dir = to / dist;
            float step = Mathf.Min(dist, Speed * dt);
            pos += dir * step;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-dt * 12f));
            _cycle += step * 5.2f;

            float ground = LoomaTerrainShape.Height(pos.x, pos.z);
            bool overWater = ground < LoomaTerrainShape.WaterLevel - 0.02f;
            float baseY = Mathf.Max(ground, LoomaTerrainShape.WaterLevel);
            float bounce;
            if (overWater)
            {
                // bonds par-dessus l'eau, avec un petit plouf à chaque appui
                float hop = Mathf.Abs(Mathf.Sin(_cycle * 0.5f));
                if (_wasOverWater > 0.5f && hop < 0.15f && _wasOverWater < 1.5f) { LoomaWater.Instance?.Disturb(new Vector3(pos.x, 0f, pos.z), 0.18f, -0.05f); _wasOverWater = 2f; }
                if (hop > 0.5f) _wasOverWater = 1f;
                bounce = 0.05f + hop * 0.32f;
            }
            else { bounce = Mathf.Abs(Mathf.Sin(_cycle)) * 0.035f; _wasOverWater = 0f; }
            pos.y = baseY + bounce;
            transform.position = pos;
            float swing = overWater ? 35f : 50f;
            Pose(Mathf.Sin(_cycle) * swing, -Mathf.Sin(_cycle) * 45f, Mathf.Sin(_cycle) * 45f, 8f);
        }

        void Show()
        {
            var pos = transform.position;
            var look = Flat(_animal - pos);
            if (look.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look.normalized), 1f - Mathf.Exp(-Time.deltaTime * 8f));
            // deux petits sauts à l'arrivée, puis un rebond doux toutes les 2 s
            float j = _t < 1.2f ? Mathf.Abs(Mathf.Sin(_t * Mathf.PI * 1.7f)) * 0.14f : Mathf.Max(0f, Mathf.Sin(_t * Mathf.PI)) * (Mathf.Repeat(_t, 2f) < 1f ? 0.05f : 0f);
            pos.y = Mathf.Max(LoomaTerrainShape.Height(pos.x, pos.z), LoomaTerrainShape.WaterLevel) + j;
            transform.position = pos;
            // bras droit tendu vers l'animal (en l'air s'il vole), bras gauche qui fait signe
            float up = Mathf.Clamp((_animal.y - pos.y) * 40f, -10f, 60f);
            _armR.localRotation = Quaternion.Euler(-(95f + up), 0f, 0f);
            _armL.localRotation = Quaternion.Euler(0f, 0f, -150f + Mathf.Sin(_t * 9f) * 22f);
            _legL.localRotation = Quaternion.identity; _legR.localRotation = Quaternion.identity;
            _root.localRotation = Quaternion.Euler(4f, 0f, 0f);
        }

        void Cheer()
        {
            var pos = transform.position;
            pos.y = Mathf.Max(LoomaTerrainShape.Height(pos.x, pos.z), LoomaTerrainShape.WaterLevel) + Mathf.Abs(Mathf.Sin(_t * Mathf.PI * 2.2f)) * 0.18f;
            transform.position = pos;
            transform.Rotate(0f, Time.deltaTime * 260f, 0f);
            _armL.localRotation = Quaternion.Euler(0f, 0f, -160f);
            _armR.localRotation = Quaternion.Euler(0f, 0f, 160f);
        }

        void Pose(float legs, float armL, float armR, float lean)
        {
            _legL.localRotation = Quaternion.Euler(legs, 0f, 0f);
            _legR.localRotation = Quaternion.Euler(-legs, 0f, 0f);
            _armL.localRotation = Quaternion.Euler(armL, 0f, -8f);
            _armR.localRotation = Quaternion.Euler(armR, 0f, 8f);
            _root.localRotation = Quaternion.Euler(lean, 0f, 0f);
        }

        float _starFade;
        void UpdateStar(float dt)
        {
            bool on = _phase == Phase.Show;
            _starFade = Mathf.MoveTowards(_starFade, on ? 1f : 0f, dt * 2f);
            if (_starFade <= 0f) { if (_star.gameObject.activeSelf) _star.gameObject.SetActive(false); return; }
            if (!_star.gameObject.activeSelf) _star.gameObject.SetActive(true);
            float t = Time.time;
            _star.position = _animal + Vector3.up * (0.55f + Mathf.Sin(t * 2.4f) * 0.07f);
            _star.rotation = Quaternion.Euler(0f, t * 120f, 0f);
            _star.localScale = Vector3.one * (1f + Mathf.Sin(t * 6f) * 0.15f) * _starFade;
            _starMat.SetColor("_BaseColor", new Color(1f, 0.86f, 0.42f, 0.95f * _starFade));
        }

        // ------------------------------------------------------------------ Bulle au-dessus de la tête (IMGUI)

        static readonly string[] Here = { "Ici !", "Here!", "¡Aquí!" };
        static readonly string[] HereWater = { "Là, dans l'eau !", "There, in the water!", "¡Ahí, en el agua!" };
        static readonly string[] Bravo = { "Bravo !", "Well done!", "¡Bravo!" };

        public void DrawBubble()
        {
            var cam = Camera.main;
            if (cam == null || _scale < 0.3f) return;
            var head = transform.position + Vector3.up * (Height * 1.25f * transform.localScale.y);
            var sp = cam.WorldToScreenPoint(head);
            if (sp.z < 0f) return;
            T.UpdateScale();
            var pt = new Vector2(sp.x, Screen.height - sp.y);
            var safe = T.Safe;
            bool off = !safe.Contains(pt);
            float d = T.U(off ? 44f : 36f);
            Texture2D portrait = LoomaHelpers.PortraitOf(Character);

            if (off)
            {
                // hors de l'écran : le portrait se pose sur le bord, tourné vers le coureur
                var c = safe.center;
                var v = pt - c;
                float kx = Mathf.Abs(v.x) > 0.001f ? (safe.width * 0.5f - d) / Mathf.Abs(v.x) : float.MaxValue;
                float ky = Mathf.Abs(v.y) > 0.001f ? (safe.height * 0.5f - d) / Mathf.Abs(v.y) : float.MaxValue;
                var e = c + v * Mathf.Min(kx, ky, 1f);
                var r = new Rect(e.x - d * 0.5f, e.y - d * 0.5f, d, d);
                K.Glow(r, T.A(T.Secondary, 0.45f), d * 0.5f / T.K, 10f);
                K.Avatar(r, portrait, Character.name.Substring(0, 1));
                return;
            }

            string msg = null;
            if (_phase == Phase.Show) msg = (_inWater ? HereWater : Here)[(int)LoomaLoc.Current];
            else if (_phase == Phase.Cheer) msg = Bravo[(int)LoomaLoc.Current];

            var ar = new Rect(pt.x - d * 0.5f, pt.y - d, d, d);
            if (msg == null) { K.Avatar(ar, portrait, Character.name.Substring(0, 1)); return; }

            float h = T.U(36f);
            float tw = K.TextWidth(msg, T.SizeBody, K.Weight.Bold);
            float w = d + T.U(10f) + tw + T.U(14f);
            float pop = K.EaseOutBack(Mathf.Clamp01(_t / 0.35f));
            var br = new Rect(pt.x - w * 0.5f, pt.y - h - T.U(6f), w, h);
            br = K.Scale(br, pop);
            K.Panel(br, K.Surface.Light, 18f);
            K.Avatar(new Rect(br.x + T.U(3f), br.y + (br.height - d * pop) * 0.5f, d * pop, d * pop), portrait, Character.name.Substring(0, 1));
            K.Text(new Rect(br.x + d * pop + T.U(8f), br.y, br.width - d * pop - T.U(10f), br.height), msg, T.SizeBody * pop, K.Weight.Bold, T.TextDark, TextAnchor.MiddleLeft);
        }
    }
}
