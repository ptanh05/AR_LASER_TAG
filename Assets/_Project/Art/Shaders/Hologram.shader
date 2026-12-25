// Hình chiếu và khiên năng lượng: trong suốt ở giữa, sáng ở rìa, có vạch quét chạy dọc.
// Không cần màu đỉnh nên dùng được với cả khối cầu có sẵn của Unity.
Shader "ARLaserTag/Hologram"
{
    Properties
    {
        [MainColor] _Color ("Màu", Color) = (0, 0.9, 1, 1)
        _Fill ("Độ sáng phần giữa", Range(0, 1)) = 0.25
        _RimPower ("Độ gắt của rìa", Range(0.5, 6)) = 2
        _Cover ("Che nền", Range(0, 1)) = 0.55
        _Lines ("Số vạch quét mỗi mét", Range(0, 120)) = 40
        _LineSpeed ("Tốc độ vạch quét", Range(0, 4)) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half _Fill;
            half _RimPower;
            half _Cover;
            float _Lines;
            float _LineSpeed;
        CBUFFER_END
        ENDHLSL

        // Ghi độ sâu trước để không thấy các bộ phận bên trong chồng lên nhau.
        Pass
        {
            Name "Depth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Vert(float3 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
                float height : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(input.positionOS);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.viewWS = GetWorldSpaceViewDir(positionWS);
                // Tính từ tâm vật thể để vạch quét không trượt khi vật thể bay lên xuống.
                o.height = positionWS.y - UNITY_MATRIX_M._m13;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half facing = saturate(dot(normalize(i.normalWS), (half3)normalize(i.viewWS)));
                half rim = pow(1 - facing, _RimPower);
                half scan = smoothstep(0.35, 0.65, abs(frac(i.height * _Lines - _Time.y * _LineSpeed * 4) - 0.5) * 2);
                half amount = saturate((_Fill + rim) * lerp(0.55, 1, scan)) * _Color.a;
                half3 color = lerp(_Color.rgb, half3(1, 1, 1), rim * rim * 0.5);
                return half4(color * amount, amount * _Cover);
            }
            ENDHLSL
        }
    }
}
