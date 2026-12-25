// Vật liệu chung của mọi mô hình. Không dùng texture: màu và bóng tiếp xúc nằm trong màu đỉnh,
// độ sáng và độ kim loại nằm trong UV0 (xem Tools/blender/neon_kit.py).
// Ánh sáng tính theo hướng nhìn, nên mô hình rõ khối ở mọi góc mà không cần đèn trong scene.
Shader "ARLaserTag/Neon Model"
{
    Properties
    {
        _Glow ("Độ sáng phần phát sáng", Range(0, 2)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half _Glow;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                half3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
                half2 surface : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(input.positionOS);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = (half3)TransformObjectToWorldNormal(input.normalOS);
                o.viewWS = GetWorldSpaceViewDir(positionWS);
                // Màu đỉnh lưu theo mã màu sRGB.
                o.color = half4(SRGBToLinear(input.color.rgb), input.color.a);
                o.surface = (half2)input.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 normal = normalize(i.normalWS);
                half3 view = (half3)normalize(i.viewWS);
                half3 right = (half3)UNITY_MATRIX_V[0].xyz;
                half3 up = (half3)UNITY_MATRIX_V[1].xyz;
                half emission = i.surface.x;
                half metal = i.surface.y;
                half shade = i.color.a;
                half3 albedo = i.color.rgb;

                half3 key = normalize(view + up * 0.9h - right * 0.5h);
                half3 light = 0.95h * saturate(dot(normal, key))
                    + lerp(half3(0.16h, 0.17h, 0.24h), half3(0.42h, 0.46h, 0.55h), normal.y * 0.5h + 0.5h);

                // Phòng chụp giả lập: trần sáng, một dải đèn lạnh bên trái và một dải tím bên phải.
                half3 bounce = reflect(-view, normal);
                half side = dot(bounce, right);
                half3 studio = lerp(half3(0.03h, 0.035h, 0.06h), half3(0.62h, 0.72h, 0.9h), smoothstep(-0.1h, 1.0h, bounce.y));
                studio += half3(0.35h, 0.8h, 1.0h) * smoothstep(0.55h, 0.8h, -side) * 0.7h;
                studio += half3(0.55h, 0.3h, 1.0h) * smoothstep(0.55h, 0.8h, side) * 0.6h;
                half rim = Pow4(1.0h - saturate(dot(normal, view)));
                half3 mirror = lerp(half3(0.04h, 0.04h, 0.04h), saturate(albedo * 1.6h + 0.12h), metal) + rim * 0.35h;

                half3 color = albedo * light * (1.0h - 0.55h * metal) + studio * mirror;
                color *= lerp(shade * shade, 1.0h, emission);
                color = lerp(color, albedo * _Glow, emission);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Vert(float3 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS);
            }

            half4 Frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
