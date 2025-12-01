Shader "Hidden/URP/FullscreenDistort"
{
    Properties
    {
        _DistortAmount("Distort Amount", Range(0,0.05)) = 0.02
        _NoiseScale("Noise Scale", Range(0, 10)) = 3
        _Speed("Speed", Range(0, 5)) = 1
        [Toggle] _FlipY("Flip Y", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "FullscreenDistort"
            ZTest Always ZWrite Off Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D_X(_BlitTexture);
            SAMPLER(sampler_BlitTexture);

            float4 _BlitScaleBias; // xy = scale, zw = bias
            float _DistortAmount, _NoiseScale, _Speed, _FlipY;

            struct Attributes { uint vertexID : SV_VertexID; };
            struct Varyings   { float4 positionHCS : SV_Position; float2 uv02 : TEXCOORD0; };

            Varyings Vert (Attributes v)
            {
                Varyings o;
                // Full-screen triangle in 0..2 UV space
                float2 uv02 = float2((v.vertexID << 1) & 2, v.vertexID & 2); // (0,0),(2,0),(0,2)
                o.positionHCS = float4(uv02 * 2.0 - 1.0, 0.0, 1.0);
                o.uv02 = uv02;
                return o;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            inline float2 ApplyScaleBias02(float2 uv02)
            {
                float2 uv = uv02 * _BlitScaleBias.xy + _BlitScaleBias.zw; // apply URP scale/bias
                if (_FlipY > 0.5) uv.y = 1.0 - uv.y;                       // optional Y flip
                return uv;
            }

            half4 Frag (Varyings i) : SV_Target
            {
                // Work in 0..1 for the distortion math
                float2 uv = i.uv02 * 0.5;

                // Animated distortion
                float2 nUV = uv * _NoiseScale + float2(_Time.y * _Speed, 0);
                float n = hash21(nUV) * 2 - 1;
                float2 offset = float2(0, sin(uv.x * 50 + _Time.y * 4) * 0.003) + n * _DistortAmount;

                // Convert back to 0..2, then apply scale/bias (+ optional flip)
                float2 sampleUV  = ApplyScaleBias02((uv + offset) * 2.0);
                float2 sampleUVr = ApplyScaleBias02((uv + offset + float2( 0.001, 0)) * 2.0);
                float2 sampleUVb = ApplyScaleBias02((uv + offset + float2(-0.001, 0)) * 2.0);

                float3 baseCol = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_BlitTexture, sampleUV).rgb;
                float  r       = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_BlitTexture, sampleUVr).r;
                float  b       = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_BlitTexture, sampleUVb).b;

                return half4(r, baseCol.g, b, 1);
            }
            ENDHLSL
        }
    }
}
