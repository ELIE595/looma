using System;
using UnityEngine;

namespace Looma
{
    // Petite scène isolée, utilisée uniquement pendant l’ouverture Studio.
    public sealed class LoomaLogoStageV3 : IDisposable
    {
        GameObject _root;
        Camera _camera;
        Transform _turn;
        Quaternion _orientation = Quaternion.identity;
        RenderTexture _texture;
        Material _face, _edge;
        public RenderTexture Texture => _texture;
        public bool Valid => _camera != null && _texture != null;

        public LoomaLogoStageV3()
        {
            var prefab = Resources.Load<GameObject>("StudioStonyV3/LogoMesh_v3");
            var logo = Resources.Load<Texture2D>("StudioStonyV3/Logo_v3");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (prefab == null || logo == null || shader == null) return;
            _root = new GameObject("LOOMA Stony AI logo");
            _root.hideFlags = HideFlags.HideAndDontSave;
            _root.transform.position = new Vector3(0,-1500,0);
            _turn = new GameObject("Logo").transform;
            _turn.SetParent(_root.transform, false);
            var model = UnityEngine.Object.Instantiate(prefab, _turn, false);
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) { Dispose(); return; }
            _face = new Material(shader);
            _face.SetTexture("_BaseMap", logo);
            _face.SetColor("_BaseColor", Color.white);
            _face.SetFloat("_Metallic", .18f);
            _face.SetFloat("_Smoothness", .46f);
            _edge = new Material(shader);
            _edge.SetColor("_BaseColor", new Color(.025f,.18f,.44f));
            _edge.SetFloat("_Metallic", .65f);
            _edge.SetFloat("_Smoothness", .57f);
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers)
            {
                bounds.Encapsulate(r.bounds);
                var slots = r.sharedMaterials;
                for (int i=0; i<slots.Length; i++)
                    slots[i] = slots[i] != null && slots[i].name.Contains("LogoFace") ? _face : _edge;
                r.sharedMaterials = slots;
                r.gameObject.layer = 31;
            }
            if (bounds.size.z > bounds.size.y * 1.5f)
            {
                _orientation = Quaternion.Euler(90,0,0);
                _turn.localRotation = _orientation;
                bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            }
            float size = Mathf.Max(bounds.size.x, bounds.size.y);
            if (size < .001f) { Dispose(); return; }
            _turn.localScale = Vector3.one / size;
            bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            _turn.position += _root.transform.position - bounds.center;
            var cameraObject = new GameObject("Caméra du logo");
            cameraObject.transform.SetParent(_root.transform, false);
            cameraObject.transform.localPosition = new Vector3(0,0,2);
            cameraObject.transform.localRotation = Quaternion.Euler(0,180,0);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = .54f;
            _camera.nearClipPlane = .1f; _camera.farClipPlane = 5;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.clear;
            _camera.cullingMask = 1 << 31;
            _camera.allowHDR = false;
            _texture = new RenderTexture(512,512,24,RenderTextureFormat.ARGB32);
            _texture.name = "LOOMA Stony AI logo";
            _texture.Create();
            _camera.targetTexture = _texture;
            _camera.enabled = Application.isPlaying;
            LightAt(new Vector3(-.65f,.75f,.9f), new Color(.78f,.92f,1f), 2.2f);
            LightAt(new Vector3(.7f,.15f,.7f), new Color(.50f,.83f,1f), 1.5f);
            LightAt(new Vector3(0,-.6f,-.6f), new Color(1f,.80f,.55f), 1.5f);
        }

        void LightAt(Vector3 position, Color color, float intensity)
        {
            var go = new GameObject("Lumière du logo");
            go.transform.SetParent(_root.transform, false);
            go.transform.localPosition = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point; light.color = color; light.intensity = intensity;
            light.range = 3; light.shadows = LightShadows.None; light.cullingMask = 1 << 31;
        }

        public void Animate(float time)
        {
            if (_turn != null) _turn.localRotation = _orientation * Quaternion.Euler(
                3*Mathf.Sin(time*.9f), 12*Mathf.Sin(time*.8f-.5f), 0);
        }

        public void RenderNow() { if (Valid) _camera.Render(); }

        static void Release(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }

        public void Dispose()
        {
            if (_camera != null) { _camera.enabled = false; _camera.targetTexture = null; }
            if (_texture != null) _texture.Release();
            Release(_texture); Release(_face); Release(_edge); Release(_root);
            _texture = null; _root = null; _camera = null;
        }
    }
}
