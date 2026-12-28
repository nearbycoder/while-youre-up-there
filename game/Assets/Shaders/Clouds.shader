// The cloud sea: a dozen thin sheets stacked round the mountain. Each one is a slice through the same lumps, which is enough to give them bellies.
Shader "WYUT/Clouds"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Air.hlsl"
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float4 c : TEXCOORD1; };
            V vert(float3 p : POSITION, float4 c : COLOR) { V o; o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); o.c = c; return o; } // r height in the deck, a how open the sky is here
            float One(float2 u, float f) { return SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, u, max(log2(max(f, 1e-4))+.6, 0)).r; }
            float Lump(float2 u, float f) { float t = _Time.y*.0009; return One(u*.0031+t, f*.0031)*.62+One(u*.0102-t*1.7, f*.0102)*.28+SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, u*.034+t*3, max(log2(max(f*.034, 1e-4))+.6, 0)).g*.10; }
            half4 frag(V i) : SV_Target
            {
                float h = i.c.r+(frac(52.98*frac(dot(i.cs.xy, float2(.0671, .00584))))-.5)*.085, f = max(fwidth(i.ws.x), fwidth(i.ws.z))*512, k = Lump(i.ws.xz, f), top = smoothstep(.36, .70, k); float a = smoothstep(h*.92-.03, h*.92+.25, top)*(h < .12 ? h/.12 : 1); float k2 = Lump(i.ws.xz+_SunDir.xz*26, f); float lit = saturate((k-k2)*5+.42+h*.5);
                float3 c = lerp(_CloudDark.rgb, _CloudCol.rgb, lit); float3 v = i.ws-_WorldSpaceCameraPos; float d = length(v); c += _Glow.rgb*pow(saturate(dot(v/d, _SunDir.xyz)), 6)*.8; a *= i.c.a*smoothstep(5, 34, d)*.62; return half4(Haze(c, i.ws), a);
            }
            ENDHLSL
        }
    }
}
