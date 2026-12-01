// Martian dust settling on a machine, drawn as a thin shell over its own meshes (see Machine.UpdateDust). _Dust (0..1,
// per renderer) is how dirty the machine is: the dust lands first on the faces turned to the sky, in patches that
// spread and join as it builds up, then runs down the sides in streaks; undersides stay clean. Matte ochre, lit by
// the Sun (with its shadows) and the sky, fogged like the rest of the world.
Shader "MarsBloom/MachineDust"
{
    Properties
    {
        _Dust ("Dust", Range(0, 1)) = 0
        _ColorA ("Dust (dark)", Color) = (0.42, 0.25, 0.15, 1)
        _ColorB ("Dust (light)", Color) = (0.66, 0.45, 0.3, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual
        Cull Back
        Offset -1, -1

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Dust;
                half4 _ColorA;
                half4 _ColorB;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                float3 p = TransformObjectToWorld(v.positionOS.xyz) + n * 0.003;     // a hair above the surface
                o.positionWS = p;
                o.normalWS = n;
                o.positionCS = TransformWorldToHClip(p);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // value noise (hash after Inigo Quilez), 0..1
            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x),
                                 lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x),
                                 lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 p = i.positionWS;
                float3 n = normalize(i.normalWS);

                // where it settles: the faces turned up, a little on the sides (in streaks), never underneath
                float top = saturate((n.y - 0.1) / 0.55);
                float side = saturate(1.0 - abs(n.y) * 1.6);
                float streak = Noise(p * float3(13.0, 1.4, 13.0));
                float cover = top + side * 0.5 * streak;

                // patches: they appear where the noise is lowest and spread as the dust builds up
                float blot = Noise(p * 2.7) * 0.6 + Noise(p * 7.9 + 31.0) * 0.4;
                float edge = _Dust * cover * 1.6 - (0.12 + 0.88 * blot);
                float mask = smoothstep(-0.05, 0.07, edge);

                // fine grains (fading out with distance so they don't shimmer), and a faint film over every top
                float dist = distance(p, GetCameraPositionWS());
                float grain = lerp(1.0, lerp(0.7, 1.0, Noise(p * 70.0)), saturate(1.0 - dist / 25.0));
                half alpha = mask * lerp(0.6, 0.95, saturate(_Dust * 1.4)) * grain;
                alpha = max(alpha, _Dust * 0.22 * top);
                if (alpha < 0.004) discard;

                half3 albedo = lerp(_ColorA.rgb, _ColorB.rgb, saturate(blot * 1.3 + (grain - 0.85)));
                Light sun = GetMainLight(TransformWorldToShadowCoord(p));
                half3 lit = sun.color * (saturate(dot(n, sun.direction)) * sun.shadowAttenuation) + SampleSH(n);
                half3 col = MixFog(albedo * lit, i.fog);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
