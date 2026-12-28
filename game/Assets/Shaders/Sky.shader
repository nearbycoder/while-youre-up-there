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
            // Four looks blended with a curve that has no corners, because at this size the texels would show.
            float2 Cub(float2 u) { u = u*512-.5; float2 i = floor(u), f = u-i, g = 1-f; float2 w0 = g*g*g/6, w1 = (4-6*f*f+3*f*f*f)/6, w3 = f*f*f/6, w2 = 1-w0-w1-w3, a = w0+w1, b = w2+w3, p = (i-.5+w1/a)/512, q = (i+1.5+w3/b)/512; return a.y*(a.x*SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(p.x, p.y), 0).rg+b.x*SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(q.x, p.y), 0).rg)+b.y*(a.x*SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(p.x, q.y), 0).rg+b.x*SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(q.x, q.y), 0).rg); }
            // Towards the horizon a pixel covers more and more cloud. An octave too fine to draw there fades into its own average; a coarser copy of the picture would show as combed hair.
            // Every octave lies at its own angle: the noise is woven on a grid, and seen this flat its threads line up into rows.
            float Fbm(float2 u, float f) { float t = _Time.y*.0016; float2 v = float2(u.x*.80-u.y*.60, u.x*.60+u.y*.80), w = float2(u.x*.31+u.y*.95, -u.x*.95+u.y*.31); float2 e = Cub(w*1.6+t*.7)-.5; v += e*.055; float a = Cub(v+t).r, b = lerp(Cub(w*3.1+e*.10-t*1.4).r, .5, smoothstep(.7, 2.2, f*3.1)), c = lerp(Cub((v+w)*5.2+t*2).g, .5, smoothstep(.35, 1.3, f*7.3)); b = 1-abs(b*2-1);
            #if _LITE
                return a*.60+b*.24+c*.16;
            #else
                float g = lerp(SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, (v*.6-w)*17+t*3, 0).r, .5, smoothstep(.5, 1.6, f*20)); return a*.58+b*.22+c*.14+g*.06;
            #endif
            }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float3 c = SkyBase(d); float s = saturate(dot(d, _SunDir.xyz));
                if (_AirP.z > .01 && d.y > 0) { float3 q = d*190, f = floor(q); float h = Hash(f); float2 o = float2(Hash(f+3.1), Hash(f+7.7)); float st = smoothstep(.985, 1, h)*smoothstep(.34, .0, length(frac(q).xy-.3-o*.4)); c += st*_AirP.z*(1.2+.8*sin(_Time.y*3+h*900))*saturate(d.y*4)*float3(.9, .95, 1.1)*1.4; }
                c += _SunCol.rgb*smoothstep(.99955, .99985, s)*9*saturate(_SunDir.y*14+.8);
                // Two decks of cloud: heaped ones that catch the sun on their edges, and a thin high veil.
                if (d.y > .012)
                {
                    float2 u = d.xz/(d.y+.21)*.115; float2 du = fwidth(u)*512; float fw = max(du.x, du.y); float k = Fbm(u, fw), cover = 1-_AirP.w; float a = smoothstep(cover*.62+.12, cover*.62+.30, k); float k2 = Fbm(u+_SunDir.xz*.020, fw); float lit = saturate((k-k2)*4.2+.52); float fade = smoothstep(.012, .16, d.y);
                    float3 cc = lerp(_CloudDark.rgb, _CloudCol.rgb, lit)+_Glow.rgb*pow(s, 9)*1.5*(1-a*.6); c = lerp(c, cc, a*fade*.94);
                    float2 w = d.xz/(d.y+.22)*float2(.05, .16); float2 dw = fwidth(w)*512; float ci = smoothstep(.50, .80, Fbm(w+4.3, max(dw.x, dw.y)))*.42*fade*(1-a); c = lerp(c, _CloudCol.rgb*1.05, ci);
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
