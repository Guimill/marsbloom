// The in-game HUD seen on the helmet's visor: the HUD is rendered into a texture, then drawn bulged (like a
// projection on curved glass: magnified in the middle, compressed towards the rim) and semi-transparent.
// Used by Player/HelmetView.cs on a full-screen RawImage of an overlay canvas.
Shader "MarsBloom/HelmetVisor"
{
    Properties
    {
        [PerRendererData] _MainTex ("HUD", 2D) = "black" {}
        _Bulge ("Bulge", Float) = 0.07
        _Opacity ("Opacity", Float) = 0.88
        _Tint ("Glass tint", Color) = (0.85, 0.97, 1, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Bulge, _Opacity;
            float4 _Tint;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 c = i.uv * 2.0 - 1.0;
                float r2 = dot(c, c);
                // barrel mapping that keeps the corners in place: the middle is magnified, the rim compressed
                float2 src = c * (1.0 + _Bulge * r2) / (1.0 + 2.0 * _Bulge);
                float2 uv = src * 0.5 + 0.5;
                // 4 taps half a texel apart (the HUD is rendered at 2x): smooth edges after the curvature
                float2 o = _MainTex_TexelSize.xy * 0.5;
                float4 hud = 0.25 * (tex2D(_MainTex, uv + float2(-o.x, -o.y)) + tex2D(_MainTex, uv + float2(o.x, -o.y))
                                   + tex2D(_MainTex, uv + float2(-o.x, o.y)) + tex2D(_MainTex, uv + float2(o.x, o.y)));
                // the UI was blended over a transparent clear: colour is premultiplied, alpha squared
                float a = sqrt(saturate(hud.a));
                float edge = 1.0 - 0.35 * smoothstep(0.82, 1.0, max(abs(c.x), abs(c.y)));
                float k = _Opacity * edge * i.color.a;
                return float4(hud.rgb * _Tint.rgb * k, a * k);
            }
            ENDCG
        }
    }
}
