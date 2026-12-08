Shader "SENA/Domo"
{
    Properties
    {
        _TopColor ("Arriba", Color) = (0, 0.19, 0.3, 1)
        _HorizonColor ("Horizonte", Color) = (0, 0.35, 0.22, 1)
        _BandColor ("Franja", Color) = (0.22, 0.66, 0, 0)
        _Height ("Altura del degradado", Float) = 7
        _BandHeight ("Altura de la franja", Float) = 3.6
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
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BandColor;
                float _Height;
                float _BandHeight;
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
                half t = smoothstep(0.0, 1.0, saturate(input.positionWS.y / _Height));
                half3 color = lerp(_HorizonColor.rgb, _TopColor.rgb, t);
                half band = 1.0 - smoothstep(0.05, 0.07, abs(input.positionWS.y - _BandHeight));
                color = lerp(color, _BandColor.rgb, band * _BandColor.a);
                return half4(color + Grain(input.positionCS.xy), 1);
            }
            ENDHLSL
        }
    }
}
