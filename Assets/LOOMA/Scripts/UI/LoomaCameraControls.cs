using System.Collections.Generic;
using UnityEngine;
using Icon = Looma.LoomaUITextures.Icon;
using K = Looma.LoomaUIKit;
using T = Looma.LoomaTheme;

namespace Looma
{
    /// <summary>
    /// Rotation à 360° de la plateforme (demande d'Elie, 15/12/2026 : « je veux être capable de tourner la plateforme à 360° »).
    ///
    /// Petite colonne à droite, sous le bouton pause : tourner à gauche, boussole, tourner à droite.
    /// La boussole montre l'orientation ; la toucher remet la vue d'origine. Les mêmes boutons tournent la vue sous l'eau.
    /// Les gestes (deux doigts qui tournent, clic droit glissé, Q / E, flèches) sont dans LoomaGestures et LoomaDive.
    /// </summary>
    public class LoomaCameraControls : MonoBehaviour
    {
        /// <summary>Zones des boutons (pixels IMGUI) : les gestes y sont ignorés.</summary>
        public static readonly List<Rect> UiRects = new List<Rect>();

        const float Step = 45f;
        const string HintKey = "looma_rotate_hint_done";
        const string LookKey = "looma_look_hint_done"; // le geste n'est pas le même en vue immersive
        const string HorizonKey = "looma_horizon_seen";

        LoomaCameraRig _rig;
        bool _hintDone, _lookDone;
        float _hintAlpha;

        public void Init(LoomaCameraRig rig)
        {
            _rig = rig;
            _hintDone = PlayerPrefs.GetInt(HintKey, 0) == 1;
            _lookDone = PlayerPrefs.GetInt(LookKey, 0) == 1;
        }

        void OnDisable() { UiRects.Clear(); }

        float Heading
        {
            get
            {
                if (LoomaDive.Active && LoomaDive.Instance != null) return LoomaDive.Instance.Heading;
                return _rig != null ? _rig.Heading : 0f;
            }
        }

        bool Turned => LoomaDive.Active ? Mathf.Abs(Heading) > 2f : _rig != null && _rig.Turned;

        void Turn(float deg)
        {
            if (LoomaDive.Active) { if (LoomaDive.CanSteer) LoomaDive.Instance.TurnStep(deg); }
            else _rig?.RotateStep(deg);
            DoneHint();
        }

        void Recenter()
        {
            if (LoomaDive.Active) { if (LoomaDive.CanSteer) LoomaDive.Instance.TurnHome(); }
            else _rig?.Recenter();
        }

        static bool Immersive => LoomaImmersion.Instance != null && LoomaImmersion.Instance.On && !LoomaDive.Active;
        bool HintDone => Immersive ? _lookDone : _hintDone;

        void DoneHint()
        {
            if (HintDone) return;
            if (Immersive) { _lookDone = true; PlayerPrefs.SetInt(LookKey, 1); }
            else { _hintDone = true; PlayerPrefs.SetInt(HintKey, 1); }
        }

        void Update()
        {
            // une première rotation, quelle qu'elle soit, suffit à apprendre le geste
            if (!HintDone && Turned && Time.timeSinceLevelLoad > 1f) DoneHint();
        }

