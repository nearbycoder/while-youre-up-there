Shader "Hidden/WYUT/Shafts"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" } ZWrite Off ZTest Always Cull Off
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Air.hlsl"
        ENDHLSL
        Pass
        {   // x: how much sunlit air is in front of this pixel, y: how far the pixel is
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            float2 frag(Varyings i) : SV_Target
            {
                float raw = SampleSceneDepth(i.texcoord); 
                #if !UNITY_REVERSED_Z
                raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
                #endif
                float3 end = ComputeWorldSpacePosition(i.texcoord, raw, UNITY_MATRIX_I_VP), eye = _WorldSpaceCameraPos, v = end-eye; float len = length(v); v /= len; float reach = min(len, 130), jit = InterleavedGradientNoise(i.positionCS.xy, 0), sum = 0, at0 = 0; const int N = 24;
                [loop] for (int k = 0; k < N; k++)
                {   // short steps near the eye, long ones far away
                    float q = (k+jit)/N, at = reach*q*q, wide = reach*2*q/N; float3 p = eye+v*at; float4 sc = TransformWorldToShadowCoord(p); float lit = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, sc.xyz); lit = (sc.z <= 0 || sc.z >= 1) ? 1 : lit;
                    float n = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, p.xz*.021+p.y*.017+_Time.y*float2(.006, .004), 0).r; sum += lit*wide*(.35+1.3*n*n)*exp(-max(p.y, 0)*.004-at*.028);
                }
                return float2(sum, len);
            }
            ENDHLSL
        }
        Pass
        {   // rubs out the grain without rubbing over edges
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            float2 frag(Varyings i) : SV_Target
            {
                float2 px = _BlitTexture_TexelSize.xy, m = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, i.texcoord, 0).xy; float s = 0, w = 0;
                for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) { float2 q = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, i.texcoord+px*float2(x, y), 0).xy; float k = exp(-abs(q.y-m.y)/(.06*m.y+.15)); s += q.x*k; w += k; } return float2(s/w, m.y);
            }
            ENDHLSL
        }
        Pass
        {
            Blend One One ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target
            {
                float raw = SampleSceneDepth(i.texcoord); 
                #if !UNITY_REVERSED_Z
                raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
                #endif
                float3 v = ComputeWorldSpacePosition(i.texcoord, raw, UNITY_MATRIX_I_VP)-_WorldSpaceCameraPos; float len = length(v), s = 0, w = 1e-4; v /= len; float2 px = _BlitTexture_TexelSize.xy; float2 f = i.texcoord*_BlitTexture_TexelSize.zw-.5, b = floor(f); f -= b;
                for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) { float2 q = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_PointClamp, (b+float2(x, y)+.5)*px, 0).xy; float k = (x ? f.x : 1-f.x)*(y ? f.y : 1-f.y)*exp(-abs(q.y-len)/(.05*len+.2))+1e-4; s += q.x*k; w += k; } s /= w;
                float c = dot(v, _SunDir.xyz), g = .62, ph = (1-g*g)/pow(max(1+g*g-2*g*c, .02), 1.5)*.25; return half4(_SunCol.rgb*s*_AirP.x*min(ph, 1.35)*.95*(len > 900 ? .55 : 1), 0);
            }
            ENDHLSL
        }
    }
}
