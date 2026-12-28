using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WYUT
{
    /// <summary>
    /// What the water sees: a second camera below the surface, looking up at the same mountain. One water at a time, whichever is nearest, and only while it is in the picture.
    /// It is an ordinary camera turned over rather than a mirrored one, so its picture comes out left to right and Sea.shader reads it backwards.
    /// </summary>
    public class Mirror
    {
        public struct Water { public Bounds B; public float Y, Far; }
        readonly Camera c; readonly bool lite; RenderTexture rt; float bias; static readonly int Tex = Shader.PropertyToID("_MirrorTex"), At = Shader.PropertyToID("_MirrorAt"); static readonly Plane[] pl = new Plane[6]; public bool On { get; private set; }
        public Mirror(bool lite)
        {
            this.lite = lite; var g = new GameObject("Mirror"); c = g.AddComponent<Camera>(); c.enabled = false; c.depth = -20; c.allowHDR = true; c.allowMSAA = false; c.clearFlags = CameraClearFlags.Skybox; c.cullingMask = ~(1 << Lay.Water); var u = c.GetUniversalAdditionalCameraData(); u.renderPostProcessing = false; u.renderShadows = false; u.antialiasing = AntialiasingMode.None; u.requiresDepthOption = CameraOverrideOption.Off; u.requiresColorOption = CameraOverrideOption.Off; u.SetRenderer(1); Shader.SetGlobalVector(At, new Vector4(-999, 0, 0, 0));
            // The reflection makes do with the simple copies of everything.
            RenderPipelineManager.beginCameraRendering += Begin; RenderPipelineManager.endCameraRendering += End;
        }
        void Begin(ScriptableRenderContext _, Camera q) { if (q != c) return; bias = QualitySettings.lodBias; QualitySettings.lodBias = .35f; } void End(ScriptableRenderContext _, Camera q) { if (q == c) QualitySettings.lodBias = bias; }
        public void Dispose() { RenderPipelineManager.beginCameraRendering -= Begin; RenderPipelineManager.endCameraRendering -= End; if (rt) rt.Release(); if (c) Object.DestroyImmediate(c.gameObject); }
        /// <summary>Call when the eye is where it will be drawn from. With now, the picture is taken at once instead of with the frame.</summary>
        public void Frame(Camera eye, List<Water> all, int w, int h, bool now = false)
        {
            var p = eye.transform.position; GeometryUtility.CalculateFrustumPlanes(eye, pl); float y = 0, k0 = 0; On = false;
            foreach (var a in all) { if (p.y < a.Y + .02f) continue; float d = Mathf.Sqrt(a.B.SqrDistance(p)); if (d > a.Far || !GeometryUtility.TestPlanesAABB(pl, a.B)) continue; k0 = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(a.Far * .7f, a.Far, d)); y = a.Y; On = true; break; }
            c.enabled = On && !now; Shader.SetGlobalVector(At, On ? new Vector4(y, k0, 0, 0) : new Vector4(-999, 0, 0, 0)); if (!On) return;
            int k = lite ? 3 : 2; w = Mathf.Max(64, w / k); h = Mathf.Max(64, h / k); if (!rt || rt.width != w || rt.height != h) { if (rt) rt.Release(); rt = new RenderTexture(w, h, 24, SystemInfo.IsFormatSupported(UnityEngine.Experimental.Rendering.GraphicsFormat.B10G11R11_UFloatPack32, UnityEngine.Experimental.Rendering.GraphicsFormatUsage.Render) ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.ARGBHalf) { name = "Mirror", useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp }; c.targetTexture = rt; Shader.SetGlobalTexture(Tex, rt); }
            Vector3 M(Vector3 v) => new(v.x, -v.y, v.z); var t = c.transform; t.SetPositionAndRotation(new Vector3(p.x, 2 * y - p.y, p.z), Quaternion.LookRotation(M(eye.transform.forward), M(eye.transform.up))); c.fieldOfView = eye.fieldOfView; c.aspect = eye.aspect; c.nearClipPlane = eye.nearClipPlane; c.farClipPlane = eye.farClipPlane; c.ResetProjectionMatrix();
            var m = c.worldToCameraMatrix; Vector3 n = m.MultiplyVector(Vector3.up).normalized, o = m.MultiplyPoint(new Vector3(p.x, y - .04f, p.z)); c.projectionMatrix = c.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(o, n)));
            if (now) { var rq = new RenderPipeline.StandardRequest { destination = rt }; if (RenderPipeline.SupportsRenderRequest(c, rq)) RenderPipeline.SubmitRenderRequest(c, rq); else c.Render(); }
        }
    }
}
