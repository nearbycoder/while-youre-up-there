Shader "Hidden/WYUT/Composite"
{
    Properties { _MainTex ("", 2D) = "black" {} _UiTex ("", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment f
            #include "UnityCG.cginc"
            sampler2D _MainTex, _UiTex;
            float4 f(v2f_img i) : SV_Target { float4 c = tex2D(_MainTex, i.uv), u = tex2D(_UiTex, i.uv); return float4(c.rgb * (1 - u.a) + u.rgb, 1); }
            ENDHLSL
        }
    }
}
