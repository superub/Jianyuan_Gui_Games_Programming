Shader "AshenSpire/Status/SpriteBurnDebuff"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FlameColor ("Flame Color", Color) = (1,0.35,0.05,1)
        _EmberColor ("Ember Color", Color) = (1,0.85,0.15,1)
        _CharColor ("Char Color", Color) = (0.18,0.04,0.02,1)
        _EffectAmount ("Effect Amount", Range(0, 1)) = 1
        _FlickerSpeed ("Flicker Speed", Range(0, 18)) = 8
        _FlameScale ("Flame Scale", Range(2, 30)) = 12
        _HeatWobble ("Heat Wobble", Range(0, 0.04)) = 0.008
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
            fixed4 _FlameColor;
            fixed4 _EmberColor;
            fixed4 _CharColor;
            fixed4 _RendererColor;
            float _EffectAmount;
            float _FlickerSpeed;
            float _FlameScale;
            float _HeatWobble;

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
                float wobble = sin((uv.y * 18 + _Time.y * _FlickerSpeed) + sin(uv.x * 11)) * _HeatWobble * _EffectAmount;
                fixed4 color = tex2D(_MainTex, uv + float2(wobble, 0)) * input.color;
                float alpha = color.a;

                float flameWave = sin((uv.y * _FlameScale) - _Time.y * _FlickerSpeed + sin(uv.x * 16));
                float emberWave = sin((uv.x + uv.y) * _FlameScale * 1.6 + _Time.y * _FlickerSpeed * 1.4);
                float flame = saturate(0.5 + 0.5 * flameWave);
                float ember = step(0.82, saturate(0.5 + 0.5 * emberWave));
                float heat = saturate((1 - uv.y) * 0.75 + flame * 0.45 + ember * 0.25);

                fixed3 heated = lerp(_CharColor.rgb, _FlameColor.rgb, heat);
                heated = lerp(heated, _EmberColor.rgb, ember * 0.55);
                color.rgb = lerp(color.rgb, color.rgb * 0.55 + heated * 0.85, _EffectAmount * alpha);
                color.rgb += _EmberColor.rgb * ember * _EffectAmount * alpha * 0.35;
                return color;
            }
            ENDCG
        }
    }

    Fallback "Sprites/Default"
}