        void OnGUI()
        {
            UiRects.Clear();
            if (_rig != null && _rig.Veil > 0f && Event.current.type == EventType.Repaint)
            {
                var was = GUI.color;
                GUI.color = new Color(0.93f, 0.97f, 0.96f, Mathf.SmoothStep(0f, 1f, _rig.Veil));
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = was;
            }
            if (_rig == null || LoomaSplash.Active || LoomaHud.ModalOpen || LoomaHud.Paused) return;
            if (LoomaDive.Active && !LoomaDive.CanSteer) return; // pendant la traversée de la surface
            GUI.depth = 7;
            T.UpdateScale();
            var safe = T.Safe;

            // même grille que le HUD : pause en haut à droite (52), ligne des découvertes (44), marée éventuelle
            float m = T.U(12f), top = safe.y + T.U(8f);
            float y = top + T.U(52f) + T.U(8f) + T.U(44f) + T.U(14f);
            if (LoomaTide.Active) y += T.U(34f);
            float d = T.U(46f), gap = T.U(8f);
            float x = safe.xMax - m - d + T.U(3f);

            // déplacement libre : le doigt tourne déjà la vue dans tous les sens, les flèches seraient en trop
            bool free = _rig.FreeRoam;
            var left = new Rect(x, y, d, d);
            var comp = new Rect(x, free ? y : y + d + gap, d, d);
            var right = new Rect(x, y + 2f * (d + gap), d, d);
            foreach (var r in free ? new[] { comp } : new[] { left, comp, right }) UiRects.Add(K.Grow(r, T.U(4f)));

            if (!free && K.IconButton(left, Icon.Back, "cam_rot_l", false, K.Surface.GlassLite)) Turn(-Step);

            // boussole : l'aiguille garde le nord du niveau ; anneau doré quand la vue est tournée
            bool turned = Turned;
            if (K.ButtonLogic(comp, "cam_comp", out float p)) Recenter();
            var cr = K.Scale(comp, 1f - 0.08f * p);
            K.Panel(cr, K.Surface.GlassLite, d * 0.5f / T.K, false);
            if (turned) K.Tex(K.Grow(cr, T.U(2f)), LoomaUITextures.Ring(1f, 128, 0.05f), T.A(T.Accent, 0.85f));
            var mat = GUI.matrix;
            GUIUtility.RotateAroundPivot(Heading, cr.center);
            K.IconAt(K.Inset(cr, 9f), Icon.Compass, turned ? T.Accent : T.Text);
            GUI.matrix = mat;

            if (!free && K.IconButton(right, Icon.Next, "cam_rot_r", false, K.Surface.GlassLite)) Turn(Step);

            // vue immersive (niveaux où elle existe) : bascule entre la vue de jeu et l'horizon
            var im = LoomaImmersion.Instance;
            if (im != null && !LoomaDive.Active && !LoomaDive.CameraUnderwater)
            {
                var hz = new Rect(x, y + (free ? 1f : 3f) * (d + gap), d, d);
                UiRects.Add(K.Grow(hz, T.U(4f)));
                if (im.On) K.Tex(K.Grow(hz, T.U(2f)), LoomaUITextures.Ring(1f, 128, 0.05f), T.A(T.Accent, 0.85f));
                if (K.IconButton(hz, Icon.Horizon, "cam_horizon", false, K.Surface.GlassLite)) { im.Toggle(); PlayerPrefs.SetInt(HorizonKey, 1); }
                // le nom de la vue où mène le bouton, tant qu'il n'a jamais servi
                if (PlayerPrefs.GetInt(HorizonKey, 0) == 0)
                {
                    float lw = T.U(120f), lh = T.U(28f);
                    var lr = new Rect(x - lw - T.U(8f), hz.center.y - lh * 0.5f, lw, lh);
                    K.Panel(lr, K.Surface.Glass, 14f, true);
                    K.Text(lr, Txt(im.On ? "above" : "horizon"), T.SizeCaption + 1f, K.Weight.SemiBold, T.Text, TextAnchor.MiddleCenter, false, true);
                }
            }

            // astuce : tant que le joueur n'a jamais tourné la vue, une bulle explique le geste
            _hintAlpha = LoomaDive.CameraUnderwater ? 0f : Mathf.MoveTowards(_hintAlpha, !HintDone && !LoomaDive.CameraUnderwater && Time.timeSinceLevelLoad > 2.5f && Time.timeSinceLevelLoad < 14f ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            if (_hintAlpha > 0.01f)
            {
                string msg = Txt(Immersive ? TouchDevice ? "hint_look" : "hint_look_pc" : TouchDevice ? "hint" : "hint_pc");
                float w = Mathf.Min(T.U(230f), x - safe.x - T.U(20f));
                float h = K.TextHeight(msg, T.SizeCaption + 1f, K.Weight.SemiBold, w - T.U(20f)) + T.U(16f);
                var hr = new Rect(x - w - T.U(10f), comp.center.y - h * 0.5f, w, h);
                var c = GUI.color; GUI.color = new Color(c.r, c.g, c.b, c.a * _hintAlpha);
                K.Panel(hr, K.Surface.Glass, 14f, true);
                K.Text(K.Inset(hr, 8f), msg, T.SizeCaption + 1f, K.Weight.SemiBold, T.Text, TextAnchor.MiddleCenter, false, true);
                GUI.color = c;
            }
        }

        static bool TouchDevice
        {
            get
            {
                if (Application.isMobilePlatform) return true;
#if ENABLE_INPUT_SYSTEM
                return UnityEngine.InputSystem.Touchscreen.current != null;
#else
                return Input.touchSupported;
#endif
            }
        }

        static readonly Dictionary<string, string[]> Texts = new Dictionary<string, string[]>
        {
            { "horizon", new[] { "Vue immersive", "Immersive view", "Vista inmersiva" } },
            { "above", new[] { "Vue d'en haut", "View from above", "Vista desde arriba" } },
            { "hint_look", new[] {
                "Le rond à gauche te fait avancer. Glisse un doigt ailleurs pour regarder partout. Les flèches font monter et descendre.",
                "The circle on the left moves you. Slide a finger anywhere else to look around. The arrows take you up and down.",
                "El círculo de la izquierda te mueve. Desliza un dedo en otro lugar para mirar. Las flechas suben y bajan." } },
            { "hint_look_pc", new[] {
                "ZQSD ou le rond à gauche pour avancer, souris pour regarder, Espace et F pour monter et descendre.",
                "WASD or the circle on the left to move, mouse to look, Space and F to go up and down.",
                "WASD o el círculo de la izquierda para moverte, ratón para mirar, Espacio y F para subir y bajar." } },
            { "hint", new[] {
                "Tourne deux doigts pour faire pivoter le monde à 360°.",
                "Twist two fingers to spin the world 360°.",
                "Gira dos dedos para rotar el mundo 360°." } },
            { "hint_pc", new[] {
                "Clic droit glissé ou flèches gauche / droite pour faire pivoter le monde à 360°.",
                "Right-drag or left / right arrow keys to spin the world 360°.",
                "Arrastra con clic derecho o las flechas izquierda / derecha para rotar el mundo 360°." } },
        };

        static string Txt(string key) => Texts.TryGetValue(key, out var a) ? a[(int)LoomaLoc.Current] : key;
    }
}
