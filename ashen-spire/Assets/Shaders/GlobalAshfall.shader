Shader "AshenSpire/Particles/GlobalAshfall"
{
    Properties
    {
        _Tint ("Ash Tint", Color) = (0.78, 0.76, 0.70, 0.55)
        _EdgeSoftness ("Edge Softness", Range(0.01, 0.5)) = 0.18
        _FlickerStrength ("Flicker Strength", Range(0, 0.8)) = 0.22
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float3 worldPosition : TEXCOORD1;
            };

            fixed4 _Tint;
            float _EdgeSoftness;
            float _FlickerStrength;

            float Hash(float2 value)
            {
                return frac(sin(dot(value, float2(127.1, 311.7))) * 43758.5453);
            }

            v2f vert(appdata_t input)
            {
                v2f output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.texcoord = input.texcoord;
                output.color = input.color * _Tint;
                output.worldPosition = mul(unity_ObjectToWorld, input.vertex).xyz;
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float2 centeredUv = input.texcoord * 2.0 - 1.0;
                float distanceFromCenter = length(centeredUv);
                float softDisc = 1.0 - smoothstep(1.0 - _EdgeSoftness, 1.0, distanceFromCenter);
                float innerDust = smoothstep(1.0, 0.1, distanceFromCenter);
                float grain = Hash(floor((input.worldPosition.xy + _Time.yy * float2(0.37, 0.91)) * 18.0));
                float flicker = lerp(1.0 - _FlickerStrength, 1.0 + _FlickerStrength, grain);

                fixed4 color = input.color;
                color.rgb *= lerp(0.72, 1.18, innerDust);
                color.a *= saturate(softDisc * flicker);
                return color;
            }
            ENDCG
        }
    }

    Fallback "Particles/Standard Unlit"
}
