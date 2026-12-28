Shader "WYUT/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _LITE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Air.hlsl"
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float Hash(float3 p) { p = frac(p*.1031); p += dot(p, p.zyx+31.32); return frac((p.x+p.y)*p.z); }
            float2 Soft(float2 u) { u = u*512-.5; float2 i = floor(u), f = u-i; return (i+f*f*f*(f*(f*6-15)+10)+.5)/512; } // rounds off the texels, which would otherwise show at this size
            float Fbm(float2 u) { float t = _Time.y*.0016; float a = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, Soft(u+t), 0).r, b = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, Soft(u*2.7-t*1.4), 0).r, c = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, u*7.3+t*2, 0).g; return a*.56+b*.28+c*.16; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float3 c = SkyBase(d); float s = saturate(dot(d, _SunDir.xyz));
                if (_AirP.z > .01 && d.y > 0) { float3 q = d*190, f = floor(q); float h = Hash(f); float2 o = float2(Hash(f+3.1), Hash(f+7.7)); float st = smoothstep(.985, 1, h)*smoothstep(.34, .0, length(frac(q).xy-.3-o*.4)); c += st*_AirP.z*(1.2+.8*sin(_Time.y*3+h*900))*saturate(d.y*4)*float3(.9, .95, 1.1)*1.4; }
                c += _SunCol.rgb*smoothstep(.99955, .99985, s)*9*saturate(_SunDir.y*14+.8);
                // Two decks of cloud: heaped ones that catch the sun on their edges, and a thin high veil.
                if (d.y > .012)
                {
                    float2 u = d.xz/(d.y+.12)*.13; float k = Fbm(u), cover = 1-_AirP.w; float a = smoothstep(cover*.62+.12, cover*.62+.30, k); float k2 = Fbm(u+_SunDir.xz*.020); float lit = saturate((k-k2)*4.2+.52); float fade = smoothstep(.012, .16, d.y);
                    float3 cc = lerp(_CloudDark.rgb, _CloudCol.rgb, lit)+_Glow.rgb*pow(s, 9)*1.5*(1-a*.6); c = lerp(c, cc, a*fade*.94);
                    float2 w = d.xz/(d.y+.22)*float2(.05, .16); float ci = smoothstep(.50, .80, Fbm(w+4.3))*.42*fade*(1-a); c = lerp(c, _CloudCol.rgb*1.05, ci);
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
