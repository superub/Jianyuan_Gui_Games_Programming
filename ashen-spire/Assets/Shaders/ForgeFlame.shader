Shader "AshenSpire/Environment/ForgeFlame"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _CoreColor ("Core Color", Color) = (1,0.92,0.38,1)
        _FlameColor ("Flame Color", Color) = (1,0.36,0.04,1)
        _SmokeColor ("Smoke Color", Color) = (0.22,0.08,0.04,0.45)
        _Intensity ("Intensity", Range(0, 3)) = 1.35
        _FlickerSpeed ("Flicker Speed", Range(0, 16)) = 7
        _NoiseScale ("Noise Scale", Range(1, 30)) = 11
        _Wobble ("Heat Wobble", Range(0, 0.08)) = 0.025
        _Softness ("Edge Softness", Range(0.01, 0.6)) = 0.18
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
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _CoreColor;
            fixed4 _FlameColor;
            fixed4 _SmokeColor;
            fixed4 _RendererColor;
            float _Intensity;
            float _FlickerSpeed;
            float _NoiseScale;
            float _Wobble;
            float _Softness;

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            v2f vert(appdata_t input)
            {
                v2f output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord;
                output.color = input.color * _Color * _RendererColor;

                #ifdef PIXELSNAP_ON
                output.vertex = UnityPixelSnap(output.vertex);
                #endif

                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float2 uv = input.uv;
                fixed4 sprite = tex2D(_MainTex, uv) * input.color;
                float time = _Time.y * _FlickerSpeed;
                float vertical = saturate(uv.y);
                float center = abs(uv.x - 0.5) * 2.0;

                float n1 = noise(float2(uv.x * _NoiseScale + sin(time * 0.21), uv.y * _NoiseScale - time));
                float n2 = noise(float2(uv.x * _NoiseScale * 1.7 - time * 0.17, uv.y * _NoiseScale * 0.75 - time * 1.35));
                float flicker = saturate(n1 * 0.62 + n2 * 0.38);

                float sway = sin(time * 0.55 + uv.y * 7.0) * _Wobble * (0.25 + vertical);
                float flameWidth = lerp(0.82, 0.16, vertical);
                float flameMask = 1.0 - smoothstep(flameWidth - _Softness, flameWidth + _Softness, center + sway);
                float taper = smoothstep(0.02, 0.2, vertical) * (1.0 - smoothstep(0.78 + flicker * 0.16, 1.0, vertical));
                float flame = saturate(flameMask * taper * (0.6 + flicker * 0.75));

                float coreWidth = lerp(0.34, 0.05, vertical);
                float core = (1.0 - smoothstep(coreWidth, coreWidth + _Softness, center - sway * 0.35)) * taper;
                core *= smoothstep(0.06, 0.28, vertical) * (1.0 - smoothstep(0.62, 0.9, vertical));

                float smoke = smoothstep(0.45, 1.0, vertical) * smoothstep(0.18, 0.88, flicker) * flameMask * 0.45;
                fixed3 color = lerp(_FlameColor.rgb, _CoreColor.rgb, saturate(core * 1.4));
                color = lerp(color, _SmokeColor.rgb, smoke);
                color *= _Intensity;

                float alpha = saturate((flame + core * 0.65 + smoke * _SmokeColor.a) * sprite.a);
                return fixed4(color, alpha * input.color.a);
            }
            ENDCG
        }
    }

    Fallback "Sprites/Default"
}
