#ifndef WYUT_AIR
#define WYUT_AIR
// The sky, and what the sky does to everything under it. Every colour comes from Air.cs, which mixes them by how far up the mountain the evening has got.
float4 _SunDir, _SunCol, _Zenith, _Horizon, _Glow, _Ground, _CloudCol, _CloudDark, _AirP; // _AirP: haze density, haze height, stars, cloud cover
float4 _Bulb, _BulbCol; // the bulb at the top: position and reach, colour and strength
// How much of the bulb arrives at a distance: strong for two hundred metres, and behind it an edge that travels outwards when it is first lit.
float Lamp(float d) { return _BulbCol.a*min(1/(1+d*d*.00016)+.95*exp(-d*.0024), 1.3)*(1-smoothstep(_Bulb.w*.72, _Bulb.w, d))+step(.01, _BulbCol.a)*2.0*exp(-pow((d-_Bulb.w*.84)/(4+_Bulb.w*.05), 2))*saturate(1-_Bulb.w/900); }
TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
float3 SkyBase(float3 d)
{
    float h = saturate(d.y); float3 c = lerp(_Horizon.rgb, _Zenith.rgb, pow(h, .42)); float s = saturate(dot(d, _SunDir.xyz)); float low = exp(-abs(d.y)*5);
    c += _Glow.rgb*(pow(s, 5)*.55*(.35+.65*low)+pow(s, 42)*.7); c = lerp(c, _Ground.rgb, smoothstep(0, -.22, d.y)); return c;
}
// Haze: thick at sea level, thin at the top, and it glows towards the sun.
float3 Haze(float3 col, float3 ws)
{
    float3 v = ws-_WorldSpaceCameraPos; float len = length(v); float3 d = v/max(len, .001); float k = 1/_AirP.y, y0 = max(_WorldSpaceCameraPos.y, 0)*k, dy = d.y*len*k;
    float od = _AirP.x*len*exp(-y0)*(abs(dy) > .001 ? (1-exp(-dy))/dy : 1); float f = 1-exp(-max(od, 0)); float3 fc = SkyBase(normalize(float3(d.x, max(d.y*.35, .015), d.z))); return lerp(col, fc, f*.94);
}
#endif
