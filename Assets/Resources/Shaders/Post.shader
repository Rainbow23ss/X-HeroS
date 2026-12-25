// Soft shine around bright glass and magic, a light tone and darker corners. The interface is drawn afterwards.
Shader "XHeroS/Post"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Bloom; float4 _MainTex_TexelSize; half _Threshold, _Strength, _Vignette;
    half3 Box(float2 uv, float s) { float4 o = _MainTex_TexelSize.xyxy * float4(-s, -s, s, s); return (tex2D(_MainTex, uv + o.xy).rgb + tex2D(_MainTex, uv + o.zy).rgb + tex2D(_MainTex, uv + o.xw).rgb + tex2D(_MainTex, uv + o.zw).rgb) * 0.25; }
    half4 Bright(v2f_img i) : SV_Target { half3 c = min(Box(i.uv, 1), 6); half l = max(c.r, max(c.g, c.b)); return half4(c * max(0, l - _Threshold) / max(l, 0.001), 1); }
    half4 Down(v2f_img i) : SV_Target { return half4(Box(i.uv, 1), 1); }
    half4 Up(v2f_img i) : SV_Target { return half4(Box(i.uv, 0.5), 1); }
    half4 Last(v2f_img i) : SV_Target
    {
        half3 c = tex2D(_MainTex, i.uv).rgb + tex2D(_Bloom, i.uv).rgb * _Strength; half2 d = (i.uv - 0.5) * half2(1.05, 1);
        half v = saturate(dot(d, d) * 2 - 0.12); c = lerp(c, c * half3(0.36, 0.26, 0.52), v * _Vignette);
        c = c / max(1, 0.55 + 0.45 * max(c.r, max(c.g, c.b))); return half4(c, 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Bright
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Down
            ENDCG }
        Pass { Blend One One CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Up
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Last
            ENDCG }
    }
}
