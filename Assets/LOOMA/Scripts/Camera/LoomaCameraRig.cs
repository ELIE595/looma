using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Looma
{
    /// <summary>
    /// Caméra rapprochée des niveaux (choix validé : isométrique sur la carte, rapprochée dans les niveaux).
    /// Vue en trois-quarts plongeante sur le bassin, léger mouvement « respiration », zoom et déplacement limités.
    /// </summary>
    public class LoomaCameraRig : MonoBehaviour
    {
        public Vector3 target = new Vector3(0.6f, 0f, -0.8f);
        public float yaw = -18f;
        public float pitch = 42f;
        public float distance = 11f;
        public float minDistance = 3.2f;   // v1.1 : on peut s'approcher tout près des animaux
        public float maxDistance = 17f;
        public Vector2 panMin = new Vector2(-7f, -5.5f);
        public Vector2 panMax = new Vector2(7f, 7.5f);
        public float breathing = 0.12f;

        /// <summary>v1.4 : au-delà de maxDistance, on continue de dézoomer vers la « vue diorama » : le niveau entier,
        /// sa tranche de terre et de pierre comprise, posé sur le fond crème des planches de l'Art Bible.</summary>
        public float dioramaSpan = 7f;
        public float dioramaPitch = 33f;
        public Vector3 dioramaCenter = new Vector3(0f, 0.2f, 0.6f);
        /// <summary>Distance la plus éloignée permise par le zoom (vue de jeu + passage en vue diorama).</summary>
        public float MaxZoomOut => maxDistance + dioramaSpan;
        /// <summary>0 = vue de jeu, 1 = vue diorama complète.</summary>
        public float Diorama01 => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(maxDistance, MaxZoomOut, _distSmooth));

        /// <summary>Champ vertical : 38° en paysage ; en portrait (le jeu se joue à la verticale) on l'ouvre et on recule
        /// pour garder le bassin entier en largeur, et la caméra plonge un peu plus pour montrer le diorama de haut en bas.</summary>
        public float landscapeFov = 38f;
        public float portraitFov = 58f;
        public float portraitPitchBonus = 7f;

        float Aspect => _cam != null && _cam.aspect > 0.01f ? _cam.aspect : (float)Screen.width / Mathf.Max(1, Screen.height);
        bool Portrait => Aspect < 1f;
        float Fov => Portrait ? portraitFov : landscapeFov;

        /// <summary>Recul supplémentaire pour voir la même largeur qu'en paysage (borné pour rester proche des animaux).</summary>
        float DistanceScale
        {
            get
            {
                if (!Portrait) return 1f;
                // v1.1 : la plateforme remplit l'écran en hauteur (on coupe un peu les côtés au lieu de laisser du vide en haut et en bas)
                float wantHalf = Mathf.Tan(landscapeFov * 0.5f * Mathf.Deg2Rad) * 1.2f;
                float haveHalf = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * Aspect;
                return Mathf.Clamp(wantHalf / Mathf.Max(haveHalf, 0.01f), 1f, 1.5f);
            }
        }

        Camera _cam;
        Vector3 _targetSmooth;
        float _distSmooth;

        // Carte « au doigt » : le point saisi reste sous le doigt, élan au lâcher, bords souples, double-toucher = recentrer.
        Vector3 _home; float _homeDist, _homeYaw;

        // Rotation à 360° (v0.9.11) : le diorama tourne sous les doigts, avec élan ; les boutons tournent par pas lissés.
        float _yawVel;               // élan de rotation (degrés/s)
        float? _yawGoal;             // rotation animée (boutons, recentrage)
        public float yawDamping = 4f;
        /// <summary>Vrai pendant qu'un geste fait tourner la vue (pas de lissage, pas d'élan).</summary>
        public bool Rotating { get; private set; }
        Vector3 _vel;                 // élan (m/s)
        bool _held;                   // un doigt tient la carte
        bool _recentering;            // seul cas encore lissé (retour au centre)
        public float inertiaDamping = 4.5f;   // plus grand = l'élan s'arrête plus vite
        public float rubber = 0.35f;          // hors des bords, la carte ne suit plus qu'à 35 %
        public Vector3 Velocity => _vel;
        public bool Held => _held;

        public Camera Camera => _cam;

        /// <summary>Vrai pendant la plongée : la caméra appartient à <see cref="LoomaDive"/>, le rig ne la bouge plus.</summary>
        public bool Suspended;
        /// <summary>On continue de zoomer alors que la caméra est déjà au plus près (quantité 0..1 par geste) : sert à plonger.</summary>
        public static event System.Action<float> ZoomPushedIn;
        // ---- Vue immersive (essai Dimerss 01) : caméra basse qui regarde l'horizon.
        // Le décor (ciel, vallée, herbes, lumière) est dans LoomaImmersion ; ici, seulement la pose et la brume.
        /// <summary>Demandée par le bouton de la vue immersive ; la caméra y glisse en douceur.</summary>
        public bool Immersed;
        /// <summary>0 = vue de jeu, 1 = vue immersive complète (déjà lissé).</summary>
        public float Immersion01 => Mathf.SmoothStep(0f, 1f, _immersion);
        /// <summary>Hauteur du sol sous la caméra, y compris hors du diorama (la vallée lointaine).</summary>
        public System.Func<float, float, float> GroundHeight;
        public float immersiveFogStart = 16f, immersiveFogEnd = 210f;
        public float immersiveSeconds = 2.2f;
        float _immersion, _lookPitch;
        const float VeilIn = 0.25f, VeilOut = 0.45f;
        float _lookedAt = -9f;             // dernier geste pour regarder : l'aide à la nage ne le contredit pas
        float _veil = -1f;                 // retour de loin : temps écoulé depuis le début du voile
        /// <summary>Voile de lumière du retour à la vue d'ouverture (0 à 1) : on ne traverse ni arbres ni maisons.</summary>
        public float Veil => _veil < 0f ? 0f : _veil < VeilIn ? _veil / VeilIn : 1f - Mathf.Clamp01((_veil - VeilIn) / VeilOut);
        /// <summary>Pieds des arbres du niveau : la vue immersive s'avance pour ne pas avoir un feuillage dans l'objectif.</summary>
        public System.Collections.Generic.List<Vector3> Obstacles;
        float _immersiveDist = -1f;
        /// <summary>Déplacement libre en vue immersive (joystick, boutons monter et descendre, pincer, double-toucher).</summary>
        public readonly LoomaFreeMove Free = new LoomaFreeMove();
        /// <summary>Vrai quand le joueur se déplace librement (vue immersive installée).</summary>
        public bool FreeRoam => Immersed && _immersion > 0.6f && !Suspended;
        const float BasePitch = 5f, MaxPitch = 86f;
        float _pitchVel;
        float? _pitchGoal;
        /// <summary>Inclinaison du regard en vue immersive : positif vers le bas.</summary>
        public float LookPitch => BasePitch + _lookPitch;
        float LookYaw => yaw + FrameYaw();

        /// <summary>Maisons du village (pied en x et z, demi-largeur en y) : en portrait, la vue immersive s'ouvre un peu tournée pour ne pas en couper une.</summary>
        public System.Collections.Generic.List<Vector3> Frame;
        float _frameYaw = float.NaN;

        /// <summary>Plus petite rotation (12° au plus) qui met tout le village dans l'écran tenu en portrait, depuis la vue de départ.</summary>
        float FrameYaw()
        {
            if (!Portrait || Frame == null || Frame.Count == 0) return 0f;
            if (!float.IsNaN(_frameYaw)) return _frameYaw;
            float half = Mathf.Atan(Mathf.Tan(32f * Mathf.Deg2Rad) * Aspect) * Mathf.Rad2Deg - 0.7f, wanted = ImmersiveDistance(_homeDist);
            // la caméra tourne sur place : tourner autour du bassin la ferait buter sur un arbre et avancer, ce qui recoupe le village
            Vector3 back = Quaternion.Euler(0f, _homeYaw, 0f) * Vector3.back, q = _home + back * ClearDistance(_home, back, wanted);
            float best = 0f, bestOut = float.PositiveInfinity;
            for (int i = 0; i <= 24; i++)
            {
                float off = (i + 1) / 2 * (i % 2 == 0 ? -1f : 1f), y = _homeYaw + off, outside = 0f; // 0, 1, -1, 2, -2…
                foreach (var o in Frame)
                {
                    float ox = o.x - q.x, oz = o.z - q.z, dist = Mathf.Max(1f, Mathf.Sqrt(ox * ox + oz * oz));
                    float angle = Mathf.Abs(Mathf.DeltaAngle(y, Mathf.Atan2(ox, oz) * Mathf.Rad2Deg)) + Mathf.Atan(o.y / dist) * Mathf.Rad2Deg;
                    outside = Mathf.Max(outside, angle - half);
                }
                if (outside < bestOut - 0.05f) { bestOut = outside; best = off; }
                if (outside <= 0f) break;
            }
            if (best != 0f || bestOut > 0f) Debug.Log($"[LOOMA] Vue immersive : ouverture tournée de {best}° pour cadrer le village (débord {Mathf.Max(0f, bestOut):F1}°).");
            return _frameYaw = best;
        }

        float ImmersiveDistance(float dist) => Mathf.Lerp(5.5f, 14f, Mathf.InverseLerp(minDistance, maxDistance, Mathf.Min(dist, maxDistance)));

        /// <summary>
        /// Recul libre le plus long, au plus égal à celui demandé. Obstacle : pied en x et z ; y > 0 = demi-largeur d'un feuillage bas
        /// (sapin, palétuvier, bambou), qui ne doit pas non plus se trouver juste devant l'objectif. Si rien n'est libre : l'endroit le plus dégagé.
        /// </summary>
        float ClearDistance(Vector3 aim, Vector3 back, float wanted)
        {
            if (Obstacles == null) return wanted;
            float best = 4.5f, bestRoom = float.NegativeInfinity;
            int closer = Mathf.Max(1, Mathf.FloorToInt((wanted - 4.5f) / 0.5f) + 1);
            for (int i = 0; i < closer + 8; i++) // d'abord en avançant, puis, si rien n'est libre, en reculant de 4 m au plus
            {
                float d = i < closer ? wanted - i * 0.5f : wanted + (i - closer + 1) * 0.5f;
                Vector3 q = aim + back * d;
                float room = float.PositiveInfinity;
                foreach (var o in Obstacles)
                {
                    float ox = o.x - q.x, oz = o.z - q.z, limit = 3.4f;
                    if (o.y > 0f)
                    {
                        float along = Mathf.Clamp(-(ox * back.x + oz * back.z), 0f, 3.5f);
                        ox += back.x * along; oz += back.z * along;
                        limit = o.y + 0.9f;
                    }
                    room = Mathf.Min(room, Mathf.Sqrt(ox * ox + oz * oz) - limit);
                }
                if (room >= 0f) return d;
                if (room > bestRoom) { bestRoom = room; best = d; }
            }
            return best;
        }


        /// <summary>Regarder autour de soi en vue immersive (glisser un doigt) : degrés horizontaux et verticaux, du ciel jusqu'à ses pieds.</summary>
        public void Look(float yawDeg, float pitchDeg, float dt)
        {
            RotateBy(yawDeg, dt);
            _pitchGoal = null;
            _lookPitch = ClampLook(_lookPitch + pitchDeg);
            _pitchVel = Mathf.Lerp(_pitchVel, pitchDeg / Mathf.Max(dt, 1e-3f), 0.5f);
        }

        static float ClampLook(float p) => Mathf.Clamp(p, -MaxPitch - BasePitch, MaxPitch - BasePitch);

        /// <summary>Tourne doucement le regard vers une direction du monde (degrés) et une inclinaison.</summary>
        public void LookAt(float worldYaw, float worldPitch)
        {
            _yawVel = _pitchVel = 0f;
            _yawGoal = yaw + Mathf.DeltaAngle(LookYaw, worldYaw);
            _pitchGoal = ClampLook(worldPitch - BasePitch);
        }

        /// <summary>Vue immersive : va tout seul jusqu'au point touché.</summary>
        public void WalkTo(Vector3 p)
        {
            p.y = Mathf.Max(LoomaImmersion.VistaHeight(p.x, p.z), LoomaTerrainShape.WaterLevel) + 1.7f;
            Free.Glide(p);
        }

        /// <summary>Captures : vue immersive depuis n'importe quel point et sous n'importe quel angle (orientation du monde).</summary>
        public void SnapFree(Vector3 p, float worldYaw, float worldPitch)
        {
            SnapImmersion(true);
            Free.Place(p, true);
            yaw += Mathf.DeltaAngle(LookYaw, worldYaw); _lookPitch = ClampLook(worldPitch - BasePitch);
            Apply(0f);
        }

        /// <summary>Change de vue sans transition (plongée, captures).</summary>
        public void SnapImmersion(bool on)
        {
            Immersed = on; _immersion = on ? 1f : 0f; _lookPitch = _pitchVel = 0f; _pitchGoal = null;
            Free.Reset();
            Apply(0f);
        }

        public float Zoom01 => Mathf.InverseLerp(minDistance, maxDistance, Mathf.Min(distance, maxDistance));

        public void Init(Camera cam)
        {
            _cam = cam;
            _targetSmooth = target;
            _distSmooth = distance;
            distance = Mathf.Clamp(distance * 0.88f, minDistance, maxDistance); // départ un peu plus près : la plateforme occupe tout l'écran
            _distSmooth = distance;
            _home = target; _homeDist = distance; _homeYaw = yaw;
            _fogStart = RenderSettings.fogStartDistance; _fogEnd = RenderSettings.fogEndDistance;
            _urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (_urp != null) _shadowBase = _urp.shadowDistance;
            Apply(0f);
        }

        public void Zoom(float factor, bool immediate = false)
        {
            if (Immersed) { Free.Push(Quaternion.Euler(LookPitch, LookYaw, 0f) * Vector3.forward * (-Mathf.Log(Mathf.Max(factor, 0.01f)) * 26f)); return; } // pincer = avancer dans la direction du regard
            if (factor < 1f && distance <= minDistance + 0.01f) ZoomPushedIn?.Invoke(1f - factor);
            distance = Mathf.Clamp(distance * factor, minDistance, MaxZoomOut);
            if (immediate) _distSmooth = distance; // pincer : la vue suit les doigts sans retard
        }

        /// <summary>Zoom vers un point de l'écran (molette) : le point sous le curseur reste sous le curseur, en douceur.</summary>
        public void ZoomAt(float factor, Vector2 screen)
        {
            if (Immersed) { Zoom(factor); return; } // caméra basse : pas de point au sol fiable sous le curseur
            float before = distance;
            if (factor < 1f && distance <= minDistance + 0.01f) ZoomPushedIn?.Invoke(1f - factor);
            distance = Mathf.Clamp(distance * factor, minDistance, MaxZoomOut);
            float applied = distance / Mathf.Max(before, 1e-3f);
            if (Mathf.Abs(applied - 1f) < 1e-4f || !GroundPoint(screen, target.y, out Vector3 g)) return;
            Vector3 t = target + (g - target) * (1f - applied);
            t.y = target.y;
            t.x = Mathf.Clamp(t.x, panMin.x, panMax.x); t.z = Mathf.Clamp(t.z, panMin.y, panMax.y);
            target = t;
            _vel = Vector3.zero;
            _recentering = true; // la cible glisse au même rythme que le zoom
        }

        /// <summary>Point du sol (plan horizontal de hauteur h) sous un point de l'écran, avec la caméra telle qu'elle est affichée.</summary>
        public bool GroundPoint(Vector2 screen, float h, out Vector3 p)
        {
            p = default;
            if (_cam == null) return false;
            Ray r = _cam.ScreenPointToRay(screen);
            if (Mathf.Abs(r.direction.y) < 1e-4f) return false;
            float t = (h - r.origin.y) / r.direction.y;
            if (t <= 0f) return false;
            p = r.origin + r.direction * t;
            return true;
        }

        public void BeginGrab()
        {
            _held = true;
            _recentering = _recentering && Immersed; // en vue immersive, regarder autour de soi n'arrête pas la marche
            _vel = Vector3.zero;
        }

        /// <summary>Déplace la carte pour ramener le point saisi sous le doigt (delta = point saisi − point sous le doigt).</summary>
        public void GrabMove(Vector3 delta, float dt)
        {
            delta.y = 0f;
            Vector3 t = target + delta;
            t.x = Rubber(target.x, t.x, panMin.x, panMax.x);
            t.z = Rubber(target.z, t.z, panMin.y, panMax.y);
            Vector3 v = (t - target) / Mathf.Max(dt, 1e-3f);
            _vel = Vector3.Lerp(_vel, v, 0.6f);   // vitesse du doigt (pour l'élan au lâcher)
            target = t;
            _targetSmooth = target;               // aucun retard pendant que le doigt tient la carte
        }

        public void EndGrab()
        {
            _held = false;
            if (_vel.magnitude > 30f) _vel = _vel.normalized * 30f;
        }

        /// <summary>Tourne la vue de deg degrés autour du point visé, sans retard (geste à deux doigts, souris).</summary>
        public void RotateBy(float deg, float dt)
        {
            Rotating = true;
            _yawGoal = null;
            yaw += deg;
            _yawVel = Mathf.Lerp(_yawVel, deg / Mathf.Max(dt, 1e-3f), 0.5f);
        }

        /// <summary>Fin du geste de rotation : l'élan continue puis s'arrête doucement.</summary>
        public void EndRotate()
        {
            Rotating = false;
            _yawVel = Mathf.Clamp(_yawVel, -240f, 240f);
            _pitchVel = Mathf.Clamp(_pitchVel, -160f, 160f);
            if (Mathf.Abs(_yawVel) < 8f) _yawVel = 0f;
        }

        /// <summary>Rotation animée (bouton) : ajoute deg à la cible, la vue y glisse en douceur.</summary>
        public void RotateStep(float deg)
        {
            _yawVel = 0f;
            _yawGoal = (_yawGoal ?? yaw) + deg;
        }

        /// <summary>Orientation de la vue par rapport au départ, entre -180 et 180 (boussole).</summary>
        public float Heading => Mathf.DeltaAngle(_homeYaw, yaw);
        /// <summary>Orientation de départ du niveau (degrés).</summary>
        public float HomeYaw => _homeYaw;
        /// <summary>Vrai tant que la vue n'est pas revenue à son orientation de départ.</summary>
        public bool Turned => Mathf.Abs(Heading) > 2f || _yawGoal.HasValue;

        /// <summary>Place de l'œil à l'ouverture du niveau.</summary>
        public Vector3 HomePoint
        {
            get { Vector3 was = target; target = _home; Vector3 p = OpeningPoint(_homeYaw, _homeDist); target = was; return p; }
        }

        public void Recenter()
        {
            _pitchVel = 0f; _pitchGoal = 0f;
            target = _home; distance = _homeDist; _vel = Vector3.zero; _recentering = true;
            _yawVel = 0f; _yawGoal = _homeYaw + Mathf.Round((yaw - _homeYaw) / 360f) * 360f; // retour à l'orientation de départ par le plus court chemin
            if (Immersed && Free.Moved)
            {
                _immersiveDist = -1f;
                Vector3 open = OpeningPoint(_homeYaw, _homeDist);
                if ((open - Free.Position).magnitude > 4f) { if (_veil < 0f) _veil = 0f; _yawGoal = _pitchGoal = null; } // la vue ne tournoie pas sous le voile
                else Free.Glide(open, true);
            }
        }

        float Rubber(float from, float to, float min, float max)
        {
            if (to >= min && to <= max) return to;
            float edge = to < min ? min : max;
            float inside = Mathf.Clamp(from, min, max);
            float beyondFrom = from - inside, beyondTo = to - edge;
            // hors limite : le mouvement vers l'extérieur ne compte qu'à 35 %, avec 1,5 m au plus de dépassement
            float b = Mathf.Clamp(beyondFrom + (beyondTo - beyondFrom) * rubber, -1.5f, 1.5f);
            return edge + b;
        }

        /// <summary>Déplace la vue d'un décalage écran (pixels), comme si on faisait glisser la maquette.</summary>
        public void PanScreen(Vector2 screenDelta)
        {
            if (_cam == null) return;
            float worldPerPixel = 2f * distance * DistanceScale * Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(Screen.height, 1);
            Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 right = yawRot * Vector3.right;
            Vector3 forward = yawRot * Vector3.forward;
            target -= (right * screenDelta.x + forward * screenDelta.y / Mathf.Sin(pitch * Mathf.Deg2Rad)) * worldPerPixel;
            target.x = Mathf.Clamp(target.x, panMin.x, panMax.x);
            target.z = Mathf.Clamp(target.z, panMin.y, panMax.y);
            _targetSmooth = target;
        }

        void LateUpdate()
        {
            if (Suspended) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f); // une image très longue ne doit pas emballer l'élan (la vue tournait d'un demi-tour)
            if (!_held)
            {
                // élan puis retour souple dans les limites (léger rebond)
                target += _vel * dt;
                _vel *= Mathf.Exp(-inertiaDamping * dt);
                if (_vel.sqrMagnitude < 0.0004f) _vel = Vector3.zero;
                float k = 1f - Mathf.Exp(-dt * 9f);
                Vector3 c = new Vector3(Mathf.Clamp(target.x, panMin.x, panMax.x), target.y, Mathf.Clamp(target.z, panMin.y, panMax.y));
                if (c.x != target.x) { _vel.x *= Mathf.Exp(-12f * dt); target.x = Mathf.Lerp(target.x, c.x, k); }
                if (c.z != target.z) { _vel.z *= Mathf.Exp(-12f * dt); target.z = Mathf.Lerp(target.z, c.z, k); }
                if (!_recentering) _targetSmooth = target;
            }
            if (!Rotating)
            {
                if (_yawGoal.HasValue)
                {
                    float g = _yawGoal.Value;
                    yaw = Mathf.Lerp(yaw, g, 1f - Mathf.Exp(-dt * 7f));
                    if (Mathf.Abs(g - yaw) < 0.05f) { yaw = g; _yawGoal = null; }
                }
                else if (_yawVel != 0f)
                {
                    yaw += _yawVel * dt;
                    _yawVel *= Mathf.Exp(-yawDamping * dt);
                    if (Mathf.Abs(_yawVel) < 2f) _yawVel = 0f;
                }
            }
            if (_veil >= 0f)
            {
                bool before = _veil < VeilIn;
                _veil += Mathf.Min(dt, 0.05f);
                if (before && _veil >= VeilIn && Immersed)
                {
                    Free.Reset();
                    target = _targetSmooth = _home; distance = _homeDist; _vel = Vector3.zero; _immersiveDist = -1f;
                    yaw = _homeYaw; _yawGoal = null; _yawVel = 0f; _lookPitch = 0f; _pitchGoal = null; _pitchVel = 0f;
                }
                if (_veil > VeilIn + VeilOut) _veil = -1f;
            }
            _immersion = Mathf.MoveTowards(_immersion, Immersed ? 1f : 0f, Mathf.Min(dt, 0.05f) / Mathf.Max(immersiveSeconds, 0.1f));
            if (!Immersed && _immersion <= 0f) { _lookPitch = _pitchVel = 0f; _pitchGoal = null; Free.Reset(); }
            if (_pitchGoal.HasValue)
            {
                _lookPitch = Mathf.Lerp(_lookPitch, _pitchGoal.Value, 1f - Mathf.Exp(-dt * 5f));
                if (Mathf.Abs(_pitchGoal.Value - _lookPitch) < 0.05f) { _lookPitch = _pitchGoal.Value; _pitchGoal = null; }
            }
            else if (!Rotating && _pitchVel != 0f)
            {
                _lookPitch = ClampLook(_lookPitch + _pitchVel * dt);
                _pitchVel *= Mathf.Exp(-yawDamping * dt);
                if (Mathf.Abs(_pitchVel) < 2f) _pitchVel = 0f;
            }
            if (FreeRoam)
            {
                Free.Step(dt, LoomaGestures.FreeStick, LoomaGestures.FreeRise, LookYaw, LookPitch);
                if (Rotating) _lookedAt = Time.unscaledTime;
                if (Time.unscaledTime - _lookedAt > 2f && Free.Steer != Vector2.zero && !_yawGoal.HasValue && !_pitchGoal.HasValue)
                {
                    yaw += Free.Steer.x * dt;
                    _lookPitch = ClampLook(_lookPitch + Free.Steer.y * dt);
                }
                if (Free.Moved && !Free.GoingHome && _veil < 0f)
                {
                    // le reste du jeu (plongée, aides, retour en vue de jeu) suit l'endroit où l'on se trouve
                    Vector3 f = Free.Position + Quaternion.Euler(0f, LookYaw, 0f) * Vector3.forward * 3f;
                    target = _targetSmooth = new Vector3(Mathf.Clamp(f.x, panMin.x, panMax.x), target.y, Mathf.Clamp(f.z, panMin.y, panMax.y));
                    _vel = Vector3.zero; _recentering = false;
                }
            }
            if (Mathf.Abs(yaw) > 3600f) { float w = Mathf.Repeat(yaw, 360f); if (_yawGoal.HasValue) _yawGoal += w - yaw; yaw = w; }
            Apply(dt);
        }

        /// <summary>Pose de la caméra quand elle aura rejoint sa cible (sans la bouger) : sert à la sortie de plongée.</summary>
        public void RestPose(out Vector3 pos, out Quaternion rot, out float fov)
        {
            var ts = _targetSmooth; var ds = _distSmooth; bool rc = _recentering;
            _targetSmooth = target; _distSmooth = distance; _recentering = false;
            Pose(out pos, out rot, out fov);
            _targetSmooth = ts; _distSmooth = ds; _recentering = rc;
        }

        /// <summary>Reprend la main après la plongée, en partant de la pose de repos (aucun saut).</summary>
        public void Resume()
        {
            _targetSmooth = target; _distSmooth = distance; _recentering = false; _vel = Vector3.zero; _held = false;
            Suspended = false;
            Apply(0f);
        }

        void Apply(float dt)
        {
            if (_cam == null) return;
            float k = dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 8f);
            if (_recentering)
            {
                _targetSmooth = Vector3.Lerp(_targetSmooth, target, Immersed && dt > 0f ? 1f - Mathf.Exp(-dt * 1.8f) : k);
                if ((_targetSmooth - target).sqrMagnitude < 0.0001f) _recentering = false;
            }
            _distSmooth = Mathf.Lerp(_distSmooth, distance, k);
            Pose(out var pos, out var rot, out var fov, out float camDist);
            _cam.fieldOfView = fov;
            ApplyDistanceEffects(camDist);
            _cam.transform.SetPositionAndRotation(pos, rot);
        }

        float _fogStart, _fogEnd, _shadowBase, _shadowSet = -1f;
        UniversalRenderPipelineAsset _urp;

        /// <summary>Place la caméra directement en vue diorama complète (captures).</summary>
        /// <summary>Applique tout de suite la pose (après un changement de format d'écran, pour les captures).</summary>
        public void SnapPose() => Apply(0f);

        public void SnapDiorama()
        {
            distance = MaxZoomOut; _distSmooth = distance;
            _targetSmooth = target; _recentering = false;
            Apply(0f);
        }

        static readonly Vector3[] _box = new Vector3[8];
        /// <summary>Haut du bloc cadré en vue diorama (cimes des arbres ; plus haut quand le niveau a des montagnes).</summary>
        public const float DefaultDioramaTop = 9f;
        public static float DioramaTop = DefaultDioramaTop;

        /// <summary>
        /// Cadrage de la vue diorama : on projette les 8 coins du bloc (socle compris, cimes des arbres comprises) et on cherche
        /// le recul le plus court qui les fait tous tenir dans l'écran avec une marge, puis on recentre la visée sur le bloc.
        /// Tient compte de la perspective (le coin le plus proche paraît plus gros), du sens de l'écran et de la rotation.
        /// </summary>
        void DioramaFit(Quaternion rot, float fovDeg, out Vector3 aim, out float dist)
        {
            float H = LoomaTerrainShape.HalfSize;
            for (int k = 0; k < 8; k++) // socle (bas de la tranche) et cimes des arbres du fond (collines + 7 m)
                _box[k] = new Vector3((k & 1) == 0 ? -H : H, (k & 4) == 0 ? LoomaTerrainShape.SkirtBottom : DioramaTop, (k & 2) == 0 ? -H : H);
            float tanV = Mathf.Tan(fovDeg * 0.5f * Mathf.Deg2Rad), tanH = tanV * Aspect;
            const float margin = 0.88f; // 6 % de marge de chaque côté
            Quaternion inv = Quaternion.Inverse(rot);
            Vector3 right = rot * Vector3.right, up = rot * Vector3.up, fwd = rot * Vector3.forward;
            Vector3 a = dioramaCenter; // les fonctions locales ne peuvent pas lire un paramètre out
            float best = 40f;
            for (int pass = 0; pass < 3; pass++)
            {
                // recul minimal (dichotomie) pour que tous les coins tiennent dans l'écran
                float lo = 8f, hi = 160f;
                for (int it = 0; it < 22; it++)
                {
                    float d = (lo + hi) * 0.5f;
                    if (Fits(d, out _, out _)) hi = d; else lo = d;
                }
                best = hi;
                // recentrage : on décale la visée vers le milieu de l'emprise à l'écran
                Fits(best, out Vector2 min, out Vector2 max);
                Vector2 c = (min + max) * 0.5f;
                a += right * (c.x * tanH * best) + up * (c.y * tanV * best);
            }

            aim = a; dist = best;

            bool Fits(float d, out Vector2 min, out Vector2 max)
            {
                Vector3 cam = a - fwd * d;
                min = new Vector2(9f, 9f); max = new Vector2(-9f, -9f);
                for (int i = 0; i < 8; i++)
                {
                    Vector3 v = inv * (_box[i] - cam);
                    if (v.z < 0.5f) return false;
                    var p = new Vector2(v.x / (v.z * tanH), v.y / (v.z * tanV));
                    min = Vector2.Min(min, p); max = Vector2.Max(max, p);
                }
                return Mathf.Max(Mathf.Abs(min.x), Mathf.Abs(max.x)) <= margin && Mathf.Max(Mathf.Abs(min.y), Mathf.Abs(max.y)) <= margin;
            }
        }

        /// <summary>Brouillard et ombres suivent le recul, pour que le diorama vu de loin garde ses ombres et reste net.</summary>
        void ApplyDistanceEffects(float camDist)
        {
            float extra = Mathf.Max(0f, camDist - maxDistance * DistanceScale);
            float im = Immersion01;
            if (!LoomaDive.CameraUnderwater) // sous l'eau, la brume appartient à la plongée
            {
                RenderSettings.fogStartDistance = Mathf.Lerp(_fogStart + extra, immersiveFogStart, im);
                RenderSettings.fogEndDistance = Mathf.Lerp(_fogEnd + extra * 1.3f, immersiveFogEnd, im);
            }
            if (_urp == null) return;
            float want = extra > 0.5f ? Mathf.Max(_shadowBase, camDist + 22f) : _shadowBase;
            if (Mathf.Abs(want - _shadowSet) > 0.5f) { _urp.shadowDistance = want; _shadowSet = want; }
        }

        void OnDestroy() => RestoreShadows();

        /// <summary>Rend à l'asset URP (partagé) sa distance d'ombres d'origine.</summary>
        public void RestoreShadows()
        {
            if (_urp != null && _shadowSet >= 0f) { _urp.shadowDistance = _shadowBase; _shadowSet = -1f; }
        }

        void Pose(out Vector3 pos, out Quaternion rot, out float fov)
        {
            Pose(out pos, out rot, out fov, out _);
        }

        void Pose(out Vector3 pos, out Quaternion rot, out float fov, out float camDist)
        {
            float t = Time.time;
            float y = yaw + Mathf.Sin(t * 0.13f) * 1.6f * breathing / 0.12f;
            float p = pitch + Mathf.Sin(t * 0.17f + 1.3f) * 0.8f * breathing / 0.12f;
            // Plus on zoome, plus la caméra se redresse un peu (vue plus « à hauteur d'animal »)
            float zoom01 = Mathf.InverseLerp(minDistance, maxDistance, Mathf.Min(_distSmooth, maxDistance));
            p = Mathf.Lerp(p - 8f, p + 6f, zoom01);
            if (Portrait) p += portraitPitchBonus;
            fov = Fov;

            // Vue diorama : on glisse vers le centre du niveau, une plongée plus douce (trois-quarts des planches) et un recul
            // qui fait tenir tout le niveau, tranche comprise.
            float dio = Diorama01;
            float dist = Mathf.Min(_distSmooth, maxDistance) * DistanceScale;
            Vector3 aim = _targetSmooth + Vector3.up * 0.4f;
            if (dio > 0f)
            {
                p = Mathf.Lerp(p, dioramaPitch + (Portrait ? 4f : 0f), dio);
                DioramaFit(Quaternion.Euler(dioramaPitch + (Portrait ? 4f : 0f), y, 0f), fov, out Vector3 dAim, out float dDist);
                dist = Mathf.Lerp(dist, dDist, dio);
                aim = Vector3.Lerp(aim, dAim, dio);
            }
            camDist = dist;

            rot = Quaternion.Euler(p, y, 0f);
            pos = aim - rot * Vector3.forward * dist;

            float im = Immersion01;
            if (im > 0f) ImmersivePose(im, y, t, ref pos, ref rot, ref fov);
        }

        /// <summary>Point d'où s'ouvre la vue immersive : au ras des herbes, face au bassin et à l'horizon, à l'écart des arbres.</summary>
        Vector3 OpeningPoint(float y, float dist, bool smooth = false)
        {
            Vector3 aim = _targetSmooth;
            if (!smooth) aim = target;
            // seul le recul horizontal compte : regarder en l'air ou en bas ne fait ni monter ni descendre la caméra
            Vector3 back = Quaternion.Euler(0f, y, 0f) * Vector3.back;
            float clear = ClearDistance(aim, back, ImmersiveDistance(dist));
            if (smooth) clear = _immersiveDist = _immersiveDist < 0f || !Application.isPlaying ? clear : Mathf.Lerp(_immersiveDist, clear, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 3f));
            Vector3 q = aim + back * clear;
            float ground = GroundHeight != null ? GroundHeight(q.x, q.z) : LoomaTerrainShape.Height(q.x, q.z);
            q.y = Mathf.Max(ground, LoomaTerrainShape.WaterLevel) + 2.5f;
            return q;
        }

        /// <summary>Vue immersive : l'ouverture face à l'horizon, puis la position libre dès que le joueur a bougé.</summary>
        void ImmersivePose(float im, float y, float t, ref Vector3 pos, ref Quaternion rot, ref float fov)
        {
            if (!Free.Moved) Free.Place(OpeningPoint(y, _distSmooth, true), false);
            Vector3 q = Free.Position + Vector3.up * (Mathf.Sin(t * 0.6f) * 0.03f);
            Quaternion r = Quaternion.Euler(LookPitch + Mathf.Sin(t * 0.23f) * 0.35f, LookYaw + (y - yaw) * 0.4f, 0f);
            pos = Vector3.Lerp(pos, q, im);
            rot = Quaternion.Slerp(rot, r, im);
            fov = Mathf.Lerp(fov, Portrait ? 64f : 46f, im);
        }
    }
}
