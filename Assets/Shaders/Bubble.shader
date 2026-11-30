// Iridescent soap-bubble film for URP: fresnel rim, thin-film rainbow, sun specular.
Shader "MarsBloom/Bubble"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Intensity ("Intensity", Float) = 1.6
        // colour bands of the film per metre of height (a planet-sized bubble needs far fewer), and their slow drift
        _BandScale ("Band scale", Float) = 0.2
        _BandSpeed ("Band drift", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Intensity;
                float _BandScale;
                float _BandSpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; float3 posWS : TEXCOORD2; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.posWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceViewDir(p.positionWS);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = normalize(i.viewWS);
                float f = 1.0 - saturate(dot(n, v));
                float rim = pow(f, 2.2);
                float3 irid = 0.5 + 0.5 * cos(6.28318 * (f * 1.7 + i.posWS.y * _BandScale + _Time.y * _BandSpeed + float3(0.0, 0.33, 0.67)));
                float3 col = irid * rim * _Intensity * _Tint.rgb;

                Light l = GetMainLight();
                float3 hv = normalize(l.direction + v);
                col += pow(saturate(dot(n, hv)), 150.0) * 5.0 * l.color;

                float a = saturate(rim * 0.85 + 0.04) * _Tint.a;
                return half4(col * _Tint.a, a);
            }
            ENDHLSL
        }
    }
}
