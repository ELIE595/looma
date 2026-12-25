using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Looma.EditorTools
{
    /// <summary>
    /// Vérifie la vue immersive en mode Play : ouverture directe, regarder autour de soi, marcher vers un point,
    /// joystick, monter pour voir d'en haut, regarder à la verticale, bouton aller et retour,
    /// puis entrer dans l'eau, nager jusqu'au fond, regarder la surface d'en dessous et ressortir.
    /// Ligne de commande (sans -quit ni -nographics, l'outil ferme Unity lui-même) :
    ///   Unity.exe -batchmode -force-d3d11 -projectPath … -executeMethod Looma.EditorTools.LoomaImmersionPlayTest.Run -loomaOutDir dossier -logFile …
    /// Les doigts ne sont pas simulés : l'outil appelle les mêmes fonctions que les gestes.
    /// </summary>
    public static class LoomaImmersionPlayTest
    {
        const string Scene = "Assets/LOOMA/Scenes/dimerss/Dimerss_01_PetalGate.unity";
        const string OpenKey = "looma_immersive";
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        static int _step, _fails, _savedPref;
        static double _wait, _start;
        static bool _optEnabled; static EnterPlayModeOptions _opt;
        static string _dir, _progressPath, _progressBackup;
        static StringBuilder _rep;
        static readonly List<string> _errors = new List<string>();
        static Vector3 _from; static float _heading;

        public static void Run()
        {
            var a = Environment.GetCommandLineArgs();
            int k = Array.IndexOf(a, "-loomaOutDir");
            _dir = Path.GetFullPath(k >= 0 && k + 1 < a.Length ? a[k + 1] : "docs/captures/immersion");
            Directory.CreateDirectory(_dir);
            _rep = new StringBuilder("LOOMA : test de la vue immersive en mode Play\n");
            _step = _fails = 0; _worstStep = 0f; _lowest = 99f; _errors.Clear();
            // le test ne doit rien changer aux réglages ni à la progression de la personne
            _savedPref = PlayerPrefs.GetInt(OpenKey, -1);
            PlayerPrefs.DeleteKey(OpenKey);
            _progressPath = Path.Combine(Application.persistentDataPath, "looma_progress.json");
            _progressBackup = File.Exists(_progressPath) ? File.ReadAllText(_progressPath) : null;
            _optEnabled = EditorSettings.enterPlayModeOptionsEnabled; _opt = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            LoomaImmersion.OpenInTests = true;
            Application.logMessageReceived += OnLog;
            EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
            _start = EditorApplication.timeSinceStartup;
            EditorApplication.isPlaying = true;
            EditorApplication.update += Tick;
        }

        static void OnLog(string msg, string stack, LogType t)
        {
            if ((t == LogType.Error || t == LogType.Exception) && !(stack ?? "").Contains("UnityEditor.Search")) _errors.Add(msg.Split('\n')[0]);
        }

        static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup - _start > 240) { Check(false, "le test se termine en moins de 4 minutes"); Finish(); return; }
                if (EditorApplication.isPlaying && EditorApplication.timeSinceStartup >= _wait) Step();
            }
            catch (Exception e) { _rep.AppendLine("ERREUR de l'outil : " + e); _fails++; Finish(); }
        }

        static void Check(bool ok, string what)
        {
            if (!ok) _fails++;
            _rep.AppendLine((ok ? "   OK     " : "   ÉCHEC  ") + what);
        }

        static void Next(double seconds) { _step++; _wait = EditorApplication.timeSinceStartup + seconds; }

        static void Step()
        {
            var rig = UnityEngine.Object.FindFirstObjectByType<LoomaCameraRig>();
            var im = LoomaImmersion.Instance;
            var cam = Camera.main;
            switch (_step)
            {
                case 0: // écran d'ouverture passé
                    if (Time.frameCount < 10 || LoomaSplash.Active) return;
                    if (rig == null || im == null || cam == null) { Check(false, "niveau construit avec la vue immersive"); Finish(); return; }
                    Next(1.5); break;
                case 1:
                    Check(im.On && rig.Immersion01 >= 1f, "le niveau s'ouvre en vue immersive");
                    Check(cam.clearFlags == CameraClearFlags.Skybox && Mathf.Abs(RenderSettings.fogEndDistance - rig.immersiveFogEnd) < 1f, "ciel et brume lointaine en place");
                    Shot("play_ouverture.png");
                    _heading = rig.Heading;
                    rig.Look(40f, -4f, 0.3f); rig.EndRotate();
                    Next(1.5); break;
                case 2:
                    Check(Mathf.Abs(Mathf.DeltaAngle(_heading, rig.Heading)) > 35f && Mathf.Abs(Mathf.DeltaAngle(_heading, rig.Heading)) < 90f, $"regarder autour de soi (de {_heading:F0}° à {rig.Heading:F0}°)");
                    _from = cam.transform.position;
                    rig.WalkTo(new Vector3(-3f, 0f, 3f));
                    Next(3); break;
                case 3:
                {
                    Vector3 c = cam.transform.position;
                    float ground = Mathf.Max(LoomaImmersion.VistaHeight(c.x, c.z), LoomaTerrainShape.WaterLevel);
                    Check((c - _from).magnitude > 1f, $"marcher vers un point ({(c - _from).magnitude:F1} m parcourus)");
                    Check(c.y - ground > 1f, $"la caméra reste au-dessus du sol ({c.y - ground:F1} m)");
                    Shot("play_marche.png");
                    im.Toggle();
                    Next(3); break;
                }
                case 4:
                    Check(!im.On && rig.Immersion01 <= 0f && cam.clearFlags == CameraClearFlags.SolidColor, "le bouton ramène à la vue de jeu");
                    Check(PlayerPrefs.GetInt(OpenKey, 1) == 0, "le choix du joueur est retenu");
                    im.Toggle();
                    Next(3); break;
                case 5:
                    Check(im.On && rig.Immersion01 >= 1f, "le bouton rouvre la vue immersive");
                    _from = cam.transform.position;
                    Drive(rig, new Vector2(0f, 1f), 0f, 1.5f);
                    Check(Flat(cam.transform.position - _from) > 2f, $"le joystick fait avancer ({Flat(cam.transform.position - _from):F1} m en 1,5 s)");
                    Drive(rig, Vector2.zero, 1f, 5f);
                    rig.Look(0f, 120f, 0.3f); rig.EndRotate();
                    Next(1); break;
                case 6:
                    Check(rig.Free.Position.y > 8f, $"on monte pour voir d'en haut ({rig.Free.Position.y:F1} m)");
                    Check(cam.transform.forward.y < -0.95f, $"on regarde à la verticale sous soi ({cam.transform.eulerAngles.x:F0}°)");
                    Shot("play_dessus.png");
                    rig.Look(0f, -200f, 0.3f); rig.EndRotate();
                    Next(1); break;
                case 7:
                    Check(cam.transform.forward.y > 0.95f, "on regarde le ciel au-dessus de soi");
                    rig.Free.Place(rig.Free.Position + Quaternion.Euler(0f, 60f, 0f) * Vector3.forward * 9f, true); // loin et de côté
                    rig.Recenter();
                    Next(9); break;
                case 8:
                {
                    float off = Vector3.Distance(cam.transform.position, rig.HomePoint);
                    Check(!rig.Free.Moved && off < 1f, $"la boussole ramène de loin à la vue d'ouverture (à {off:F2} m)");
                    Check(LoomaDive.Instance.DiveFree(), "la plongée est proposée depuis la vue immersive");
                    Next(7); break;
                }
                case 9:
                {
                    Vector3 c = cam.transform.position;
                    Check(LoomaDive.CameraUnderwater && cam.clearFlags == CameraClearFlags.SolidColor && RenderSettings.fogEndDistance < 16f, $"sous l'eau, l'ambiance de plongée est en place ({c.y:F1} m)");
                    Shot("play_plongee.png");
                    Check(rig.Free.Room(c) > 0.3f, $"la vue est dégagée en arrivant ({rig.Free.Room(c):F2} m de place)");
                    SwimAround(rig);
                    FromBank(rig);
                    Drive(rig, Vector2.zero, -1f, 4f);
                    c = cam.transform.position;
                    float bed = LoomaImmersion.VistaHeight(c.x, c.z);
                    Check(c.y - bed > 0.2f && c.y - bed < 0.8f, $"on descend jusqu'au fond (fond {bed:F1} m, œil {c.y:F1} m)");
                    Shot("play_fond.png");
                    rig.Look(0f, -80f, 0.3f); rig.EndRotate();
                    Next(1); break;
                }
                case 10:
                    Shot("play_surface_dessous.png");
                    _from = cam.transform.position;
                    rig.LookAt(rig.HomeYaw, 0f);
                    Next(1); break;
                case 11:
                    // tout droit jusqu'à la rive : on doit ressortir en marchant, sans rester bloqué
                    Drive(rig, new Vector2(0f, 1f), 0f, 9f);
                    LoomaDive.Instance.SurfaceFree();
                    Next(5); break;
                case 12:
                    Check(!LoomaDive.CameraUnderwater && im.On && rig.Immersion01 >= 1f, $"on ressort de l'eau dans la même vue ({cam.transform.position.y:F1} m)");
                    Check(cam.clearFlags == CameraClearFlags.Skybox && Mathf.Abs(RenderSettings.fogEndDistance - rig.immersiveFogEnd) < 1f, "ciel et brume de nouveau en place");
                    Shot("play_remontee.png");
                    Finish(); break;
            }
        }

        /// <summary>Flèche du bas depuis l'herbe de la rive, sur quatre côtés du bassin : on doit finir sous l'eau.</summary>
        static void FromBank(LoomaCameraRig rig)
        {
            Vector3 start = rig.Free.Position;
            int wet = 0, tried = 0;
            string dry = "";
            for (int k = 0; k < 4; k++)
            {
                var d = new Vector3(Mathf.Cos(k * 1.5708f + 0.4f), 0f, Mathf.Sin(k * 1.5708f + 0.4f));
                var p = new Vector3(LoomaTerrainShape.PoolCenter.x, 0f, LoomaTerrainShape.PoolCenter.y);
                for (int i = 0; i < 80 && LoomaImmersion.WaterDepthAt(p.x, p.z) > -0.1f; i++) p += d * 0.2f;
                p += d * 0.8f;
                rig.Free.Place(new Vector3(p.x, LoomaImmersion.VistaHeight(p.x, p.z) + 1.7f, p.z), true);
                if (rig.Free.Room(rig.Free.Position) < 0.5f) continue; // un arbre ou un rocher occupe la place
                tried++;
                for (float t = 0f; t < 6f; t += 1f / 60f) rig.Free.Step(1f / 60f, Vector2.zero, -1f, 0f, 0f);
                if (rig.Free.Position.y < LoomaTerrainShape.WaterLevel - 0.3f) wet++;
                else dry += $" ; côté {k} : départ {p.x:F1}, {p.z:F1}, arrivée {rig.Free.Position}";
            }
            rig.Free.Place(start, true);
            Check(tried > 0 && wet == tried, $"la flèche du bas mène de la rive sous l'eau ({wet} sur {tried}{dry})");
        }

        /// <summary>Nage tout droit dans huit directions depuis l'arrivée : la vue ne doit jamais entrer dans le fond ni dans le décor.</summary>
        static void SwimAround(LoomaCameraRig rig)
        {
            Vector3 start = rig.Free.Position;
            float bed = 9f, room = 9f;
            for (int k = 0; k < 8; k++)
            {
                rig.Free.Place(start, true);
                float yaw = k * 45f, pitch = 8f;
                for (float t = 0f; t < 5f; t += 1f / 60f)
                {
                    rig.Free.Step(1f / 60f, new Vector2(0f, 1f), 0f, yaw, pitch);
                    yaw += rig.Free.Steer.x / 60f; pitch += rig.Free.Steer.y / 60f;
                    Vector3 p = rig.Free.Position;
                    if (p.y > LoomaTerrainShape.WaterLevel) break;
                    room = Mathf.Min(room, rig.Free.Room(p));
                    for (int a = 0; a < 12; a++)
                        for (float r = 0f; r < 0.4f; r += 0.1f)
                        {
                            float x = p.x + Mathf.Cos(a * 0.5236f) * r, z = p.z + Mathf.Sin(a * 0.5236f) * r;
                            float over = p.y - LoomaImmersion.VistaHeight(x, z);
                            bed = Mathf.Min(bed, over <= 0f ? 0f : Mathf.Sqrt(over * over + r * r));
                        }
                }
            }
            rig.Free.Place(start, true);
            Check(bed > 0.28f && room > 0.2f, $"nager dans tous les sens sans traverser le fond ni le décor (fond à {bed:F2} m, décor à {room:F2} m)");
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>Tient le joystick (et monter ou descendre) pendant un certain temps, image par image.</summary>
        static void Drive(LoomaCameraRig rig, Vector2 stick, float rise, float seconds)
        {
            const float dt = 1f / 60f;
            float yaw = rig.Camera.transform.eulerAngles.y, pitch = rig.LookPitch;
            for (float t = 0f; t < seconds; t += dt)
            {
                Vector3 before = rig.Free.Position;
                rig.Free.Step(dt, stick, rise, yaw, pitch);
                Vector3 p = rig.Free.Position;
                _worstStep = Mathf.Max(_worstStep, (p - before).magnitude);
                _lowest = Mathf.Min(_lowest, p.y - LoomaImmersion.VistaHeight(p.x, p.z));
            }
            rig.SnapPose();
        }
        static float _worstStep, _lowest = 99f;

        static void Shot(string name)
        {
            var cam = Camera.main;
            var rt = new RenderTexture(720, 1280, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(720, 1280, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 720, 1280), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(Path.Combine(_dir, name), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            LoomaImmersion.OpenInTests = false;
            if (_savedPref < 0) PlayerPrefs.DeleteKey(OpenKey); else PlayerPrefs.SetInt(OpenKey, _savedPref);
            PlayerPrefs.Save();
            if (_progressBackup != null) File.WriteAllText(_progressPath, _progressBackup);
            EditorSettings.enterPlayModeOptionsEnabled = _optEnabled; EditorSettings.enterPlayModeOptions = _opt;
            Check(_lowest > 0.1f, $"jamais sous le sol (au plus près : {_lowest:F2} m)");
            Check(_worstStep < 0.35f, $"aucun à-coup (plus grand déplacement en une image : {_worstStep:F2} m)");
            Check(_errors.Count == 0, _errors.Count == 0 ? "aucune erreur dans le journal" : "erreurs dans le journal : " + string.Join(" | ", _errors));
            _rep.AppendLine(_fails == 0 ? "RÉSULTAT : tout est bon." : $"RÉSULTAT : {_fails} problème(s).");
            File.WriteAllText(Path.Combine(_dir, "play_rapport.txt"), _rep.ToString());
            Debug.Log("[LOOMA] " + _rep);
            if (Application.isBatchMode) EditorApplication.Exit(_fails == 0 ? 0 : 1);
            else EditorApplication.isPlaying = false;
        }
    }
}
