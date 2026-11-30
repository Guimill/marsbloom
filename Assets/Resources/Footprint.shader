// Boot prints in the regolith (Player/Footprints.cs): the sole's alpha darkens the ground by multiplying it
// (so the prints follow the light, day and night), drawn slightly in front of the terrain (depth offset: the
// rendered terrain is a simplified mesh that can stand a few centimetres above the collider the prints sit on).
Shader "MarsBloom/Footprint"
{
    Properties
    {
        _MainTex ("Sole (alpha)", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent-20" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest LEqual
        Offset -4, -60
        Blend DstColor Zero

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            sampler2D _MainTex;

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
                float a = tex2D(_MainTex, i.uv).a * i.color.a;
                return fixed4(lerp(float3(1, 1, 1), i.color.rgb, a), 1);
            }
            ENDCG
        }
    }
}
