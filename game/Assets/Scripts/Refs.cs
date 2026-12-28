using UnityEngine;

namespace WYUT
{
    /// <summary>The few assets that have to be found by hand; Setup.cs fills it in.</summary>
    public class Refs : ScriptableObject
    {
        public Shader World, Sky, Sea, Clouds, Fx, Shafts; public Texture2DArray Surface, Bump; public Texture2D Noise; public Font Display, Text, TextBold, Hand;
        static Refs it; public static Refs I { get { if (!it) it = Resources.Load<Refs>("Refs"); return it; } }
        public Material M(Shader s, string name) => new(s) { name = name };
        /// <summary>Textures that every shader reads.</summary>
        public void Bind() { Shader.SetGlobalTexture("_Surface", Surface); Shader.SetGlobalTexture("_Bump", Bump); Shader.SetGlobalTexture("_Noise", Noise); }
    }
}
