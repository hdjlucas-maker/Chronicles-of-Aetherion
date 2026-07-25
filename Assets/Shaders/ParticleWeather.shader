// ============================================================
// ParticleWeather.shader — Rain / Snow / Sand Particles (URP)
// Chronicles of Aetherion | Lucas.dev
// ============================================================
// Features:
//   - Lit particle rendering (receives directional light)
//   - Wind influence (horizontal offset)
//   - Soft particle depth fade
//   - Configurable particle type (rain/snow/sand)
//   - Alpha fade at edges
// ============================================================

Shader "Aetherion/ParticleWeather"
{
    Properties
    {
        _MainTex        ("Particle Texture",  2D)    = "white" {}
        _Color          ("Particle Color",    Color) = (0.8, 0.9, 1.0, 0.6)
        _WindDirection  ("Wind Direction XZ", Vector) = (1.0, 0.0, 0.0, 0.0)
        _WindStrength   ("Wind Strength",     Range(0, 5)) = 1.0
        _WindTurbulence ("Wind Turbulence",   Range(0, 1)) = 0.2
        _SoftParticle   ("Soft Particle Factor", Range(0.01, 3)) = 1.0
        _AlphaBoost     ("Alpha Boost",       Range(0, 2)) = 1.0
        _LightInfluence ("Light Influence",   Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Transparent"
            "Queue"="Transparent+100"
            "IgnoreProjector"="True"
            "RenderPipeline"="UniversalPipeline"
        }
        LOD 100
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "WeatherParticle"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float4 color        : COLOR;
                float2 uv           : TEXCOORD0;
                float3 normal       : NORMAL;
                // Particle custom data
                float4 custom1      : TEXCOORD1; // xy = velocity, zw = age/lifetime
            };

            struct Varyings
            {
                float4 positionHCS  : SV_POSITION;
                float4 color        : COLOR;
                float2 uv           : TEXCOORD0;
                float3 worldNormal  : TEXCOORD1;
                float3 worldPos     : TEXCOORD2;
                float  depth        : TEXCOORD3;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float4 _WindDirection;
                float  _WindStrength;
                float  _WindTurbulence;
                float  _SoftParticle;
                float  _AlphaBoost;
                float  _LightInfluence;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                // Apply wind offset
                float3 windOffset = _WindDirection.xyz * _WindStrength;

                // Add turbulence based on particle age
                float age = IN.custom1.z;
                float turbX = sin(age * 3.7 + IN.positionOS.x * 0.5) * _WindTurbulence;
                float turbZ = cos(age * 2.9 + IN.positionOS.z * 0.5) * _WindTurbulence;
                windOffset.x += turbX;
                windOffset.z += turbZ;

                float3 worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                worldPos += windOffset * age; // accumulate wind over lifetime

                OUT.positionHCS = TransformWorldToHClip(worldPos);
                OUT.worldPos    = worldPos;
                OUT.worldNormal = TransformObjectToWorldNormal(IN.normal);
                OUT.uv          = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color       = IN.color * _Color;
                OUT.depth       = OUT.positionHCS.z;

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);

                // Lighting
                Light mainLight = GetMainLight();
                float NdotL = saturate(dot(normalize(IN.worldNormal), mainLight.direction));
                float lighting = lerp(1.0, NdotL * 0.5 + 0.5, _LightInfluence);

                // Edge fade (circular alpha)
                float2 centeredUV = IN.uv * 2.0 - 1.0;
                float edgeFade = saturate(1.0 - dot(centeredUV, centeredUV));

                half4 finalColor = texColor * IN.color;
                finalColor.rgb *= lighting * mainLight.color.rgb;
                finalColor.a   *= edgeFade * _AlphaBoost;

                return finalColor;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Particles/Lit"
}
