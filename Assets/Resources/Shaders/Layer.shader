// One painted sheet of the scenery. It can drift sideways, sway like cloth or pulse like a lantern.
Shader "XHeroS/Layer"
{
    Properties
    {
        _MainTex ("Art", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Drift ("Drift", Float) = 0
        _Sway ("Sway", Float) = 0
        _Pulse ("Pulse", Float) = 0
        _Add ("Additive", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex; half4 _Color; float _Drift, _Sway, _Pulse, _Add;
            struct V { float4 at : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(appdata_base v) { V o; o.at = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            half4 Frag(V i) : SV_Target
            {
                float2 uv = i.uv; uv.x += _Drift * _Time.y;
                uv.x += _Sway * sin(_Time.y * 0.9 + uv.x * 5) * uv.y * uv.y;
                half4 c = tex2D(_MainTex, uv) * _Color; c.rgb *= c.a;
                c.rgb *= 1 + _Pulse * (sin(_Time.y * 1.3 + i.uv.x * 9) * 0.6 + sin(_Time.y * 7.1 + i.uv.x * 31) * 0.25);
                return half4(c.rgb, c.a * (1 - _Add));
            }
            ENDCG
        }
    }
}
