Shader "Hidden/Fullscreen/CRT_Scanlines_URP"
{
    Properties
    {
        _LineCount ("Lines per screen height", Float) = 540
        _Thickness ("Line thickness (0-1)", Range(0,1)) = 0.35
        _Intensity ("Darken amount", Range(0,1)) = 0.35
        _Flicker   ("Flicker amount", Range(0,1)) = 0.05
        _Speed     ("Flicker speed (Hz-ish)", Float) = 60
        _Curvature ("Barrel curvature", Range(0,1)) = 0.12
        _Vignette  ("Vignette strength", Range(0,1)) = 0.2
        _ScanJitter("Horizontal jitter", Range(0,2)) = 0.2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "CRTFullScreen"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { uint vertexID : SV_VertexID; };
            struct Varyings {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float2 uvNDC      : TEXCOORD1; // -1..1 for curvature/vignette
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                o.uv         = GetFullScreenTriangleTexCoord(input.vertexID);
                o.uvNDC      = o.uv * 2.0 - 1.0; // -1..1
                return o;
            }

            // Source texture from URP Fullscreen Pass
            TEXTURE2D_X(_BlitTexture);
            SAMPLER(sampler_BlitTexture);

            // URP provides _TimeParameters = (t/20, t, t*2, t*3)
            // Do NOT redeclare it; it's in Core.hlsl already.

            // Params
            float _LineCount, _Thickness, _Intensity, _Flicker, _Speed, _Curvature, _Vignette, _ScanJitter;

            float2 Barrel(float2 uv, float k)
            {
                float r2 = dot(uv, uv);
                return uv * (1.0 + k * r2);
            }

            float4 Frag(Varyings i) : SV_Target
            {
                // Curvature in -1..1 space
                float2 curved = Barrel(i.uvNDC, _Curvature);

                // Soft edge fade to imitate rounded mask
                float edge = max(abs(curved.x), abs(curved.y));
                float edgeMask = smoothstep(1.2, 0.98, edge); // 1 center -> 0 outside

                // Back to 0..1 for sampling
                float2 uv = curved * 0.5 + 0.5;

                // Time
                float t = _TimeParameters.y; // seconds

                // Small horizontal jitter (rolling distortion)
                float jitter = (sin((t * _Speed) + uv.y * 120.0) * 0.5 + 0.5) * _ScanJitter * 0.002;
                float2 uvJ = float2(uv.x + jitter, uv.y);

                // Sample the scene color (use jittered UV for subtle wobble)
                float4 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_BlitTexture, uvJ);

                // Horizontal scanlines
                float y = frac(uv.y * _LineCount);
                float scanMask = step(1.0 - _Thickness, y); // 1 on dark stripe

                // Flicker (tiny global brightness mod)
                float flicker = (sin(t * _Speed * 0.5) * 0.5 + 0.5) * _Flicker;

                // Vignette (radial)
                float2 d = i.uvNDC;
                float vig = 1.0 - _Vignette * saturate(dot(d, d));

                // Darken where scanMask==1
                float dark = saturate(_Intensity + flicker);
                float lineDark = scanMask * dark;

                // Apply multiplicatively
                float3 rgb = col.rgb * (1.0 - lineDark);

                // Edge fade
                rgb *= edgeMask;

                return float4(rgb, col.a);
            }
            ENDHLSL
        }
    }
}
