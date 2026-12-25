using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Looma.EditorTools
{
    /// <summary>
    /// Captures et mesure de la vue immersive, sans entrer en Play :
    /// -executeMethod Looma.EditorTools.LoomaImmersionCapture.Batch -loomaScene scène.unity -loomaOutDir dossier
    /// Écrit la vue de jeu (témoin), la vue immersive en portrait et en paysage, à plusieurs orientations, puis le coût de rendu.
    /// </summary>
    public static class LoomaImmersionCapture
    {
        /// <summary>
        /// Tous les niveaux en un seul lancement, sans mesure : <univers>_<nn>.png (portrait, vue d'ouverture) et <univers>_<nn>_large.png.
        /// -executeMethod Looma.EditorTools.LoomaImmersionCapture.BatchAll -loomaOutDir dossier [-loomaOnly "stony_01;coral_kingdom"]
        /// Avec -loomaFree : à la place, le déplacement libre sous tous les angles (d'en haut, sous la surface, au fond, vers la surface).
        /// </summary>
        public static void BatchAll()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            string dir = Path.GetFullPath("docs/captures/immersion/tous"), only = null;
            bool free = System.Array.IndexOf(args, "-loomaFree") >= 0;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-loomaOutDir") dir = args[i + 1];
                if (args[i] == "-loomaOnly") only = args[i + 1];
            }
            AssetDatabase.Refresh();
            Directory.CreateDirectory(dir);
            int done = 0, failed = 0;
            foreach (string universe in LoomaLayout.UniverseOrder)
                for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++)
                {
                    string id = LoomaLayout.IdFor(universe, n);
                    if (!string.IsNullOrEmpty(only) && !System.Array.Exists(only.Split(';'), o => o.Length > 0 && id.StartsWith(o.Trim()))) continue;
                    try
                    {
                        string name = LoomaLayout.Load(universe, n).scene, path = null;
                        foreach (string g in AssetDatabase.FindAssets(name + " t:Scene"))
                            if (Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == name) path = AssetDatabase.GUIDToAssetPath(g);
                        if (path == null) { Debug.LogError("[LOOMA] Vue immersive : scène introuvable pour " + id); failed++; continue; }
                        var watch = System.Diagnostics.Stopwatch.StartNew();
                        if (!Open(path)) { failed++; continue; }
                        long ms = watch.ElapsedMilliseconds;
                        var cam = Camera.main;
                        var rig = cam.GetComponent<LoomaCameraRig>();
                        float home = rig.yaw;
                        if (free) FreeShots(cam, rig, dir, id);
                        else
                        {
                            Shot(cam, rig, Path.Combine(dir, id + ".png"), 540, 960, true, home);
                            Shot(cam, rig, Path.Combine(dir, id + "_large.png"), 960, 540, true, home + 50f);
                        }
                        rig.RestoreShadows();
                        Debug.Log($"[LOOMA] Vue immersive {id} : {LoomaImmersiveStyle.Current.moment}, {LoomaImmersiveStyle.Current.relief}, {ms} ms.");
                        done++;
                    }
                    catch (System.Exception e) { Debug.LogError($"[LOOMA] Vue immersive {id} : {e}"); failed++; }
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    EditorUtility.UnloadUnusedAssetsImmediate(); // 66 niveaux à la suite sur un PC de 8 Go
                }
            Debug.Log($"[LOOMA] Vue immersive, tous les niveaux : {done} faits, {failed} en échec.");
        }

        /// <summary>Construit un niveau hors du mode Play, comme au lancement du jeu.</summary>
        internal static bool Open(string scene)
        {
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            var src = Object.FindFirstObjectByType<LoomaLevel>();
            if (src == null) { Debug.LogError("[LOOMA] Vue immersive : pas de LoomaLevel dans " + scene); return false; }
            LoomaNatureImporter.Fill(src);
            string json = EditorJsonUtility.ToJson(src);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var level = new GameObject("LOOMA_Level").AddComponent<LoomaLevel>();
            EditorJsonUtility.FromJsonOverwrite(json, level);
            typeof(LoomaLevel).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(level, null);
            Shader.SetGlobalVector("_LoomaWind", new Vector4(0.8f, 0.6f, 1.4f, 0.1f)); // LoomaWind ne tourne pas hors Play
            if (LoomaImmersion.Instance == null) { Debug.LogError("[LOOMA] Vue immersive absente de ce niveau."); return false; }
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(2f, true, true);
            return true;
        }

        public static void Batch()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            string scene = "Assets/LOOMA/Scenes/dimerss/Dimerss_01_PetalGate.unity", dir = Path.GetFullPath("docs/captures/immersion");
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-loomaScene") scene = args[i + 1];
                if (args[i] == "-loomaOutDir") dir = args[i + 1];
            }
            AssetDatabase.Refresh();
            Directory.CreateDirectory(dir);
            var build = System.Diagnostics.Stopwatch.StartNew();
            if (!Open(scene)) return;
            Debug.Log($"[LOOMA] Ouverture et construction du niveau avec la vue immersive : {build.ElapsedMilliseconds} ms.");

            var cam = Camera.main;
            var rig = cam.GetComponent<LoomaCameraRig>();
            var im = LoomaImmersion.Instance;
            float home = rig.yaw;

            Shot(cam, rig, Path.Combine(dir, "jeu_portrait.png"), 720, 1280, false, 0f);
            Shot(cam, rig, Path.Combine(dir, "immersif_portrait.png"), 720, 1280, true, home);
            Shot(cam, rig, Path.Combine(dir, "immersif_paysage.png"), 1280, 720, true, home);
            Shot(cam, rig, Path.Combine(dir, "immersif_paysage_droite.png"), 1280, 720, true, home + 90f);
            Shot(cam, rig, Path.Combine(dir, "immersif_paysage_arriere.png"), 1280, 720, true, home + 180f);
            rig.yaw = home;
            // mesures alternées : le PC ralentit en chauffant, la seconde vue mesurée serait toujours désavantagée
            double before = 1e9, after = 1e9;
            for (int pass = 0; pass < 3; pass++) { before = System.Math.Min(before, Bench(false)); after = System.Math.Min(after, Bench(true)); }
            Debug.Log($"[LOOMA] Vue immersive, coût de rendu sur ce PC (720x1280) : vue de jeu {before:F1} ms, vue immersive {after:F1} ms par image.");
            var root = im.transform.Find("Immersion");
            foreach (string part in new[] { "WindGrass", "Mist", "Mountains", "Valley" })
            {
                var off = new System.Collections.Generic.List<Renderer>();
                foreach (var r in root.GetComponentsInChildren<Renderer>(true)) if (r.enabled && r.name.StartsWith(part)) { r.enabled = false; off.Add(r); }
                double without = Bench(true);
                foreach (var r in off) r.enabled = true;
                Debug.Log($"[LOOMA] Vue immersive sans {part} ({off.Count} objets) : {without:F1} ms par image.");
            }
            rig.RestoreShadows();

            double Bench(bool immersive)
            {
                int q = QualitySettings.GetQualityLevel();
                QualitySettings.SetQualityLevel(0, true); // réglages « Mobile »
                var rt = new RenderTexture(720, 1280, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                cam.aspect = 720f / 1280f;
                var px = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                void Frame()
                {
                    Prepare(cam, rig, immersive);
                    cam.Render();
                    RenderTexture.active = rt;
                    px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); // attend la fin du rendu
                    RenderTexture.active = null;
                }
                for (int i = 0; i < 5; i++) Frame();
                var sw = System.Diagnostics.Stopwatch.StartNew();
                const int frames = 40;
                for (int i = 0; i < frames; i++) Frame();
                sw.Stop();
                cam.targetTexture = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(px);
                QualitySettings.SetQualityLevel(q, true);
                return sw.Elapsed.TotalMilliseconds / frames;
            }
        }

        /// <summary>Tous les angles du déplacement libre, au-dessus et au-dessous de l'eau.</summary>
        static void FreeShots(Camera cam, LoomaCameraRig rig, string dir, string id)
        {
            Vector2 c = LoomaTerrainShape.PoolCenter, r = LoomaTerrainShape.PoolRadii;
            float yaw = rig.HomeYaw, a = yaw * Mathf.Deg2Rad;
            Vector3 fwd = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), side = new Vector3(fwd.z, 0f, -fwd.x);
            Vector3 mid = new Vector3(c.x, 0f, c.y);
            float bed = LoomaTerrainShape.Height(c.x, c.y);
            // à cette distance du centre, on voit le grand élément du fond en entier
            Vector3 near = mid - new Vector3(fwd.x * r.x, 0f, fwd.z * r.y) * 0.56f;
            float nearBed = LoomaTerrainShape.Height(near.x, near.z);
            Free("_haut", mid - fwd * 9f + Vector3.up * 17f, yaw, 58f);
            Free("_plongee", new Vector3(near.x, -0.45f, near.z), yaw, 28f);
            Free("_fond", new Vector3(near.x, Mathf.Lerp(nearBed, 0f, 0.4f), near.z) + side * 0.3f, yaw - 6f, 6f);
            // ce que voit le joueur après le bouton « Plonger »
            rig.SnapFree(mid - fwd * 7f + Vector3.up * 2f, yaw, 6f);
            LoomaDive.Instance.EditorFrame();
            if (LoomaDive.Instance.DiveView(out Vector3 eye, out float diveYaw, out float divePitch))
            {
                Free("_arrivee", eye, diveYaw, divePitch);
                // puis tout droit, comme un joueur qui pousse le joystick
                rig.Free.Place(eye, true);
                for (int f = 1; f <= 240; f++)
                {
                    rig.Free.Step(1f / 60f, new Vector2(0f, 1f), 0f, diveYaw, divePitch);
                    diveYaw += rig.Free.Steer.x / 60f; divePitch += rig.Free.Steer.y / 60f;
                    if (f % 80 != 0) continue;
                    Vector3 at = rig.Free.Position, vel = rig.Free.Velocity;
                    Free("_nage" + f / 80, at, diveYaw, divePitch);
                    rig.Free.Place(at, true); rig.Free.Push(vel);
                }
            }
            else Debug.LogWarning($"[LOOMA] {id} : pas de place dégagée face au grand élément.");
            Free("_surface", new Vector3(c.x, bed + 0.7f, c.y) - fwd * 0.5f, yaw + 140f, -58f);
            Free("_sortie", mid - fwd * 9f + Vector3.up * 2.5f, yaw, 6f); // remet l'ambiance de l'air libre
            Debug.Log($"[LOOMA] {id} : fond à {bed:F1} m, bassin {r.x:F1} x {r.y:F1} m.");

            void Free(string name, Vector3 p, float y, float pitch)
            {
                cam.aspect = 540f / 960f;
                rig.SnapFree(p, y, pitch);
                LoomaDive.Instance.EditorFrame();
                LoomaImmersion.Instance.EditorFrame(cam, 12f, true);
                rig.SnapPose();
                if (LoomaAmbientFauna.Instance != null) LoomaAmbientFauna.Instance.EditorFrame(cam, 1f / 30f);
                Render(cam, Path.Combine(dir, id + name + ".png"), 540, 960);
            }
        }

        static void Prepare(Camera cam, LoomaCameraRig rig, bool immersive)
        {
            if (immersive) LoomaImmersion.Instance.EditorFrame(cam, 12f);
            else { LoomaImmersion.Instance.LeaveNow(); rig.SnapImmersion(false); }
            if (LoomaAmbientFauna.Instance != null) LoomaAmbientFauna.Instance.EditorFrame(cam, 1f / 30f);
            if (LoomaPetals.Instance != null) LoomaPetals.Instance.EditorFrame(cam, 1f / 30f);
        }

        static void Shot(Camera cam, LoomaCameraRig rig, string path, int w, int h, bool immersive, float yaw)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.aspect = w / (float)h;
            if (immersive) rig.yaw = yaw;
            Prepare(cam, rig, immersive);
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Render(cam, path, w, h);
        }

        internal static void Render(Camera cam, string path, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.aspect = w / (float)h;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Debug.Log("[LOOMA] Capture : " + path);
        }
    }
}
