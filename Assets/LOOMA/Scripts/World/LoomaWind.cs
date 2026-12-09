using UnityEngine;

namespace Looma
{
    /// <summary>Vent global (direction + rafales) lu par le shader de végétation.</summary>
    public class LoomaWind : MonoBehaviour
    {
        public Vector2 direction = new Vector2(0.8f, 0.6f);
        public float speed = 1.4f;

        void Update()
        {
            float gust = (Mathf.PerlinNoise(Time.time * 0.15f, 3.7f) - 0.4f) * 0.6f;
            Vector2 d = direction.normalized;
            Shader.SetGlobalVector("_LoomaWind", new Vector4(d.x, d.y, speed, gust));
        }
    }
}
