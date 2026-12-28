// The ocean at the bottom of everything, and every pool on the way down to it.
Shader "WYUT/Sea"
{
    Properties { _Deep("Deep", Color) = (.012,.06,.075,1) _Shallow("Shallow", Color) = (.05,.24,.24,1) _Pool("Pool", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Deep, _Shallow; float _Pool;
            CBUFFER_END
            #include "Air.hlsl"
            TEXTURE2D(_MirrorTex); SAMPLER(sampler_MirrorTex); float4 _MirrorAt; // height of the water it was taken for, how much to believe it
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float4 c : TEXCOORD1; };
            V vert(float3 p : POSITION, float4 c : COLOR) { V o; o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); o.c = c; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 v = _WorldSpaceCameraPos-i.ws; float dist = length(v); v /= dist; float t = _Time.y, f = exp(-dist*.004), z = _Pool > .5 ? 5 : 1; float2 p = i.ws.xz*z;
                float2 a = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p*.021+t*.011).ba-.5, b = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p*.057-t*float2(.017, .012)).ba-.5, e = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p*.17+t*.03).ba-.5; float2 g = (a*1.0+b*.8+e*.5*f)*lerp(.35, 1, f)*(_Pool > .5 ? .35 : 1);
                float3 n = normalize(float3(g.x, 1.25, g.y)); float fr = .02+.98*pow(1-saturate(dot(n, v)), 5); float3 r = reflect(-v, n); r.y = abs(r.y)+.01; float3 c = lerp(_Deep.rgb, _Shallow.rgb, saturate(i.c.r))*(_SunCol.rgb*.32+_Zenith.rgb*.8+_Horizon.rgb*.2); float3 sky = SkyBase(normalize(r)); float body = saturate(_Pool > .5 ? .72 : .93-.55*i.c.b*i.c.b);
                if (abs(i.ws.y-_MirrorAt.x) < .3) { float2 uv = GetNormalizedScreenSpaceUV(i.cs); uv.x = 1-uv.x; float2 gg = (a*.85+b*.50+e*.12*f)*(_Pool > .5 ? .5 : 1); uv += gg*float2(.07, .20)*saturate(5/(dist+4)+.10); float3 m = SAMPLE_TEXTURE2D_LOD(_MirrorTex, sampler_MirrorTex, saturate(uv), 1.1+2.2*(1-f)).rgb; sky = lerp(sky, m, _MirrorAt.y); fr = min(1, fr*1.15+.05); }
                c = lerp(c, sky, saturate(fr)); body = saturate(lerp(body, 1, fr));
                float s = saturate(dot(normalize(v+_SunDir.xyz), n)); c += _SunCol.rgb*(pow(s, 900)*18+pow(s, 90)*.35);
                float foam = saturate(i.c.g*2-.6+.55*sin(i.c.g*16-t*.9)+a.x*1.2)*step(.02, i.c.g); foam *= smoothstep(.42, .60, SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p*.13+t*.01).r+foam*.22); c = lerp(c, (_SunCol.rgb*.5+_Zenith.rgb+_Horizon.rgb*.3)*.8, foam*.8); return half4(Haze(c, i.ws), saturate(body+foam));
            }
            ENDHLSL
        }
    }
}
