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
        _HeightMap ("Height (planet radii)", 2D) = "black" {}
        _HeightScale ("Height Scale", Float) = 0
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
            TEXTURE2D(_HeightMap); SAMPLER(sampler_HeightMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _LightDir;
                half4 _LightColor;
                half4 _RimColor;
                half _Ambient;
                float4 _HeightMap_TexelSize;
                float _HeightScale;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; float2 uv : TEXCOORD2; float3 normalOS : TEXCOORD3; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceViewDir(p.positionWS);
                o.uv = v.uv;
                o.normalOS = v.normalOS;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                if (_HeightScale > 0)
                {
                    // relief: the height's slope east and north (uv = longitude / 2pi, latitude / pi + 1/2) tilts the
                    // sphere's normal; the tangents come from the object-space normal (east = d/dlon, north = d/dlat)
                    float3 no = normalize(i.normalOS);
                    float3 e = float3(-no.z, 0, no.x);
                    float ce = length(e);
                    if (ce > 0.02)
                    {
                        e /= ce;
                        float3 nth = cross(e, no);
                        float2 t = _HeightMap_TexelSize.xy;
                        float hE = SAMPLE_TEXTURE2D(_HeightMap, sampler_HeightMap, i.uv + float2(t.x, 0)).r;
                        float hW = SAMPLE_TEXTURE2D(_HeightMap, sampler_HeightMap, i.uv - float2(t.x, 0)).r;
                        float hN = SAMPLE_TEXTURE2D(_HeightMap, sampler_HeightMap, i.uv + float2(0, t.y)).r;
                        float hS = SAMPLE_TEXTURE2D(_HeightMap, sampler_HeightMap, i.uv - float2(0, t.y)).r;
                        float dEast = (hE - hW) * _HeightScale / (2.0 * t.x * 6.2831853 * ce);
                        float dNorth = (hN - hS) * _HeightScale / (2.0 * t.y * 3.1415927);
                        n = normalize(TransformObjectToWorldNormal(normalize(no - e * dEast - nth * dNorth)));
                    }
                }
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
