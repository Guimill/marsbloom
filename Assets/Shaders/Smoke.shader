// Soft billowing particles for the big blasts: smoke and dust (alpha blended) or fire (additive, through the blend
// factors), a puff texture times the particle's colour (_Boost lifts fire above white). Only part of the fog is
// applied, so a plume on the horizon still shows against the hazy sky.
Shader "MarsBloom/Smoke"
{
    Properties
    {
        _MainTex ("Puff", 2D) = "white" {}
        _Boost ("Boost", Float) = 1
        _FogAmount ("Fog Amount", Range(0, 1)) = 0.35
        [HideInInspector] _SrcBlend ("Src Blend", Float) = 5
        [HideInInspector] _DstBlend ("Dst Blend", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _Boost;
                half _FogAmount;
                half _SrcBlend;
                half _DstBlend;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.color = v.color;
                o.uv = v.uv;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;
                c.rgb *= _Boost;
                bool additive = _DstBlend < 1.5;
                half3 fogged = additive ? MixFogColor(c.rgb, half3(0, 0, 0), i.fog) : MixFog(c.rgb, i.fog);
                c.rgb = lerp(c.rgb, fogged, _FogAmount);
                if (additive) c.rgb *= c.a;          // Blend One One: the alpha fades the light
                return c;
            }
            ENDHLSL
        }
    }
}
