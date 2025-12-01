Shader "Unlit/LighthouseBeam"
{
    Properties
    {
        [HDR]_BeamColor   ("Beam Color (HDR)", Color) = (1,1,1,8)
        _BaseAlpha        ("Base Alpha", Range(0,1)) = 0.35
        _DepthFade        ("Depth Fade Distance", Float) = 4.0

        // Geometric soft edge & distance taper
        _EdgeSharpness    ("Edge Sharpness", Range(0.5, 8)) = 3.0
        _LengthFadePower  ("Length Fade Power", Range(0, 4)) = 0.0  // 0 = off until controller is active

        // Subtle dust noise
        _NoiseTex         ("Noise Texture (Gray)", 2D) = "white" {}
        _NoiseTiling      ("Noise Tiling", Float) = 0.02
        _NoiseStrength    ("Noise Strength", Range(0,1)) = 0.1
        _NoiseSpeed       ("Noise Scroll Speed", Float) = 0.2

        // Driven by controller (world-space, robust to pivots):
        [HideInInspector]_TipWS          ("Tip (World)", Vector) = (0,0,0,0)
        [HideInInspector]_AxisDirWS      ("Axis Dir (World, norm)", Vector) = (0,0,1,0)
        [HideInInspector]_RadiusPerMeter ("Radius per meter", Float) = 0.1
        [HideInInspector]_ConeLength     ("Cone Length (m)", Float) = 1.0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex   vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            { float4 positionOS:POSITION; float3 normalOS:NORMAL; };

            struct Varyings
            {
                float4 positionCS:SV_POSITION;
                float3 positionWS:TEXCOORD0;
            };

            float4 _BeamColor;
            float  _BaseAlpha, _DepthFade, _EdgeSharpness, _LengthFadePower;

            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            float  _NoiseTiling, _NoiseStrength, _NoiseSpeed;

            float3 _TipWS;
            float3 _AxisDirWS;     // normalized
            float  _RadiusPerMeter;
            float  _ConeLength;

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                float3 ws = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionWS = ws;
                OUT.positionCS = TransformWorldToHClip(ws);
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                // ---- Soft fade into scene geometry (requires URP depth texture) ----
                float depthFade = 1.0;
                #if defined(HAVE_DEPTH_TEXTURE)
                    float2 uvSS = GetNormalizedScreenSpaceUV(IN.positionCS);
                    float raw   = SampleSceneDepth(uvSS);
                    float scene = LinearEyeDepth(raw, _ZBufferParams);
                    float3 vpos = TransformWorldToView(IN.positionWS);
                    float part  = -vpos.z;
                    depthFade   = saturate(max(0, scene - part) / max(_DepthFade, 1e-4));
                #endif

                // ---- World-space beam geometry ----
                float3 d     = IN.positionWS - _TipWS;                     // vector from tip to point
                float  zRel  = dot(d, _AxisDirWS);                         // distance along axis (meters)
                if (zRel <= 0.0) discard;                                  // behind the tip

                float3 proj  = _AxisDirWS * zRel;
                float  r     = length(d - proj);                            // radial distance from axis (meters)
                float  rMax  = max(_RadiusPerMeter * zRel, 1e-5);           // cone radius at this z
                float  edge  = pow(saturate(1.0 - saturate(r / rMax)), _EdgeSharpness);

                // ---- Distance taper along the beam ----
                float  L      = max(_ConeLength, 1e-5);
                float  t      = saturate(zRel / L);                         // 0 at tip, 1 at end
                float  lenFade= (_LengthFadePower > 1e-5) ? pow(saturate(1.0 - t), _LengthFadePower) : 1.0;

                // ---- Subtle moving noise (world-based) ----
                float2 nUV = float2(zRel, IN.positionWS.y) * _NoiseTiling;
                nUV.y += _Time.y * _NoiseSpeed;
                float n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, nUV).r;
                float noise = lerp(1.0, n, _NoiseStrength);

                float alpha = saturate(_BaseAlpha * depthFade * edge * lenFade) * noise;
                float3 rgb  = _BeamColor.rgb * _BeamColor.a * alpha;
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
