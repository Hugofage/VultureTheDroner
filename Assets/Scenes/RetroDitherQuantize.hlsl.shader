// File: Assets/Shaders/RetroDitherQuantize.shader
Shader "Hidden/Retro/DitherQuantize"
{
    Properties{
        _StepsRGB("Steps (R,G,B)", Vector) = (8,8,8,0)
        _DitherStrength("Dither Strength", Range(0,1)) = 0.6
    }
    SubShader{
        Tags{ "RenderPipeline"="UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always

        Pass{
            Name "RetroDitherQuantize"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // URP Fullscreen/Blit naming:
            TEXTURE2D(_BlitTexture);
            SAMPLER(sampler_BlitTexture);
            float4 _BlitTexture_TexelSize; // x=1/w, y=1/h, z=w, w=h

            float3 _StepsRGB;
            float _DitherStrength;

            struct Attributes { float4 positionOS: POSITION; float2 uv: TEXCOORD0; };
            struct Varyings  { float4 positionCS: SV_POSITION; float2 uv: TEXCOORD0; };

            Varyings Vert(Attributes v){
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            // 8x8 Bayer matrix in [0,1]
            float bayer8x8(float2 p){
                int2 ip = int2(floor(p)) & 7;
                static const int m[64] = {
                    0,32,8,40,2,34,10,42,
                    48,16,56,24,50,18,58,26,
                    12,44,4,36,14,46,6,38,
                    60,28,52,20,62,30,54,22,
                    3,35,11,43,1,33,9,41,
                    51,19,59,27,49,17,57,25,
                    15,47,7,39,13,45,5,37,
                    63,31,55,23,61,29,53,21
                };
                return m[ip.y*8+ip.x] / 64.0;
            }

            float3 quantize(float3 c, float3 steps){ return round(c * steps) / steps; }

            float4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float3 col = SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv).rgb;

                // Stable pattern in pixel space of the source
                float2 px = uv / _BlitTexture_TexelSize.xy; // = uv * (width,height)
                float d = bayer8x8(px) - 0.5;

                float3 steps = max(_StepsRGB, 1.0.xxx);
                col += d * (_DitherStrength / steps);
                col = saturate(quantize(col, steps));

                return float4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
