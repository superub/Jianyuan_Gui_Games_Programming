Shader "AshenSpire/Status/SpritePoisonDebuff"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _PoisonColor ("Poison Color", Color) = (0.25,1,0.18,1)
        _SickColor ("Sick Color", Color) = (0.55,0.08,0.8,1)
        _EffectAmount ("Effect Amount", Range(0, 1)) = 1
        _BubbleScale ("Bubble Scale", Range(2, 36)) = 14
        _BubbleSpeed ("Bubble Speed", Range(0, 12)) = 3.5
        _PulseStrength ("Pulse Strength", Range(0, 1)) = 0.45
        _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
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

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ PIXELSNAP_ON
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
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _PoisonColor;
            fixed4 _SickColor;
            fixed4 _RendererColor;
            float _EffectAmount;
            float _BubbleScale;
            float _BubbleSpeed;
            float _PulseStrength;

            float Hash21(float2 value)
            {
                return frac(sin(dot(value, float2(269.5, 183.3))) * 43758.5453);
            }

            v2f vert(appdata_t input)
            {
                v2f output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.texcoord = input.texcoord;
                output.color = input.color * _Color * _RendererColor;

                #ifdef PIXELSNAP_ON
                output.vertex = UnityPixelSnap(output.vertex);
                #endif

                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float2 uv = input.texcoord;
                fixed4 color = tex2D(_MainTex, uv) * input.color;
                float alpha = color.a;

                float2 bubbleCell = floor((uv + float2(0, _Time.y * _BubbleSpeed * 0.05)) * _BubbleScale);
                float bubbleNoise = Hash21(bubbleCell);
                float bubble = step(0.76, bubbleNoise) * (0.5 + 0.5 * sin(_Time.y * _BubbleSpeed + bubbleNoise * 6.2831));
                float pulse = 0.5 + 0.5 * sin(_Time.y * _BubbleSpeed + uv.y * 10);
                float sickMix = saturate(pulse * _PulseStrength + bubble * 0.65);

                fixed3 poisonTint = lerp(_PoisonColor.rgb, _SickColor.rgb, sickMix);
                color.rgb = lerp(color.rgb, color.rgb * 0.58 + poisonTint * (0.65 + bubble * 0.45), _EffectAmount * alpha);
                color.rgb += _PoisonColor.rgb * bubble * _EffectAmount * alpha * 0.25;
                return color;
            }
            ENDCG
        }
    }

    Fallback "Sprites/Default"
}
