using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Looma.EditorTools
{
    /// <summary>
    /// Capture du niveau sans entrer en Play : construit le niveau dans une scène temporaire,
    /// rend la caméra du jeu dans une image PNG et affiche le bilan (objets, triangles).
    /// Ligne de commande : -executeMethod Looma.EditorTools.LoomaCapture.Batch -loomaOut chemin.png
    /// </summary>
    public static class LoomaCapture
    {
        [MenuItem("LOOMA/Capture du niveau (PNG dans docs/captures)", priority = 30)]
        public static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string path = Path.GetFullPath("docs/captures/stony01_" + System.DateTime.Now.ToString("yyyyMMdd_HHmm") + ".png");
            Capture(path, 1920, 1080);
            EditorSceneManager.OpenScene(SceneToUse, OpenSceneMode.Single);
            EditorUtility.RevealInFinder(path);
        }

        public static void Batch()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            string path = Path.GetFullPath("docs/captures/stony01.png");
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-loomaOut") path = args[i + 1];
            AssetDatabase.Refresh();
            Capture(path, 1920, 1080);
        }

        /// <summary>Planche de contrôle : les arbres réalistes alignés sur un sol neutre, à côté du niveau (même lumière).</summary>
        public static void BatchLineup()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            string path = Path.GetFullPath("docs/captures/arbres.png");
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-loomaOut") path = args[i + 1];
            AssetDatabase.Refresh();
            Capture(path, 1920, 1080, true);
        }

        /// <summary>Niveau + planche des arbres : -loomaOut niveau.png -loomaLineup planche.png</summary>
        static string SceneToUse = LoomaSetup.ScenePath;

        public static void BatchAll()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            string level = null, lineup = null, overview = null, fall = null, diorama = null;
            bool bench = false;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-loomaOut") level = args[i + 1];
                if (args[i] == "-loomaLineup") lineup = args[i + 1];
                if (args[i] == "-loomaOverview") overview = args[i + 1];
                if (args[i] == "-loomaBench") bench = true;
                if (args[i] == "-loomaNoFauna") LoomaAmbientFauna.Disabled = true;
                if (args[i] == "-loomaFall") fall = args[i + 1];
                if (args[i] == "-loomaDiorama") diorama = args[i + 1];
                if (args[i] == "-loomaScene") SceneToUse = args[i + 1];
            }
            AssetDatabase.Refresh();
            if (level != null) Capture(level, 1920, 1080, false);
            if (overview != null) Capture(overview, 1920, 1080, false, 2.1f);
            if (lineup != null) Capture(lineup, 1920, 1080, true);
            if (fall != null) Capture(fall, 1920, 1080, false, 1f, true);
            if (diorama != null)
            {
                // vue diorama (dézoom complet) en paysage, puis en portrait (le jeu se joue à la verticale)
                Capture(diorama, 1920, 1080, false, 1f, false, true);
                Capture(Path.ChangeExtension(diorama, null) + "_portrait" + Path.GetExtension(diorama), 1080, 1920, false, 1f, false, true);
            }
            if (bench)
            {
                Bench(false);
                Bench(true);
            }
        }

        /// <summary>
        /// Plusieurs niveaux en un seul lancement d'Unity (le PC de test est lent à démarrer) : vue de jeu et vue diorama
        /// de chaque scène. -loomaScenes "Assets/…/A.unity;Assets/…/B.unity" -loomaOutDir dossier [-loomaNoLandscape]
        /// </summary>
        public static void BatchScenes()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            string scenes = null, outDir = Path.GetFullPath("docs/captures/paysages");
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-loomaScenes") scenes = args[i + 1];
                if (args[i] == "-loomaOutDir") outDir = args[i + 1];
            }
            if (System.Array.IndexOf(args, "-loomaNoLandscape") >= 0) LoomaEnvironmentBuilder.LandscapeDisabled = true;
            if (System.Array.IndexOf(args, "-loomaNoFauna") >= 0) LoomaAmbientFauna.Disabled = true;
            if (string.IsNullOrEmpty(scenes)) { Debug.LogError("[LOOMA] BatchScenes : -loomaScenes manquant."); return; }
            AssetDatabase.Refresh();
            foreach (string sc in scenes.Split(';'))
            {
                if (string.IsNullOrWhiteSpace(sc)) continue;
                SceneToUse = sc.Trim();
                string name = Path.GetFileNameWithoutExtension(SceneToUse);
                Capture(Path.Combine(outDir, name + "_jeu.png"), 1280, 720, false);
                Capture(Path.Combine(outDir, name + "_jeu_portrait.png"), 720, 1280, false);
                Capture(Path.Combine(outDir, name + "_diorama.png"), 1600, 900, false, 1f, false, true);
            }
        }

        /// <summary>
        /// Mesure indicative du coût de rendu (vue de jeu, 1280x720, 60 images rendues à la suite sur ce PC) :
        /// décor d'origine (procédural) contre décor réaliste. Sert à comparer, pas à prédire les fps d'un téléphone.
        /// </summary>
        static void Bench(bool realistic)
        {
            EditorSceneManager.OpenScene(SceneToUse, OpenSceneMode.Single);
            var src = Object.FindFirstObjectByType<LoomaLevel>();
            LoomaNatureImporter.Fill(src);
            string json = EditorJsonUtility.ToJson(src);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var level = new GameObject("LOOMA_Level").AddComponent<LoomaLevel>();
            EditorJsonUtility.FromJsonOverwrite(json, level);
            if (!realistic) { level.nature = new System.Collections.Generic.List<LoomaNatureAsset>(); level.groundLayers = new Texture2D[5]; }
            int q = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(0, true); // réglages « Mobile » (ceux des téléphones)
            typeof(LoomaLevel).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(level, null);
            var cam = Camera.main;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            void Frame()
            {
                if (LoomaAmbientFauna.Instance != null) LoomaAmbientFauna.Instance.EditorFrame(cam, 1f / 30f); if (LoomaPetals.Instance != null) LoomaPetals.Instance.EditorFrame(cam, 1f / 30f); // test Unity : objet détruit au changement de scène
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); // attend la fin du rendu GPU
                RenderTexture.active = null;
            }
            for (int i = 0; i < 5; i++) Frame();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            const int frames = 60;
            for (int i = 0; i < frames; i++) Frame();
            sw.Stop();
            double ms = sw.Elapsed.TotalMilliseconds / frames;
            var fa = LoomaAmbientFauna.Instance;
            if (fa != null) Debug.Log($"[LOOMA] Faune d'ambiance : {fa.Total} animaux, {fa.SpeciesCount} sortes, {fa.Triangles} triangles dessinés.");
            Debug.Log($"[LOOMA] Mesure {(realistic ? "décor réaliste" : "décor d'origine")} : {ms:F1} ms par image (≈ {1000.0 / ms:F0} images/s sur ce PC, rendu seul).");
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            QualitySettings.SetQualityLevel(q, true);
        }

        static void Lineup(LoomaLevel level, Camera cam)
        {
            var origin = new Vector3(120f, 0f, 0f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.position = origin;
            ground.transform.localScale = new Vector3(5f, 1f, 3f);
            var gm = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            gm.SetColor("_BaseColor", new Color(0.36f, 0.48f, 0.22f));
            gm.SetFloat("_Smoothness", 0.05f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = gm;

            var lib = new LoomaNatureLibrary(level.nature, null);
            var order = new[] { (LoomaNatureRole.TreeOak, 5.6f), (LoomaNatureRole.TreeWillow, 5.0f), (LoomaNatureRole.TreeBirch, 6.2f),
                                (LoomaNatureRole.TreeAlder, 5.4f), (LoomaNatureRole.TreeYoung, 2.4f) };
            float x = -9.2f;
            var rng = new System.Random(4);
            foreach (var (role, h) in order)
            {
                var a = lib.Pick(role, rng);
                if (a == null) { x += 5.5f; continue; }
                Vector3 sz = LoomaNatureLibrary.Size(a);
                float k = h / sz.y;
                lib.Place(a, origin + new Vector3(x, 0f, 0f), Quaternion.Euler(0f, 30f, 0f), Vector3.one * k, true);
                x += 4.6f;
            }
            Debug.Log($"[LOOMA] Planche arbres : {lib.Instances} arbres, {lib.Triangles} triangles (LOD0).");
            cam.transform.position = origin + new Vector3(0f, 3.6f, -17f);
            cam.transform.LookAt(origin + new Vector3(0f, 2.9f, 0f));
            cam.fieldOfView = 42f;
            cam.farClipPlane = 200f;
            QualitySettings.shadowDistance = 60f;
        }

        public static void Capture(string path, int width, int height) => Capture(path, width, height, false);

        /// <param name="pullBack">Vue d'ensemble : recule la caméra (1 = vue de jeu).</param>
        /// <param name="fallView">Vue rapprochée de la petite cascade.</param>
        public static void Capture(string path, int width, int height, bool lineup, float pullBack = 1f, bool fallView = false, bool dioramaView = false)
        {
            EditorSceneManager.OpenScene(SceneToUse, OpenSceneMode.Single);
            var src = Object.FindFirstObjectByType<LoomaLevel>();
            if (src == null) { Debug.LogError("[LOOMA] Capture : pas de LoomaLevel dans la scène."); return; }
            LoomaNatureImporter.Fill(src);
            string json = EditorJsonUtility.ToJson(src);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("LOOMA_Level");
            var level = go.AddComponent<LoomaLevel>();
            EditorJsonUtility.FromJsonOverwrite(json, level);
            typeof(LoomaLevel).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(level, null);

            var cam = Camera.main;
            if (cam == null) { Debug.LogError("[LOOMA] Capture : pas de caméra."); return; }
            // les particules (éclaboussures, brume) ne tournent pas hors Play : on les avance de 2 s
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(2f, true, true);
            if (fallView)
            {
                Vector3 foot = LoomaTerrainShape.FallFoot;
                Vector2 b = LoomaTerrainShape.FallBackDir;
                Vector3 fwd = new Vector3(-b.x, 0f, -b.y);
                Vector3 side = Vector3.Cross(Vector3.up, fwd);
                cam.transform.position = foot + fwd * 4.6f + side * 1.4f + Vector3.up * 2.3f;
                cam.transform.LookAt(foot + Vector3.up * 0.75f);
                cam.fieldOfView = 46f;
            }
            LoomaCameraRig rig = cam.GetComponent<LoomaCameraRig>();
            if (dioramaView && rig != null)
            {
                cam.aspect = width / (float)height;
                rig.SnapDiorama();
            }
            else if (rig != null && !fallView && !lineup)
            {
                // vue de jeu : le rig choisit champ et recul selon le format (portrait : 58° et recul) ; il faut lui donner
                // le format de l'image avant de figer la pose, sinon le portrait n'est qu'un rognage de la vue horizontale
                cam.aspect = width / (float)height;
                rig.SnapPose();
            }
            if (lineup) Lineup(level, cam);
            else if (pullBack != 1f && cam.transform.forward.y < -0.05f)
            {
                var f = cam.transform.forward;
                float t = -cam.transform.position.y / f.y;
                var target = cam.transform.position + f * t;
                cam.transform.position = target - f * t * pullBack;
                cam.farClipPlane = Mathf.Max(cam.farClipPlane, t * pullBack * 3f);
                QualitySettings.shadowDistance = Mathf.Max(QualitySettings.shadowDistance, t * pullBack * 2f);
            }
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.aspect = width / (float)height;
            if (LoomaAmbientFauna.Instance != null) LoomaAmbientFauna.Instance.EditorFrame(cam, 0.5f); if (LoomaPetals.Instance != null) LoomaPetals.Instance.EditorFrame(cam, 0.5f); // test Unity : objet détruit au changement de scène
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            if (rig != null) rig.RestoreShadows();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());

            int tris = 0, renderers = 0;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (mf.sharedMesh == null || mf.GetComponent<MeshRenderer>() == null) continue;
                if (mf.name.EndsWith("_LOD1")) continue; // compte du pire cas : tout en LOD0
                renderers++;
                for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) tris += (int)(mf.sharedMesh.GetIndexCount(s) / 3);
            }
            Debug.Log($"[LOOMA] Capture : {path} — {renderers} objets affichés, {tris} triangles au total, {level.nature.Count} assets nature.");
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            _ = scene;
        }
    }
}
