Shader "AshenSpire/Status/SpriteFrostDebuff"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FrostColor ("Frost Color", Color) = (0.45,0.9,1,1)
        _DeepFrostColor ("Deep Frost Color", Color) = (0.1,0.35,0.85,1)
        _EffectAmount ("Effect Amount", Range(0, 1)) = 1
        _RimStrength ("Rim Strength", Range(0, 2)) = 0.75
        _CrystalScale ("Crystal Scale", Range(4, 40)) = 18
        _PulseSpeed ("Pulse Speed", Range(0, 12)) = 3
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
            fixed4 _FrostColor;
            fixed4 _DeepFrostColor;
            fixed4 _RendererColor;
            float _EffectAmount;
            float _RimStrength;
            float _CrystalScale;
            float _PulseSpeed;

            float Hash21(float2 value)
            {
                return frac(sin(dot(value, float2(127.1, 311.7))) * 43758.5453);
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

                float pulse = 0.65 + 0.35 * sin(_Time.y * _PulseSpeed);
                float crystal = Hash21(floor((uv + float2(_Time.y * 0.03, -_Time.y * 0.08)) * _CrystalScale));
                crystal = step(0.78, crystal) * pulse;

                float rim = saturate((abs(uv.x - 0.5) + abs(uv.y - 0.5)) * 1.65);
                float frostMask = saturate((crystal * 0.55) + rim * _RimStrength);
                fixed3 coldTint = lerp(_FrostColor.rgb, _DeepFrostColor.rgb, uv.y);
                color.rgb = lerp(color.rgb, color.rgb * 0.62 + coldTint * (0.55 + frostMask), _EffectAmount * alpha);
                color.rgb += _FrostColor.rgb * frostMask * _EffectAmount * alpha * 0.35;
                return color;
            }
            ENDCG
        }
    }

    Fallback "Sprites/Default"
}
