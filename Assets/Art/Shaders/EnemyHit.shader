// 맞은 적: 검은 외곽선은 그대로 두고 몸만 잠깐 빨갛게 번쩍인다. 시간과 간격은 Enemy.cs가 정한다.
// 밝기가 0에 가까운 칸(외곽선)은 섞지 않는다.
// 미리보기(Design/Preview/enemy-hit-motion.html)의 SVG 필터 hit-flash와 같은 계산이다. 값을 바꾸면 같이 바꾼다.
Shader "RandomDefense/EnemyHit"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _HitColor ("Hit Color", Color) = (1,0.4,0.333,1)
        _HitAmount ("Hit Amount", Range(0,1)) = 0.85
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
            #pragma fragment HitFrag
            #pragma target 2.0
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ PIXELSNAP_ON
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            fixed4 _HitColor;
            half _HitAmount;

            fixed4 HitFrag(v2f IN) : SV_Target
            {
                half4 c = SampleSpriteTexture(IN.texcoord) * IN.color;
                half body = saturate(dot(c.rgb, half3(0.2126, 0.7152, 0.0722)) * 40);
                c.rgb = lerp(c.rgb, _HitColor.rgb, _HitAmount * body);
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
