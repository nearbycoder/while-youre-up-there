using System.Collections.Generic;
using UnityEngine;

namespace WYUT
{
    /// <summary>What a surface looks like: a colour, one of sixteen scanned patterns, gloss, metal and glow. The numbers travel in the mesh.</summary>
    public readonly struct Mat
    {
        public const int Plain = 0, Grass = 1, Asphalt = 2, Concrete = 3, Brick = 4, Siding = 5, Shingle = 6, Iron = 7, Rust = 8, Wood = 9, Rock = 10, Snow = 11, Castle = 12, Dirt = 13, Bark = 14, Fabric = 15, Plaster = 16, Leaf = 17, Glass = 18, Cloth = 19, Land = 20, Flesh = 21, Aloha = 22, GrainX = 23, GrainY = 24, GrainZ = 25;
        public readonly Color32 C; public readonly Color32 M;
        public Mat(int layer, uint rgb, float smooth = .2f, float metal = 0, float glow = 0, float strength = 1) { C = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)(glow * 255)); M = new Color32((byte)layer, (byte)(strength * 255), (byte)(smooth * 255), (byte)(metal * 255)); }
        Mat(Color32 c, Color32 m) { C = c; M = m; }
        public Mat Tint(Color32 c) => new(new Color32(c.r, c.g, c.b, C.a), M);
        public Mat Dim(float k) => new(new Color32((byte)Mathf.Clamp(C.r * k, 0, 255), (byte)Mathf.Clamp(C.g * k, 0, 255), (byte)Mathf.Clamp(C.b * k, 0, 255), C.a), M);
        public static Color32 Rgb(uint c) => new((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        /// <summary>The names the models use (models/*.blood), and a few more for what is built here.</summary>
        public static readonly Dictionary<string, Mat> By = new()
        {
            ["paint"] = new(Plain, 0xC8C8C8, .82f, .15f), ["skin"] = new(Flesh, 0xD9A183, .34f), ["skin2"] = new(Flesh, 0xB97A55, .36f), ["skin3"] = new(Flesh, 0x8A5A3C, .34f), ["shirt"] = new(Fabric, 0x2F6E8E, .12f, 0, 0, .7f), ["khaki"] = new(Fabric, 0xB49B6C, .10f, 0, 0, .8f), ["denim"] = new(Fabric, 0x3D5A80, .10f, 0, 0, .9f), ["aloha"] = new(Aloha, 0xD8432F, .16f), ["navy"] = new(Fabric, 0x243B5A, .14f, 0, 0, .6f), ["charcoal"] = new(Fabric, 0x3A3D42, .12f, 0, 0, .6f), ["hivis"] = new(Fabric, 0xD6F11E, .2f, 0, .16f, .5f),
            ["wood_x"] = new(GrainX, 0x8A6238, .30f), ["wood_y"] = new(GrainY, 0x8A6238, .30f), ["wood_z"] = new(GrainZ, 0x8A6238, .30f), ["pine_x"] = new(GrainX, 0xCFA468, .24f), ["pine_y"] = new(GrainY, 0xCFA468, .24f), ["pine_z"] = new(GrainZ, 0xCFA468, .24f), ["go"] = new(Plain, 0x35C759, .4f, 0, .35f), ["enamelgreen"] = new(Plain, 0x1F4A3A, .7f), ["enamelred"] = new(Plain, 0xB4261C, .88f), ["mailblue"] = new(Iron, 0x2F5E93, .5f, .1f, 0, .5f), ["gnomeblue"] = new(Plain, 0x2C5FA8, .45f), ["duckyellow"] = new(Plain, 0xFFC818, .72f), ["gargoyle"] = new(Castle, 0x8F877A, .14f, 0, 0, .45f), ["bumper"] = new(Plain, 0x2A2C30, .34f), ["rope"] = new(Fabric, 0xD8C49A, .1f, 0, 0, .8f), ["ledsign"] = new(Plain, 0xFFA21A, .4f, 0, .6f), ["teal"] = new(Fabric, 0x1F6F68, .2f, 0, 0, .4f), ["silver"] = new(Plain, 0xD4DADF, .62f, .25f), ["sock"] = new(Fabric, 0xF1EFE8, .1f, 0, 0, .6f), ["shoe"] = new(Plain, 0xF2F1EC, .42f), ["sole"] = new(Plain, 0xD9D8D2, .2f), ["leather"] = new(Plain, 0x5B3A22, .45f), ["hair"] = new(Plain, 0x4A3324, .32f), ["grey"] = new(Plain, 0xB9B6AE, .3f), ["cap"] = new(Fabric, 0xC4342B, .14f, 0, 0, .5f), ["cream"] = new(Fabric, 0xE9DFC4, .1f, 0, 0, .5f), ["eye"] = new(Plain, 0xFFFFFF, .92f), ["shades"] = new(Plain, 0x101215, .96f, .3f),
            ["black"] = new(Plain, 0x17181A, .42f), ["white"] = new(Plain, 0xF0EFEA, .45f), ["red"] = new(Plain, 0xC5281C, .45f), ["pink"] = new(Plain, 0xF2648E, .5f), ["yellow"] = new(Plain, 0xF2BE1A, .5f), ["orange"] = new(Plain, 0xF0641A, .5f), ["amber"] = new(Plain, 0xFFB030, .4f, 0, .5f), ["enamel"] = new(Plain, 0x2A2C30, .86f), ["hydrantred"] = new(Iron, 0xD23A20, .5f, 0, 0, .5f), ["webbing"] = new(Fabric, 0x4FA08C, .2f, 0, 0, .6f), ["canopy"] = new(Plain, 0xE8B83A, .5f),
            ["alu"] = new(Iron, 0xE6E9EA, .60f, .55f, 0, .3f), ["steel"] = new(Iron, 0x9CA3A8, .58f, .85f, 0, .7f), ["chrome"] = new(Plain, 0xE4E8EA, .90f, 1), ["iron"] = new(Iron, 0x2E3436, .45f, .4f, 0, .8f), ["brass"] = new(Plain, 0xD8B35A, .80f, 1), ["rubber"] = new(Plain, 0x1C1D1F, .18f), ["glass"] = new(Glass, 0x33424A, .96f), ["bulbglass"] = new(Plain, 0xF4F1E6, .95f), ["filament"] = new(Plain, 0xC8792A, .5f, .5f), ["screen"] = new(Plain, 0x2A5FA8, .7f, 0, .26f), ["beercan"] = new(Plain, 0x2F7D4F, .72f, .6f),
            ["headlight"] = new(Plain, 0xE8E4D4, .95f, 0, .20f), ["taillight"] = new(Plain, 0xE01810, .8f, 0, .35f), ["lampglow"] = new(Plain, 0xFFD79A, .4f, 0, .62f), ["wood"] = new(Wood, 0x8A6238, .28f), ["pine"] = new(Wood, 0xC99A5B, .22f), ["bark"] = new(Bark, 0x6B5440, .1f), ["leaves"] = new(Leaf, 0x5E8A2E, .22f), ["needles"] = new(Leaf, 0x2F5D3A, .2f), ["snowneedles"] = new(Leaf, 0x9DB6B4, .3f), ["rock"] = new(Rock, 0x85796B, .15f), ["castle"] = new(Castle, 0x9A9183, .14f),
        };
    }
}
