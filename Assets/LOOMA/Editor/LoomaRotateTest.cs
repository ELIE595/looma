using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Looma.EditorTools
{
    /// <summary>
    /// Vérifie la v1.1 en mode Play : rotation de la plateforme à 360° (captures à 0°, 90°, 180°, 270°, mesure du vide
    /// visible derrière la plateforme), plateforme plein écran en portrait 1080×1920, animaux visibles et leur taille
    /// à l'écran, zoom au plus près, puis plongée avec rotation (TurnStep) et quelques secondes de nage.
    /// Ligne de commande (sans -quit ni -nographics, l'outil ferme Unity lui-même) :
    ///   Unity.exe -batchmode -force-d3d11 -projectPath … -executeMethod Looma.EditorTools.LoomaRotateTest.Run
    ///             [-rotLevels stony_01,coral_kingdom_01] [-rotOut docs/captures] -logFile …
    /// Le « vide » est mesuré en rendant la vue avec un fond magenta, sans ciel : chaque pixel resté magenta est
    /// un endroit où l'on voit à travers le décor. Les captures enregistrées, elles, gardent le vrai ciel.
    /// </summary>
    public static class LoomaRotateTest
    {
        static List<(LoomaLayout lay, string path)> _jobs;
        static int _i, _phase, _frame0, _fails, _step;
        static double _t0;
        static string _outDir;
        static StringBuilder _rep;
        static readonly List<string> _errors = new List<string>();
        static readonly List<float> _voids = new List<float>();
        static bool _optEnabled; static EnterPlayModeOptions _opt;
        static string _progressPath, _progressBackup;
        static readonly Color Magenta = new Color(1f, 0f, 1f, 1f);

        public static void Run()
        {
            var a = Environment.GetCommandLineArgs();
            string Arg(string k) { int i = Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
            var only = (Arg("-rotLevels") ?? "stony_01,coral_kingdom_01").Split(',');
            _outDir = Path.GetFullPath(Arg("-rotOut") ?? "docs/captures");
            Directory.CreateDirectory(_outDir);
            _rep = new StringBuilder($"LOOMA v1.1 — test rotation 360°, plein écran, zoom et plongée ({DateTime.Now:dd/MM/yyyy HH:mm})\n");
            var scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/LOOMA/Scenes" }).Select(AssetDatabase.GUIDToAssetPath).ToList();
            _jobs = new List<(LoomaLayout, string)>();
            foreach (var u in LoomaLayout.UniverseOrder)
                for (int n = 1; n <= 6; n++)
                {
                    if (!LoomaLayout.Exists(u, n)) continue;
                    var lay = LoomaLayout.Load(u, n);
                    if (!only.Contains(lay.id)) continue;
                    string path = scenes.FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == lay.scene);
                    if (path == null) { _rep.AppendLine($"{lay.id} ÉCHEC : scène introuvable"); _fails++; continue; }
                    _jobs.Add((lay, path));
                }
            _progressPath = Path.Combine(Application.persistentDataPath, "looma_progress.json");
            _progressBackup = File.Exists(_progressPath) ? File.ReadAllText(_progressPath) : null;
            _optEnabled = EditorSettings.enterPlayModeOptionsEnabled; _opt = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            Application.logMessageReceived += OnLog;
            _i = 0; _phase = 0;
            EditorApplication.update += Tick;
        }

        static void OnLog(string msg, string stack, LogType t)
        {
            if (_phase > 0 && (t == LogType.Error || t == LogType.Exception) && !(stack ?? "").Contains("UnityEditor.Search")) _errors.Add(msg.Split('\n')[0]);
        }

        static void Tick()
        {
            try { Step(); }
            catch (Exception e) { _rep.AppendLine("ERREUR de l'outil : " + e); _fails++; Finish(); }
        }

        static double Now => EditorApplication.timeSinceStartup;
        static string Tag => _jobs[_i].lay.id.Replace("_", "");

        static void Step()
        {
            switch (_phase)
            {
                case 0:
                    if (_i >= _jobs.Count) { Finish(); return; }
                    LoomaProgress.ResetAll();
                    _errors.Clear(); _voids.Clear();
                    EditorSceneManager.OpenScene(_jobs[_i].path, OpenSceneMode.Single);
                    EditorApplication.isPlaying = true;
                    _phase = 1; _frame0 = -1; _step = 0;
                    break;
                case 1: // construction du niveau
                    if (!EditorApplication.isPlaying) return;
                    if (_frame0 < 0) { _frame0 = Time.frameCount; _t0 = Now; return; }
                    if (Time.frameCount - _frame0 < 30 || Now - _t0 < 2.0) return;
                    _rep.AppendLine($"{_jobs[_i].lay.id} :");
                    _phase = 2; _t0 = Now - 10;
                    break;
                case 2: // rotation 0°, 90°, 180°, 270°, puis retour à 360°
                {
                    if (Now - _t0 < 1.2) return;
                    var rig = Rig();
                    if (rig == null) { Fail("LoomaCameraRig absent"); return; }
                    if (_step < 4)
                    {
                        int deg = _step * 90;
                        float v = Measure($"v11_{Tag}_rot{deg:000}.png", out int animals, out float px, out float fill);
                        _voids.Add(v);
                        _rep.AppendLine($"   {deg,3}° : cap {rig.Heading:F0}°, vide visible {v * 100f:F1} % (bas de l'écran {fill * 100f:F1} %), animaux en vue {animals}, taille médiane {px:F0} px");
                        rig.RotateStep(90f);
                        _step++; _t0 = Now;
                    }
                    else
                    {
                        float h = Mathf.Abs(rig.Heading);
                        _rep.AppendLine($"   après 4 × 90° : cap {rig.Heading:F1}° ({(h < 2f ? "revenu au départ, OK" : "ÉCART")})");
                        if (h >= 2f) _fails++;
                        float worst = _voids.Max();
                        if (worst > 0.04f) { _fails++; _rep.AppendLine($"   ÉCHEC : trou visible en tournant ({worst * 100f:F1} % de l'écran)"); }
                        rig.distance = rig.minDistance; // zoom au plus près
                        _phase = 3; _t0 = Now;
                    }
                    break;
                }
                case 3: // zoom minimum
                {
                    if (Now - _t0 < 2.0) return;
                    var rig = Rig();
                    float v = Measure($"v11_{Tag}_zoom.png", out int animals, out float px, out _);
                    _rep.AppendLine($"   zoom au plus près (distance {rig.distance:F1}) : vide {v * 100f:F1} %, animaux en vue {animals}, taille médiane {px:F0} px");
                    rig.distance = 11f * 0.88f;
                    var dive = LoomaDive.Instance;
                    if (dive == null) { _rep.AppendLine("   pas de plongée (LoomaDive absent)"); EndLevel(); return; }
                    if (!DeepPoint(rig, out var p, out float depth)) { _rep.AppendLine("   pas de point d'eau profonde : plongée non testée"); EndLevel(); return; }
                    typeof(LoomaDive).GetMethod("BeginDive", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(dive, new object[] { p });
                    _rep.AppendLine($"   plongée en ({p.x:F1}, {p.z:F1}), profondeur {depth:F2} m");
                    _phase = 4; _t0 = Now;
                    break;
                }
                case 4: // sous l'eau : rotation
                {
                    if (Now - _t0 < 2.5) return;
                    if (!LoomaDive.CameraUnderwater) Fail("caméra pas sous l'eau après 2,5 s", false);
                    float before = LoomaDive.Instance.Heading;
                    LoomaDive.Instance.TurnStep(90f);
                    _rep.AppendLine($"   sous l'eau : cap {before:F0}°, rotation de 90° demandée");
                    _phase = 5; _t0 = Now;
                    break;
                }
                case 5: // nage simulée vers l'avant pendant 2 s
                {
                    var dive = LoomaDive.Instance;
                    if (Now - _t0 < 1.3) return;
                    var cam = Camera.main;
                    Vector3 fwd = cam.transform.forward; fwd.y = 0f;
                    typeof(LoomaDive).GetMethod("SwimAlong", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(dive, new object[] { fwd, Time.deltaTime > 0 ? Time.deltaTime : 0.02f });
                    if (Now - _t0 < 3.3) return;
                    Vector3 c = cam.transform.position;
                    float bed = LoomaTerrainShape.Height(c.x, c.z);
                    var water = UnityEngine.Object.FindFirstObjectByType<LoomaWater>();
                    float surf = water != null ? water.SurfaceY(c.x, c.z) : LoomaTerrainShape.WaterLevel;
                    _rep.AppendLine($"   après rotation et nage : cap {dive.Heading:F0}°, sous l'eau={LoomaDive.CameraUnderwater}, caméra y={c.y:F2} (fond {bed:F2}, surface {surf:F2})");
                    if (!LoomaDive.CameraUnderwater) Fail("sortie de l'eau pendant la nage", false);
                    Measure($"v11_{Tag}_plongee.png", out int animals, out float px, out _, false);
                    _rep.AppendLine($"   animaux en vue sous l'eau {animals}, taille médiane {px:F0} px");
                    dive.Surface();
                    _phase = 6; _t0 = Now;
                    break;
                }
                case 6:
                    if (Now - _t0 < 2.2) return;
                    _rep.AppendLine($"   retour en surface : {(!LoomaDive.Active ? "OK" : "ÉCHEC")}");
                    if (LoomaDive.Active) _fails++;
                    EndLevel();
                    break;
                case 7:
                    if (EditorApplication.isPlaying) return;
                    _i++; _phase = 0;
                    break;
            }
        }

        static LoomaCameraRig Rig() => UnityEngine.Object.FindFirstObjectByType<LoomaCameraRig>();

        static void EndLevel()
        {
            if (_errors.Count > 0) { _fails++; _rep.AppendLine($"   {_errors.Count} erreur(s) dans le log :"); foreach (var e in _errors.Distinct().Take(10)) _rep.AppendLine("     " + e); }
            else _rep.AppendLine("   aucune erreur ni exception dans le log");
            EditorApplication.isPlaying = false;
            _phase = 7;
        }

        static void Fail(string why, bool abort = true)
        {
            _fails++;
            _rep.AppendLine($"   ÉCHEC : {why}");
            if (abort) EndLevel();
        }

        /// <summary>Capture 540×960 (rendue en 1080×1920), part de vide visible, animaux dans le champ et leur hauteur médiane à l'écran (px sur 1920).</summary>
        static float Measure(string file, out int animals, out float medianPx, out float bottomVoid, bool measureVoid = true)
        {
            var cam = Camera.main;
            const int w = 1080, h = 1920;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            var prev = cam.targetTexture;
            cam.targetTexture = rt; cam.aspect = (float)w / h;

            // animaux dans le champ
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            var sizes = new List<float>();
            foreach (var k in UnityEngine.Object.FindObjectsByType<LoomaCreature>(FindObjectsSortMode.None))
            {
                var rs = k.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
                if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                if (!GeometryUtility.TestPlanesAABB(planes, b)) continue;
                Vector3 lo = cam.WorldToScreenPoint(b.center - Vector3.up * b.extents.y), hi = cam.WorldToScreenPoint(b.center + Vector3.up * b.extents.y);
                Vector3 l = cam.WorldToScreenPoint(b.center - cam.transform.right * b.extents.magnitude), rr = cam.WorldToScreenPoint(b.center + cam.transform.right * b.extents.magnitude);
                if (lo.z <= 0f) continue;
                sizes.Add(Mathf.Max(Mathf.Abs(hi.y - lo.y), Mathf.Abs(rr.x - l.x) * 0.7f));
            }
            animals = sizes.Count;
            sizes.Sort();
            medianPx = sizes.Count > 0 ? sizes[sizes.Count / 2] : 0f;

            // vide : fond magenta sans ciel
            float voidAll = 0f; bottomVoid = 0f;
            if (measureVoid)
            {
                var flags = cam.clearFlags; var bg = cam.backgroundColor; var sky = RenderSettings.skybox;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Magenta; RenderSettings.skybox = null;
                var px = Grab(cam, rt, w, h);
                cam.clearFlags = flags; cam.backgroundColor = bg; RenderSettings.skybox = sky;
                int n = 0, nb = 0, cnt = 0, cntb = 0;
                for (int y = 0; y < h; y += 4)
                    for (int x = 0; x < w; x += 4)
                    {
                        var c = px[y * w + x];
                        bool mag = c.r > 240 && c.g < 20 && c.b > 240;
                        cnt++; if (mag) n++;
                        if (y < h * 2 / 3) { cntb++; if (mag) nb++; } // y = 0 en bas de l'image
                    }
                voidAll = (float)n / cnt; bottomVoid = (float)nb / cntb;
            }

            // capture réelle, réduite à 540×960
            cam.Render();
            var small = RenderTexture.GetTemporary(w / 2, h / 2, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(rt, small);
            RenderTexture.active = small;
            var tex = new Texture2D(w / 2, h / 2, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w / 2, h / 2), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(small);
            cam.targetTexture = prev; cam.ResetAspect();
            File.WriteAllBytes(Path.Combine(_outDir, file), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex); rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
            return voidAll;
        }

        static Color32[] Grab(Camera cam, RenderTexture rt, int w, int h)
        {
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            var px = tex.GetPixels32();
            UnityEngine.Object.DestroyImmediate(tex);
            return px;
        }

        static bool DeepPoint(LoomaCameraRig rig, out Vector3 point, out float depth)
        {
            point = default; depth = 0f;
            Vector2 min = rig.panMin, max = rig.panMax, mid = (min + max) * 0.5f;
            float best = -1f;
            for (float x = min.x; x <= max.x; x += 0.25f)
                for (float z = min.y; z <= max.y; z += 0.25f)
                {
                    float d = LoomaTerrainShape.WaterDepth(x, z);
                    if (d < 0.32f) continue;
                    float ring = Mathf.Min(LoomaTerrainShape.WaterDepth(x + 1f, z), LoomaTerrainShape.WaterDepth(x - 1f, z),
                                           LoomaTerrainShape.WaterDepth(x, z + 1f), LoomaTerrainShape.WaterDepth(x, z - 1f));
                    float score = Mathf.Min(d, 1.2f) + Mathf.Min(ring, 0.6f) - (new Vector2(x, z) - mid).magnitude * 0.02f;
                    if (score > best) { best = score; point = new Vector3(x, 0f, z); depth = d; }
                }
            return best > -1f;
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            EditorSettings.enterPlayModeOptionsEnabled = _optEnabled; EditorSettings.enterPlayModeOptions = _opt;
            if (_progressBackup != null) File.WriteAllText(_progressPath, _progressBackup);
            _rep.AppendLine(_fails == 0 ? "RÉSULTAT : tout est bon." : $"RÉSULTAT : {_fails} problème(s).");
            File.WriteAllText(Path.Combine(_outDir, "v11_rapport.txt"), _rep.ToString());
            Debug.Log("[LOOMA] " + _rep);
            if (Application.isBatchMode) EditorApplication.Exit(_fails == 0 ? 0 : 1);
        }
    }
}
