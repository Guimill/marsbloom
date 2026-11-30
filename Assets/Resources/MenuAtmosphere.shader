// Title-screen atmosphere halo: additive glow on a shell around the planet that fades smoothly
// from the planet's limb to the shell's edge, brighter on the sunlit side.
Shader "MarsBloom/MenuAtmosphere"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1.4, 0.6, 0.35, 1)
        _LightDir ("Light Direction (towards light)", Vector) = (-1, 0.3, -0.4, 0)
        _PlanetRadius ("Planet Radius (world)", Float) = 10
        _ShellRadius ("Shell Radius (world)", Float) = 11.5
        _Center ("Center (world)", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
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

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _LightDir;
                float _PlanetRadius;
                float _ShellRadius;
                float4 _Center;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 ro = GetCameraPositionWS();
                float3 rd = normalize(i.positionWS - ro);
                float3 oc = _Center.xyz - ro;
                float along = dot(oc, rd);
                float3 closest = ro + rd * along;
                float d = length(closest - _Center.xyz);
                float t = saturate((d - _PlanetRadius) / (_ShellRadius - _PlanetRadius));
                float g = pow(1.0 - t, 3.0);
                g *= saturate((d - _PlanetRadius * 0.92) / (_PlanetRadius * 0.08));   // thin haze over the disk edge only
                float3 dir = normalize(closest - _Center.xyz);
                float lit = smoothstep(-0.35, 0.6, dot(dir, normalize(_LightDir.xyz)));
                return half4(_Color.rgb * g * lit, 1);
            }
            ENDHLSL
        }
    }
}
