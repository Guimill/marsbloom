// Equirectangular HDRI skybox that is re-graded into a dusty Martian sky
// (butterscotch day, blue halo around the sun) and blends back to the original
// Earth-like HDRI as the atmosphere is terraformed (_Terraform 0..1).
Shader "MarsBloom/HDRISky"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("HDRI (equirect)", 2D) = "grey" {}
        _Exposure ("Exposure", Float) = 1
        _Rotation ("Rotation", Range(0, 360)) = 0
        _Terraform ("Terraform", Range(0, 1)) = 0
        _MarsZenith ("Mars Zenith", Color) = (0.36, 0.2, 0.13, 1)
        _MarsHorizon ("Mars Horizon", Color) = (0.95, 0.62, 0.4, 1)
        _SunHalo ("Mars Sun Halo", Color) = (0.45, 0.65, 1, 1)
        _GroundColor ("Below Horizon", Color) = (0.5, 0.3, 0.2, 1)
        _SunDir ("Sun Direction", Vector) = (0, 0.5, 0.8, 0)
        _SunSize ("Sun Size", Range(0.9990, 0.99999)) = 0.99975
        _Flash ("Flash Color", Color) = (0, 0, 0, 0)
        _FlashDir ("Flash Direction", Vector) = (0, 0, 1, 0)
        _Night ("Night", Range(0, 1)) = 0
        _Storm ("Storm", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half _Exposure, _Rotation, _Terraform, _SunSize, _Night, _Storm;
            half4 _MarsZenith, _MarsHorizon, _SunHalo, _GroundColor, _Flash;
            float4 _SunDir, _FlashDir;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float2 EquirectUV (float3 d)
            {
                float r = radians(_Rotation);
                float s = sin(r), c = cos(r);
                d.xz = float2(c * d.x - s * d.z, s * d.x + c * d.z);
                return float2(atan2(d.x, d.z) / (2.0 * UNITY_PI) + 0.5, asin(clamp(d.y, -1.0, 1.0)) / UNITY_PI + 0.5);
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 hdr = min(tex2Dlod(_MainTex, float4(EquirectUV(d), 0, 0)).rgb, 3.0); // clip the HDRI's own sun
                float lum = dot(hdr, float3(0.2126, 0.7152, 0.0722));
                float h = saturate(d.y);

                // Mars grading: luminance detail of the HDRI over a dusty gradient.
                float3 mars = lerp(_MarsHorizon.rgb, _MarsZenith.rgb, pow(h, 0.45));
                mars *= lerp(0.75, 1.35, saturate(lum / (lum + 0.6)));
                float3 earth = hdr * 1.1;

                float t = smoothstep(0.0, 1.0, _Terraform);
                float3 col = lerp(mars, earth, t);

                // Sun: small and with a blue halo on Mars, warmer and wider on Earth.
                float3 sunDir = normalize(_SunDir.xyz);
                float sd = dot(d, sunDir);
                float disk = smoothstep(_SunSize, _SunSize + 0.00008, sd);
                float3 halo = lerp(_SunHalo.rgb, float3(1.0, 0.92, 0.8), t);
                col += halo * (pow(saturate(sd), 90.0) * 1.2 + pow(saturate(sd), 12.0) * 0.25);
                col += disk * float3(30, 28, 25);

                // Night: very dark sky with twinkling stars (hidden by storms).
                float3 cell = floor(d * 420.0);
                float hs = frac(sin(dot(cell, float3(12.9898, 78.233, 45.164))) * 43758.5453);
                float star = step(0.9982, hs) * saturate(d.y * 5.0) * (0.55 + 0.45 * sin(_Time.y * 2.5 + hs * 90.0));
                float3 nightCol = col * 0.035 + float3(0.01, 0.012, 0.025) + star * (1.0 - _Storm) * 2.2;
                col = lerp(col, nightCol, _Night);

                // Dust storm: the sky becomes an opaque ochre haze.
                col = lerp(col, _GroundColor.rgb * 1.15, _Storm * 0.85);

                // Below horizon fades into the fog colour so the terrain edge disappears.
                col = lerp(col, _GroundColor.rgb, saturate(-d.y * 8.0));

                // Nuclear flash on the horizon.
                col += _Flash.rgb * (pow(saturate(dot(d, normalize(_FlashDir.xyz))), 6.0) * 4.0 + 0.25);

                return half4(col * _Exposure, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
