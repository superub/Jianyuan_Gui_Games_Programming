Shader "AshenSpire/Status/SpriteShockDebuff"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _ArcColor ("Arc Color", Color) = (0.35,0.85,1,1)
        _CoreColor ("Core Color", Color) = (1,1,0.55,1)
        _EffectAmount ("Effect Amount", Range(0, 1)) = 1
        _ArcDensity ("Arc Density", Range(4, 40)) = 18
        _ArcSpeed ("Arc Speed", Range(0, 24)) = 12
        _FlashStrength ("Flash Strength", Range(0, 2)) = 0.8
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
            fixed4 _ArcColor;
            fixed4 _CoreColor;
            fixed4 _RendererColor;
            float _EffectAmount;
            float _ArcDensity;
            float _ArcSpeed;
            float _FlashStrength;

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

                float diagonalA = sin((uv.x + uv.y) * _ArcDensity + _Time.y * _ArcSpeed);
                float diagonalB = sin((uv.x - uv.y) * _ArcDensity * 1.35 - _Time.y * _ArcSpeed * 1.2);
                float arc = step(0.9, saturate(0.5 + 0.5 * diagonalA)) + step(0.92, saturate(0.5 + 0.5 * diagonalB));
                float flash = pow(saturate(0.5 + 0.5 * sin(_Time.y * _ArcSpeed * 0.85)), 5) * _FlashStrength;

                fixed3 electric = lerp(_ArcColor.rgb, _CoreColor.rgb, saturate(arc));
                color.rgb = lerp(color.rgb, color.rgb * 0.75 + electric * (arc * 0.8 + flash * 0.35), _EffectAmount * alpha);
                color.rgb += electric * arc * _EffectAmount * alpha * 0.35;
                return color;
            }
            ENDCG
        }
    }

    Fallback "Sprites/Default"
}
