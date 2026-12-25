using System.Collections.Generic;
using UnityEngine;
using Icon = Looma.LoomaUITextures.Icon;
using K = Looma.LoomaUIKit;
using T = Looma.LoomaTheme;

namespace Looma
{
    /// <summary>
    /// Commandes du déplacement libre (vue immersive) : joystick en bas à gauche, boutons monter et descendre à droite.
    /// L'interface du jeu (OnGUI) ne suit qu'un doigt à la fois : les doigts sont donc lus par LoomaGestures,
    /// et chacun est attribué à sa commande dès qu'il se pose. Les autres doigts continuent de tourner la vue.
    /// </summary>
    public class LoomaMoveControls : MonoBehaviour
    {
        const int None = int.MinValue;

        /// <summary>Joystick : x = côté, y = avant, longueur de 0 à 1.</summary>
        public static Vector2 Stick { get; private set; }
        /// <summary>+1 monter, -1 descendre.</summary>
        public static float Rise { get; private set; }

        static int _stickId = None, _upId = None, _downId = None;
        static Vector2 _origin, _landed;
        static float _landedAt;
        static bool _slid;
        static readonly HashSet<int> _known = new HashSet<int>();
        static float _alpha;

        /// <summary>Hauteur prise par le joystick en bas de l'écran : les astuces s'affichent au-dessus.</summary>
        public static float HintLift => _alpha > 0.5f ? T.U(142f) : 0f;

        static float Radius => T.U(56f);
        static Vector2 Home { get { var s = T.Safe; return new Vector2(s.x + T.U(84f), s.yMax - T.U(92f)); } }
        static Rect UpRect { get { var s = T.Safe; float d = T.U(54f); return new Rect(s.xMax - T.U(14f) - d, s.center.y + T.U(4f), d, d); } }
        static Rect DownRect { get { var r = UpRect; r.y += r.height + T.U(10f); return r; } }

        public static bool Owns(int id) => id == _stickId || id == _upId || id == _downId;

        void OnDisable() { Release(); _known.Clear(); _alpha = 0f; }

        static void Release() { _stickId = _upId = _downId = None; Stick = Vector2.zero; Rise = 0f; }

        /// <summary>Attribue les doigts qui viennent de se poser et lit les commandes. Un toucher bref sur le joystick reste un toucher du décor.</summary>
        public static void Read(List<KeyValuePair<int, Vector2>> touches, bool active, ref Vector2? quickTap)
        {
            if (!active) Release();
            bool stick = false, up = false, down = false;
            foreach (var t in touches)
            {
                var gui = new Vector2(t.Value.x, Screen.height - t.Value.y);
                if (active && !_known.Contains(t.Key))
                {
                    if (_upId == None && K.Grow(UpRect, T.U(5f)).Contains(gui)) _upId = t.Key;
                    else if (_downId == None && K.Grow(DownRect, T.U(5f)).Contains(gui)) _downId = t.Key;
                    else if (_stickId == None && (gui - Home).magnitude < Radius * 1.6f && !LoomaHud.IsOverUI(t.Value))
                    {
                        _stickId = t.Key; _origin = _landed = gui; _landedAt = Time.unscaledTime; _slid = false;
                    }
                }
                if (t.Key == _upId) up = true;
                if (t.Key == _downId) down = true;
                if (t.Key != _stickId) continue;
                stick = true;
                Vector2 d = gui - _origin;
                float r = Radius * 0.85f;
                if (d.magnitude > r) { _origin = gui - d.normalized * r; d = gui - _origin; } // le socle suit un doigt qui va plus loin
                if ((gui - _landed).magnitude > T.U(9f)) _slid = true;
                float m = Mathf.InverseLerp(0.12f, 1f, d.magnitude / r);
                Stick = d.sqrMagnitude > 0.01f ? new Vector2(d.x, -d.y).normalized * m : Vector2.zero;
            }
            if (!stick)
            {
                if (_stickId != None && !_slid && Time.unscaledTime - _landedAt < 0.3f) quickTap = new Vector2(_landed.x, Screen.height - _landed.y);
                _stickId = None; Stick = Vector2.zero;
            }
            if (!up) _upId = None;
            if (!down) _downId = None;
            Rise = (up ? 1f : 0f) - (down ? 1f : 0f);
            _known.Clear();
            foreach (var t in touches) _known.Add(t.Key);
        }

        LoomaCameraRig _rig;
        public void Init(LoomaCameraRig rig) { _rig = rig; }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            bool show = _rig != null && _rig.FreeRoam && !LoomaSplash.Active && !LoomaHud.ModalOpen && !LoomaHud.Paused;
            _alpha = Mathf.MoveTowards(_alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            if (_alpha <= 0.01f) return;
            GUI.depth = 9;
            T.UpdateScale();
            var c = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * _alpha);

            bool held = _stickId != None;
            Vector2 at = held ? _origin : Home;
            float r = Radius, k = T.U(25f);
            var disc = new Rect(at.x - r, at.y - r, r * 2f, r * 2f);
            K.Tex(disc, LoomaUITextures.Disc(), T.A(T.Background, held ? 0.34f : 0.24f));
            K.Tex(disc, LoomaUITextures.Ring(1f, 128, 0.035f), T.A(T.Text, held ? 0.75f : 0.45f));
            Vector2 knob = at + new Vector2(Stick.x, -Stick.y) * r * 0.62f;
            K.Tex(new Rect(knob.x - k, knob.y - k, k * 2f, k * 2f), LoomaUITextures.Disc(), T.A(held ? T.SecondaryLight : T.Text, held ? 0.95f : 0.6f));

            Arrow(UpRect, -90f, _upId != None);
            Arrow(DownRect, 90f, _downId != None);
            GUI.color = c;
        }

        static void Arrow(Rect r, float angle, bool held)
        {
            if (held) r = K.Scale(r, 0.93f);
            K.Panel(r, K.Surface.GlassLite, r.width * 0.5f / T.K, false);
            if (held) K.Tex(K.Grow(r, T.U(2f)), LoomaUITextures.Ring(1f, 128, 0.05f), T.A(T.Accent, 0.85f));
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, r.center);
            K.IconAt(K.Inset(r, 14f), Icon.Next, held ? T.Accent : T.Text);
            GUI.matrix = m;
        }
    }
}
