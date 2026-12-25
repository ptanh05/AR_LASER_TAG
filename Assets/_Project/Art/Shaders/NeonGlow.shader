// Tia laser, hạt sáng và vụ nổ. Vừa cộng sáng vừa che bớt nền, vì cộng sáng đơn thuần
// sẽ biến mất khi camera nhìn vào tường trắng.
Shader "ARLaserTag/Neon Glow"
{
    Properties
    {
        [MainTexture] _BaseMap ("Hình dạng (kênh alpha)", 2D) = "white" {}
        _Core ("Lõi trắng", Range(0, 1)) = 0.9
        _Cover ("Che nền", Range(0, 1)) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half _Core;
                half _Cover;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.color = input.color;
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half shape = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a;
                half amount = shape * i.color.a;
                half3 color = lerp(i.color.rgb, half3(1, 1, 1), shape * shape * shape * _Core);
                return half4(color * amount, amount * _Cover);
            }
            ENDHLSL
        }
    }
}
