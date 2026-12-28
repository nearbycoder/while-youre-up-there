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
                // Between two sheets there is nothing, and at a flat angle the gaps show as stripes. So every pixel looks a little above or below its sheet, further along its own line of sight.
                float3 e = i.ws-_WorldSpaceCameraPos; float j = frac(52.9829*frac(dot(floor(i.cs.xy), float2(.06711056, .00583715))))-.5; float2 step_ = e.xz/max(abs(e.y), 1)*2.36; step_ *= min(1, 60/max(length(step_), 1e-3)); float2 at = i.ws.xz+step_*j*(e.y > 0 ? 1 : -1);
                float h = i.c.r+j*.0909, f = max(fwidth(i.ws.x), fwidth(i.ws.z))*512, k = Lump(at, f), top = smoothstep(.36, .70, k); float a = smoothstep(h*.92-.03, h*.92+.32, top)*(h < .12 ? h/.12 : 1); float k2 = Lump(at+_SunDir.xz*26, f); float lit = saturate((k-k2)*5+.42+h*.5);
                float3 c = lerp(_CloudDark.rgb, _CloudCol.rgb, lit); float3 v = i.ws-_WorldSpaceCameraPos; float d = length(v); c += _Glow.rgb*pow(saturate(dot(v/d, _SunDir.xyz)), 6)*.8; { float3 tb = _Bulb.xyz-i.ws; c += _BulbCol.rgb*(.30+.55*h)*(.55+.6*lit)*Lamp(length(tb))*.75; } a *= i.c.a*smoothstep(5, 34, d)*.62; return half4(Haze(c, i.ws), a);
            }
            ENDHLSL
        }
    }
}
