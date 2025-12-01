Shader "Custom/SimpleWaterURP_Fog_Opacity"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.1, 0.6, 0.8, 0.6)
        _Opacity   ("Opacity", Range(0,1)) = 0.9

        _Amp1 ("Wave Amplitude 1", Float) = 0.1
        _Freq1 ("Wave Frequency 1", Float) = 1.0
        _Speed1("Wave Speed 1", Float) = 1.0

        _Amp2 ("Wave Amplitude 2", Float) = 0.05
        _Freq2 ("Wave Frequency 2", Float) = 2.0
        _Speed2("Wave Speed 2", Float) = 1.3
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "Queue"="Transparent"
            "RenderType"="Transparent"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings   { float4 positionHCS : SV_POSITION; float  fogFactor : TEXCOORD0; };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float  _Opacity;
                float  _Amp1, _Freq1, _Speed1;
                float  _Amp2, _Freq2, _Speed2;
            CBUFFER_END

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                float3 pos = IN.positionOS.xyz;

                float t = _Time.y;
                float wave1 = sin(pos.x * _Freq1 + t * _Speed1) * _Amp1;
                float wave2 = sin(pos.z * _Freq2 + t * _Speed2) * _Amp2;
                pos.y += wave1 + wave2;

                float4 clipPos = TransformObjectToHClip(pos);
                OUT.positionHCS = clipPos;
                OUT.fogFactor = ComputeFogFactor(clipPos.z);
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                half4 col = _BaseColor;
                col.rgb = MixFog(col.rgb, IN.fogFactor);
                col.a = saturate(_Opacity);   // << control transparency here
                return col;
            }
            ENDHLSL
        }
    }
}
