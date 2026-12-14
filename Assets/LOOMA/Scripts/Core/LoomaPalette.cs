using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Palette de l'univers Stony (direction artistique v1.0) : vert émeraude, turquoise,
    /// vert mousse, pierre naturelle, lumière solaire chaude.
    /// Valeurs provisoires : à recaler sur les planches Art Bible une fois approuvées.
    /// </summary>
    public static class LoomaPalette
    {
        public static readonly Color Emerald = new Color(0.16f, 0.55f, 0.32f);
        public static readonly Color EmeraldDeep = new Color(0.07f, 0.36f, 0.22f);
        public static readonly Color EmeraldLight = new Color(0.36f, 0.72f, 0.38f);
        public static readonly Color Moss = new Color(0.42f, 0.58f, 0.24f);
        public static readonly Color MossLight = new Color(0.64f, 0.76f, 0.33f);
        public static readonly Color Stone = new Color(0.60f, 0.58f, 0.52f);
        public static readonly Color StoneDark = new Color(0.38f, 0.37f, 0.34f);
        public static readonly Color Soil = new Color(0.42f, 0.30f, 0.20f);
        public static readonly Color SoilDark = new Color(0.26f, 0.19f, 0.13f);
        public static readonly Color Sand = new Color(0.80f, 0.72f, 0.54f);
        public static readonly Color Bark = new Color(0.36f, 0.25f, 0.17f);
        public static readonly Color BarkLight = new Color(0.52f, 0.40f, 0.28f);
        public static readonly Color Turquoise = new Color(0.25f, 0.85f, 0.80f);
        public static readonly Color WaterShallow = new Color(0.34f, 0.86f, 0.79f, 0.34f);
        public static readonly Color WaterDeep = new Color(0.035f, 0.32f, 0.37f, 0.82f);
        public static readonly Color WaterReflection = new Color(0.80f, 0.94f, 0.89f);
        public static readonly Color WaterFoam = new Color(0.93f, 0.98f, 0.92f);

        public static readonly Color Sun = new Color(1.0f, 0.91f, 0.76f);
        public static readonly Color SkyAmbient = new Color(0.56f, 0.70f, 0.72f);
        public static readonly Color GroundAmbient = new Color(0.30f, 0.30f, 0.20f);
        public static readonly Color Fog = new Color(0.74f, 0.86f, 0.82f);
        public static readonly Color Background = new Color(0.80f, 0.90f, 0.86f);

        public static readonly Color[] Flowers =
        {
            new Color(0.98f, 0.97f, 0.92f), // blanc
            new Color(1.00f, 0.84f, 0.30f), // jaune
            new Color(0.93f, 0.52f, 0.68f), // rose
            new Color(0.66f, 0.55f, 0.92f), // mauve
        };

        public static Color Vary(Color c, float amount, System.Random rng)
        {
            float k = 1f + ((float)rng.NextDouble() * 2f - 1f) * amount;
            float hueShift = ((float)rng.NextDouble() * 2f - 1f) * amount * 0.08f;
            Color.RGBToHSV(c, out float h, out float s, out float v);
            h = Mathf.Repeat(h + hueShift, 1f);
            var o = Color.HSVToRGB(h, s, Mathf.Clamp01(v * k));
            o.a = c.a;
            return o;
        }

        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }
    }
}
