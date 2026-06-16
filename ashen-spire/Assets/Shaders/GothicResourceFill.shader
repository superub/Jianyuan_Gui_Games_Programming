Shader "AshenSpire/UI/GothicResourceFill"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Top Color", Color) = (1, 0.12, 0.18, 1)
        _SecondColor ("Bottom Color", Color) = (0.35, 0.02, 0.05, 1)
        _GlowColor ("Glow Color", Color) = (1, 0.2, 0.45, 1)
        _SegmentCount ("Segment Count", Float) = 24
        _SegmentWidth ("Segment Line Width", Range(0.002, 0.08)) = 0.018
        _ShineStrength ("Shine Strength", Range(0, 2)) = 0.65
        _ShineSpeed ("Shine Speed", Float) = 0.55
        _PulseStrength ("Pulse Strength", Range(0, 1)) = 0.12

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _SecondColor;
            fixed4 _GlowColor;
            float4 _ClipRect;
            float _SegmentCount;
            float _SegmentWidth;
            float _ShineStrength;
            float _ShineSpeed;
            float _PulseStrength;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(o.worldPosition);
                o.uv = v.texcoord;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);

                float vertical = saturate(i.uv.y);
                fixed4 baseColor = lerp(_SecondColor, _Color, vertical);

                float edgeGlow = smoothstep(0.0, 0.12, i.uv.y) * (1.0 - smoothstep(0.88, 1.0, i.uv.y));
                float topHighlight = smoothstep(0.48, 1.0, i.uv.y) * 0.24;
                float bottomShade = (1.0 - smoothstep(0.05, 0.55, i.uv.y)) * 0.32;

                float segmentPosition = frac(i.uv.x * max(1.0, _SegmentCount));
                float segmentLine = 1.0 - smoothstep(_SegmentWidth, _SegmentWidth * 2.2, min(segmentPosition, 1.0 - segmentPosition));

                float shineCenter = frac(_Time.y * _ShineSpeed);
                float shine = 1.0 - smoothstep(0.0, 0.18, abs(i.uv.x - shineCenter));
                shine *= smoothstep(0.18, 0.58, i.uv.y) * (1.0 - smoothstep(0.9, 1.0, i.uv.y));

                float pulse = 1.0 + sin(_Time.y * 3.0) * _PulseStrength;
                fixed4 color = baseColor;
                color.rgb *= (1.0 - bottomShade);
                color.rgb += _GlowColor.rgb * edgeGlow * 0.18 * pulse;
                color.rgb += _GlowColor.rgb * topHighlight;
                color.rgb += _GlowColor.rgb * shine * _ShineStrength;
                color.rgb = lerp(color.rgb, fixed3(0.015, 0.008, 0.012), segmentLine * 0.82);
                color.a *= tex.a * i.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }
}
