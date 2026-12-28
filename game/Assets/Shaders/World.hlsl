#ifndef WYUT_WORLD
#define WYUT_WORLD
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
CBUFFER_START(UnityPerMaterial)
half4 _Flash; half _Snow, _Sway, _Boost;
CBUFFER_END
#include "Air.hlsl"
TEXTURE2D_ARRAY(_Surface); SAMPLER(sampler_Surface); TEXTURE2D_ARRAY(_Bump); SAMPLER(sampler_Bump);
struct Attributes { float3 pos : POSITION; float3 nor : NORMAL; half4 col : COLOR; half4 mat : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
#define LAYER(m) (int)(m.x*255+.5)
float3 Wind3(float3 ws, half4 mat, float3 os) { if (LAYER(mat) == 17) { float t = _Time.y, a = .035+.03*sin(t*.31+ws.x*.02); ws += a*float3(sin(t*1.7+ws.x*.5+ws.y*.9), .4*sin(t*2.3+ws.z), cos(t*1.3+ws.z*.6+ws.y*.7)); } else if (LAYER(mat) == 19) { float t = _Time.y; ws += .10*mat.z*float3(sin(t*6+ws.y*5+ws.x*3), 0, cos(t*5+ws.y*4+ws.x*4)); } return ws; }
#endif
