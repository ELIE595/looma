using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Looma.EditorTools
{
    /// <summary>
    /// Portraits des animaux, sans entrer en Play.
    /// Dans leur niveau : -executeMethod Looma.EditorTools.LoomaAnimalCapture.Levels -loomaOnly "stony_01;wild_jungle_02" -loomaOutDir dossier
    /// En studio (planches de 48) : -executeMethod Looma.EditorTools.LoomaAnimalCapture.Studio -loomaOutDir dossier
    /// </summary>
    public static class LoomaAnimalCapture
    {
        static string Arg(string name, string def)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, name);
            return i >= 0 && i < args.Length - 1 ? args[i + 1] : def;
        }

        public static void Levels()
        {
            string dir = Path.GetFullPath(Arg("-loomaOutDir", "docs/captures/animaux")), only = Arg("-loomaOnly", "stony_01");
            AssetDatabase.Refresh();
            Directory.CreateDirectory(dir);
            foreach (string universe in LoomaLayout.UniverseOrder)
                for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++)
                {
                    string id = LoomaLayout.IdFor(universe, n);
                    if (!System.Array.Exists(only.Split(';'), o => o.Trim().Length > 0 && id.StartsWith(o.Trim()))) continue;
                    string scene = LoomaLayout.Load(universe, n).scene, path = null;
                    foreach (string g in AssetDatabase.FindAssets(scene + " t:Scene"))
                        if (Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == scene) path = AssetDatabase.GUIDToAssetPath(g);
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    if (path == null || !LoomaImmersionCapture.Open(path)) { Debug.LogError("[LOOMA] Portraits : niveau introuvable " + id); continue; }
                    Debug.Log($"[LOOMA] Portraits {id} : niveau construit en {watch.ElapsedMilliseconds} ms.");
                    var cam = Camera.main;
                    LoomaImmersion.Instance.LeaveNow();
                    LoomaAmbientFauna.Closeness = 1f;
                    var fauna = LoomaAmbientFauna.Instance;
                    for (int k = 0; fauna != null && fauna.Portrait(k, out string look, out Vector3 pos, out float yaw, out float size); k++)
                        Close(cam, Path.Combine(dir, $"{id}_{look}.png"), pos, yaw, size);
                    foreach (var c in Object.FindObjectsByType<LoomaCreature>(FindObjectsSortMode.InstanceID))
                    {
                        string file = Path.Combine(dir, $"{id}_vedette_{c.GetType().Name.Replace("Looma", "")}_{c.species}.png");
                        if (File.Exists(file)) continue;
                        var r = c.GetComponentInChildren<Renderer>();
                        if (r != null) Close(cam, file, r.bounds.center - Vector3.up * r.bounds.extents.y, c.transform.eulerAngles.y, r.bounds.extents.magnitude);
                    }
                    if (fauna != null) Debug.Log($"[LOOMA] Portraits {id} : {fauna.Total} animaux d'ambiance, {fauna.Triangles} triangles.");
                    LoomaAmbientFauna.Closeness = 0f;
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    EditorUtility.UnloadUnusedAssetsImmediate();
                }
        }

        static void Close(Camera cam, string path, Vector3 pos, float yaw, float size)
        {
            Vector3 aim = pos + Vector3.up * size * 0.4f;
            Vector3 dir = Quaternion.Euler(0f, yaw + 50f, 0f) * new Vector3(0f, 0.42f, 1f);
            cam.nearClipPlane = 0.02f;
            cam.fieldOfView = 38f;
            cam.transform.position = aim + dir.normalized * (0.1f + size * 2.3f);
            float ground = LoomaTerrainShape.Height(cam.transform.position.x, cam.transform.position.z);
            if (cam.transform.position.y < ground + 0.12f) cam.transform.position += Vector3.up * (ground + 0.12f - cam.transform.position.y);
            cam.transform.LookAt(aim);
            LoomaAmbientFauna.Instance?.EditorFrame(cam, 0.001f);
            LoomaImmersionCapture.Render(cam, path, 420, 420);
        }
    }
}
