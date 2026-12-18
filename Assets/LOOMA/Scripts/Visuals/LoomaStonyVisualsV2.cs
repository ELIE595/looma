using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Looma
{
    // Ce composant appartient uniquement à la scène de vitrine Stony 01 v2.
    [RequireComponent(typeof(LoomaLevel))]
    public sealed class LoomaStonyVisualsV2 : MonoBehaviour
    {
        public enum Quality { Auto, Bas, Moyen, Haut }
        public LoomaStonyVisualProfileV2 profile;
        public Quality quality = Quality.Auto;
        public bool IsApplied => _applied;
        public int CurrentTier => _tier;
        public int InstancedPlantBatches => _batches.Count;

        readonly List<Object> _owned = new List<Object>();
        readonly Dictionary<Material, Material> _materials = new Dictionary<Material, Material>();
        readonly GameObject[] _plants = new GameObject[3];
        sealed class PlantBatch
        {
            public Mesh mesh;
            public Material material;
            public int group, kind, count;
            public Matrix4x4[] matrices, visible;
            public Vector4[] bounds;
        }
        readonly List<PlantBatch> _batches = new List<PlantBatch>();
        readonly Plane[] _planes = new Plane[6];
        Camera _camera;
        LoomaCameraRig _rig;
        UniversalAdditionalCameraData _cameraData;
        Volume _focusVolume;
        DepthOfField _focus;
        VolumeProfile _grading;
        Material _water, _sky;
        Material _oldSky;
        CameraClearFlags _oldClear;
        Color _oldSunColor;
        float _oldSunIntensity;
        LightShadows _oldSunShadows;
        Light _sun;
        bool _oldColorTexture;
        Color _oldFog, _oldSkyAmbient, _oldGroundAmbient, _oldHeightFog;
        float _oldFogStart, _oldFogEnd, _oldHeightStrength;
        Color _oldAmbientSky, _oldAmbientEquator, _oldAmbientGround;
        AmbientMode _oldAmbientMode;
        FogMode _oldFogMode;
        bool _oldFogEnabled, _applied;
        int _tier;
        Quality _lastQuality;
        float _slow, _fast, _sampleTime;
        int _sampleFrames;

        void Start() { Apply(); }

        public void Apply()
        {
            if (_applied || profile == null) return;
            var level = GetComponent<LoomaLevel>();
            if (level == null || level.universe != "stony" || level.levelNumber != 1) return;
            _camera = GetComponentInChildren<Camera>(true);
            if (_camera == null) return;
            _applied = true;
            _rig = _camera.GetComponent<LoomaCameraRig>();
            _cameraData = _camera.GetUniversalAdditionalCameraData();
            SaveAndSetLighting();
            ReplaceMaterials();
            ReplaceDetails(level.seed);
            CreatePlants(level.seed);
            CreateBankStones(level.seed);
            CreateVolumes();
            _lastQuality = quality;
            SetTier(InitialTier());
        }

        public void SetQuality(Quality setting)
        {
            quality = _lastQuality = setting;
            if (_applied) { SetTier(InitialTier()); _slow = _fast = _sampleTime = 0; _sampleFrames = 0; }
        }

        void SaveAndSetLighting()
        {
            _oldSky = RenderSettings.skybox;
            _oldClear = _camera.clearFlags;
            _oldColorTexture = _cameraData.requiresColorTexture;
            _oldFog = RenderSettings.fogColor;
            _oldFogStart = RenderSettings.fogStartDistance;
            _oldFogEnd = RenderSettings.fogEndDistance;
            _oldFogMode = RenderSettings.fogMode;
            _oldFogEnabled = RenderSettings.fog;
            _oldAmbientMode = RenderSettings.ambientMode;
            _oldAmbientSky = RenderSettings.ambientSkyColor;
            _oldAmbientEquator = RenderSettings.ambientEquatorColor;
            _oldAmbientGround = RenderSettings.ambientGroundColor;
            _oldSkyAmbient = Shader.GetGlobalColor("_LoomaSkyAmbient");
            _oldGroundAmbient = Shader.GetGlobalColor("_LoomaGroundAmbient");
            _oldHeightFog = Shader.GetGlobalColor("_LoomaStonyFogColor");
            _oldHeightStrength = Shader.GetGlobalFloat("_LoomaStonyFogStrength");

            var sun = _sun = RenderSettings.sun;
            if (sun != null)
            {
                _oldSunColor = sun.color;
                _oldSunIntensity = sun.intensity;
                _oldSunShadows = sun.shadows;
                sun.color = profile.sun;
                sun.intensity = profile.sunIntensity;
                sun.shadows = LightShadows.Soft;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = profile.skyAmbient;
            RenderSettings.ambientEquatorColor = Color.Lerp(profile.skyAmbient, profile.groundAmbient, 0.38f);
            RenderSettings.ambientGroundColor = profile.groundAmbient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = profile.air;
            RenderSettings.fogStartDistance = 28f;
            RenderSettings.fogEndDistance = 70f;
            Shader.SetGlobalColor("_LoomaSkyAmbient", profile.skyAmbient);
            Shader.SetGlobalColor("_LoomaGroundAmbient", profile.groundAmbient);
            Shader.SetGlobalColor("_LoomaStonyFogColor", profile.air);
            Shader.SetGlobalFloat("_LoomaStonyFogStrength", profile.heightHaze);

            if (profile.sky != null)
            {
                _sky = Own(new Material(profile.sky) { name = "Stony01_Sky_v2" });
                _sky.SetColor("_Horizon", profile.horizon);
                _sky.SetColor("_Zenith", profile.zenith);
                _sky.SetColor("_Cloud", profile.cloud);
                _sky.SetColor("_SunColor", profile.sun);
                Vector3 direction = sun != null ? -sun.transform.forward : Vector3.up;
                _sky.SetVector("_SunDirection", new Vector4(direction.x, direction.y, direction.z, 0));
                RenderSettings.skybox = _sky;
                _camera.clearFlags = CameraClearFlags.Skybox;
            }
        }

        T Own<T>(T obj) where T : Object { _owned.Add(obj); return obj; }

        Material CopyMaterial(Material source, Shader shader)
        {
            if (_materials.TryGetValue(source, out var existing)) return existing;
            var copy = Own(new Material(source) { shader = shader, name = source.name + "_v2" });
            copy.enableInstancing = true;
            _materials.Add(source, copy);
            return copy;
        }

        void ReplaceMaterials()
        {
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                var source = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < source.Length; i++)
                {
                    var mat = source[i];
                    if (mat == null || mat.shader == null) continue;
                    string name = mat.shader.name;
                    if (name == "LOOMA/Terrain" && profile.terrain != null)
                    {
                        source[i] = CopyMaterial(mat, profile.terrain);
                        source[i].SetColor("_GrassTint", profile.grass);
                        source[i].SetFloat("_CausticStrength", 0.20f);
                        changed = true;
                    }
                    else if (name == "LOOMA/Water" && profile.water != null)
                    {
                        _water = source[i] = CopyMaterial(mat, profile.water);
                        _water.SetColor("_ShallowColor", profile.shallow);
                        _water.SetColor("_DeepColor", profile.deep);
                        _water.SetColor("_SkyColor", profile.reflection);
                        _water.SetColor("_FoamColor", profile.foam);
                        _water.SetFloat("_DetailScale", 2.2f);
                        _water.SetFloat("_DetailStrength", 0.085f);
                        _water.SetFloat("_RefractionStrength", 0.009f);
                        _water.SetFloat("_SunGlint", 0.22f);
                        changed = true;
                    }
                    else if (name == "LOOMA/StylizedLit" && profile.foliage != null &&
                             mat.HasProperty("_WindStrength") && mat.GetFloat("_WindStrength") > 0.01f)
                    {
                        source[i] = CopyMaterial(mat, profile.foliage);
                        changed = true;
                    }
                }
                if (changed) renderer.sharedMaterials = source;
            }
        }

        void ReplaceDetails(int seed)
        {
            int i = 0;
            foreach (var pad in GetComponentsInChildren<LoomaFloater>(true))
            {
                if (pad.kind != LoomaFloater.Kind.LilyPad) continue;
                var filter = pad.GetComponent<MeshFilter>();
                if (filter != null)
                    filter.sharedMesh = Own(LoomaStonyMeshesV2.Lily(pad.radius, i % 3 == 1, seed + i));
                i++;
            }
            Mesh frog = null;
            foreach (var creature in GetComponentsInChildren<LoomaFrog>(true))
            {
                var filter = creature.GetComponentInChildren<MeshFilter>(true);
                if (filter == null) continue;
                // Le niveau Stony construit la grenouille avec une taille de 0,42.
                if (frog == null) frog = Own(LoomaStonyMeshesV2.Frog(0.42f));
                filter.sharedMesh = frog;
            }
            foreach (var snail in GetComponentsInChildren<LoomaSnail>(true))
            {
                var body = snail.transform.Find("Body");
                var shell = snail.transform.Find("Shell");
                if (body != null) body.GetComponent<MeshFilter>().sharedMesh = Own(LoomaStonyMeshesV2.SnailBody(0.6f));
                if (shell != null) shell.GetComponent<MeshFilter>().sharedMesh = Own(LoomaStonyMeshesV2.SnailShell(0.6f));
            }
            Mesh dragonBody = null, dragonWing = null;
            foreach (var flyer in GetComponentsInChildren<LoomaFlyer>(true))
            {
                if (flyer.kind != LoomaFlyer.Kind.Dragonfly) continue;
                if (dragonBody == null) dragonBody = Own(LoomaStonyMeshesV2.DragonflyBody(0.34f));
                if (dragonWing == null) dragonWing = Own(LoomaStonyMeshesV2.DragonflyWing(0.26f, 0.05f));
                flyer.GetComponent<MeshFilter>().sharedMesh = dragonBody;
                foreach (var filter in flyer.GetComponentsInChildren<MeshFilter>(true))
                    if (filter.gameObject.name == "Mesh") filter.sharedMesh = dragonWing;
            }
        }

        void CreatePlants(int seed)
        {
            if (profile.foliage == null) return;
            var mat = Own(profile.plantMaterial != null ? new Material(profile.plantMaterial) : new Material(profile.foliage));
            mat.name = "Stony01_Plants_v2_runtime"; mat.enableInstancing = true;
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_WindStrength", 0.12f);
            mat.SetFloat("_Smoothness", 0.12f);
            mat.SetFloat("_Cull", (float)CullMode.Off);
            var meshes = new[]
            {
                Own(LoomaStonyMeshesV2.Fern(seed + 21)),
                Own(LoomaStonyMeshesV2.BankLeaves(seed + 42)),
                Own(LoomaStonyMeshesV2.Grass(seed + 63))
            };
            var rng = new System.Random(seed + 8041);
            bool instanced = Application.isPlaying && SystemInfo.supportsInstancing;
            // Les groupes sont emboîtés afin que les changements de qualité conservent les plantes déjà visibles.
            for (int group = 0; group < 3; group++)
            {
                _plants[group] = new GameObject("Sous-bois v2 - " + group);
                _plants[group].transform.SetParent(transform, false);
                int[] counts = group == 0 ? new[] { 12, 12, 34 } :
                               group == 1 ? new[] { 15, 13, 40 } : new[] { 16, 14, 48 };
                for (int kind = 0; kind < meshes.Length; kind++)
                {
                  var batch = instanced ? new PlantBatch
                  {
                      mesh = meshes[kind], material = mat, group = group, kind = kind,
                      matrices = new Matrix4x4[counts[kind]], visible = new Matrix4x4[counts[kind]],
                      bounds = new Vector4[counts[kind]]
                  } : null;
                  for (int n = 0; n < counts[kind]; n++)
                  {
                    Vector2 p;
                    float h;
                    bool valid = false;
                    int tries = 0;
                    do
                    {
                        if (rng.NextDouble() < 0.52)
                        {
                            float t = 0.08f + (float)rng.NextDouble() * 0.87f;
                            float side = rng.Next(2) == 0 ? -1 : 1;
                            float offset = LoomaTerrainShape.StreamWidth(t) + 0.45f + (float)rng.NextDouble() * 1.7f;
                            p = LoomaTerrainShape.StreamSide(t, side, offset);
                        }
                        else
                        {
                            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                            float r = 1.05f + (float)rng.NextDouble() * 0.65f;
                            p = LoomaTerrainShape.PoolCenter + new Vector2(
                                Mathf.Cos(a) * LoomaTerrainShape.PoolRadii.x * r,
                                Mathf.Sin(a) * LoomaTerrainShape.PoolRadii.y * r);
                        }
                        h = LoomaTerrainShape.Height(p.x, p.y);
                        valid = LoomaTerrainShape.InsideIsland(p.x, p.y, 0.55f) && h > 0.07f &&
                                LoomaTerrainShape.Normal(p.x, p.y).y > 0.73f;
                    } while (!valid && ++tries < 12);
                    if (!valid) continue;
                    Vector3 pos = new Vector3(p.x, h - 0.035f, p.y);
                    Quaternion rot = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                    float s = 0.62f + (float)rng.NextDouble() * 0.68f;
                    if (batch != null)
                    {
                        var matrix = Matrix4x4.TRS(pos, rot, Vector3.one * s);
                        Vector3 center = matrix.MultiplyPoint3x4(meshes[kind].bounds.center);
                        float radius = meshes[kind].bounds.extents.magnitude * s;
                        batch.matrices[batch.count] = matrix;
                        batch.bounds[batch.count++] = new Vector4(center.x, center.y, center.z, radius);
                        continue;
                    }
                    var go = new GameObject(kind == 0 ? "Fougère" : kind == 1 ? "Feuilles de rive" : "Herbes");
                    go.transform.SetParent(_plants[group].transform, false);
                    go.transform.position = pos;
                    go.transform.rotation = rot;
                    go.transform.localScale = Vector3.one * s;
                    go.AddComponent<MeshFilter>().sharedMesh = meshes[kind];
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = mat;
                    renderer.shadowCastingMode = kind == 2 ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    renderer.receiveShadows = true;
                  }
                  if (batch != null && batch.count > 0) _batches.Add(batch);
                }
            }
        }

        void LateUpdate()
        {
            if (!_applied || _camera == null || _batches.Count == 0) return;
            GeometryUtility.CalculateFrustumPlanes(_camera, _planes);
            foreach (var batch in _batches)
            {
                if (batch.group > _tier) continue;
                int count = 0;
                for (int i = 0; i < batch.count; i++)
                {
                    Vector4 b = batch.bounds[i];
                    Vector3 center = new Vector3(b.x, b.y, b.z);
                    // Une marge conserve les ombres des plantes proches du bord de l'image.
                    float radius = b.w + (batch.kind == 2 ? 0.2f : 1.5f);
                    bool visible = true;
                    for (int p = 0; p < 6; p++)
                        if (_planes[p].GetDistanceToPoint(center) < -radius) { visible = false; break; }
                    if (visible) batch.visible[count++] = batch.matrices[i];
                }
                if (count > 0)
                    Graphics.DrawMeshInstanced(batch.mesh, 0, batch.material, batch.visible, count, null,
                        batch.kind == 2 ? ShadowCastingMode.Off : ShadowCastingMode.On,
                        true, gameObject.layer, _camera, LightProbeUsage.Off);
            }
        }

        void CreateBankStones(int seed)
        {
            var level = GetComponent<LoomaLevel>();
            var rocks = new List<LoomaNatureAsset>();
            var rockMeshes = new HashSet<Mesh>();
            foreach (var asset in level.nature)
                if (asset != null && asset.role == LoomaNatureRole.Rock && asset.mesh != null && asset.material != null)
                {
                    rocks.Add(asset); rockMeshes.Add(asset.mesh);
                    if (asset.lod1 != null) rockMeshes.Add(asset.lod1);
                }
            if (rocks.Count == 0) return;
            var occupied = new List<Bounds>();
            foreach (var filter in GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null && rockMeshes.Contains(filter.sharedMesh))
                {
                    var renderer = filter.GetComponent<Renderer>();
                    if (renderer != null) occupied.Add(renderer.bounds);
                }
            var materials = new Dictionary<Material, Material>();
            var rng = new System.Random(seed + 202);
            var root = new GameObject("Roches de rive v2");
            root.transform.SetParent(transform, false);
            void Place(Vector2 p, float radius, int index)
            {
                float h = LoomaTerrainShape.Height(p.x, p.y);
                if (!LoomaTerrainShape.InsideIsland(p.x, p.y, 0.8f) || h < 0.04f || h > 2.3f) return;
                var point = new Vector3(p.x, h, p.y);
                foreach (var bounds in occupied) if (bounds.SqrDistance(point) < radius * radius * 0.5f) return;
                var asset = rocks[index % rocks.Count];
                var mesh = asset.lod1 != null ? asset.lod1 : asset.mesh;
                Vector3 size = mesh.bounds.size;
                float scale = radius * 2f / Mathf.Max(0.05f, Mathf.Max(size.x, size.z));
                var source = asset.MaterialsFor(mesh);
                for (int i = 0; i < source.Length; i++)
                {
                    if (source[i] == null) continue;
                    if (!materials.TryGetValue(source[i], out var copy))
                    {
                        copy = Own(new Material(source[i]) { name = source[i].name + "_rive_v2", enableInstancing = true });
                        if (copy.HasProperty("_BaseColor"))
                            copy.SetColor("_BaseColor", Color.Lerp(copy.GetColor("_BaseColor"), new Color(0.78f, 0.86f, 0.72f), 0.08f));
                        materials.Add(source[i], copy);
                    }
                    source[i] = copy;
                }
                var go = new GameObject("Pierre de rive");
                go.transform.SetParent(root.transform, false);
                go.transform.position = point - Vector3.up * (size.y * scale * 0.30f);
                go.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                go.transform.localScale = Vector3.one * scale;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = source;
                occupied.Add(new Bounds(point, Vector3.one * radius * 1.5f));
            }
            for (int cluster = 0; cluster < 4; cluster++)
            {
                float t = 0.22f + cluster * 0.23f;
                float side = cluster % 2 == 0 ? 1f : -1f;
                Vector2 p = LoomaTerrainShape.StreamSide(t, side, LoomaTerrainShape.StreamWidth(t) + 1.25f);
                Place(p, 0.50f + (float)rng.NextDouble() * 0.18f, cluster);
                for (int j = 0; j < 2; j++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    Vector2 q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (0.45f + (float)rng.NextDouble() * 0.35f);
                    Place(q, 0.16f + (float)rng.NextDouble() * 0.12f, cluster + j + 1);
                }
            }
        }

        void CreateVolumes()
        {
            if (profile.grading == null) return;
            _grading = Own(ScriptableObject.CreateInstance<VolumeProfile>());
            foreach (var component in profile.grading.components)
                _grading.components.Add(Own(Instantiate(component)));
            var go = new GameObject("Stony01_Post_v2");
            go.transform.SetParent(transform, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 30; vol.sharedProfile = _grading;

            var focusProfile = Own(ScriptableObject.CreateInstance<VolumeProfile>());
            _focus = focusProfile.Add<DepthOfField>(true);
            Own(_focus);
            _focus.mode.Override(DepthOfFieldMode.Gaussian);
            _focus.gaussianStart.Override(5f);
            _focus.gaussianEnd.Override(13f);
            _focus.gaussianMaxRadius.Override(0.65f);
            var focusGo = new GameObject("Stony01_Focus_v2");
            focusGo.transform.SetParent(transform, false);
            _focusVolume = focusGo.AddComponent<Volume>();
            _focusVolume.isGlobal = true; _focusVolume.priority = 31;
            _focusVolume.sharedProfile = focusProfile; _focusVolume.weight = 0;
        }

        int InitialTier()
        {
            if (quality != Quality.Auto) return (int)quality - 1;
            if (LoomaWebProfile.Light) return 0;
            if (!Application.isMobilePlatform) return 2;
            int memory = SystemInfo.systemMemorySize;
            return memory >= 7000 ? 2 : memory >= 3500 ? 1 : 0;
        }

        void SetTier(int tier)
        {
            _tier = Mathf.Clamp(tier, 0, 2);
            for (int i = 0; i < _plants.Length; i++)
                if (_plants[i] != null) _plants[i].SetActive(i <= _tier);
            bool refract = _tier == 2 && !LoomaWebProfile.Light;
            if (_cameraData != null) _cameraData.requiresColorTexture = refract;
            if (_water != null)
            {
                if (refract) _water.EnableKeyword("_LOOMA_STONY_REFRACTION");
                else _water.DisableKeyword("_LOOMA_STONY_REFRACTION");
            }
            if (_grading != null && _grading.TryGet<Bloom>(out var bloom))
                bloom.intensity.Override(_tier == 0 ? 0f : _tier == 1 ? 0.10f : 0.16f);
            if (_focusVolume != null && _tier < 2) _focusVolume.weight = 0f;
        }

        void Update()
        {
            if (!_applied) return;
            if (quality != _lastQuality) SetQuality(quality);
            if (_focusVolume != null && _rig != null && _focus != null)
            {
                float close = _tier == 2 ? 1f - Mathf.InverseLerp(4.2f, 6.5f, _rig.distance) : 0f;
                _focusVolume.weight = Mathf.MoveTowards(_focusVolume.weight, close, Time.unscaledDeltaTime * 2f);
                float focusDistance = _rig.distance;
                _focus.gaussianStart.Override(focusDistance + 1.8f);
                _focus.gaussianEnd.Override(focusDistance + 7f);
            }
            if (quality != Quality.Auto || !Application.isMobilePlatform) return;
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0 || dt > 0.5f) return;
            _sampleTime += dt; _sampleFrames++;
            if (_sampleTime < 1f) return;
            float fps = _sampleFrames / _sampleTime;
            _slow = fps < 48f ? _slow + _sampleTime : 0f;
            _fast = fps > 57f ? _fast + _sampleTime : 0f;
            _sampleTime = 0; _sampleFrames = 0;
            if (_slow >= 3f && _tier > 0) { SetTier(_tier - 1); _slow = _fast = 0; }
            else if (_fast >= 12f && _tier < InitialTier()) { SetTier(_tier + 1); _slow = _fast = 0; }
        }

        void OnDestroy()
        {
            if (_applied)
            {
                RenderSettings.skybox = _oldSky;
                RenderSettings.fog = _oldFogEnabled; RenderSettings.fogMode = _oldFogMode;
                RenderSettings.fogColor = _oldFog; RenderSettings.fogStartDistance = _oldFogStart;
                RenderSettings.fogEndDistance = _oldFogEnd;
                RenderSettings.ambientMode = _oldAmbientMode;
                RenderSettings.ambientSkyColor = _oldAmbientSky;
                RenderSettings.ambientEquatorColor = _oldAmbientEquator;
                RenderSettings.ambientGroundColor = _oldAmbientGround;
                Shader.SetGlobalColor("_LoomaSkyAmbient", _oldSkyAmbient);
                Shader.SetGlobalColor("_LoomaGroundAmbient", _oldGroundAmbient);
                Shader.SetGlobalColor("_LoomaStonyFogColor", _oldHeightFog);
                Shader.SetGlobalFloat("_LoomaStonyFogStrength", _oldHeightStrength);
                if (_camera != null) _camera.clearFlags = _oldClear;
                if (_cameraData != null) _cameraData.requiresColorTexture = _oldColorTexture;
                if (_sun != null)
                {
                    _sun.color = _oldSunColor; _sun.intensity = _oldSunIntensity; _sun.shadows = _oldSunShadows;
                }
            }
            foreach (var obj in _owned)
                if (obj != null) { if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj); }
            _owned.Clear();
        }
    }
}
