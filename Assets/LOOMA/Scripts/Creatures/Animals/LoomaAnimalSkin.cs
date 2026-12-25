using UnityEngine;
using UnityEngine.Rendering;

namespace Looma
{
    /// <summary>Les trois matières des animaux : peau pleine, aile d'insecte translucide, méduse.</summary>
    public static class LoomaAnimalSkin
    {
        public static readonly int Anim = Shader.PropertyToID("_LoomaAnim");
        static Material _solid, _glass, _jelly;

        public static Material Solid => _solid != null ? _solid : _solid = Make("LOOMA_AnimalSolid", 1f);
        public static Material Glass => _glass != null ? _glass : _glass = Make("LOOMA_AnimalGlass", 0.42f);
        public static Material Jelly => _jelly != null ? _jelly : _jelly = Make("LOOMA_AnimalJelly", 0.72f);

        public static Material Body(LoomaAnimal a) => a.jelly ? Jelly : Solid;
        public static Material Wing(LoomaAnimal a) => a.glass ? Glass : Solid;

        static Material Make(string name, float alpha)
        {
            // le matériau du projet garde l'instanciation GPU dans la version web (sinon Unity la retire à la compilation)
            var m = new Material(Resources.Load<Material>("Shaders/LoomaAnimals")) { name = name, enableInstancing = true };
            m.SetFloat("_WaterLevel", LoomaTerrainShape.WaterLevel);
            m.SetColor("_BaseColor", new Color(1f, 1f, 1f, alpha));
            if (alpha < 1f)
            {
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.renderQueue = (int)RenderQueue.Transparent - 20; // avant l'eau : reste visible depuis la surface
            }
            return m;
        }
    }
}
