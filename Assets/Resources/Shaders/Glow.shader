// Fire, light and magic as flat painted shapes: they shine, but also cover what lies behind, so layers never burn out to white.
Shader "XHeroS/Glow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 8
        _Boost ("Boost", Float) = 1
        _Cover ("Cover", Range(0,1)) = 0.66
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
            float _Boost, _Cover;
            half4 Frag(v2f IN) : SV_Target
            {
                half4 c = SampleSpriteTexture(IN.texcoord) * IN.color;
                c.rgb *= c.a * _Boost; c.a *= _Cover;
                return c;
            }
            ENDCG
        }
    }
}
