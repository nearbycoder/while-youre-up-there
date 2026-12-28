#ifndef WYUT_WORLD
#define WYUT_WORLD
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
CBUFFER_START(UnityPerMaterial)
half4 _Flash; half _Snow, _Sway, _Boost, _Rim;
CBUFFER_END
#include "Air.hlsl"
TEXTURE2D_ARRAY(_Surface); SAMPLER(sampler_Surface); TEXTURE2D_ARRAY(_Bump); SAMPLER(sampler_Bump);
struct Attributes { float3 pos : POSITION; float4 nor : NORMAL; half4 col : COLOR; half4 mat : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
float4 _WetBox[2], _WetY;
// Sunlight through moving water, gathered into bright threads. Under the surface it lies on the bottom; over it, it is thrown up onto hulls and walls and undersides.
float Threads(float2 p, float t) { p = frac(p*.36)*6.2831853-250; float2 i = p; float c = 1; [unroll] for (int n = 0; n < 4; n++) { float q = t*(1-3.5/(n+1)); i = p+float2(cos(q-i.x)+sin(q+i.y), sin(q-i.y)+cos(q+i.x)); c += 1/length(float2(p.x*.005/sin(i.x+q), p.y*.005/cos(i.y+q))); } c = 1.17-pow(c*.25, 1.4); c = abs(c); c *= c; c *= c; return min(c*c, 3); }
half Caustic(float3 p, half3 n, half nl)
{
    float y = -999, off = 1; 
    if (p.y < _WetY.z+4) { y = _WetY.z; } [unroll] for (int k = 0; k < 2; k++) { float2 o = max(_WetBox[k].xy-p.xz, p.xz-_WetBox[k].zw); float d = max(max(o.x, o.y), 0); if (d < 4 && abs(p.y-_WetY[k]) < 7) { y = _WetY[k]; off = 1-d/4; } }
    float under = y-p.y; [branch] if (y < -900 || under > 6 || under < -4) return 0; float2 q = p.xz+_SunDir.xz/max(_SunDir.y, .25)*under;
    [branch] if (under > 0) return (Threads(q*.9, _Time.y*.7)*1.3*saturate(n.y*.8+.35)-.62*saturate(nl))*exp(-under*.16)*saturate(under*5)*off;
    return Threads((q+(1-abs(n.y))*p.y*float2(1, .8))*.55, _Time.y*.55)*saturate(1+under*.25)*saturate(1+under*.25)*saturate(.42-n.y*.6)*.42*off;
}
#define LAYER(m) (int)(m.x*255+.5)
float3 Wind3(float3 ws, half4 mat, float3 os) { if (LAYER(mat) == 17) { float t = _Time.y, a = .035+.03*sin(t*.31+ws.x*.02); ws += a*float3(sin(t*1.7+ws.x*.5+ws.y*.9), .4*sin(t*2.3+ws.z), cos(t*1.3+ws.z*.6+ws.y*.7)); } else if (LAYER(mat) == 19) { float t = _Time.y; ws += .10*mat.z*float3(sin(t*6+ws.y*5+ws.x*3), 0, cos(t*5+ws.y*4+ws.x*4)); } return ws; }
#endif
