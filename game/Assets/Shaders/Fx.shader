// Dust, snow, splashes, sparks, light. Vertex colour, a soft round dot or a puff from the noise, added or blended.
Shader "WYUT/Fx"
{
    Properties { _Dst("Dst", Float) = 10 _Kind("0 dot, 1 puff, 2 flat, 3 beam", Float) = 0 _Air("Haze", Float) = 1 [HideInInspector] _ZT("ZTest", Float) = 4 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha [_Dst] ZWrite Off Cull Off ZTest [_ZT]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Dst, _Kind, _Air, _ZT;
            CBUFFER_END
            #include "Air.hlsl"
            struct A { float3 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(A v) { V o; o.ws = TransformObjectToWorld(v.p); o.cs = TransformWorldToHClip(o.ws); o.c = v.c; o.uv = v.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                half4 c = i.c; float2 q = i.uv*2-1; float r = length(q); if (_Kind < .5) c.a *= saturate(1-r)*saturate(1-r)*(2-saturate(1-r)); else if (_Kind < 1.5) { half n = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.uv*.35+c.rg).r; c.a *= smoothstep(1, .25, r+(.5-n)*1.3); c.rgb *= .8+.35*q.y; } else if (_Kind > 2.5) c.a *= saturate(1-abs(q.x))*saturate(1-abs(q.x));
                if (_Air > .5 && _Dst > 5) c.rgb = Haze(c.rgb*(_SunCol.rgb*.32+_Horizon.rgb*.7+_Zenith.rgb*.3), i.ws); return c;
            }
            ENDHLSL
        }
    }
}
