Shader "Universal Render Pipeline/Unlit Additive No Fog Glow"
{
    Properties
    {
        [HDR]_BaseColor ("Base Color (HDR)", Color) = (1, 0, 0, 1)
        _Intensity      ("Intensity", Float) = 12.0
        _EdgePower      ("Center Falloff Power", Range(0.0, 8.0)) = 3.0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        LOD 100

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex   vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float  _Intensity;
            float  _EdgePower;
            CBUFFER_END

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 ws = TransformObjectToWorld(IN.positionOS);
                OUT.positionWS = ws;
                OUT.normalWS   = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(ws);
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                // NO FOG on purpose.

                // Center-bright falloff using N·V (perfect for a glowing sphere)
                float3 V   = normalize(_WorldSpaceCameraPos - IN.positionWS);
                float  ndv = saturate(dot(normalize(IN.normalWS), V));    // 1 at center, 0 at rim
                float  center = (_EdgePower <= 1e-4) ? ndv : pow(ndv, _EdgePower);

                float3 rgb = _BaseColor.rgb * _Intensity * center;
                return half4(rgb, 0);   // additive, alpha not used
            }
            ENDHLSL
        }
    }
}
