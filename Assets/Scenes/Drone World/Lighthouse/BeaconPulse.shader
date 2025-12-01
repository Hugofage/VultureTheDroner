Shader "Unlit/BeaconPulse"
{
    Properties
    {
        [HDR]_Color     ("Beacon Color (HDR)", Color) = (1,0,0,12) // bright red
        _BaseAlpha      ("Base Alpha", Range(0,1)) = 0.7            // higher so it reads
        _EdgePower      ("Soft Edge Power", Range(0.5,8)) = 3.0

        // Occlusion / Fade
        _DepthFade      ("Depth Fade Dist (m)", Float) = 2.0
        _Occlude        ("Hard Occlusion (0/1)", Float) = 1.0
        _OcclusionBias  ("Occlusion Bias (m)", Float) = 0.01

        // Pulse (whole radius expands; a bit of intensity too)
        _PulseSpeedHz   ("Pulse Speed (Hz)", Float) = 1.0
        _PulseCurve     ("Pulse Curve", Range(0.5,4)) = 1.6
        _RadiusPulseMinMul    ("Radius Pulse Min ×", Float) = 0.85
        _RadiusPulseMaxMul    ("Radius Pulse Max ×", Float) = 1.45
        _IntensityPulseMinMul ("Intensity Pulse Min ×", Float) = 1.0
        _IntensityPulseMaxMul ("Intensity Pulse Max ×", Float) = 1.25

        // Driven by script (world sizing + pixel stability)
        [HideInInspector]_CenterWS          ("Center (World)", Vector) = (0,0,0,0)
        [HideInInspector]_OuterRadiusMeters ("Base Outer Radius (m)", Float) = 3.0
        [HideInInspector]_MinPixelRadiusPx  ("Min Pixel Radius (px)", Float) = 2.0
        [HideInInspector]_ViewMppSlope      ("Meters/Pixel per Meter", Float) = 0.001
        [HideInInspector]_EnergyComp        ("Energy Compensation (0/1)", Float) = 1.0
        [HideInInspector]_QuantizeOn        ("Quantize On (0/1)", Float) = 1.0
        [HideInInspector]_QuantizeStepPx    ("Quantize Step (px)", Float) = 1.0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 100

        Pass
        {
            Name "Forward"
            Blend One One
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex   vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings   { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            float4 _Color;
            float  _BaseAlpha, _EdgePower;
            float  _DepthFade, _Occlude, _OcclusionBias;

            float  _PulseSpeedHz, _PulseCurve;
            float  _RadiusPulseMinMul, _RadiusPulseMaxMul;
            float  _IntensityPulseMinMul, _IntensityPulseMaxMul;

            float3 _CenterWS;
            float  _OuterRadiusMeters;

            float  _MinPixelRadiusPx, _ViewMppSlope, _EnergyComp;
            float  _QuantizeOn, _QuantizeStepPx;

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                float3 ws = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionWS = ws;
                OUT.positionCS = TransformWorldToHClip(ws);
                return OUT;
            }

            float Pulse01(float t, float hz, float curve)
            {
                float s = 0.5 + 0.5 * sin(6.2831853 * hz * t);
                return pow(s, curve); // 0..1
            }

            half4 frag (Varyings IN) : SV_Target
            {
                // View-space depth at this pixel
                float3 vpos = TransformWorldToView(IN.positionWS);
                float  part = -vpos.z; // meters from camera

                // Sample scene depth (URP depth texture)
                float depthFade = 1.0;
                #if defined(HAVE_DEPTH_TEXTURE)
                    float2 uvSS = GetNormalizedScreenSpaceUV(IN.positionCS);
                    float raw   = SampleSceneDepth(uvSS);
                    float scene = LinearEyeDepth(raw, _ZBufferParams);

                    // hard occlusion if behind geometry
                    if (_Occlude > 0.5 && part - scene > _OcclusionBias) discard;

                    // soft fade into geometry
                    depthFade = saturate(max(0, scene - part) / max(_DepthFade, 1e-4));
                #endif

                // Pulse
                float p01          = Pulse01(_Time.y, _PulseSpeedHz, _PulseCurve);
                float radiusMul    = lerp(_RadiusPulseMinMul,    _RadiusPulseMaxMul,    p01);
                float intensityMul = lerp(_IntensityPulseMinMul, _IntensityPulseMaxMul, p01);

                // World radial distance in camera-facing plane
                float3 toCam   = normalize(_WorldSpaceCameraPos - _CenterWS);
                float3 d       = IN.positionWS - _CenterWS;
                float  rMeters = length(d - toCam * dot(d, toCam));

                // Nominal outer radius (with pulse)
                float rNominal = max(1e-5, _OuterRadiusMeters) * max(0.001, radiusMul);

                // Pixel-stability floor (prevent sub-pixel flicker on low-res RT)
                float  metersPerPixel = _ViewMppSlope * part; // part = view depth
                float  rMin = _MinPixelRadiusPx * metersPerPixel;

                if (_QuantizeOn > 0.5)
                {
                    float stepM = max(0.25, _QuantizeStepPx) * metersPerPixel;
                    rMin = ceil(rMin / stepM) * stepM; // snap up to pixel steps
                }

                float  rOuter = max(rNominal, rMin);

                // Soft circular falloff
                float edge = pow(saturate(1.0 - saturate(rMeters / rOuter)), _EdgePower);

                // Energy comp: if pixel-floor widened it, dim proportionally
                float comp = (_EnergyComp > 0.5) ? saturate(rNominal / rOuter) : 1.0;

                float alpha = saturate(_BaseAlpha * depthFade * edge);
                float3 rgb  = _Color.rgb * _Color.a * alpha * comp * intensityMul;

                return half4(rgb, alpha);
            }
            ENDCG
        }
    }
}
