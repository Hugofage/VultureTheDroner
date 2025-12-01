Shader "Custom/FadingCylinder_DoubleSided_Fog"
{
    Properties
    {
        _Color      ("Color (RGBA)", Color) = (1,1,0,1)
        _FadeHeight ("Fade Height",  Float) = 2.0
        _BottomBias ("Bottom Offset", Float) = 0.0
        _HardTop    ("Hard Top Cut (0/1)", Float) = 0.0
        _Cutoff     ("Alpha Cutoff", Range(0,1)) = 0.02
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 100

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off     // two-sided

        Pass
        {
            CGPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma multi_compile_fog     // enable Unity fog keywords
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos      : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                UNITY_FOG_COORDS(1)       // fog interpolator
            };

            float4 _Color;
            float  _FadeHeight;
            float  _BottomBias;
            float  _HardTop;
            float  _Cutoff;

            float3 GetObjectWorldOrigin()
            {
                return float3(unity_ObjectToWorld._m03,
                              unity_ObjectToWorld._m13,
                              unity_ObjectToWorld._m23);
            }
            float3 GetObjectWorldUp()
            {
                float3 up = float3(unity_ObjectToWorld._m01,
                                   unity_ObjectToWorld._m11,
                                   unity_ObjectToWorld._m21);
                return normalize(up);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o,o.pos);   // pass fog data
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 originWS = GetObjectWorldOrigin();
                float3 upWS     = GetObjectWorldUp();

                float height = dot(i.worldPos - originWS, upWS);
                float h = height - _BottomBias;
                float fade = 1.0 - saturate(h / max(_FadeHeight, 1e-5));

                if (_HardTop > 0.5)
                {
                    clip(fade - _Cutoff);
                }

                fixed4 col = float4(_Color.rgb, _Color.a * fade);

                UNITY_APPLY_FOG(i.fogCoord, col); // apply scene fog
                return col;
            }
            ENDCG
        }
    }
}
