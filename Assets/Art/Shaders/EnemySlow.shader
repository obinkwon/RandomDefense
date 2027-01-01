// 느려진 적: 명암과 검은 외곽선은 그대로 두고 몸 색만 하늘색으로 바꾼다.
// 색을 곱하기만 하면 초록 적은 어두운 초록이 되므로, 밝기만 남긴 뒤 하늘색을 입혀 원래 색과 섞는다.
// 미리보기(Design/Preview)의 SVG 필터 slow-tint와 같은 계산이다. 값을 바꾸면 같이 바꾼다.
// URP 기본 스프라이트 셰이더와 같은 틀 (UnitOutline과 같음). 옛 UnitySprites.cginc로 쓰면 SRP Batcher와 맞지 않아, 겹친 적끼리 그림이 바뀌어 나올 수 있다.
Shader "RandomDefense/EnemySlow"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        _SlowColor ("Slow Color", Color) = (0.561,0.867,0.961,1)
        _SlowAmount ("Slow Amount", Range(0,1)) = 0.85
        _SlowBrightness ("Slow Brightness", Range(1,2)) = 1.6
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

            #pragma vertex SlowVert
            #pragma fragment SlowFrag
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
                half4 _SlowColor;
                half _SlowAmount;
                half _SlowBrightness;
            CBUFFER_END

            Varyings SlowVert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 SlowFrag(Varyings input) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                half light = dot(c.rgb, half3(0.2126, 0.7152, 0.0722));
                c.rgb = saturate(lerp(c.rgb, light * _SlowBrightness * _SlowColor.rgb, _SlowAmount));
                return c;
            }
            ENDHLSL
        }
    }
}
