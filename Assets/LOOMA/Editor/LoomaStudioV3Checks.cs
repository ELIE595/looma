using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Looma.EditorTools
{
    [InitializeOnLoad]
    public static class LoomaStudioV3Checks
    {
        const string Key = "LOOMA.StudioV3.Smoke";
        static double _phaseTime;
        static int _phase;

        static LoomaStudioV3Checks()
        {
            EditorApplication.playModeStateChanged += StateChanged;
            Application.logMessageReceived += Log;
        }

        public static void CheckAll()
        {
            CaptureAssets();
            Smoke();
        }

        public static void CaptureAssets()
        {
            if (!Application.isBatchMode) throw new IOException("Utiliser le mode batch pour les captures.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string dir = Path.GetFullPath("docs/captures/stony_v3");
            Directory.CreateDirectory(dir);
            var camera = new GameObject("Caméra de contrôle").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.085f,.15f,.16f);
            camera.orthographic = true;
            camera.allowHDR = true;
            var key = new GameObject("Lumière chaude").AddComponent<Light>();
            key.type = LightType.Directional; key.color = new Color(1f,.84f,.68f);
            key.intensity = 1.7f; key.shadows = LightShadows.Soft;
            key.transform.rotation = Quaternion.Euler(40,-35,0);
            var rim = new GameObject("Contre-jour").AddComponent<Light>();
            rim.type = LightType.Directional; rim.color = new Color(.60f,.88f,1f);
            rim.intensity = .8f; rim.transform.rotation = Quaternion.Euler(28,145,0);
            var oldAmbient = RenderSettings.ambientLight;
            RenderSettings.ambientLight = new Color(.36f,.42f,.43f);
            Capture(camera, "StudioStonyV3/CHR_11_Stony_v3", "unity_stony", dir, true);
            Capture(camera, "StudioStonyV3/Stony_Frog_v3", "unity_frog", dir, false);
            using (var logo = new LoomaLogoStageV3())
            {
                if (!logo.Valid) throw new IOException("Logo 3D absent.");
                logo.Animate(1.4f);
                logo.RenderNow();
                var previous = RenderTexture.active;
                RenderTexture.active = logo.Texture;
                var image = new Texture2D(512,512,TextureFormat.RGBA32,false);
                image.ReadPixels(new Rect(0,0,512,512),0,0); image.Apply();
                File.WriteAllBytes(Path.Combine(dir,"unity_logo_v3.png"),image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
                RenderTexture.active = previous;
            }
            RenderSettings.ambientLight = oldAmbient;
            Debug.Log("[LOOMA] Captures des modèles v3 terminées.");
        }

        static void Capture(Camera camera, string path, string prefix, string dir, bool character)
        {
            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null) throw new IOException("Modèle absent " + path);
            var model = UnityEngine.Object.Instantiate(prefab);
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) throw new IOException("Modèle sans rendu " + path);
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            int width = character ? 720 : 800, height = character ? 900 : 650;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = rt;
            camera.aspect = (float)width / height;
            for (int i=0; i<2; i++)
            {
                Vector3 direction = i == 0 ? new Vector3(0,.10f,1) : new Vector3(1,.55f,1.6f);
                direction.Normalize();
                float distance = Mathf.Max(bounds.size.magnitude * 2, 1);
                camera.transform.position = bounds.center + direction * distance;
                camera.transform.LookAt(bounds.center);
                camera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x / camera.aspect) * 1.17f;
                if (!character) camera.orthographicSize = bounds.extents.magnitude * 1.13f;
                camera.Render();
                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                var image = new Texture2D(width,height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,width,height),0,0); image.Apply();
                File.WriteAllBytes(Path.Combine(dir,prefix+(i==0 ? "_front" : "_quarter")+"_v3.png"),image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
                RenderTexture.active = previous;
            }
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(model);
        }

        public static void Smoke()
        {
            if (!Application.isBatchMode) throw new IOException("Utiliser le mode batch pour le test.");
            LoomaStudioV3Preview.Validate();
            EditorSceneManager.OpenScene(LoomaStudioV3Preview.AppScene, OpenSceneMode.Single);
            SessionState.SetBool(Key,true);
            SessionState.SetBool(Key+".passed",false);
            SessionState.SetInt(Key+".errors",0);
            EditorApplication.isPlaying=true;
        }

        static void Log(string message, string stack, LogType type)
        {
            if (!SessionState.GetBool(Key,false) || (type != LogType.Error && type != LogType.Exception)) return;
            if (stack != null && stack.Contains("UnityEditor.Search.SearchDatabase")) return;
            SessionState.SetInt(Key+".errors",SessionState.GetInt(Key+".errors",0)+1);
        }

        static void StateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key,false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                _phase=0; _phaseTime=EditorApplication.timeSinceStartup;
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update -= Tick;
                int errors=SessionState.GetInt(Key+".errors",0);
                SessionState.SetBool(Key,false);
                Debug.Log("[LOOMA] Test Studio Stony v3 terminé, erreurs de jeu " + errors);
                EditorApplication.Exit(errors == 0 && SessionState.GetBool(Key+".passed",false) ? 0 : 1);
            }
        }

        static void Fail(string message)
        {
            SessionState.SetInt(Key+".errors",SessionState.GetInt(Key+".errors",0)+1);
            Debug.LogError("[LOOMA] " + message);
            EditorApplication.isPlaying=false;
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup - _phaseTime < 2) return;
            _phaseTime=EditorApplication.timeSinceStartup;
            if (_phase == 0)
            {
                if (!LoomaStudioModeV3.Enabled ||
                    Resources.Load<GameObject>(LoomaStudioModeV3.CharacterPath("CHR_11")) == null ||
                    LoomaStudioModeV3.LevelScene(LoomaLayout.Load("stony",1)) != "Stony_01_TheGreenEntrance_v3")
                { Fail("Accueil ou chemin de vitrine incorrect."); return; }
                CaptureInterface("unity_ouverture_v3.png");
            }
            else if (_phase == 1)
            {
                if (LoomaSplash.Active) return;
                CaptureInterface("unity_accueil_v3.png");
            }
            else if (_phase == 2)
            {
                Debug.Log("[LOOMA] Accueil et personnage v3 chargés.");
                SceneManager.LoadScene("Stony_01_TheGreenEntrance_v3");
            }
            else
            {
                var visual=UnityEngine.Object.FindFirstObjectByType<LoomaStonyVisualsV2>();
                var frogs=UnityEngine.Object.FindFirstObjectByType<LoomaStonyPreviewV3>();
                if (visual == null || !visual.IsApplied || frogs == null || frogs.ReplacedFrogs == 0)
                { Fail("Vitrine ou grenouilles absentes."); return; }
                var quality=(LoomaStonyVisualsV2.Quality)(_phase-2);
                visual.SetQuality(quality);
                if (visual.CurrentTier != _phase-3) { Fail("Qualité incorrecte."); return; }
                Debug.Log($"[LOOMA] {quality}, grenouilles v3 {frogs.ReplacedFrogs}.");
                if (_phase == 5)
                {
                    var camera=Camera.main;
                    if (camera != null) CaptureLevel(camera);
                }
            }
            _phase++;
            if (_phase >= 6)
            {
                SessionState.SetBool(Key+".passed",true);
                EditorApplication.isPlaying=false;
            }
        }

        static void CaptureInterface(string filename)
        {
            string path=Path.GetFullPath(Path.Combine("docs/captures/stony_v3",filename));
            ScreenCapture.CaptureScreenshot(path);
        }

        static void CaptureLevel(Camera camera)
        {
            string dir=Path.GetFullPath("docs/captures/stony_v3");
            Directory.CreateDirectory(dir);
            var rig=camera.GetComponent<LoomaCameraRig>();
            var rt=new RenderTexture(540,1168,24,RenderTextureFormat.ARGB32);
            var old=camera.targetTexture; float aspect=camera.aspect;
            camera.targetTexture=rt; camera.aspect=540f/1168f;
            if (rig != null) rig.Resume();
            camera.Render();
            var previous=RenderTexture.active;RenderTexture.active=rt;
            var image=new Texture2D(540,1168,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,540,1168),0,0);image.Apply();
            File.WriteAllBytes(Path.Combine(dir,"unity_stony01_portrait_v3.png"),image.EncodeToPNG());
            UnityEngine.Object.Destroy(image);RenderTexture.active=previous;
            camera.targetTexture=old;camera.aspect=aspect;
            if (rig != null) rig.Resume();
            UnityEngine.Object.Destroy(rt);
        }
    }
}
