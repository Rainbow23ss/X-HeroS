// Sprite with a flash colour (hits, frozen) and a dissolve (death).
Shader "XHeroS/Unit"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 8
        _Flash ("Flash", Color) = (1,1,1,0)
        _Dissolve ("Dissolve", Range(0,1)) = 0
        _Edge ("Edge", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off ZTest [_ZTest]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment Frag
            #pragma target 2.0
            #include "UnitySprites.cginc"
            fixed4 _Flash, _Edge; float _Dissolve; float4 _MainTex_TexelSize;
            float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            fixed4 Frag(v2f IN) : SV_Target
            {
                fixed4 c = SampleSpriteTexture(IN.texcoord) * IN.color;
                c.rgb = lerp(c.rgb, _Flash.rgb, _Flash.a);
                if (_Dissolve > 0)
                {
                    float2 px = IN.texcoord * _MainTex_TexelSize.zw;
                    float n = Noise(px / 26) * 0.7 + Noise(px / 9) * 0.3 - _Dissolve * 1.08;
                    clip(n);
                    c.rgb = lerp(_Edge.rgb, c.rgb, saturate(n * 9));
                }
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
