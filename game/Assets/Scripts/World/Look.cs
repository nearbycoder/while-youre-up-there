using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WYUT
{
    /// <summary>The lens: bloom, a filmic curve and a little warmth.</summary>
    public static class Look
    {
        public static Volume Volume(bool lite = false)
        {
            var g = new GameObject("Lens"); var v = g.AddComponent<Volume>(); v.isGlobal = true; var p = ScriptableObject.CreateInstance<VolumeProfile>(); v.sharedProfile = p; T Add<T>() where T : VolumeComponent { var c = p.Add<T>(true); return c; }
            var b = Add<Bloom>(); b.threshold.Override(1.05f); b.intensity.Override(.55f); b.scatter.Override(.66f); b.highQualityFiltering.Override(!lite); if (lite) b.maxIterations.Override(4); var t = Add<Tonemapping>(); t.mode.Override(TonemappingMode.ACES); var c = Add<ColorAdjustments>(); c.postExposure.Override(.32f); c.contrast.Override(4); c.saturation.Override(9); var vg = Add<Vignette>(); vg.intensity.Override(.20f); vg.smoothness.Override(.5f); return v;
        }
    }
}
