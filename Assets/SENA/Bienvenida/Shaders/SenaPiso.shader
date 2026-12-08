Shader "SENA/Piso"
{
    Properties
    {
        _CenterColor ("Centro", Color) = (0.1, 0.45, 0.1, 1)
        _HorizonColor ("Borde", Color) = (0, 0.35, 0.22, 1)
        _RingColor ("Anillos", Color) = (1, 1, 1, 0.25)
        _Radius ("Radio", Float) = 8
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CenterColor;
                half4 _HorizonColor;
                half4 _RingColor;
                float _Radius;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            // Ruido leve para que el degradado no se vea en franjas.
            half Grain(float2 pixel)
            {
                return (frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715)))) - 0.5) / 128.0;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float distance = length(input.positionWS.xz);
                half3 color = lerp(_CenterColor.rgb, _HorizonColor.rgb, smoothstep(0.0, 1.0, saturate(distance / _Radius)));
                // Tres anillos concéntricos, a 1,2, 2,4 y 3,6 metros.
                float ring = abs(distance - clamp(round(distance / 1.2), 1.0, 3.0) * 1.2);
                float edge = max(fwidth(distance), 0.001);
                half stroke = 1.0 - smoothstep(0.008, 0.008 + edge * 1.5, ring);
                color = lerp(color, _RingColor.rgb, stroke * _RingColor.a);
                return half4(color + Grain(input.positionCS.xy), 1);
            }
            ENDHLSL
        }
    }
}
