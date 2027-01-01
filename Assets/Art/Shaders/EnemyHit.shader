// 맞은 적: 검은 외곽선은 그대로 두고 몸만 잠깐 빨갛게 번쩍인다. 시간과 간격은 Enemy.cs가 정한다.
// 밝기가 0에 가까운 칸(외곽선)은 섞지 않는다.
// 미리보기(Design/Preview/enemy-hit-motion.html)의 SVG 필터 hit-flash와 같은 계산이다. 값을 바꾸면 같이 바꾼다.
// URP 기본 스프라이트 셰이더와 같은 틀 (UnitOutline과 같음). 옛 UnitySprites.cginc로 쓰면 SRP Batcher와 맞지 않아, 겹친 적끼리 그림이 바뀌어 나올 수 있다.
Shader "RandomDefense/EnemyHit"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        _HitColor ("Hit Color", Color) = (1,0.4,0.333,1)
        _HitAmount ("Hit Amount", Range(0,1)) = 0.85
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex HitVert
            #pragma fragment HitFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _HitColor;
                half _HitAmount;
            CBUFFER_END

            Varyings HitVert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 HitFrag(Varyings input) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                half body = saturate(dot(c.rgb, half3(0.2126, 0.7152, 0.0722)) * 40);
                c.rgb = lerp(c.rgb, _HitColor.rgb, _HitAmount * body);
                return c;
            }
            ENDHLSL
        }
    }
}
