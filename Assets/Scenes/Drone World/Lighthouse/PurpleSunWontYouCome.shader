Shader "URP/UnlitAdditive_NoFogGlow"
{
    Properties
    {
        [HDR]_Color   ("Color (HDR)", Color) = (1,0,0,1)
        _Intensity    ("Intensity", Float) = 10.0      // push bloom with HDR RT
        _EdgePower    ("Center Falloff Power", Range(0.0,8.0)) = 3.0  // higher = tighter hot core
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 100

        Pass
        {
            Name "Forward"
            Blend One One           // additive glow
            ZWrite Off
            ZTest LEqual
            Cull Back               // front faces only (sphere is closed)

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex   vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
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

            float4 _Color;
            float  _Intensity;
            float  _EdgePower;

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 ws = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionWS = ws;
                OUT.normalWS   = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(ws);
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                // No fog applied on purpose.

                // Center-bright falloff using N·V (looks great on a sphere “dot”)
                float3 V = normalize(_WorldSpaceCameraPos - IN.positionWS);
                float  ndv = saturate(dot(normalize(IN.normalWS), V));   // 1 at center, 0 at rim
                float  center = (_EdgePower <= 1e-4) ? ndv : pow(ndv, _EdgePower);

                float3 rgb = _Color.rgb * _Intensity * center;

                // Additive: alpha is irrelevant, but return something valid
                return half4(rgb, 0);
            }
            ENDCG
        }
    }
}
