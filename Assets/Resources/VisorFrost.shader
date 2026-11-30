// Frost on the helmet visor (Player/VisorIce.cs), drawn by a full-screen RawImage of the visor overlay.
// _MainTex: the frost (colour + opacity). _Maps: R = growth order (0 grows first: the rim, or the mouth for the
// breath frost), G = thaw order (0 melts first). _Frost (0..1) is how far the frost has grown, _Melt (0..1) how
// far the heated suit has thawed it: ice shows where it has grown and not yet melted; just behind the thaw front
// the glass stays wet for a moment (a faint film).
Shader "MarsBloom/VisorFrost"
{
    Properties
    {
        [PerRendererData] _MainTex ("Frost", 2D) = "white" {}
        _Maps ("Growth (R) / thaw (G)", 2D) = "black" {}
        _Frost ("Frost", Range(0, 1)) = 0
        _Melt ("Melt", Range(0, 1)) = 0
        _Opacity ("Opacity", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            sampler2D _MainTex, _Maps;
            float _Frost, _Melt, _Opacity;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                fixed4 m = tex2D(_Maps, i.uv);
                float grown = saturate((_Frost - m.r) / 0.035);
                float melted = saturate((_Melt - m.g) / 0.05);
                float ice = grown * (1 - melted);
                // wet film just behind the thaw front (where there was ice)
                float wet = grown * melted * saturate(1 - (_Melt - m.g) / 0.18) * step(0.02, c.a);
                float a = c.a * ice;
                float3 rgb = c.rgb;
                float wa = wet * 0.16;
                float outA = a + wa * (1 - a);
                rgb = outA > 0.0001 ? (rgb * a + float3(0.72, 0.8, 0.88) * wa * (1 - a)) / outA : rgb;
                return fixed4(rgb, outA * _Opacity * i.color.a);
            }
            ENDCG
        }
    }
}
