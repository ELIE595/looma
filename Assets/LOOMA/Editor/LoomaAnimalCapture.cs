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
                    var fauna = LoomaAmbientFauna.Instance;
                    var rig = Object.FindAnyObjectByType<LoomaCameraRig>();
                    if (rig != null) rig.SnapImmersion(true); // hors Play, le niveau ne s'ouvre pas tout seul en vue immersive
                    LoomaImmersion.Instance.EditorFrame(cam, 12f);
                    if (fauna != null) { fauna.EditorFrame(cam, 0.001f); Debug.Log($"[LOOMA] Portraits {id} : {fauna.Triangles} triangles d'animaux en vue immersive."); }
                    LoomaImmersion.Instance.LeaveNow();
                    if (fauna != null) { fauna.EditorFrame(cam, 0.001f); Debug.Log($"[LOOMA] Portraits {id} : {fauna.Triangles} triangles d'animaux en vue de jeu."); }
                    LoomaAmbientFauna.Closeness = 1f;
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

        /// <summary>Chaque espèce sur fond neutre, en pleine foulée : contrôle du shader et des formes dans Unity.</summary>
        public static void Studio()
        {
            string dir = Path.GetFullPath(Arg("-loomaOutDir", "docs/captures/animaux"));
            Directory.CreateDirectory(dir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.15f; sun.transform.rotation = Quaternion.Euler(48f, 135f, 0f);
            var cam = new GameObject("Cam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.45f, 0.58f, 0.44f); cam.nearClipPlane = 0.02f; cam.fieldOfView = 24f;
            Shader.SetGlobalColor("_LoomaSkyAmbient", LoomaPalette.SkyAmbient);
            Shader.SetGlobalColor("_LoomaGroundAmbient", LoomaPalette.GroundAmbient);
            var looks = new List<string>();
            foreach (string universe in LoomaLayout.UniverseOrder)
                for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++)
                    foreach (var e in LoomaLayout.Load(universe, n).ambient)
                        if (!looks.Contains(e.look) && LoomaAnimals.Get(e.look, 1f) != null) looks.Add(e.look);
            const int cols = 8, rows = 6, cell = 200;
            for (int page = 0; page * cols * rows < looks.Count; page++)
            {
                var sheet = new Texture2D(cols * cell, rows * cell, TextureFormat.RGB24, false);
                for (int i = 0; i < cols * rows && page * cols * rows + i < looks.Count; i++)
                {
                    var a = LoomaAnimals.Get(looks[page * cols * rows + i], 1f);
                    var go = new GameObject("Modèle");
                    go.AddComponent<MeshFilter>().sharedMesh = a.body;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = LoomaAnimalSkin.Body(a);
                    var mpb = new MaterialPropertyBlock();
                    mpb.SetVector(LoomaAnimalSkin.Anim, new Vector4(0.8f, 0.7f, 1.2f, a.bends && i % 2 == 0 ? -1.6f : 0f));
                    mr.SetPropertyBlock(mpb);
                    var b = a.body.bounds;
                    cam.transform.position = b.center + new Vector3(-0.85f, 0.35f, 0.8f).normalized * b.extents.magnitude * 5.2f;
                    cam.transform.LookAt(b.center);
                    string tmp = Path.Combine(dir, "cellule.png");
                    LoomaImmersionCapture.Render(cam, tmp, cell, cell);
                    var t = new Texture2D(2, 2); t.LoadImage(File.ReadAllBytes(tmp));
                    sheet.SetPixels(i % cols * cell, (rows - 1 - i / cols) * cell, cell, cell, t.GetPixels());
                    Object.DestroyImmediate(t); Object.DestroyImmediate(go); File.Delete(tmp);
                }
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"planche_{page + 1}.png"), sheet.EncodeToPNG());
                Object.DestroyImmediate(sheet);
            }
            Debug.Log($"[LOOMA] Studio : {looks.Count} espèces.");
        }
    }
}
