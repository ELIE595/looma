using UnityEngine;
using UnityEngine.Rendering;

namespace Looma
{
    [CreateAssetMenu(menuName = "LOOMA/Stony 01/Profil visuel v2")]
    public sealed class LoomaStonyVisualProfileV2 : ScriptableObject
    {
        public Shader terrain, foliage, water, sky;
        public VolumeProfile grading;
        public Material plantMaterial;
        [Header("Lumière et atmosphère")]
        public Color sun = new Color(1f, 0.88f, 0.69f);
        public float sunIntensity = 1.28f;
        public Color skyAmbient = new Color(0.49f, 0.66f, 0.75f);
        public Color groundAmbient = new Color(0.27f, 0.35f, 0.26f);
        public Color air = new Color(0.69f, 0.83f, 0.76f);
        [Range(0f, 0.5f)] public float heightHaze = 0.07f;
        public Color horizon = new Color(0.73f, 0.84f, 0.73f);
        public Color zenith = new Color(0.25f, 0.54f, 0.70f);
        public Color cloud = new Color(0.96f, 0.91f, 0.77f);
        [Header("Sol et eau")]
        public Color grass = new Color(0.62f, 0.90f, 0.59f);
        public Color shallow = new Color(0.20f, 0.81f, 0.73f, 0.27f);
        public Color deep = new Color(0.015f, 0.42f, 0.49f, 0.61f);
        public Color reflection = new Color(0.63f, 0.84f, 0.85f);
        public Color foam = new Color(0.82f, 0.94f, 0.85f);
    }
}
