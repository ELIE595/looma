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
    /// Vérifie la plongée sous l'eau en mode Play : pour chaque niveau, plonge au point d'eau le plus profond,
    /// attend 2,5 s, contrôle que la caméra est sous la surface et au-dessus du fond, compte les animaux aquatiques
    /// visibles, fait une capture 1080×1920, puis remonte et contrôle le retour à la surface.
    /// Ligne de commande (sans -quit ni -nographics, l'outil ferme Unity lui-même) :
    ///   Unity.exe -batchmode -projectPath … -executeMethod Looma.EditorTools.LoomaDiveTest.Run
    ///             [-diveLevels stony_01,coral_kingdom_01] [-diveOut docs/captures] -logFile …
    /// </summary>
    public static class LoomaDiveTest
    {
        static List<(LoomaLayout lay, string path)> _jobs;
        static int _i, _phase, _frame0, _fails;
        static double _t0;
        static string _outDir;
        static StringBuilder _rep;
        static readonly List<string> _errors = new List<string>();
        static bool _optEnabled; static EnterPlayModeOptions _opt;
        static string _progressPath, _progressBackup;

        public static void Run()
        {
            var a = Environment.GetCommandLineArgs();
            string Arg(string k) { int i = Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
            var only = (Arg("-diveLevels") ?? "stony_01,coral_kingdom_01,forgotten_waters_01").Split(',');
            _outDir = Path.GetFullPath(Arg("-diveOut") ?? "docs/captures");
            Directory.CreateDirectory(_outDir);
            _rep = new StringBuilder($"LOOMA — test de la plongée ({DateTime.Now:dd/MM/yyyy HH:mm})\n");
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

        static void Step()
        {
            switch (_phase)
            {
                case 0:
                    if (_i >= _jobs.Count) { Finish(); return; }
                    LoomaProgress.ResetAll();
                    _errors.Clear();
                    EditorSceneManager.OpenScene(_jobs[_i].path, OpenSceneMode.Single);
                    EditorApplication.isPlaying = true;
                    _phase = 1; _frame0 = -1;
                    break;
                case 1: // construction du niveau, puis plongée
                {
                    if (!EditorApplication.isPlaying) return;
                    if (_frame0 < 0) { _frame0 = Time.frameCount; _t0 = Now; return; }
                    if (Time.frameCount - _frame0 < 30 || Now - _t0 < 1.5) return;
                    var lay = _jobs[_i].lay;
                    var dive = LoomaDive.Instance;
                    if (dive == null) { Fail(lay.id, "LoomaDive.Instance absent"); return; }
                    if (lay.id == "stony_01") Shot("plongee_stony01_surface.png");
                    var rig = UnityEngine.Object.FindFirstObjectByType<LoomaCameraRig>();
                    if (!DeepPoint(rig, out var p, out float depth)) { Fail(lay.id, "aucun point d'eau profonde (≥ 0,32 m)"); return; }
                    _rep.AppendLine($"{lay.id} : plongée en ({p.x:F1}, {p.z:F1}), profondeur {depth:F2} m");
                    typeof(LoomaDive).GetMethod("BeginDive", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(dive, new object[] { p });
                    _t0 = Now; _phase = 2;
                    break;
                }
                case 2: // sous l'eau
                {
                    if (Now - _t0 < 2.5) return;
                    var lay = _jobs[_i].lay;
                    var cam = Camera.main;
                    Vector3 c = cam.transform.position;
                    float bed = LoomaTerrainShape.Height(c.x, c.z);
                    var water = UnityEngine.Object.FindFirstObjectByType<LoomaWater>();
                    float surf = water != null ? water.SurfaceY(c.x, c.z) : LoomaTerrainShape.WaterLevel;
                    var planes = GeometryUtility.CalculateFrustumPlanes(cam);
                    var critters = UnityEngine.Object.FindObjectsByType<LoomaAquaticCritter>(FindObjectsSortMode.None);
                    int seen = critters.Count(k => k.GetComponentsInChildren<Renderer>().Any(r => r.enabled && r.gameObject.activeInHierarchy
                                                                                               && GeometryUtility.TestPlanesAABB(planes, r.bounds)
                                                                                               && (r.bounds.center - c).magnitude < 7f));
                    int flora = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                        .Count(r => r.transform.IsChildOf(GameObject.Find("Underwater")?.transform ?? cam.transform) && r.enabled && r.gameObject.activeInHierarchy
                                    && GeometryUtility.TestPlanesAABB(planes, r.bounds));
                    bool under = LoomaDive.CameraUnderwater;
                    bool aboveBed = c.y > bed + 0.02f, belowSurf = c.y < surf;
                    _rep.AppendLine($"   sous l'eau={under}  caméra y={c.y:F2} (fond {bed:F2}, surface {surf:F2})  animaux aquatiques en vue={seen}/{critters.Length}  objets sous-marins en vue={flora}  brume={RenderSettings.fog} fin {RenderSettings.fogEndDistance:F1} m");
                    if (!under) Fail(lay.id, "CameraUnderwater est faux après 2,5 s", false);
                    if (!aboveBed) Fail(lay.id, "caméra sous le fond", false);
                    if (!belowSurf) Fail(lay.id, "caméra au-dessus de la surface", false);
                    if (seen == 0) _rep.AppendLine("   ATTENTION : aucun animal aquatique dans le champ");
                    Shot($"plongee_{lay.id.Replace("_", "")}.png");
                    LoomaDive.Instance.Surface();
                    _t0 = Now; _phase = 3;
                    break;
                }
                case 3: // retour en surface
                {
                    if (Now - _t0 < 2.2) return;
                    var lay = _jobs[_i].lay;
                    bool ok = !LoomaDive.Active && !LoomaDive.CameraUnderwater;
                    _rep.AppendLine($"   retour en surface : {(ok ? "OK" : "ÉCHEC")}");
                    if (!ok) _fails++;
                    if (_errors.Count > 0) { _fails++; _rep.AppendLine($"   {_errors.Count} erreur(s) dans le log :"); foreach (var e in _errors.Distinct().Take(10)) _rep.AppendLine("     " + e); }
                    else _rep.AppendLine("   aucune erreur ni exception dans le log");
                    EditorApplication.isPlaying = false;
                    _phase = 4;
                    break;
                }
                case 4:
                    if (EditorApplication.isPlaying) return;
                    _i++; _phase = 0;
                    break;
            }
        }

        static void Fail(string id, string why, bool abort = true)
        {
            _fails++;
            _rep.AppendLine($"{id} ÉCHEC : {why}");
            if (abort) { EditorApplication.isPlaying = false; _phase = 4; }
        }

        /// <summary>Point d'eau le plus profond dans la zone où la caméra peut aller (profondeur plafonnée, préfère le centre).</summary>
        static bool DeepPoint(LoomaCameraRig rig, out Vector3 point, out float depth)
        {
            point = default; depth = 0f;
            Vector2 min = rig != null ? rig.panMin : new Vector2(-12f, -12f), max = rig != null ? rig.panMax : new Vector2(12f, 12f);
            Vector2 mid = (min + max) * 0.5f;
            float best = -1f;
            for (float x = min.x; x <= max.x; x += 0.25f)
                for (float z = min.y; z <= max.y; z += 0.25f)
                {
                    float d = LoomaTerrainShape.WaterDepth(x, z);
                    if (d < 0.32f) continue;
                    // un peu d'eau tout autour (la caméra recule de 1,5 m)
                    float ring = Mathf.Min(LoomaTerrainShape.WaterDepth(x + 1f, z), LoomaTerrainShape.WaterDepth(x - 1f, z),
                                           LoomaTerrainShape.WaterDepth(x, z + 1f), LoomaTerrainShape.WaterDepth(x, z - 1f));
                    float score = Mathf.Min(d, 1.2f) + Mathf.Min(ring, 0.6f) - (new Vector2(x, z) - mid).magnitude * 0.02f;
                    if (score > best) { best = score; point = new Vector3(x, 0f, z); depth = d; }
                }
            return best > -1f;
        }

        static void Shot(string file)
        {
            var cam = Camera.main;
            const int w = 1080, h = 1920;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            var prev = cam.targetTexture; float aspect = cam.aspect;
            cam.targetTexture = rt; cam.aspect = (float)w / h;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = prev; cam.ResetAspect();
            string path = Path.Combine(_outDir, file);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex); rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
            _rep.AppendLine($"   capture : {path}");
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            EditorSettings.enterPlayModeOptionsEnabled = _optEnabled; EditorSettings.enterPlayModeOptions = _opt;
            if (_progressBackup != null) File.WriteAllText(_progressPath, _progressBackup);
            _rep.AppendLine(_fails == 0 ? "RÉSULTAT : tout est bon." : $"RÉSULTAT : {_fails} problème(s).");
            File.WriteAllText(Path.Combine(_outDir, "plongee_rapport.txt"), _rep.ToString());
            Debug.Log("[LOOMA] " + _rep);
            if (Application.isBatchMode) EditorApplication.Exit(_fails == 0 ? 0 : 1);
        }
    }
}
