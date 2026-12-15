// 느려진 적: 명암과 검은 외곽선은 그대로 두고 몸 색만 하늘색으로 바꾼다.
// 색을 곱하기만 하면 초록 적은 어두운 초록이 되므로, 밝기만 남긴 뒤 하늘색을 입혀 원래 색과 섞는다.
// 미리보기(Design/Preview)의 SVG 필터 slow-tint와 같은 계산이다. 값을 바꾸면 같이 바꾼다.
Shader "RandomDefense/EnemySlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _SlowColor ("Slow Color", Color) = (0.561,0.867,0.961,1)
        _SlowAmount ("Slow Amount", Range(0,1)) = 0.85
        _SlowBrightness ("Slow Brightness", Range(1,2)) = 1.6
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment SlowFrag
            #pragma target 2.0
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ PIXELSNAP_ON
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            fixed4 _SlowColor;
            half _SlowAmount;
            half _SlowBrightness;

            fixed4 SlowFrag(v2f IN) : SV_Target
            {
                half4 c = SampleSpriteTexture(IN.texcoord) * IN.color;
                half light = dot(c.rgb, half3(0.2126, 0.7152, 0.0722));
                c.rgb = saturate(lerp(c.rgb, light * _SlowBrightness * _SlowColor.rgb, _SlowAmount));
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
