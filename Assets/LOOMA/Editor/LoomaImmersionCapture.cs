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
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            var src = Object.FindFirstObjectByType<LoomaLevel>();
            if (src == null) { Debug.LogError("[LOOMA] Vue immersive : pas de LoomaLevel dans " + scene); return; }
            LoomaNatureImporter.Fill(src);
            string json = EditorJsonUtility.ToJson(src);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var level = new GameObject("LOOMA_Level").AddComponent<LoomaLevel>();
            EditorJsonUtility.FromJsonOverwrite(json, level);
            var build = System.Diagnostics.Stopwatch.StartNew();
            typeof(LoomaLevel).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(level, null);
            Debug.Log($"[LOOMA] Construction du niveau avec la vue immersive : {build.ElapsedMilliseconds} ms.");
            Shader.SetGlobalVector("_LoomaWind", new Vector4(0.8f, 0.6f, 1.4f, 0.1f)); // LoomaWind ne tourne pas hors Play

            var cam = Camera.main;
            var rig = cam.GetComponent<LoomaCameraRig>();
            var im = LoomaImmersion.Instance;
            if (im == null) { Debug.LogError("[LOOMA] Vue immersive absente de ce niveau."); return; }
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(2f, true, true);
            float home = rig.yaw;

            Shot(Path.Combine(dir, "jeu_portrait.png"), 720, 1280, false, 0f);
            Shot(Path.Combine(dir, "immersif_portrait.png"), 720, 1280, true, home);
            Shot(Path.Combine(dir, "immersif_paysage.png"), 1280, 720, true, home);
            Shot(Path.Combine(dir, "immersif_paysage_droite.png"), 1280, 720, true, home + 90f);
            Shot(Path.Combine(dir, "immersif_paysage_arriere.png"), 1280, 720, true, home + 180f);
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

            void Prepare(bool immersive)
            {
                if (immersive) im.EditorFrame(cam, 12f);
                else { im.LeaveNow(); rig.SnapImmersion(false); }
                if (LoomaAmbientFauna.Instance != null) LoomaAmbientFauna.Instance.EditorFrame(cam, 1f / 30f);
                if (LoomaPetals.Instance != null) LoomaPetals.Instance.EditorFrame(cam, 1f / 30f);
            }

            void Shot(string path, int w, int h, bool immersive, float yaw)
            {
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.aspect = w / (float)h;
                if (immersive) rig.yaw = yaw;
                Prepare(immersive);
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
                    Prepare(immersive);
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
    }
}
