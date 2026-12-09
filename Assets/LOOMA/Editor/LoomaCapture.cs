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
            EditorSceneManager.OpenScene(LoomaSetup.ScenePath, OpenSceneMode.Single);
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

        public static void Capture(string path, int width, int height)
        {
            EditorSceneManager.OpenScene(LoomaSetup.ScenePath, OpenSceneMode.Single);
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
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.aspect = width / (float)height;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());

            int tris = 0, renderers = 0;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (mf.sharedMesh == null || mf.GetComponent<MeshRenderer>() == null) continue;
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
