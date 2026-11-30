// Title-screen planet: own light direction (independent of the in-game sun), soft terminator,
// dusty rim on the day side and a faint night side. Loaded with Shader.Find from Resources.
Shader "MarsBloom/MenuPlanet"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _LightDir ("Light Direction (towards light)", Vector) = (-1, 0.3, -0.4, 0)
        [HDR] _LightColor ("Light Color", Color) = (1.6, 1.45, 1.3, 1)
        _RimColor ("Rim Color", Color) = (1, 0.55, 0.35, 1)
        _Ambient ("Ambient", Float) = 0.02
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _LightDir;
                half4 _LightColor;
                half4 _RimColor;
                half _Ambient;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; float2 uv : TEXCOORD2; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceViewDir(p.positionWS);
                o.uv = v.uv;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 l = normalize(_LightDir.xyz);
                float3 v = normalize(i.viewWS);
                half3 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb;
                float ndl = dot(n, l);
                float day = smoothstep(-0.12, 0.35, ndl) * saturate(ndl * 0.7 + 0.35);
                float fres = pow(1.0 - saturate(dot(n, v)), 3.0);
                half3 col = albedo * (_LightColor.rgb * day + _Ambient);
                col += _RimColor.rgb * fres * smoothstep(-0.25, 0.4, ndl) * 0.9;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
