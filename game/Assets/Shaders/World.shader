// One shader for everything solid. Colour, pattern, gloss and metal come from the mesh, so a whole neighbourhood is one draw call.
Shader "WYUT/World"
{
    Properties { _Flash("Flash", Color) = (0,0,0,0) _Snow("Snow falls on it", Float) = 0 _Sway("Sway", Float) = 0 _Boost("Glow", Float) = 1 _Rim("Edge light", Float) = 0 [HideInInspector] _Cull("Cull", Float) = 2 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _LITE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "World.hlsl"
            // centroid: where a wire covers only a corner of a pixel, the middle of the pixel lies far outside the triangle, and what is worked out there can be no number at all
            struct V { float4 cs : SV_POSITION; centroid float3 ws : TEXCOORD0; centroid float3 os : TEXCOORD1; centroid half3 n : TEXCOORD2; centroid half3 on : TEXCOORD3; centroid half4 col : TEXCOORD4; nointerpolation half4 mat : TEXCOORD5; centroid half shut : TEXCOORD6; };
            V vert(Attributes v) { V o; o.ws = Wind3(TransformObjectToWorld(v.pos), v.mat, v.pos); o.cs = TransformWorldToHClip(o.ws); o.os = v.pos; o.on = v.nor.xyz; o.n = TransformObjectToWorldNormal(v.nor.xyz); o.shut = v.nor.w; o.col = half4(v.col.rgb*(v.col.rgb*(v.col.rgb*.305306011+.682171111)+.012522878), v.col.a); o.mat = v.mat; return o; }
            //                                grass asph conc brick siding shing iron rust wood rock snow castle dirt bark fabric plaster
            static const half TILE[16] = { 2.6, 3.0, 3.2, 1.9, 2.0, 2.2, 1.6, 2.2, 1.5, 6.5, 5.0, 3.4, 3.0, 1.2, .35, 2.4 };
            static const half BUMP[16] = { .8, .8, .7, 1.1, 1.0, 1.1, .35, .8, .8, 1.3, .6, 1.2, .9, 1.2, .5, .6 };
            // Three looks at the same picture, one along each axis; on a flat wall only one of them is ever taken.
            void Tri(float3 p, half3 on, int layer, float tile, float3 dx, float3 dy, out half4 a, out half4 b, out half3 bn)
            {
                half3 w = abs(on); w = w*w; w = w*w; 
                #if _LITE
                w = w*w; w *= w;
                #endif
                w = saturate(w/(w.x+w.y+w.z)-.04); w /= w.x+w.y+w.z; a = 0; b = 0; bn = 0; float k = 1/tile; p *= k; dx *= k; dy *= k; half3 s = sign(on);
                [branch] if (w.x > 0) { float2 u = p.zy; half4 q = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Bump, sampler_Bump, u, layer, dx.zy, dy.zy); a += w.x*SAMPLE_TEXTURE2D_ARRAY_GRAD(_Surface, sampler_Surface, u, layer, dx.zy, dy.zy); b += w.x*q; q.xy = q.xy*2-1; bn += w.x*half3(0, q.y, q.x); }
                [branch] if (w.y > 0) { float2 u = p.xz; half4 q = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Bump, sampler_Bump, u, layer, dx.xz, dy.xz); a += w.y*SAMPLE_TEXTURE2D_ARRAY_GRAD(_Surface, sampler_Surface, u, layer, dx.xz, dy.xz); b += w.y*q; q.xy = q.xy*2-1; bn += w.y*half3(q.x, 0, q.y); }
                [branch] if (w.z > 0) { float2 u = p.xy; half4 q = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Bump, sampler_Bump, u, layer, dx.xy, dy.xy); a += w.z*SAMPLE_TEXTURE2D_ARRAY_GRAD(_Surface, sampler_Surface, u, layer, dx.xy, dy.xy); b += w.z*q; q.xy = q.xy*2-1; bn += w.z*half3(q.x, q.y, 0); }
            }
            half D(half nh, half r) { half a = r*r, d = (nh*a-nh)*nh+1; return a/(d*d+1e-4); }
            half4 frag(V i) : SV_Target
            {
                float L = floor(i.mat.x*255+.5); /* a float on purpose: WebGL keeps small whole numbers in float registers, where some drivers round them to nought */ half3 n = normalize(i.n), on = normalize(i.on); i.col = max(i.col, 0); half3 alb = i.col.rgb; half smooth = i.mat.z, metal = i.mat.w, ao = 1, strength = i.mat.y; float3 dx = ddx(i.os), dy = ddy(i.os); half trans = 0; half3 through = 0; float3 view = normalize(_WorldSpaceCameraPos-i.ws);
                bool land = L == 20; float big = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, i.ws.xz*.013, 0).r, mid = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, i.ws.xz*.11+i.ws.y*.07, 0).g; half green = 0;
                if (land) { green = smoothstep(.70, .80, on.y+(mid-.5)*.25)*(1-smoothstep(82, 118, i.ws.y+big*40)); L = green > .5 ? 1.0 : 10.0; alb = green > .5 ? lerp(half3(.115, .165, .035), half3(.20, .205, .05), big) : lerp(half3(.20, .165, .13), half3(.29, .255, .215), big); float beach = 1-smoothstep(1.0, 1.75, i.ws.y+(mid-.5)*.5); if (beach > .5) { L = 13; alb = half3(.56, .44, .27); } strength = 1; smooth = .1; metal = 0; }
                if (land && L == 10) { half2 st = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(i.ws.x*.004+i.ws.z*.004, i.ws.y*.045+big*.25), 0).rg; half lump = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(i.ws.x+i.ws.z*.8, i.ws.y*1.3)*.021, 0).r; alb *= (.62+.75*st.r)*(.70+.62*lump); alb = lerp(alb, alb*half3(1.12, .95, .80), st.g); }
                half snow = 0; if (_Snow > .5) { snow = smoothstep(112, 142, i.ws.y+(big-.5)*34)*smoothstep(.42, .72, on.y+(mid-.5)*.5+smoothstep(150, 200, i.ws.y)*.14); if (land) snow = max(snow, smoothstep(.35, .62, on.y+(mid-.5)*.3)*smoothstep(132, 170, i.ws.y)); if (snow > .5) { through = half3(.16, .30, .46); L = 11; alb = half3(.80, .84, .92); strength = .8; smooth = .30; metal = 0; } }
                if (L >= 1 && L <= 16)
                {
                    half4 a, b; half3 bn; int k = (int)(L-.5); Tri(i.os, on, k, TILE[k], dx, dy, a, b, bn); 
                    #ifndef _LITE
                    [branch] if (k == 11 || k == 9) { half4 a2, b2; half3 n2; Tri(i.os+float3(7.3, 2.1, 5.7), on, k, TILE[k]*1.73, dx, dy, a2, b2, n2); half q = smoothstep(.42, .58, SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, (i.ws.xz+i.ws.yy*.8)*.047, 0).r); a = lerp(a, a2, q); b = lerp(b, b2, q); bn = lerp(bn, n2, q); }
                    #endif
                    half3 g = a.rgb*a.rgb*(a.rgb*.7+.3)*4.9; alb *= lerp(half3(1,1,1), g, strength); n = normalize(n+TransformObjectToWorldDir(bn, false)*BUMP[k]*strength); smooth = lerp(smooth, saturate(smooth+(.62-a.a)*.5), strength); ao = lerp(1, b.b, strength*.8);
                }
                else if (L == 17) { trans = .55; through = half3(1.0, 1.05, .30); half2 q = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, (abs(on.y) > .6 ? i.os.xz : i.os.xy+i.os.zz*.7)*.9).rg; alb *= .55+.95*q.g; n = normalize(n+(half3(q.g, q.r, q.g)-.5)*1.3); }
                else if (L == 18) { alb *= .35; smooth = .96; metal = .35; }
                else if (L == 19) { trans = .5; through = half3(1.1, .95, .8); }
                else if (L >= 23 && L <= 25)
                {   // sawn wood: the grain runs along one axis of the thing itself, so a small board looks like a board and not like a floor
                    float3 q = i.os; float2 g = L == 23 ? float2(q.x, q.y+q.z*1.31) : L == 24 ? float2(q.y, q.x+q.z*1.31) : float2(q.z, q.x+q.y*1.31); half w = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(g.x*.23, g.y*.9)).r, f = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(g.x*.32, g.y*6.5)).g, r = frac(g.y*23+w*7); r = smoothstep(0, .75, r)*smoothstep(1, .86, r);
                    alb *= (.66+.42*r)*(.72+.52*f); alb = lerp(alb, alb*half3(1.12, .94, .78), w); smooth *= .7+.5*r; half e = r-.5; n = normalize(n+TransformObjectToWorldDir(L == 23 ? half3(0, e, e) : L == 24 ? half3(e, 0, e) : half3(e, e, 0), false)*.10);
                }
                else if (L == 22)
                {   // Gary's shirt: big pale flowers, dark leaves, no taste. Drawn from where you are on the shirt, so it is sharp however close you get.
                    float rr = length(i.os.xz) < .115 ? .085 : .19; float2 u = float2(atan2(i.os.x, i.os.z)*rr, i.os.y)/.086; if (abs(on.y) > .74) u = i.os.xz/.086;
                    [unroll] for (int k = 0; k < 2; k++)
                    {
                        float2 q = u+k*float2(.5, .37), c = floor(q+float2(0, .5*fmod(abs(floor(q.x)), 2))); float2 f = q+float2(0, .5*fmod(abs(floor(q.x)), 2))-c-.5; float h = frac(sin(dot(c, float2(12.98, 78.23))+k*3.1)*43758.5), an = atan2(f.y, f.x)+h*6.28, r = length(f);
                        if (k == 0) { float s1 = sin(an), c1 = cos(an); float2 g = r*float2(c1, s1); half leaf = smoothstep(.02, -.02, abs(g.y)-.12*(1-pow(abs(g.x)/.47, 2))); alb = lerp(alb, half3(.012, .16, .13)*(1+.6*step(abs(g.y), .012)), leaf*step(.25, h)); }
                        else { half pet = .23+.17*sqrt(abs(cos(an*2.5))); half fl = smoothstep(.012, -.012, r-pet); alb = lerp(alb, lerp(half3(.95, .62, .32), half3(.93, .85, .66), smoothstep(.05, .22, r)), fl); alb = lerp(alb, half3(.90, .36, .05), smoothstep(.065, .05, r)); }
                    }
                }
                bool skin = L == 21; if (skin) through = half3(1.0, .30, .16)*.20; if (L == 15) through = half3(.9, .8, .7)*.35;
                // years of dirt settle where the air never moves: in corners, under ledges, along the ground. Only on things that stand still.
                if (_Snow > .5 && L != 17 && snow < .5) { half age = saturate(i.shut*1.35-.10)*saturate(.35+1.5*mid-.25*big); half run = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2((i.ws.x+i.ws.z)*.31, i.ws.y*.022), 0).g; age += saturate(1-abs(on.y)*2)*smoothstep(.56, .80, run)*(.18+.4*i.shut); alb = lerp(alb, alb*half3(.44, .39, .31)+half3(.010, .009, .006), saturate(age)*.72); smooth *= 1-.5*saturate(age); }
                if (snow > .5 && snow < .62) alb *= .86;
                float4 sc = TransformWorldToShadowCoord(i.ws); Light l = GetMainLight(sc, i.ws, 1); half sh = l.shadowAttenuation; float cl = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, i.ws.xz*.0022+_Time.y*.0011, 0).r; sh *= 1-.45*smoothstep(.50, .66, cl);
                half open = 1-saturate(i.shut), occ = ao*open; sh *= lerp(1, open, .45); 
                #if defined(_SCREEN_SPACE_OCCLUSION)
                { AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.cs)); occ *= f.indirectAmbientOcclusion; sh *= f.directAmbientOcclusion; }
                #endif
                half3 sun = _SunCol.rgb*sh; half nl = dot(n, _SunDir.xyz), rough = max(1-smooth, .045); rough *= rough; half3 f0 = lerp(half3(.04, .04, .04), alb, metal), dif = alb*(1-metal); half3 H = normalize(view+_SunDir.xyz); half nh = saturate(dot(n, H)), lh = saturate(dot(_SunDir.xyz, H)), nv = saturate(dot(n, view));
                half3 c = dif*sun*(saturate(nl)+trans*saturate(-nl*.5+.35)*.8); if (skin) c += dif*sun*half3(.30, .10, .05)*(saturate((nl+.38)/1.38)-saturate(nl)*.72); { half3 t = through*dif*sun; half back = pow(saturate(dot(-view, normalize(_SunDir.xyz+n*.35))), 3); c += t*(back*1.5+.18*saturate(.6-nl))*(1-.6*saturate(i.shut)); }
                c += min(D(nh, rough)*.25/max(lh*lh*(rough+.5)*1.2, .06), 28)*f0*sun*saturate(nl);
                // light from the sky, from the haze at the sides and bounced off the ground
                half3 amb = lerp(_Horizon.rgb*.62+_Glow.rgb*.10*saturate(dot(n.xz, _SunDir.xz)*.5+.5), _Zenith.rgb*1.05+_Horizon.rgb*.22, saturate(n.y)); amb = lerp(amb, _Ground.rgb*.75+_SunCol.rgb*.055, saturate(-n.y)); c += dif*amb*occ;
                float3 r = reflect(-view, n); half3 env = lerp(SkyBase(r), amb, saturate(rough*1.4)); half fr = Pow4(1-nv)*(1-rough*.8); c += env*(f0+(1-f0)*fr*.6)*occ*lerp(.5, 1, smooth);
                if (_Rim > 0) { half e = pow(1-nv, 3); half3 lit = _SunCol.rgb*(.25+.75*sh)*saturate(dot(n, _SunDir.xyz)*.6+.5)*.42+_Horizon.rgb*.30; c += _Rim*e*lit*(.35+.65*sqrt(max(alb, 1e-4)))*occ; }
                c += dif*Caustic(i.ws, on, nl)*sun*occ; if (i.ws.y < _WetY.z) c = lerp(half3(.012, .075, .085)*(_SunCol.rgb*.3+_Zenith.rgb*.8), c, exp(i.ws.y*half3(1.1, .62, .55))); // the sea swallows what is deep in it
                float3 tb = _Bulb.xyz-i.ws; float bd = length(tb); c += alb*_BulbCol.rgb*lerp(saturate(dot(n, tb/bd)*.55+.45), .72+.28*n.y, smoothstep(30, 130, bd))*(1+1.5*smoothstep(50, 150, bd))*Lamp(bd)*(.45+.55*occ);
                c += i.col.rgb*i.col.a*i.col.a*14*_Boost; c = lerp(c, _Flash.rgb, _Flash.a); return half4(min(max(Haze(c, i.ws), 0), 90), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "World.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(Attributes v) : SV_POSITION { float3 p = Wind3(TransformObjectToWorld(v.pos), v.mat, v.pos); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(v.nor.xyz), _LightDirection))); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "World.hlsl"
            float4 vert(Attributes v) : SV_POSITION { return TransformWorldToHClip(Wind3(TransformObjectToWorld(v.pos), v.mat, v.pos)); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "World.hlsl"
            struct V { float4 cs : SV_POSITION; half3 n : TEXCOORD0; };
            V vert(Attributes v) { V o; o.cs = TransformWorldToHClip(Wind3(TransformObjectToWorld(v.pos), v.mat, v.pos)); o.n = TransformObjectToWorldNormal(v.nor.xyz); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
