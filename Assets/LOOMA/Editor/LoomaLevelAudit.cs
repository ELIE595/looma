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
    /// Vérifie que chaque niveau peut être fini, en mode Play, comme un joueur.
    /// Pour chaque niveau (et plusieurs graines pour Stony 03) : construit le niveau, compte les animaux de chaque espèce
    /// obligatoire, puis joue : touche chaque animal pas encore découvert (une salamandre cachée sort quand on touche le sol
    /// à côté de son tas de feuilles), jusqu'à la réussite. Vérifie que « niveau réussi » se déclenche et que le niveau suivant
    /// se débloque. La sauvegarde du joueur et les réglages sont remis à l'identique à la fin.
    ///
    /// Ligne de commande (sans -quit, l'outil ferme Unity lui-même) :
    ///   Unity.exe -batchmode -projectPath … -executeMethod Looma.EditorTools.LoomaLevelAudit.Run
    ///             [-auditSeeds 20] [-auditOnly stony_03] [-auditOut chemin.txt] -logFile …
    /// Menu : LOOMA > Vérifier les niveaux (rapport dans Logs/LOOMA_level_audit.txt).
    /// </summary>
    public static class LoomaLevelAudit
    {
        class Job { public LoomaLayout lay; public string path; public int seed = int.MinValue; public bool light; }

        static List<Job> _jobs;
        static int _i, _phase, _frame0, _taps;
        static double _t0, _nextTap;
        static bool _completed;
        static readonly List<string> _errors = new List<string>();
        static StringBuilder _rep;
        static string _outPath, _progressBackup, _progressPath;
        static int _fails;
        static bool _optEnabled; static EnterPlayModeOptions _opt;
        static int _prefLight, _prefQuality;
        static string _counts;
        static List<string> _notVisible = new List<string>();

        [MenuItem("LOOMA/Vérifier les niveaux (mode Play)", priority = 80)]
        public static void Menu() => Start(5, null, Path.GetFullPath("Logs/LOOMA_level_audit.txt"));

        public static void Run()
        {
            var a = Environment.GetCommandLineArgs();
            string Arg(string k) { int i = Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
            int seeds = int.TryParse(Arg("-auditSeeds"), out int s) ? s : 20;
            Start(seeds, Arg("-auditOnly"), Arg("-auditOut") ?? Path.GetFullPath("Logs/LOOMA_level_audit.txt"));
        }

        static void Start(int seeds, string only, string outPath)
        {
            _outPath = outPath;
            _rep = new StringBuilder();
            _rep.AppendLine($"LOOMA — vérification des niveaux ({DateTime.Now:dd/MM/yyyy HH:mm})");
            _jobs = new List<Job>();
            var scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/LOOMA/Scenes" }).Select(AssetDatabase.GUIDToAssetPath).ToList();
            foreach (var u in LoomaLayout.UniverseOrder)
                for (int n = 1; n <= 6; n++)
                {
                    if (!LoomaLayout.Exists(u, n)) continue;
                    var lay = LoomaLayout.Load(u, n);
                    if (only != null && lay.id != only) continue;
                    string path = scenes.FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == lay.scene);
                    if (path == null) { _rep.AppendLine($"{lay.id}  ÉCHEC : scène « {lay.scene} » introuvable"); _fails++; continue; }
                    _jobs.Add(new Job { lay = lay, path = path, light = true });                 // graine de la scène, profil web
                    for (int k = 0; k < 2 && lay.id != "stony_03"; k++)                                // deux autres graines
                        _jobs.Add(new Job { lay = lay, path = path, seed = 500 + k * 71, light = k == 0 });
                    if (lay.id == "stony_03")
                    {
                        _jobs.Add(new Job { lay = lay, path = path, light = false });            // graine de la scène, application
                        for (int k = 0; k < seeds; k++) _jobs.Add(new Job { lay = lay, path = path, seed = 100 + k * 37, light = k % 2 == 0 });
                    }
                }
            _rep.AppendLine($"{_jobs.Count} parties à jouer.");

            _progressPath = Path.Combine(Application.persistentDataPath, "looma_progress.json");
            _progressBackup = File.Exists(_progressPath) ? File.ReadAllText(_progressPath) : null;
            _prefLight = PlayerPrefs.GetInt("looma_light_profile", -1);
            _prefQuality = PlayerPrefs.GetInt("looma_quality_30fps", -1);
            _optEnabled = EditorSettings.enterPlayModeOptionsEnabled; _opt = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;   // pas de rechargement du code entre deux parties (plus rapide)
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            Application.logMessageReceived += OnLog;
            LoomaDiscovery.Completed += OnCompleted;
            _i = 0; _phase = 0;
            EditorApplication.update += Tick;
        }

        static void OnLog(string msg, string stack, LogType t)
        {
            if (_phase is 1 or 2 && (t == LogType.Error || t == LogType.Exception)) _errors.Add(msg.Split('\n')[0]);
        }

        static void OnCompleted() { if (_phase is 1 or 2) _completed = true; }

        static void Tick()
        {
            try { Step(); }
            catch (Exception e) { _rep.AppendLine("ERREUR de l'outil : " + e); _fails++; Finish(); }
        }

        static void Step()
        {
            switch (_phase)
            {
                case 0: // préparer la partie suivante
                {
                    if (_i >= _jobs.Count) { Finish(); return; }
                    var j = _jobs[_i];
                    PlayerPrefs.SetInt("looma_light_profile", j.light ? 1 : 0);
                    PlayerPrefs.SetInt("looma_quality_30fps", j.light ? 1 : 0);
                    LoomaLevel.SeedOverride = j.seed;
                    LoomaProgress.ResetAll();
                    _errors.Clear(); _completed = false; _taps = 0;
                    EditorSceneManager.OpenScene(j.path, OpenSceneMode.Single);
                    EditorApplication.isPlaying = true;
                    _phase = 1; _frame0 = -1;
                    break;
                }
                case 1: // laisser le niveau se construire
                {
                    if (!EditorApplication.isPlaying) return;
                    if (_frame0 < 0) { _frame0 = Time.frameCount; return; }
                    if (Time.frameCount - _frame0 < 20) return;
                    _counts = CountAnimals(_jobs[_i].lay);
                    Time.timeScale = 4f;
                    _t0 = EditorApplication.timeSinceStartup; _nextTap = 0;
                    _phase = 2;
                    break;
                }
                case 2: // jouer
                {
                    double t = EditorApplication.timeSinceStartup - _t0;
                    if (!LoomaDiscovery.IsComplete && t < 40 && t >= _nextTap) { _nextTap = t + 0.4; TapUndiscovered(); }
                    if (LoomaDiscovery.IsComplete || t >= 40) { Report(t); Time.timeScale = 1f; EditorApplication.isPlaying = false; _phase = 3; }
                    break;
                }
                case 3: // attendre la fin du mode Play
                    if (EditorApplication.isPlaying) return;
                    _i++; _phase = 0;
                    break;
            }
        }

        static string CountAnimals(LoomaLayout lay)
        {
            var creatures = UnityEngine.Object.FindObjectsByType<LoomaCreature>(FindObjectsSortMode.None);
            var fauna = LoomaAmbientFauna.Instance;
            var parts = new List<string>();
            var rig = UnityEngine.Object.FindFirstObjectByType<LoomaCameraRig>();
            _notVisible = new List<string>();
            foreach (var id in lay.SpeciesIds)
            {
                int n = creatures.Count(c => c.species == id);
                bool amb = fauna != null && fauna.HasDiscoverable(id);
                parts.Add($"{id}={n}{(amb ? "+ambiance" : "")}");
                // visible : au moins un animal à moins de 4 m de la zone où la caméra peut se centrer (limites de défilement)
                var pos = creatures.Where(c => c.species == id).Select(c => c.transform.position).ToList();
                if (amb && fauna.HintPosition(id, out var hp)) pos.Add(hp);
                bool vis = rig == null || pos.Any(p =>
                {
                    float cx = Mathf.Clamp(p.x, rig.panMin.x, rig.panMax.x), cz = Mathf.Clamp(p.z, rig.panMin.y, rig.panMax.y);
                    // les animaux qui volent (papillons, oiseaux de mer…) passent un moment hors du cadre puis reviennent : 7 m
                    return new Vector2(p.x - cx, p.z - cz).magnitude <= (Flies(id) ? 7f : 4f);
                });
                if (!vis) _notVisible.Add(id.ToString());
            }
            return string.Join(" ", parts);
        }

        static bool Flies(SpeciesId id)
        {
            if (id == SpeciesId.Butterfly || id == SpeciesId.Dragonfly) return true;
            var f = LoomaAmbientFauna.Instance;
            return f != null && f.IsFlying(id);
        }

        static readonly List<Vector3> _amb = new List<Vector3>();

        static void TapUndiscovered()
        {
            var g = UnityEngine.Object.FindFirstObjectByType<LoomaGestures>();
            if (g == null) return;
            var cam = (Camera)typeof(LoomaGestures).GetField("_cam", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(g);
            var tap = typeof(LoomaGestures).GetMethod("DoTap", BindingFlags.NonPublic | BindingFlags.Instance);
            var targets = new List<Vector3>();
            foreach (var c in UnityEngine.Object.FindObjectsByType<LoomaCreature>(FindObjectsSortMode.None))
                if (LoomaDiscovery.InLevel(c.species) && !LoomaDiscovery.IsFound(c.species)) targets.Add(c.transform.position);
            if (LoomaAmbientFauna.Instance != null) { LoomaAmbientFauna.Instance.Reveal(_amb, false); targets.AddRange(_amb); }
            foreach (var p in targets)
            {
                Vector3 s = cam.WorldToScreenPoint(p);
                if (s.z <= 0f) continue;
                tap.Invoke(g, new object[] { (Vector2)s });
                _taps++;
            }
        }

        static void Report(double t)
        {
            var j = _jobs[_i];
            bool ok = LoomaDiscovery.IsComplete && _completed;
            bool next = j.lay.number >= 6 || LoomaProgress.IsUnlocked(j.lay.universe, j.lay.number + 1);
            var removed = _errors.Where(e => e.Contains("sans animal")).ToList();
            bool pass = ok && next && removed.Count == 0 && _notVisible.Count == 0;
            if (!pass) _fails++;
            string missing = string.Join(",", LoomaDiscovery.All.Where(s => !LoomaDiscovery.IsFound(s.id)).Select(s => s.id));
            _rep.AppendLine($"{(pass ? "OK   " : "ÉCHEC")} {j.lay.id} graine {(j.seed == int.MinValue ? "scène" : j.seed.ToString())} {(j.light ? "web" : "appli")} | {_counts} | " +
                            $"réussi {(ok ? $"oui en {t:0.0} s ({_taps} touchers)" : "NON, manque " + missing)} | suivant débloqué {(next ? "oui" : "NON")}" +
                            (_notVisible.Count > 0 ? " | hors de vue : " + string.Join(",", _notVisible) : "") +
                            (removed.Count > 0 ? " | garde-fou : " + string.Join(" ; ", removed) : "") +
                            (_errors.Count > removed.Count ? " | erreurs : " + string.Join(" ; ", _errors.Except(removed).Distinct().Take(3)) : ""));
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            LoomaDiscovery.Completed -= OnCompleted;
            LoomaLevel.SeedOverride = int.MinValue;
            EditorSettings.enterPlayModeOptionsEnabled = _optEnabled; EditorSettings.enterPlayModeOptions = _opt;
            if (_prefLight < 0) PlayerPrefs.DeleteKey("looma_light_profile"); else PlayerPrefs.SetInt("looma_light_profile", _prefLight);
            if (_prefQuality < 0) PlayerPrefs.DeleteKey("looma_quality_30fps"); else PlayerPrefs.SetInt("looma_quality_30fps", _prefQuality);
            LoomaProgress.ResetAll();
            if (_progressBackup != null) File.WriteAllText(_progressPath, _progressBackup);
            _rep.AppendLine(_fails == 0 ? "Résultat : tout est bon." : $"Résultat : {_fails} échec(s).");
            File.WriteAllText(_outPath, _rep.ToString());
            Debug.Log("[LOOMA] Vérification des niveaux terminée → " + _outPath + "\n" + _rep);
            if (Application.isBatchMode) EditorApplication.Exit(_fails == 0 ? 0 : 2);
        }
    }
}
