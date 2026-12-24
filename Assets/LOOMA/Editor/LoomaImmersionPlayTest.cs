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
    /// bouton aller et retour, plongée depuis la vue immersive puis retour à cette vue.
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
            _step = _fails = 0; _errors.Clear();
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
                    Check(Mathf.Abs(Mathf.DeltaAngle(_heading, rig.Heading)) > 35f && Mathf.Abs(Mathf.DeltaAngle(_heading, rig.Heading)) < 80f, $"regarder autour de soi (de {_heading:F0}° à {rig.Heading:F0}°)");
                    _from = cam.transform.position;
                    rig.WalkTo(new Vector3(-3f, 0f, 3f));
                    Next(3); break;
                case 3:
                {
                    Vector3 c = cam.transform.position;
                    float ground = Mathf.Max(LoomaImmersion.VistaHeight(c.x, c.z), LoomaTerrainShape.WaterLevel);
                    Check((c - _from).magnitude > 1f, $"marcher vers un point ({(c - _from).magnitude:F1} m parcourus)");
                    Check(c.y - ground > 1.5f, $"la caméra reste au-dessus du sol ({c.y - ground:F1} m)");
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
                {
                    Check(im.On && rig.Immersion01 >= 1f, "le bouton rouvre la vue immersive");
                    rig.Recenter();
                    var args = new object[] { null };
                    bool found = (bool)typeof(LoomaDive).GetMethod("FindDivePoint", Private).Invoke(LoomaDive.Instance, args);
                    Check(found, "la plongée est proposée depuis la vue immersive");
                    if (!found) { Finish(); return; }
                    typeof(LoomaDive).GetMethod("BeginDive", Private).Invoke(LoomaDive.Instance, args);
                    Next(3); break;
                }
                case 6:
                    Check(LoomaDive.CameraUnderwater && cam.clearFlags == CameraClearFlags.SolidColor && RenderSettings.fogEndDistance < 10f, "sous l'eau, l'ambiance de plongée est intacte");
                    Shot("play_plongee.png");
                    LoomaDive.Instance.Surface();
                    Next(6); break;
                case 7:
                    Check(!LoomaDive.Active && im.On && rig.Immersion01 >= 1f, "la remontée ramène à la vue immersive");
                    Check(cam.clearFlags == CameraClearFlags.Skybox && Mathf.Abs(RenderSettings.fogEndDistance - rig.immersiveFogEnd) < 1f, "ciel et brume de nouveau en place");
                    Shot("play_remontee.png");
                    Finish(); break;
            }
        }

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
            Check(_errors.Count == 0, _errors.Count == 0 ? "aucune erreur dans le journal" : "erreurs dans le journal : " + string.Join(" | ", _errors));
            _rep.AppendLine(_fails == 0 ? "RÉSULTAT : tout est bon." : $"RÉSULTAT : {_fails} problème(s).");
            File.WriteAllText(Path.Combine(_dir, "play_rapport.txt"), _rep.ToString());
            Debug.Log("[LOOMA] " + _rep);
            if (Application.isBatchMode) EditorApplication.Exit(_fails == 0 ? 0 : 1);
            else EditorApplication.isPlaying = false;
        }
    }
}
