// A drawn figure: flat parts in one picture. The mask says where the element's colours lie (red, green) and what shines (blue).
Shader "XHeroS/Paper"
{
    Properties
    {
        _MainTex ("Art", 2D) = "white" {}
        _Mask ("Mask", 2D) = "black" {}
        _First ("First colour", Color) = (1,1,1,1)
        _Second ("Second colour", Color) = (1,1,1,1)
        _Shine ("Shine", Float) = 0.5
        _Flash ("Flash", Color) = (1,1,1,0)
        _Dissolve ("Dissolve", Range(0,1)) = 0
        _Edge ("Edge", Color) = (1,1,1,1)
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
            sampler2D _MainTex, _Mask; float4 _MainTex_TexelSize; half4 _First, _Second, _Flash, _Edge; half _Shine, _Dissolve;
            half4 _XHAir;                       // light of the place
            float4 _XHLamp0, _XHLamp1; half4 _XHLampC0, _XHLampC1; // x, y, 1 / range, power
            struct V { float4 at : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };
            V Vert(appdata_base v) { V o; o.at = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.world = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
            half3 Lamp(float3 w, float4 l, half4 c) { half d = saturate(1 - length(w.xy - l.xy) * l.z); return c.rgb * (d * d * l.w); }
            half4 Frag(V i) : SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv); half3 m = tex2D(_Mask, i.uv).rgb;
                c.rgb *= lerp(1, _First.rgb, m.r) * lerp(1, _Second.rgb, m.g);
                half3 lit = c.rgb * lerp(0.80, 1.04, saturate((i.world.y + 3.05) * 0.42)) * lerp(_XHAir.rgb, 1, m.b);
                lit += c.rgb * (Lamp(i.world, _XHLamp0, _XHLampC0) + Lamp(i.world, _XHLamp1, _XHLampC1));
                lit += c.rgb * m.b * _Shine;
                lit = lerp(lit, _Flash.rgb, _Flash.a);
                if (_Dissolve > 0)
                {
                    float2 px = i.world.xy * 9; float n = Noise(px * 0.45) * 0.7 + Noise(px * 1.4) * 0.3 - _Dissolve * 1.08;
                    clip(n); lit = lerp(_Edge.rgb * 1.6, lit, saturate(n * 9));
                }
                return half4(lit * c.a, c.a);
            }
            ENDCG
        }
    }
}
