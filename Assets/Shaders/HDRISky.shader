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
        _Bubble ("Planet Bubble", Range(0, 1)) = 0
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
            half _Exposure, _Rotation, _Terraform, _SunSize, _Night, _Storm, _Bubble;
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

            // value noise (hash after Inigo Quilez), 0..1
            float BHash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }
            float BNoise(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(BHash(i), BHash(i + float3(1, 0, 0)), f.x),
                                 lerp(BHash(i + float3(0, 1, 0)), BHash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(BHash(i + float3(0, 0, 1)), BHash(i + float3(1, 0, 1)), f.x),
                                 lerp(BHash(i + float3(0, 1, 1)), BHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }
            // thin-film interference colour for a film "thickness" x (one cycle per unit)
            float3 Film(float x) { return 0.5 + 0.5 * cos(6.28318 * (x + float3(0.0, 0.33, 0.67))); }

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

                // The planet's bubble (free play, after the ending): its film is the sky's ceiling. Big slow swirls of
                // interference colour drift over it (thicker film draining towards the horizon), faint overhead where
                // we look through it, strong at grazing angles; a few thin black patches open near the zenith. The Sun
                // shines through it: a rainbow corona and prismatic rays round the disc; and at dawn and dusk the film
                // mirrors it, a pale ghost Sun on the opposite horizon.
                if (_Bubble > 0.001)
                {
                    float up = saturate(d.y);
                    float tm = _Time.y * 0.012;
                    float3 q = d * 2.2;
                    float3 w = float3(BNoise(q + float3(tm, 0, 0)), BNoise(q + float3(5.2, tm, 1.3)), BNoise(q + float3(1.7, 9.2, tm)));
                    float thick = BNoise(q * 1.7 + w * 2.6 + tm) + (1.0 - up) * 0.9;
                    float3 film = Film(thick * 1.6);
                    float graze = lerp(0.1, 0.5, pow(1.0 - up, 3.0));
                    float thin = smoothstep(0.75, 0.95, up) * smoothstep(0.55, 0.75, BNoise(q * 3.0 + tm * 2.0));
                    float lit = lerp(1.0, 0.15, _Night) * (1.0 - _Storm * 0.7);
                    float3 bub = film * graze * (1.0 - thin) * lit * 0.55;
                    bub -= col * thin * 0.12;                                             // black film: a touch darker

                    // the Sun through the film
                    float sunUp = saturate(sunDir.y * 6.0 + 0.4) * (1.0 - _Storm);
                    float a = degrees(acos(clamp(sd, -1.0, 1.0)));
                    float ring = exp(-pow((a - 7.5) / 1.8, 2.0));
                    bub += Film((a - 7.5) / 4.0 + 0.15) * ring * 0.45 * sunUp;
                    float3 b1 = normalize(cross(sunDir, float3(0.001, 1.0, 0.0)));
                    float3 b2 = cross(sunDir, b1);
                    float psi = atan2(dot(d, b2), dot(d, b1));
                    float rays = pow(saturate(0.5 + 0.5 * sin(psi * 23.0 + tm * 40.0)), 6.0) * 0.6
                               + pow(saturate(0.5 + 0.5 * sin(psi * 9.0 - tm * 25.0)), 4.0) * 0.4;
                    bub += Film(psi * 0.32 + a * 0.02 + tm * 3.0) * rays * exp(-a / 16.0) * step(0.0, sd) * 0.4 * sunUp;
                    float ghost = smoothstep(0.9993, 0.99975, dot(d, -sunDir));
                    bub += (Film(tm * 4.0) * 0.5 + 0.5) * ghost * 2.2 * (1.0 - _Night) * (1.0 - _Storm);

                    col += bub * _Bubble;
                }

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
